// Executes the real upload submit callback with fake network/audio; no browser or microphone.
const fs = require('node:fs');
const vm = require('node:vm');
const assert = require('node:assert/strict');
const path = require('node:path');
const source = fs.readFileSync(path.resolve(__dirname, '../../../EnglishFun.Web/wwwroot/js/site.js'), 'utf8');
const start = source.indexOf("    form.addEventListener('submit', async (event) => {");
assert(start >= 0);
const callback = source.slice(start, source.lastIndexOf('\n});'));
let submit, poll;
const nonceInput = { value: 'initial-protected-token-fixture' };
const serverNonce = 'fresh-protected-token-fixture';
const sandbox = {
    recordedBlob: {}, generation: 0,
    form: { action: '/Coach/Audio', querySelector: () => nonceInput, addEventListener: (_name, handler) => { submit = handler; } },
    uploadBtn: {}, statusElem: {}, resultElem: {},
    document: { querySelector: () => ({value: 'general'}) },
    FormData: class { append() {} },
    setInterval: (handler) => { poll = handler; return 1; }, clearInterval: () => {},
    fetch: async (url) => ({ ok: true, json: async () => url === '/Coach/Audio'
        ? { jobId: '00000000-0000-0000-0000-000000000001', status: 'Pending', nonce: serverNonce }
        : { status: 'Succeeded', result: { mode: 'live', cefr: 'B1', scores: {}, feedback: [], disclaimer: 'Estimate.' } } })
};
vm.runInNewContext(callback, sandbox);
(async () => {
    await submit({ preventDefault() {} });
    assert.equal(typeof poll, 'function');
    await poll();
    assert.equal(nonceInput.value, serverNonce, 'Successful upload must retain the fresh server-issued nonce for the next submission.');
    console.log('PASS');
})().catch(error => { console.error(error.message); process.exitCode = 1; });
