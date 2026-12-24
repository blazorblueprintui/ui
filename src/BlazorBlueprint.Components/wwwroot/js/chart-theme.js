// chart-theme.js
// CSS variable resolution and theme change detection for ECharts

/**
 * Recursively walk an option object and resolve any string values
 * that contain CSS var() references to computed color values.
 * @param {object} option - ECharts option object
 * @param {HTMLElement} contextElement - Element for getComputedStyle
 * @returns {object} - New option object with resolved colors
 */
export function resolveThemeColors(option, contextElement) {
  if (!option || !contextElement) return option;
  const resolved = applyPageFont(deepResolve(structuredClone(option), contextElement), contextElement);
  return applyLineDots(applyInactiveLegendColors(resolved, contextElement), contextElement);
}

/** The colour the chart sits on. */
function surfaceColor(style) {
  return convertToUsableColor(
    style.getPropertyValue('--bb-surface').trim() || style.getPropertyValue('--background').trim() || '#fff');
}

/**
 * Greys a hidden series' legend entry with the theme's muted colour (#688). ECharts' own fixed
 * #ccc is close to the normal text colour on a dark card. The mix is solid, as a transparent
 * colour would show darker where the ring overlaps the line.
 * @param {object} option - Resolved ECharts option
 * @param {HTMLElement} el - The chart's element
 * @returns {object}
 */
function applyInactiveLegendColors(option, el) {
  const legend = option?.legend;
  if (!legend || typeof legend !== 'object' || Array.isArray(legend)) return option;
  const style = getComputedStyle(el);
  const muted = style.getPropertyValue('--muted-foreground').trim();
  if (!muted) return option;

  const color = convertToUsableColor(
    `color-mix(in srgb, ${convertToUsableColor(muted)} 45%, ${surfaceColor(style)})`);
  legend.inactiveColor ??= color;
  legend.inactiveBorderColor ??= color;
  legend.lineStyle = { ...legend.lineStyle, inactiveColor: legend.lineStyle?.inactiveColor ?? color };
  return option;
}

/** A ring with a 2px stroke, as an ECharts image symbol `box` pixels wide. */
function ringSymbol(box, fill, stroke) {
  const svg = `<svg xmlns="http://www.w3.org/2000/svg" width="${box}" height="${box}" viewBox="0 0 ${box} ${box}">`
    + `<circle cx="${box / 2}" cy="${box / 2}" r="${box / 2 - 1}" fill="${fill}" stroke="${stroke}" stroke-width="2"/></svg>`;
  return `image://data:image/svg+xml;charset=utf-8,${encodeURIComponent(svg)}`;
}

/**
 * Has the legend draw a line's own legend ring rather than its points' image (#688). ECharts
 * can't recolour an image as it does its own symbols, and stretches it to the legend's size.
 * The legend reads the series' symbol, so that becomes the ring for the series' current state,
 * shown or hidden, and each point is given the point's image. A visual stage runs on every
 * update, before anything is drawn, so this covers clicks on the legend too.
 * @param {object} echarts - The ECharts library; call before creating a chart
 */
export function registerLegendRings(echarts) {
  echarts.registerVisual({
    seriesType: 'line',
    // Hidden series too: the legend still draws them.
    performRawSeries: true,
    reset(series, ecModel) {
      const rings = series.get('bbLegendRings');
      if (!rings) return;
      const hidden = ecModel.isSeriesFiltered(series);
      series.getData().setVisual('symbol', hidden ? rings.hidden : rings.shown);
      if (hidden) return;
      const point = series.get('symbol');
      return { dataEach: (data, index) => data.setItemVisual(index, 'symbol', point) };
    }
  });
}

/**
 * Draws a line's points as rings in the series' colour, filled with the surface the chart sits
 * on (#670). ECharts' own ring, `emptyCircle`, is filled with a fixed white, which shows as white
 * dots on a dark card. Its fill can't be set, and a plain circle filled with the surface would
 * hand that fill to the tooltip's and legend's colour marks, so each point is drawn as a small
 * SVG image instead. The series keeps its own colour for everything else.
 * @param {object} option - Resolved ECharts option
 * @param {HTMLElement} el - The chart's element
 * @returns {object}
 */
function applyLineDots(option, el) {
  if (!option || !Array.isArray(option.series)) return option;
  const lines = option.series.filter(s => s && s.type === 'line' && s.showSymbol !== false && !s.symbol);
  if (lines.length === 0) return option;

  const style = getComputedStyle(el);
  const surface = surfaceColor(style);
  // ECharts draws a line's symbol in the legend at 0.8 of the item's height, 14 by default.
  const legendBox = (option.legend?.itemHeight ?? 14) * 0.8;
  const inactive = option.legend?.inactiveBorderColor ?? '#ccc';
  const palette = Array.isArray(option.color) ? option.color : [];
  const paletteIndex = paletteIndexer(option.series);

  for (const series of lines) {
    const color = solidColor(series.lineStyle?.color) ?? solidColor(series.itemStyle?.color)
      ?? solidColor(palette[paletteIndex(series) % (palette.length || 1)]);
    if (!color) continue;

    // The point's ring is 2px wide, centred on the edge of a circle of the dot's size, as
    // ECharts draws its own ring.
    const size = (typeof series.symbolSize === 'number' ? series.symbolSize : 4);
    const box = size + 2;
    series.symbol = ringSymbol(box, surface, color);
    series.bbLegendRings = {
      shown: ringSymbol(legendBox, surface, color),
      hidden: ringSymbol(legendBox, surface, inactive)
    };
    series.symbolSize = box;
    // The line and the tooltip's mark take the colour the palette would have given.
    series.lineStyle = { ...(series.lineStyle || {}), color: series.lineStyle?.color ?? color };
    if (!series.itemStyle?.color) series.itemStyle = { ...(series.itemStyle || {}), color };
  }
  return option;
}

/**
 * ECharts gives palette colours by series name, in the order names first appear.
 * @param {object[]} series
 * @returns {(s: object) => number}
 */
function paletteIndexer(series) {
  const order = [];
  series.forEach((s, i) => {
    const key = s?.name ?? `\0${i}`;
    if (!order.includes(key)) order.push(key);
  });
  return s => Math.max(0, order.indexOf(s?.name ?? `\0${series.indexOf(s)}`));
}

/**
 * A colour string, or the first stop of a gradient; null for anything else.
 * @param {any} value
 * @returns {string|null}
 */
function solidColor(value) {
  if (typeof value === 'string' && value) return value;
  if (value && Array.isArray(value.colorStops) && typeof value.colorStops[0]?.color === 'string') {
    return value.colorStops[0].color;
  }
  return null;
}

/**
 * Gives the chart the font of the element it sits in, as every other component inherits it.
 * ECharts otherwise draws its text in its own default font (Microsoft YaHei on Windows) and
 * writes it inline on each <text>, where CSS can't reach it. A font the option already sets
 * is kept. A different font for one chart is a CSS font-family on the chart or its parent.
 * @param {object} option - Resolved ECharts option object
 * @param {HTMLElement} el - The chart's element
 * @returns {object}
 */
function applyPageFont(option, el) {
  if (!option || typeof option !== 'object') return option;
  const fontFamily = getComputedStyle(el).fontFamily;
  if (!fontFamily) return option;
  const textStyle = option.textStyle && typeof option.textStyle === 'object' ? option.textStyle : {};
  if (!textStyle.fontFamily) {
    option.textStyle = { ...textStyle, fontFamily };
  }
  return option;
}

/**
 * @param {any} obj
 * @param {HTMLElement} el
 * @returns {any}
 */
function deepResolve(obj, el) {
  if (obj === null || obj === undefined) return obj;

  if (typeof obj === 'string') {
    return resolveValue(obj, el);
  }

  if (Array.isArray(obj)) {
    return obj.map(item => deepResolve(item, el));
  }

  if (typeof obj === 'object') {
    for (const key of Object.keys(obj)) {
      obj[key] = deepResolve(obj[key], el);
    }
  }

  return obj;
}

/**
 * Resolve a single string value. If it contains var(--x), compute it.
 * Handles OKLCH values by converting to hex.
 * @param {string} value
 * @param {HTMLElement} el
 * @returns {string}
 */
function resolveValue(value, el) {
  if (typeof value !== 'string') return value;

  const varRegex = /var\(\s*(--[a-zA-Z0-9-]+)\s*(?:,\s*([^)]+))?\s*\)/g;
  if (!varRegex.test(value)) {
    // A colour-mix of plain colours, such as a bar's fill opacity on a hex colour (#670).
    return /^color-mix\s*\(/i.test(value) ? convertToUsableColor(value) : value;
  }

  // Reset regex lastIndex after test
  varRegex.lastIndex = 0;

  const resolved = value.replace(varRegex, (_match, varName, fallback) => {
    const computed = getComputedStyle(el).getPropertyValue(varName).trim();
    if (computed) {
      return convertToUsableColor(computed);
    }
    return fallback ? fallback.trim() : _match;
  });

  // If the result is still a complex CSS expression (e.g., color-mix()),
  // resolve it to a hex color through the canvas context
  if (resolved !== value && /color-mix\s*\(/i.test(resolved)) {
    return convertToUsableColor(resolved);
  }

  return resolved;
}

/**
 * Convert any CSS color expression to an rgb()/rgba() string that ECharts can parse.
 *
 * ECharts' internal zrender color parser understands hex, rgb/rgba, hsl/hsla, and
 * named colours, but NOT CSS Level 4 formats such as oklch().
 *
 * ## Why pure math is used — and why it works in ALL browsers
 *
 * CSS custom properties (e.g. `--chart-1: oklch(81% .1 252)`) are returned
 * verbatim by `getComputedStyle(el).getPropertyValue('--name')` in every browser
 * (Chrome, Firefox, Safari, Edge, Brave, Opera…).  The browser never normalises
 * or resolves a custom-property token value — it simply stores and returns the
 * raw text.  Therefore the string we receive is always the original oklch()
 * expression regardless of the browser, and we need to convert it ourselves.
 *
 * The `oklchToRgb` function below is self-contained JavaScript math (Oklab
 * reference matrices).  It uses no browser API, so it produces identical results
 * in Chrome, Firefox, Safari, and all Chromium forks.
 *
 * Additional note: Chrome 111+ also stopped normalising oklch when it appears as
 * a *resolved* non-custom value (e.g. reading back `element.style.color`).
 * Firefox and Safari still normalise those to rgb().  Neither behaviour affects
 * us because we only read from custom properties.
 *
 * Other CSS Level 4 expressions (e.g. color-mix()) that do not use oklch are
 * attempted via a DOM fallback; if that also returns oklch (Chrome behaviour),
 * the result is passed to the math converter.
 *
 * @param {string} colorValue - Any CSS colour string
 * @returns {string} - ECharts-compatible colour string
 */
function convertToUsableColor(colorValue) {
  // Fast-path: already in a format ECharts understands
  if (/^#[0-9a-fA-F]{3,8}$/.test(colorValue)) return colorValue;
  if (/^rgba?\(/.test(colorValue)) return colorValue;
  if (/^hsla?\(/.test(colorValue)) return colorValue;

  // Handle bare OKLCH token without wrapper (e.g. "0.81 0.10 252")
  if (/^\d/.test(colorValue) && colorValue.includes(' ') && !colorValue.includes('(')) {
    colorValue = `oklch(${colorValue})`;
  }

  // Convert oklch() using self-contained math — browser APIs are unreliable here
  if (/^oklch\(/i.test(colorValue)) {
    const rgb = oklchToRgb(colorValue);
    if (rgb) return rgb;
  }

  // Fallback: DOM-based resolution for other expressions (color-mix, etc.)
  const tmp = document.createElement('div');
  tmp.style.color = colorValue;
  document.documentElement.appendChild(tmp);
  const resolved = getComputedStyle(tmp).color;
  document.documentElement.removeChild(tmp);

  // A colour-mix computes to color(srgb r g b / a), which ECharts can't read.
  const srgb = /^color\(srgb\s+([-\d.e]+)\s+([-\d.e]+)\s+([-\d.e]+)(?:\s*\/\s*([-\d.e]+))?\s*\)$/i.exec(resolved || '');
  if (srgb) {
    const [r, g, b] = srgb.slice(1, 4).map(c => Math.round(Math.min(1, Math.max(0, Number(c))) * 255));
    const a = srgb[4] === undefined ? 1 : Math.min(1, Math.max(0, Number(srgb[4])));
    return a === 1 ? `rgb(${r}, ${g}, ${b})` : `rgba(${r}, ${g}, ${b}, ${a})`;
  }

  // If DOM returned a parseable non-oklch value, use it
  if (resolved && resolved !== 'rgba(0, 0, 0, 0)' && !/^oklch\(/i.test(resolved)) {
    return resolved;
  }
  // If DOM still returned oklch (e.g. color-mix with oklch inputs), try converting it
  if (resolved && /^oklch\(/i.test(resolved)) {
    const rgb = oklchToRgb(resolved);
    if (rgb) return rgb;
  }

  return colorValue;
}

/**
 * Convert an oklch() colour string to an rgb() string using self-contained math.
 * Implements the official Oklab/OKLCH → sRGB conversion matrices.
 *
 * This function is entirely browser-agnostic — it performs pure arithmetic with
 * no browser API calls, so it produces identical results in Chrome, Firefox,
 * Safari, Edge, Brave, and any other JavaScript environment.
 *
 * Handles both "oklch(L C H)" (L as 0–1) and "oklch(L% C H)" (L as 0–100%).
 * Accepts both space-separated and comma-separated component syntax.
 * Optionally ignores a trailing "/ alpha" component.
 *
 * @param {string} oklchStr - e.g. "oklch(0.42 0.18 266)" or "oklch(42% .18 266)"
 * @returns {string|null} - rgb() string, or null if the input could not be parsed
 */
function oklchToRgb(oklchStr) {
  const m = oklchStr.match(
    /oklch\(\s*([\d.]+)(%?)\s*,?\s*([\d.]+)\s*,?\s*([\d.]+)\s*(?:\/\s*[\d.]+%?\s*)?\)/i
  );
  if (!m) return null;

  let L = parseFloat(m[1]);
  if (m[2] === '%') L /= 100;       // percentage form → 0–1
  const C = parseFloat(m[3]);
  const H = parseFloat(m[4]);

  // 1. oklch → oklab
  const hRad = (H * Math.PI) / 180;
  const a = C * Math.cos(hRad);
  const b = C * Math.sin(hRad);

  // 2. oklab → linear sRGB  (Oklab reference matrix)
  const l_ = L + 0.3963377774 * a + 0.2158037573 * b;
  const m_ = L - 0.1055613458 * a - 0.0638541728 * b;
  const s_ = L - 0.0894841775 * a - 1.2914855480 * b;

  const l3 = l_ * l_ * l_;
  const m3 = m_ * m_ * m_;
  const s3 = s_ * s_ * s_;

  const rLin = +4.0767416621 * l3 - 3.3077115913 * m3 + 0.2309699292 * s3;
  const gLin = -1.2684380046 * l3 + 2.6097574011 * m3 - 0.3413193965 * s3;
  const bLin = -0.0041960863 * l3 - 0.7034186147 * m3 + 1.7076147010 * s3;

  // 3. linear sRGB → sRGB gamma + clamp to [0, 255]
  const toSrgbByte = (linear) => {
    const v = Math.max(0, Math.min(1, linear));
    const gamma = v <= 0.0031308 ? 12.92 * v : 1.055 * Math.pow(v, 1 / 2.4) - 0.055;
    return Math.round(gamma * 255);
  };

  return `rgb(${toSrgbByte(rLin)}, ${toSrgbByte(gLin)}, ${toSrgbByte(bLin)})`;
}

/**
 * Watch for theme changes (dark/light mode toggle) via MutationObserver
 * and custom 'bb-theme-changed' events.
 *
 * Observes the <html> element for class or data-theme attribute changes.
 * Also listens for 'bb-theme-changed' custom events on <html>, allowing
 * developers to trigger chart color updates after programmatically changing
 * CSS variables (e.g., dynamic theming, theme builders).
 *
 * Usage:
 *   document.documentElement.dispatchEvent(new CustomEvent('bb-theme-changed'));
 *
 * @param {Function} callback - Called when theme changes
 * @returns {Function} - Cleanup function to stop watching
 */
export function watchThemeChanges(callback) {
  const target = document.documentElement;

  const observer = new MutationObserver((mutations) => {
    for (const mutation of mutations) {
      if (mutation.type === 'attributes' &&
        (mutation.attributeName === 'class' || mutation.attributeName === 'data-theme')) {
        // Delay to let CSS variables update
        requestAnimationFrame(() => callback());
        break;
      }
    }
  });

  observer.observe(target, {
    attributes: true,
    attributeFilter: ['class', 'data-theme']
  });

  // Listen for custom theme change events (e.g., from dynamic theme editors)
  const onThemeChanged = () => requestAnimationFrame(() => callback());
  target.addEventListener('bb-theme-changed', onThemeChanged);

  return () => {
    observer.disconnect();
    target.removeEventListener('bb-theme-changed', onThemeChanged);
  };
}
