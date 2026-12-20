// Browser-only bindings. The Z42 controller supplies ordered requests and
// independently checks every result. Each invocation owns a fresh Chromium.
import { chromium } from 'playwright-core';
import { readFile } from 'node:fs/promises';
import { extname } from 'node:path';

import {timing, memory, BoundaryMismatch} from './metrics.mjs';

const [manifest, plan, mode] = process.argv.slice(2);
const assets = JSON.parse(await readFile(manifest, "utf8"));
const files = new Map(Object.entries(assets.files));
const sources = {};
for (const [name, path] of Object.entries(assets.sources)) {
    sources[name] = await readFile(path, "utf8");
}

const browser = await chromium.launch({executablePath: process.env.CHROME_BIN || '/usr/bin/chromium'});
async function openPage() {
    const page = await browser.newPage({serviceWorkers: 'block'});
    page.on('console', msg => { if (msg.type() === 'error') console.error(msg.text()); });
    const types = {'.js':'text/javascript', '.mjs':'text/javascript', '.wasm':'application/wasm', '.json':'application/json'};
    await page.route('**/*', route => {
        const url = new URL(route.request().url());
        if (url.origin !== 'https://bench.invalid') return route.abort();
        const name = url.pathname.slice(1);
        if (!name) return route.fulfill({contentType:'text/html', body:'<!doctype html><title>Bench</title>'});
        if (!files.has(name)) return route.fulfill({status:404});
        return route.fulfill({path:files.get(name), contentType:types[extname(name)] || 'application/octet-stream'});
    });
    await page.goto('https://bench.invalid/');
    const info = await page.evaluate(async ({sources, names, mode, variant}) => {
        const starts = [];
        globalThis.benchMark = phase => {
            if (phase === 'warmup' || phase === 'begin') starts.push(performance.now());
            if (phase !== 'warmup' && mode === 'time') performance.mark('bench:' + phase);
        };
        const {load} = await import('/adapter.mjs');
        const {measure, version, jiterpreter} = await load({sources, names, variant});
        globalThis.run = requests => requests.map(r => {
            starts.length = 0;
            const row = JSON.parse(measure(r.case, JSON.stringify(r.input), r.loops, r.warmup));
            if (mode === 'time') {
                if (starts.length !== 4) throw Error('Missing warmup intervals');
                row.warmup_ns = starts.slice(1).map((end, i) => Math.round((end - starts[i]) * 1e6));
            }
            return row;
        });
        return {version, jiterpreter};
    }, {sources, names:[...files.keys()], mode, variant:assets.variant});
    return {page, ...info};
}

try {
    const requests = JSON.parse(await readFile(plan, 'utf8'));
    const rows = [];
    let version, jiterpreter;
    // Only correctness vectors may share runtime state across cases.
    for (const batch of mode === 'verify' ? [requests] : requests.map(r => [r])) {
        const rejected = [];
        const context = assets.variant + ' ' + mode + ' ' + batch[0].case;
        for (;;) {
            const current = await openPage();
            const {page} = current;
            version ??= current.version;
            jiterpreter ??= current.jiterpreter;
            if (version !== current.version) throw Error('Runtime version changed');
            const run = () => page.evaluate(input => globalThis.run(input), batch);
            try {
                if (mode === 'memory') rows.push(await memory(browser, page, run));
                else if (mode === 'time') {
                    const [row] = await timing(browser, run);
                    for (const attempt of rejected) {
                        for (const key of ['ops', 'checksum', 'output']) {
                            if (JSON.stringify(attempt.row[key]) !== JSON.stringify(row[key]))
                                throw Error('Inconsistent result on retry: ' + key);
                        }
                    }
                    rows.push({...row, rejected:rejected.map(e => e.readings)});
                } else if (mode === 'verify') rows.push(...await run());
                else throw Error('Unknown browser mode');
                break;
            } catch (error) {
                if (!(error instanceof BoundaryMismatch) || rejected.length >= 2)
                    throw Error(context + ': ' + error.message, {cause:error});
                rejected.push(error);
            } finally {
                await page.close();
            }
        }
    }
    console.log(JSON.stringify({version, jiterpreter, rows, browser:browser.version()}));
} finally {
    await browser.close();
}
