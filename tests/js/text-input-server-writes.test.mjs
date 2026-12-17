import assert from 'node:assert/strict';
import { test } from 'node:test';
import { readFile } from 'node:fs/promises';

const base = '../../src/BlazorBlueprint.Components/wwwroot/js/';
const guard = await readFile(new URL(`${base}composition-guard.js`, import.meta.url), 'utf8');
const source = (await readFile(new URL(`${base}text-input.js`, import.meta.url), 'utf8'))
  .replace("'./composition-guard.js?assets=2'", `'data:text/javascript;base64,${Buffer.from(guard).toString('base64')}'`);
const { initialize, updateConfig, dispose } = await import(`data:text/javascript;base64,${Buffer.from(source).toString('base64')}`);

// Like a real input: `value` is an accessor on the prototype, and typing changes the text
// without going through it.
class FakeInput {
  #text = '';
  #listeners = new Map();
  get value() { return this.#text; }
  set value(next) { this.#text = next == null ? '' : String(next); }
  addEventListener(name, handler) { this.#listeners.set(name, handler); }
  removeEventListener(name) { this.#listeners.delete(name); }
  fire(name) { this.#listeners.get(name)?.(); }
  userTypes(text) {
    this.#text = text;
    this.fire('input');
  }
}

// Each test plays the browser and the server: `type` is the user, `serverRenders` is Blazor
// assigning a bound value, and `answer` settles the oldest report still waiting on the server.
function fixture(t, mode = 'immediate') {
  const frames = [];
  globalThis.requestAnimationFrame = fn => frames.push(fn);
  globalThis.cancelAnimationFrame = id => { frames[id - 1] = null; };
  t.mock.timers.enable({ apis: ['setTimeout'] });
  t.after(() => {
    delete globalThis.requestAnimationFrame;
    delete globalThis.cancelAnimationFrame;
  });
  const element = new FakeInput();
  const reports = [];
  const dotNetRef = {
    invokeMethodAsync: (method, value) => new Promise(resolve => reports.push({ method, value, resolve }))
  };
  const id = `text-input-${Math.random()}`;
  initialize(element, dotNetRef, id, { mode, debounceMs: 100 });
  t.after(() => dispose(id));
  return {
    id, element, reports,
    type(text) {
      element.userTypes(text);
      frames.splice(0).forEach(fn => fn?.());
    },
    serverRenders(value) { element.value = value; },
    async answer() {
      reports.shift().resolve();
      await Promise.resolve();
      await Promise.resolve();
    }
  };
}

test('an echo that arrives after more typing does not replace the newer text (#663)', async t => {
  const s = fixture(t);
  s.type('K');
  s.type('Ko');
  s.type('Kon');

  s.serverRenders('K');
  assert.equal(s.element.value, 'Kon');
  await s.answer();
  s.serverRenders('Ko');
  await s.answer();
  s.serverRenders('Kon');
  await s.answer();

  assert.equal(s.element.value, 'Kon');
  assert.deepEqual(s.reports, []);
});

test('typing between the echo and its answer is kept', async t => {
  const s = fixture(t);
  s.type('a');
  s.serverRenders('a');
  s.type('ab');
  await s.answer();
  assert.equal(s.element.value, 'ab');
  s.serverRenders('ab');
  await s.answer();
  assert.equal(s.element.value, 'ab');
});

test('debounced: text typed while the debounced report is unanswered is kept', async t => {
  const s = fixture(t, 'debounced');
  s.type('ab');
  t.mock.timers.tick(100);
  s.type('abc');
  s.serverRenders('ab');
  await s.answer();
  assert.equal(s.element.value, 'abc');

  t.mock.timers.tick(100);
  s.serverRenders('abc');
  await s.answer();
  assert.equal(s.element.value, 'abc');
  assert.deepEqual(s.reports.map(r => r.value), []);
});

test('a value the server sets while nothing is in flight is applied at once', async t => {
  const s = fixture(t);
  s.type('abc');
  s.serverRenders('abc');
  await s.answer();

  s.serverRenders(null);
  assert.equal(s.element.value, '');
  s.serverRenders('preset');
  assert.equal(s.element.value, 'preset');
});

test('a value the server changes in answer to a report arrives once it has caught up', async t => {
  const s = fixture(t);
  s.type('a');
  s.type('ab');

  s.serverRenders('A');
  await s.answer();
  assert.equal(s.element.value, 'ab');

  s.serverRenders('AB');
  await s.answer();
  assert.equal(s.element.value, 'AB');
});

test('a held value is dropped when the user keeps typing, and the next one wins', async t => {
  const s = fixture(t);
  s.type('a');
  s.serverRenders('A');
  s.type('ab');
  await s.answer();
  assert.equal(s.element.value, 'ab');
  s.serverRenders('AB');
  await s.answer();
  assert.equal(s.element.value, 'AB');
});

test('onchange mode: the server can replace the text while the user is typing, as before', async t => {
  const s = fixture(t, 'onchange');
  s.type('abc');
  s.serverRenders('from server');
  assert.equal(s.element.value, 'from server');
});

test('onchange mode: a value set in answer to the change arrives', async t => {
  const s = fixture(t, 'onchange');
  s.type('send this');
  s.element.fire('change');
  s.serverRenders(null);
  assert.equal(s.element.value, 'send this');
  await s.answer();
  assert.equal(s.element.value, '');
});

test('a report that is never answered stops holding the server back after a while', t => {
  const s = fixture(t);
  s.type('a');
  s.serverRenders('from server');
  assert.equal(s.element.value, 'a');
  t.mock.timers.tick(10000);
  assert.equal(s.element.value, 'from server');
});

test('switching to onchange with a report pending lets the server write again', t => {
  const s = fixture(t, 'debounced');
  s.type('a');
  updateConfig(s.id, { mode: 'onchange', debounceMs: 100 });
  s.serverRenders('from server');
  assert.equal(s.element.value, 'from server');
});

test('dispose gives the element back its own value property', t => {
  const s = fixture(t);
  dispose(s.id);
  assert.equal(Object.getOwnPropertyDescriptor(s.element, 'value'), undefined);
  s.element.userTypes('a');
  s.serverRenders('b');
  assert.equal(s.element.value, 'b');
});
