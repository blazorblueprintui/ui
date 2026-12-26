import assert from 'node:assert/strict';
import { test } from 'node:test';
import { readFile } from 'node:fs/promises';

// WebKit keeps painting a clip's old shape when only the shape's attributes change (#696), so
// the renderer re-attaches a clip's shape after each frame that changed it.

const wwwroot = new URL('../../src/BlazorBlueprint.Components/wwwroot/', import.meta.url);
const dataUrl = source => `data:text/javascript;base64,${Buffer.from(source).toString('base64')}`;

async function loadRenderer() {
  let source = await readFile(new URL('js/echarts-renderer.js', wwwroot), 'utf8');
  for (const name of ['chart-theme', 'world-map', 'chart-number-format']) {
    const url = new URL(`js/${name}.js`, wwwroot);
    const dependency = (await readFile(url, 'utf8')).replaceAll('import.meta.url', JSON.stringify(url.href));
    source = source.replace(`'./${name}.js'`, `'${dataUrl(dependency)}'`);
  }
  return import(dataUrl(source.replaceAll('import.meta.url', JSON.stringify(wwwroot.href))));
}

test('a clip whose shape changed in a frame has the shape re-attached', async t => {
  const clip = width => ({
    width,
    attached: 0,
    childNodes: [{}],
    get innerHTML() { return `<path d="l${this.width} 0"></path>`; },
    append(...nodes) {
      assert.deepEqual(nodes, this.childNodes);
      this.attached++;
    }
  });
  const line = clip(0);
  const still = clip(100);
  const listeners = {};
  const zr = { on: (name, listener) => { listeners[name] = listener; }, off() {} };
  const chart = {
    // ECharts paints the first frame of the animation from setOption.
    setOption: () => listeners.rendered?.(),
    getZr: () => zr,
    isDisposed: () => false,
    dispose() {}
  };
  const element = {
    isConnected: true,
    querySelectorAll: selector => selector === 'clipPath' ? [line, still] : []
  };
  const root = Object.assign(new EventTarget(), { appendChild() {}, removeChild() {} });
  const globals = {
    window: { echarts: { init: () => chart } },
    document: { documentElement: root, getElementById: () => element, createElement: () => ({ style: {}, getContext: () => null }) },
    getComputedStyle: () => ({ color: '', fontFamily: 'sans-serif', getPropertyValue: () => '' }),
    ResizeObserver: class { observe() {} disconnect() {} },
    MutationObserver: class { observe() {} disconnect() {} }
  };
  for (const [key, value] of Object.entries(globals)) {
    const original = Object.getOwnPropertyDescriptor(globalThis, key);
    Object.defineProperty(globalThis, key, { value, configurable: true, writable: true });
    t.after(() => original ? Object.defineProperty(globalThis, key, original) : delete globalThis[key]);
  }

  const renderer = await loadRenderer();
  await renderer.initialize('chart', { series: [{ type: 'line', data: [1, 2] }] });
  const [lineStart, stillStart] = [line.attached, still.attached];

  for (const width of [40, 100]) {
    line.width = width;
    listeners.rendered?.();
  }
  assert.equal(line.attached - lineStart, 2, 'once for each frame that changed it');

  listeners.rendered?.();
  assert.equal(line.attached - lineStart, 2, 'not when nothing changed');
  assert.equal(still.attached, stillStart, 'not for another clip');
  renderer.dispose('chart');
});
