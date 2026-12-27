// Exercise the actual Chromium clocks and RSS barriers before accepting data.
import {chromium} from 'playwright-core';
import {timing, memory, withClockRetries} from './metrics.mjs';

async function calibrate(page) {
    await page.route('https://bench.invalid/', route => route.fulfill({contentType:'text/html', body:'<!doctype html>'}));
    await page.goto('https://bench.invalid/');
    const [idle, busy] = await timing(browser, () => page.evaluate(async () => {
        const rows = [];
        for (const wait of [true, false]) {
            performance.mark('bench:begin');
            const start = performance.now();
            if (wait) await new Promise(resolve => setTimeout(resolve, 150));
            else while (performance.now() - start < 150) {}
            rows.push({wall_ns:Math.round((performance.now()-start)*1e6)});
            performance.mark('bench:end');
        }
        return rows;
    }));
    const rss = await memory(browser, page, () => page.evaluate(async () => {
        globalThis.benchMark('begin');
        globalThis.heap = new WebAssembly.Memory({initial:1024});
        new Uint8Array(globalThis.heap.buffer).fill(1);
        await new Promise(resolve => setTimeout(resolve, 100));
        globalThis.benchMark('end');
        return [{}];
    }));
    const growth = (rss.sampled_rss_bytes - rss.baseline_rss_bytes) / 1048576;
    if (idle.cpu_ns >= idle.wall_ns / 4 || busy.cpu_ns < 4 * idle.cpu_ns ||
        Math.abs(growth - 64) > 8 || rss.rss_samples < 3) throw Error('Chromium resource calibration failed');
    return {idle, busy, growth, samples:rss.rss_samples};
}

const browser = await chromium.launch({executablePath:process.env.CHROME_BIN || '/usr/bin/chromium'});
try {
    const result = await withClockRetries('Chromium calibration', async rejected => {
        const page = await browser.newPage();
        try {
            const probe = await calibrate(page);
            return {...probe, rejected:rejected.map(e => e.readings)};
        } finally {
            await page.close();
        }
    });
    console.log(JSON.stringify(result));
} finally {
    await browser.close();
}
