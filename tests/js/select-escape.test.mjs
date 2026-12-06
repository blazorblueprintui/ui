import assert from 'node:assert/strict';
import { test } from 'node:test';
import { readFile } from 'node:fs/promises';

const read = name => readFile(new URL(`../../src/BlazorBlueprint.Primitives/wwwroot/js/primitives/${name}`, import.meta.url), 'utf8');
const dataUrl = text => `data:text/javascript;base64,${Buffer.from(text).toString('base64')}`;

// One copy of the escape stack, shared by the select and by the dialog these tests put under it.
const escapeUrl = dataUrl(await read('escape-keydown.js'));
const escapeStack = await import(escapeUrl);
const { setupKeyboardNavigation } = await import(dataUrl((await read('select.js')).replace("'./escape-keydown.js'", `'${escapeUrl}'`)));

// An open select whose listbox does not have focus yet. WebKit does not focus a button on click,
// so between the click that opens the list and the listbox taking focus, focus is on <body> (#649).
function openSelect(t) {
  const previousDocument = globalThis.document;
  const listboxHandlers = new Map();
  const documentHandlers = new Map();
  const calls = [];
  const body = { tagName: 'BODY' };
  const listbox = {
    addEventListener: (name, callback) => listboxHandlers.set(name, callback),
    removeEventListener: name => listboxHandlers.delete(name),
    querySelectorAll: () => []
  };
  globalThis.document = {
    body, activeElement: body,
    getElementById: () => listbox,
    addEventListener: (name, callback) => documentHandlers.set(name, callback),
    removeEventListener: name => documentHandlers.delete(name)
  };
  const ref = name => ({ invokeMethodAsync: async method => { calls.push(`${name}.${method}`); } });
  escapeStack.initialize(ref('dialog'), 'dialog', 'JsOnDismissEscape');
  const handle = setupKeyboardNavigation('list', ref('select'), false);
  t.after(() => {
    handle.dispose();
    escapeStack.dispose('dialog');
    globalThis.document = previousDocument;
  });
  return {
    calls, body, listbox, handle,
    press(key, target) {
      const event = {
        key, target, stopped: false,
        preventDefault() {},
        stopPropagation() { this.stopped = true; }
      };
      // The key goes to the focused element first and bubbles to the document unless stopped.
      if (target === listbox) {
        listboxHandlers.get('keydown')(event);
      }
      if (!event.stopped) {
        documentHandlers.get('keydown')?.(event);
      }
    }
  };
}

test('Escape closes only the select while focus is still on the body', t => {
  const s = openSelect(t);
  s.press('Escape', s.body);
  assert.deepEqual(s.calls, ['select.JsOnEscapeKey']);
});

test('Escape on the focused listbox closes the select once', t => {
  const s = openSelect(t);
  s.press('Escape', s.listbox);
  assert.deepEqual(s.calls, ['select.JsOnEscapeKey']);
});

test('other keys are left alone while focus is on the body', t => {
  const s = openSelect(t);
  s.press('ArrowDown', s.body);
  assert.deepEqual(s.calls, []);
});

test('once the select has closed, Escape goes to the dialog under it', t => {
  const s = openSelect(t);
  s.handle.dispose();
  s.press('Escape', s.body);
  assert.deepEqual(s.calls, ['dialog.JsOnDismissEscape']);
});
