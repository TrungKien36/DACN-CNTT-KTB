const fs = require('node:fs');
const path = require('node:path');
const vm = require('node:vm');
const assert = require('node:assert/strict');

const view = fs.readFileSync(path.resolve(__dirname, '../../EnglishFun.Web/Views/Coach/Job.cshtml'), 'utf8');
const start = view.indexOf('(function pollJobStatus()');
const end = view.indexOf('</script>', start);
assert(start >= 0 && end > start);
const script = view.slice(start, end);

const events = Array.from({length: 24}, () => ({status: 200, data: {status: 'Processing'}}));
events.push(
    {status: 429, retryAfter: '45'},
    {status: 503},
    {networkError: true},
    {status: 200, data: {status: 'Succeeded'}}
);
const tasks = [];
const delays = [];
const banner = {querySelector: () => ({textContent: ''}), setAttribute() {}};
let now = 0;
let requests = 0;
let inFlight = 0;
let peakInFlight = 0;
let reloads = 0;
const sandbox = {
    Date: {now: () => now},
    document: {getElementById: () => banner},
    window: {location: {reload: () => { reloads++; }}},
    setTimeout: (callback, delay) => { tasks.push({callback, delay}); delays.push(delay); return tasks.length; },
    clearTimeout: () => {},
    fetch: async () => {
        requests++;
        inFlight++;
        peakInFlight = Math.max(peakInFlight, inFlight);
        const event = events.shift();
        assert(event, 'Polling exceeded expected sequence');
        try {
            if (event.networkError) throw new Error('temporary network failure');
            return {
                status: event.status, ok: event.status === 200,
                redirected: false, headers: {get: () => event.retryAfter || null},
                json: async () => event.data
            };
        } finally { inFlight--; }
    }
};

vm.runInNewContext(script, sandbox);
(async () => {
    while (tasks.length) {
        const task = tasks.shift();
        now += task.delay;
        await task.callback();
    }
    assert.equal(now >= 60000, true, 'A slow job must keep polling for at least 60 simulated seconds');
    assert.equal(requests, 28);
    assert.equal(peakInFlight, 1);
    assert(delays.includes(45000), '429 must obey Retry-After');
    assert(delays.some(delay => delay > 2500 && delay < 45000), '5xx/network must back off');
    assert.equal(reloads, 1);
    console.log('PASS: 60s processing, 429, 503, network retry, terminal stop');
})().catch(error => { console.error(error); process.exitCode = 1; });
