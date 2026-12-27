import assert from 'node:assert/strict';
import {test} from 'node:test';
import {BoundaryMismatch, withClockRetries} from './metrics.mjs';

test('accept the first valid clock window and retain rejected readings', async () => {
    const readings = {cpu_ns:487000, wall_ns:168799000, guest_wall_ns:150200000};
    let attempts = 0;
    const result = await withClockRetries('probe', async rejected => {
        if (++attempts === 1) throw new BoundaryMismatch(readings, {wall_ns:150200000});
        return rejected.map(e => e.readings);
    });
    assert.equal(attempts, 2);
    assert.deepEqual(result, [readings]);
});

test('persistent clock skew blocks publication after two retries', async () => {
    let attempts = 0;
    await assert.rejects(withClockRetries('probe', async () => {
        attempts++;
        throw new BoundaryMismatch({}, {});
    }), error => error.cause instanceof BoundaryMismatch);
    assert.equal(attempts, 3);
});

test('other calibration and result errors fail immediately', async () => {
    for (const failure of ['Invalid thread timing', 'Chromium resource calibration failed', 'Inconsistent result on retry']) {
        let attempts = 0;
        const error = Error(failure);
        await assert.rejects(withClockRetries('probe', async () => {
            attempts++;
            throw error;
        }), e => e.cause === error);
        assert.equal(attempts, 1);
    }
});
