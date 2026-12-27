import {readFileSync} from 'node:fs';

// CDP timestamps are in microseconds. Only pair user marks on the same
// renderer main thread. Browser-wide process totals include unrelated work.
async function trace(browser, run) {
    const session = await browser.newBrowserCDPSession();
    const marks = [];
    session.on('Tracing.dataCollected', ({value}) => {
        for (const event of value) if (event.name.startsWith('bench:')) marks.push(event);
    });
    try {
        await session.send('Tracing.start', {categories:'-*,blink.user_timing', transferMode:'ReportEvents'});
        const result = await run();
        const complete = new Promise(resolve => session.once('Tracing.tracingComplete', resolve));
        await session.send('Tracing.end');
        if ((await complete).dataLossOccurred) throw Error('Incomplete Chromium trace');
        const {processInfo} = await session.send('SystemInfo.getProcessInfo');
        const pid = marks[0]?.pid;
        if (!processInfo.some(p => p.type === 'renderer' && p.id === pid) ||
            marks.some(m => m.pid !== pid || m.tid !== pid)) throw Error('Unknown renderer thread');
        return {result, marks, pid};
    } finally {
        await session.detach();
    }
}

// Only clock-window mismatches can be retried. A missing CPU clock,
// broken trace or wrong output always fails the run.
export class BoundaryMismatch extends Error {
    constructor(readings, row) {
        super('Inconsistent timing boundaries ' + JSON.stringify(readings));
        this.readings = readings;
        this.row = row;
    }
}

// Both the host probe and real samples must pass the same clock check.
// Each attempt owns its page. Never retry a trace, RSS or correctness error.
export async function withClockRetries(context, attempt) {
    const rejected = [];
    for (;;) {
        try {
            return await attempt(rejected);
        } catch (error) {
            if (!(error instanceof BoundaryMismatch) || rejected.length >= 2)
                throw Error(context + ': ' + error.message, {cause:error});
            rejected.push(error);
        }
    }
}

export async function timing(browser, run) {
    const {result, marks} = await trace(browser, run);
    if (marks.length !== result.length * 2) throw Error('Missing timing marks');
    return result.map((row, i) => {
        const [start, end] = marks.slice(i*2, i*2+2);
        const wall = (end.ts - start.ts) * 1000;
        const cpu = (end.tts - start.tts) * 1000;
        const readings = {cpu_ns:cpu, wall_ns:wall, guest_wall_ns:row.wall_ns};
        if (start.name !== 'bench:begin' || end.name !== 'bench:end' ||
            !Number.isSafeInteger(cpu) || cpu <= 0 || cpu > wall + 1000000 ||
            !Number.isSafeInteger(wall) || wall <= 0 ||
            !Number.isSafeInteger(row.wall_ns) || row.wall_ns <= 0)
            throw Error('Invalid thread timing ' + JSON.stringify(readings));
        if (Math.abs(wall - row.wall_ns) > Math.max(2000000, row.wall_ns * 0.1))
            throw new BoundaryMismatch(readings, row);
        // Both reported clocks now use exactly the same trace events.
        return {...row, ...readings};
    });
}

// Synchronous barriers are installed only in the separate memory pass.
// Sampling starts after setup/warmup and stops before output serialization.
export async function memory(browser, page, run) {
    const {pid} = await trace(browser, () => page.evaluate(() => { performance.mark('bench:pid'); }));
    let timer, baseline, peak = 0, samples = 0, failure;
    function sample() {
        try {
            const status = readFileSync('/proc/' + pid + '/status', 'utf8');
            const bytes = Number(status.match(/^VmRSS:\s+(\d+) kB/m)?.[1]) * 1024;
            if (!(bytes > 0)) throw Error('Missing renderer RSS');
            peak = Math.max(peak, bytes);
            samples++;
        } catch (e) { failure = e; }
    }
    await page.route('https://bench.invalid/rss/*', route => {
        const phase = new URL(route.request().url()).pathname;
        if (phase === '/rss/begin' && !baseline) {
            sample();
            baseline = peak;
            timer = setInterval(sample, 5);
        } else if (phase === '/rss/end' && timer) {
            clearInterval(timer);
            timer = null;
            sample();
        } else failure = Error('Invalid RSS markers');
        return route.fulfill({body:'ok'});
    });
    await page.evaluate(() => {
        globalThis.benchMark = phase => {
            if (phase === 'warmup') return;
            const request = new XMLHttpRequest();
            request.open('GET', '/rss/' + phase, false);
            request.send();
            if (request.status !== 200) throw Error('RSS barrier failed');
        };
    });
    try {
        const [row] = await run();
        if (failure) throw failure;
        if (timer !== null || samples < 2) throw Error('Incomplete RSS pass');
        return {...row, baseline_rss_bytes:baseline, sampled_rss_bytes:peak, rss_samples:samples};
    } finally { clearInterval(timer); }
}
