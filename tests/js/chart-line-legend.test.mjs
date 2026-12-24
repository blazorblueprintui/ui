import assert from 'node:assert/strict';
import { test } from 'node:test';
import { readFile } from 'node:fs/promises';

// A line's ring in the legend (#688), as the bundled ECharts draws it through the real renderer.

const wwwroot = new URL('../../src/BlazorBlueprint.Components/wwwroot/', import.meta.url);
const dataUrl = source => `data:text/javascript;base64,${Buffer.from(source).toString('base64')}`;

const echarts = await import(dataUrl(await readFile(new URL('lib/echarts/echarts.min.js', wwwroot), 'utf8')));

let moduleId = 0;

// A fresh copy each time, as the renderer keeps the ECharts it first loads.
async function loadRenderer() {
  let source = await readFile(new URL('js/echarts-renderer.js', wwwroot), 'utf8');
  for (const name of ['chart-theme', 'world-map', 'chart-number-format']) {
    const url = new URL(`js/${name}.js`, wwwroot);
    const dependency = (await readFile(url, 'utf8')).replaceAll('import.meta.url', JSON.stringify(url.href));
    source = source.replace(`'./${name}.js'`, `'${dataUrl(dependency)}'`);
  }
  return import(dataUrl(`${source.replaceAll('import.meta.url', JSON.stringify(wwwroot.href))}\n// ${moduleId++}`));
}

const themes = {
  light: { '--background': '#ffffff', '--muted-foreground': '#737373' },
  dark: { '--background': '#0a0a0a', '--bb-surface': '#171717', '--muted-foreground': '#a1a1a1' }
};
const colors = { Revenue: '#e11d48', Costs: '#2563eb' };

const channels = color => color.startsWith('#')
  ? color.slice(1).match(color.length === 4 ? /./g : /../g).map(c => parseInt(c.padStart(2, c), 16))
  : color.match(/[\d.]+/g).slice(0, 3).map(Number);

/** The browser's part in resolving a colour-mix, for `color-mix(in <space>, <a> <n>%, <b>)`. */
function computeColor(value) {
  const mix = /^color-mix\(in \w+,\s*(.+?)\s+([\d.]+)%,\s*(.+)\)$/.exec(value);
  if (!mix) return value;
  const [a, b] = [channels(mix[1]), channels(mix[3])];
  const share = Number(mix[2]) / 100;
  return `color(srgb ${a.map((c, i) => (c * share + b[i] * (1 - share)) / 255).join(' ')})`;
}

async function render(t, { theme = 'light', selected, legend = {}, series = {} } = {}) {
  const state = { theme };
  let chart;
  const html = new EventTarget();
  html.appendChild = html.removeChild = () => {};
  const element = { isConnected: true };
  const globals = {
    window: { echarts: {
      ...echarts,
      init: () => (chart = echarts.init(null, null, { renderer: 'svg', ssr: true, width: 600, height: 260 }))
    } },
    document: { documentElement: html, getElementById: () => element, createElement: () => ({ style: {}, getContext: () => null }) },
    getComputedStyle: el => ({
      color: el.style ? computeColor(el.style.color) : '',
      fontFamily: 'sans-serif',
      getPropertyValue: name => themes[state.theme][name] ?? ''
    }),
    ResizeObserver: class { observe() {} disconnect() {} },
    MutationObserver: class { observe() {} disconnect() {} },
    requestAnimationFrame: callback => callback()
  };
  const originals = Object.keys(globals).map(key => [key, Object.getOwnPropertyDescriptor(globalThis, key)]);
  for (const [key, value] of Object.entries(globals)) {
    Object.defineProperty(globalThis, key, { value, configurable: true, writable: true });
  }

  const renderer = await loadRenderer();
  t.after(() => {
    renderer.dispose('chart');
    for (const [key, descriptor] of originals) {
      if (descriptor) Object.defineProperty(globalThis, key, descriptor);
      else delete globalThis[key];
    }
  });

  await renderer.initialize('chart', {
    animation: false,
    color: Object.values(colors),
    legend: { show: true, bottom: 0, selected, ...legend },
    xAxis: { type: 'category', data: ['Jan', 'Feb', 'Mar'] },
    yAxis: { type: 'value' },
    series: Object.keys(colors).map((name, i) => (
      { type: 'line', name, data: [1 + i, 3 + i, 2 + i], showSymbol: true, symbolSize: 4, ...series }))
  });

  return {
    chart,
    setTheme(name) {
      state.theme = name;
      html.dispatchEvent(new Event('bb-theme-changed'));
    },
    /** Every ring drawn. ECharts marks a point's image with its series; the legend's come in order. */
    rings() {
      const attribute = (text, name) => new RegExp(`\\s${name}="([^"]*)"`).exec(text)?.[1];
      let entry = 0;
      return [...chart.renderToSVGString().matchAll(/<image [^>]*>/g)].map(([tag]) => {
        const svg = decodeURIComponent(attribute(tag, 'href').split(',')[1]);
        const legend = attribute(tag, 'ecmeta_ssr_type') !== 'chart';
        const matrix = /matrix\(([\d.]+)/.exec(tag);
        const size = Number(attribute(tag, 'width')) * Number(matrix?.[1] ?? 1);
        return {
          legend,
          series: Object.keys(colors)[legend ? entry++ : Number(attribute(tag, 'ecmeta_series_index'))],
          fill: attribute(svg, 'fill'),
          stroke: attribute(svg, 'stroke'),
          strokeWidth: Number(attribute(svg, 'stroke-width')) * size / Number(attribute(svg, 'width')),
          size
        };
      });
    },
    legendRing(name) {
      return this.rings().find(r => r.legend && r.series === name);
    },
    legendText(name) {
      return new RegExp(`<text[^>]*fill="([^"]+)"[^>]*>${name}</text>`).exec(chart.renderToSVGString())?.[1];
    }
  };
}

const isGrey = color => {
  const c = channels(color);
  return Math.max(...c) - Math.min(...c) <= 2;
};

const contrast = (a, b) => {
  const luminance = color => channels(color).map(c => c / 255)
    .map(c => (c <= 0.04045 ? c / 12.92 : ((c + 0.055) / 1.055) ** 2.4))
    .reduce((sum, c, i) => sum + c * [0.2126, 0.7152, 0.0722][i], 0);
  const [low, high] = [luminance(a), luminance(b)].sort((x, y) => x - y);
  return (high + 0.05) / (low + 0.05);
};

test('#688 a line hidden with Hidden has a grey ring in the legend', async t => {
  const f = await render(t, { selected: { Revenue: false } });
  assert.ok(isGrey(f.legendRing('Revenue').stroke), `ring is ${f.legendRing('Revenue').stroke}`);
  assert.equal(f.legendRing('Costs').stroke, colors.Costs);
});

test('#688 a click on the legend greys the ring and a second click restores it', async t => {
  const f = await render(t);
  const click = () => f.chart.dispatchAction({ type: 'legendToggleSelect', name: 'Revenue' });
  assert.equal(f.legendRing('Revenue').stroke, colors.Revenue);

  click();
  assert.ok(isGrey(f.legendRing('Revenue').stroke), `ring is ${f.legendRing('Revenue').stroke}`);
  assert.equal(f.legendRing('Costs').stroke, colors.Costs);

  click();
  assert.equal(f.legendRing('Revenue').stroke, colors.Revenue);
});

test('#688 the legend ring is 2px wide whatever the size of the dots', async t => {
  for (const symbolSize of [4, 10]) {
    const f = await render(t, { series: { symbolSize } });
    const width = f.legendRing('Revenue').strokeWidth;
    assert.ok(Math.abs(width - 2) < 0.05, `ring is ${width.toFixed(2)}px wide with ${symbolSize}px dots`);
  }
});

test('the points keep their own size, colour and surface fill (#670)', async t => {
  const f = await render(t, { theme: 'dark', selected: { Revenue: false } });
  const points = f.rings().filter(r => !r.legend);
  assert.equal(points.length, 3);
  for (const point of points) {
    assert.deepEqual(
      { size: point.size, strokeWidth: point.strokeWidth, stroke: point.stroke, fill: point.fill },
      { size: 6, strokeWidth: 2, stroke: colors.Costs, fill: themes.dark['--bb-surface'] });
  }
  assert.equal(f.legendRing('Costs').fill, themes.dark['--bb-surface']);
});

test('#688 a hidden entry is muted against the theme, and follows a theme change', async t => {
  const f = await render(t, { selected: { Revenue: false } });
  for (const theme of ['dark', 'light']) {
    f.setTheme(theme);
    const surface = themes[theme]['--bb-surface'] ?? themes[theme]['--background'];
    const text = f.legendText('Revenue');
    const ratio = contrast(text, surface);
    assert.ok(ratio > 1.3 && ratio < 3, `${theme}: hidden text ${text} has ${ratio.toFixed(1)}:1 contrast`);
    assert.equal(f.legendRing('Revenue').stroke, text);
  }
});

test('an inactive colour set in the option is kept', async t => {
  const f = await render(t, { selected: { Revenue: false }, legend: { inactiveColor: '#123456', inactiveBorderColor: '#654321' } });
  assert.equal(f.legendText('Revenue'), '#123456');
  assert.equal(f.legendRing('Revenue').stroke, '#654321');
});
