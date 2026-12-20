const { test } = require('node:test');
const assert = require('node:assert/strict');
const { readFileSync } = require('node:fs');
const vm = require('node:vm');
const source = name => readFileSync(`${__dirname}/../uoProjects/wwwroot/js/${name}.js`, 'utf8');

function requests() {
    const events = {}, channels = [], scrolls = [], stored = new Map();
    let target = null;
    const tab = { opener: {}, location: { replace(url) { this.url = url; } } };
    const context = {
        URL, crypto: { randomUUID: () => 'random-id' }, setTimeout: () => 1, clearTimeout() {},
        matchMedia: () => ({ matches: true }),
        sessionStorage: { getItem: key => stored.get(key), setItem: (key, value) => stored.set(key, value), removeItem: key => stored.delete(key) },
        BroadcastChannel: class {
            constructor(id) { this.id = id; channels.push(this); }
            postMessage(message) { this.message = message; }
            close() { this.closed = true; }
        },
        document: {
            baseURI: 'https://portal.test/', hidden: false,
            documentElement: { scrollHeight: 2000 },
            getElementById: () => target,
            addEventListener: (name, callback) => events[name] = callback
        },
        window: {
            addEventListener: (name, callback) => events[name] = callback,
            open: url => { tab.url = url; return tab; },
            scrollTo: options => { assert.equal(options.top, context.document.documentElement.scrollHeight); scrolls.push(options.behavior); }
        }
    };
    vm.runInNewContext(source('requests'), context);
    return { api: context.window.requestOutlook, context, tab, channels, events, stored, scrolls,
        showPrompt() { target = { focus: () => scrolls.push('focus') }; } };
}

test('PDF credentials travel over a private channel after readiness, without URL credentials or an opener', () => {
    const { api, tab, channels } = requests();
    assert.equal(api.openPdf('https://api.test/files/url', 'private-token'), true);
    assert.equal(tab.opener, null);
    assert.equal(new URL(tab.url).searchParams.get('channel'), channels[0].id);
    assert.ok(!tab.url.includes('private-token'));
    assert.equal(channels[0].message, undefined);
    channels[0].onmessage({ data: { type: 'ready' } });
    assert.equal(channels[0].message.accessToken, 'private-token');
    assert.equal(channels[0].closed, true);
});

test('blocked PDF popups release their channel and report failure', () => {
    const { api, context, channels } = requests();
    context.window.open = () => null;
    assert.equal(api.openPdf('https://api.test/files/url', 'private-token'), false);
    assert.equal(channels[0].closed, true);
});

test('returning from Outlook waits for the prompt, scrolls to the page bottom, and respects reduced motion', () => {
    const state = requests();
    state.api.open('outlook');
    state.events.blur();
    state.events.focus();
    state.showPrompt();
    state.api.watchConfirmation('confirmation');
    assert.deepEqual(state.scrolls, ['auto', 'focus']);
    state.events.focus();
    assert.equal(state.scrolls.length, 4);
    state.api.clearConfirmation();
    state.events.blur();
    state.events.focus();
    assert.equal(state.scrolls.length, 4);
});

test('return focus scrolls even when the browser did not deliver an earlier blur event', () => {
    const state = requests();
    state.showPrompt();
    state.api.open('outlook');
    state.api.watchConfirmation('confirmation');
    state.events.focus();
    assert.deepEqual(state.scrolls, ['auto', 'focus']);
});

test('hidden tabs defer scrolling until visibility returns', () => {
    const state = requests();
    state.showPrompt();
    state.api.watchConfirmation('confirmation');
    state.api.open('outlook');
    state.context.document.hidden = true;
    state.events.visibilitychange();
    state.events.focus();
    assert.deepEqual(state.scrolls, []);
    state.context.document.hidden = false;
    state.events.visibilitychange();
    assert.deepEqual(state.scrolls, ['auto', 'focus']);
});

async function opening(statuses) {
    const elements = Object.fromEntries(['heading', 'message', 'retry'].map(id => [id, {
        textContent: '', hidden: true,
        classList: { add() { elements[id].hidden = true; }, remove() { elements[id].hidden = false; } },
        addEventListener(name, callback) { this[name] = callback; }
    }]));
    let channel, navigated, request;
    const context = {
        URL, URLSearchParams, AbortSignal,
        location: { search: '?channel=random-channel', replace: url => navigated = url },
        document: { getElementById: id => elements[id] },
        BroadcastChannel: class { constructor() { channel = this; } close() {} postMessage() {} },
        fetch: async (endpoint, options) => {
            request = { endpoint, options };
            const status = statuses.shift();
            return { ok: status === 200, status, json: async () => ({ url: 'https://storage.test/document.pdf' }) };
        }
    };
    vm.runInNewContext(source('opening'), context);
    channel.onmessage({ data: { type: 'open-pdf', endpoint: 'https://api.test/url', accessToken: 'secret' } });
    await new Promise(resolve => setImmediate(resolve));
    return { elements, request, navigated: () => navigated };
}

test('foreground PDF fetch authenticates and refuses credential-carrying redirects', async () => {
    const state = await opening([200]);
    assert.equal(state.request.options.headers.Authorization, 'Bearer secret');
    assert.equal(state.request.options.redirect, 'error');
    assert.equal(state.request.options.credentials, 'omit');
    assert.equal(state.navigated(), 'https://storage.test/document.pdf');
});

test('temporary PDF failures can retry without returning to the background app', async () => {
    const state = await opening([503, 200]);
    assert.equal(state.elements.retry.hidden, false);
    await state.elements.retry.click();
    assert.equal(state.navigated(), 'https://storage.test/document.pdf');
});

for (const status of [401, 403, 404]) {
    test(`PDF authorization failure ${status} explains the next step without retrying`, async () => {
        const state = await opening([status]);
        assert.equal(state.elements.retry.hidden, true);
        assert.match(state.elements.message.textContent, status === 401 ? /sign in again/ : /no longer available/);
        assert.equal(state.navigated(), undefined);
    });
}
