const fs = require('node:fs');
const path = require('node:path');
const vm = require('node:vm');
const assert = require('node:assert/strict');

const source = fs.readFileSync(path.resolve(__dirname, '../../EnglishFun.Web/wwwroot/js/site.js'), 'utf8');
const start = source.indexOf("    form.addEventListener('submit', async (event) => {");
assert(start >= 0, 'Audio submit handler must exist');
const handlerSource = source.slice(start, source.lastIndexOf('\n});'));

function harness(receipts, statuses) {
    let submit;
    const polls = [];
    const submittedNonces = [];
    const nonceInput = { value: 'server-token-1' };
    const form = {
        action: '/Coach/Audio',
        querySelector: () => nonceInput,
        addEventListener: (_event, callback) => { submit = callback; }
    };
    class FakeFormData {
        constructor() { this.nonce = nonceInput.value; }
        append() {}
    }
    const sandbox = {
        form, recordedBlob: {}, generation: 0, liveTranscript: '',
        uploadBtn: {}, statusElem: {}, resultElem: {},
        document: { querySelector: () => ({ value: 'general' }) },
        FormData: FakeFormData,
        setTimeout: callback => { polls.push(callback); return polls.length; },
        clearTimeout: () => {}, clearInterval: () => {},
        fetch: async (url, options) => {
            if (url === '/Coach/Audio') {
                submittedNonces.push(options.body.nonce);
                const next = receipts.shift();
                if (next instanceof Error) throw next;
                return { ok: true, json: async () => next };
            }
            return { ok: true, json: async () => statuses.shift() };
        }
    };
    vm.runInNewContext(handlerSource, sandbox);
    return {
        sandbox, nonceInput, submittedNonces,
        submit: () => submit({ preventDefault() {} }),
        poll: async () => { const callback = polls.shift(); assert(callback); await callback(); }
    };
}

(async () => {
    for (const firstStatus of ['Succeeded', 'Failed']) {
        const h = harness([
            { jobId: 'job-one', nonce: 'server-token-2' },
            { jobId: 'job-two', nonce: 'server-token-3' }
        ], [
            { status: firstStatus, result: firstStatus === 'Succeeded' ? { mode: 'mock', scores: {}, feedback: [] } : undefined },
            { status: 'Succeeded', result: { mode: 'mock', scores: {}, feedback: [] } }
        ]);
        await h.submit();
        assert.equal(h.nonceInput.value, 'server-token-2');
        await h.poll();
        await h.submit();
        assert.deepEqual(h.submittedNonces, ['server-token-1', 'server-token-2']);
        await h.poll();
        assert.equal(h.nonceInput.value, 'server-token-3');
    }

    const retry = harness([new Error('network lost'), { jobId: 'job-one', nonce: 'server-token-2' }], []);
    await retry.submit();
    assert.equal(retry.nonceInput.value, 'server-token-1');
    await retry.submit();
    assert.deepEqual(retry.submittedNonces, ['server-token-1', 'server-token-1']);
    assert.equal(retry.nonceInput.value, 'server-token-2');

    let releaseReceipt;
    const delayedReceipt = new Promise(resolve => { releaseReceipt = resolve; });
    const reset = harness([delayedReceipt], []);
    const pendingUpload = reset.submit();
    await Promise.resolve();
    reset.sandbox.generation++;
    releaseReceipt({ jobId: 'job-one', nonce: 'server-token-2' });
    await pendingUpload;
    assert.equal(reset.nonceInput.value, 'server-token-2');
    console.log('PASS: consecutive audio, failed job, uncertain retry and reset nonce');
})().catch(error => { console.error(error); process.exitCode = 1; });
