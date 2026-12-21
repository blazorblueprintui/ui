// chart-number-format.js
// Formats a chart's numbers in the app's culture (#666).

/**
 * Installs number formatters on a resolved option and removes the hints that asked for them.
 *
 * .NET sends the culture (`bbNumberFormat`) and, where the app set one, a .NET-style format
 * (`bbValueFormat`: N, P or C with a number of decimals) on an axis label, the tooltip or a
 * series label. ECharts works the values out itself (axis ticks, stacked totals), so they can
 * only be formatted here, with Intl.NumberFormat. Without this ECharts formats every number
 * as en-US does, whatever the app's culture.
 *
 * Axis labels are formatted on value and log axes, the tooltip's values everywhere, and series
 * labels on bars and lines. A formatter the option already has is left alone.
 * @param {object} option - Resolved ECharts option (functions can't be cloned, so call it last)
 * @returns {object}
 */
export function applyNumberFormats(option) {
  if (!option || typeof option !== 'object') return option;
  const settings = option.bbNumberFormat;
  delete option.bbNumberFormat;
  const culture = settings?.culture || 'en-US';
  const currency = settings?.currency || null;

  const axes = [option.xAxis, option.yAxis].flatMap(a => (Array.isArray(a) ? a : a ? [a] : []));
  for (const axis of axes) {
    const label = axis.axisLabel;
    if (!label) continue;
    const format = label.bbValueFormat;
    delete label.bbValueFormat;
    if (label.formatter || (axis.type !== 'value' && axis.type !== 'log')) continue;
    const formatter = numberFormatter(culture, currency, format);
    label.formatter = value => formatter(value);
  }

  const tooltips = Array.isArray(option.tooltip) ? option.tooltip : option.tooltip ? [option.tooltip] : [];
  for (const tooltip of tooltips) {
    const format = tooltip.bbValueFormat;
    delete tooltip.bbValueFormat;
    if (tooltip.valueFormatter) continue;
    const formatter = numberFormatter(culture, currency, format);
    tooltip.valueFormatter = value => (Array.isArray(value) ? value.map(formatter).join(', ') : formatter(value));
  }

  for (const series of Array.isArray(option.series) ? option.series : []) {
    const label = series?.label;
    if (!label) continue;
    const format = label.bbValueFormat;
    delete label.bbValueFormat;
    if (label.formatter || (series.type !== 'bar' && series.type !== 'line')) continue;
    const formatter = numberFormatter(culture, currency, format);
    label.formatter = params => formatter(Array.isArray(params.value) ? params.value[params.value.length - 1] : params.value);
  }

  return option;
}

const cache = new Map();

/**
 * A function formatting numbers in the culture with a .NET-style format; anything that isn't a
 * number comes back as text.
 * @param {string} culture
 * @param {string|null} currency - ISO code for C formats
 * @param {string|undefined} format - N, P or C with optional digits
 * @returns {(value: any) => string}
 */
export function numberFormatter(culture, currency, format) {
  const key = `${culture}|${currency}|${format || ''}`;
  let formatter = cache.get(key);
  if (!formatter) {
    let intl;
    try {
      intl = new Intl.NumberFormat(culture, intlOptions(format, currency));
    } catch {
      intl = new Intl.NumberFormat('en-US', intlOptions(format, null));
    }
    formatter = value => {
      if (value === null || value === undefined || value === '' || value === '-') return value ?? '';
      const number = typeof value === 'number' ? value : Number(value);
      return Number.isFinite(number) ? intl.format(number) : String(value);
    };
    cache.set(key, formatter);
  }
  return formatter;
}

function intlOptions(format, currency) {
  const match = /^([NPC])(\d{0,2})$/i.exec(format || '');
  if (!match) return {};
  const kind = match[1].toUpperCase();
  const digits = match[2] === '' ? undefined : Number(match[2]);
  const fixed = digits === undefined ? {} : { minimumFractionDigits: digits, maximumFractionDigits: digits };
  if (kind === 'P') return { style: 'percent', ...(digits === undefined ? { maximumFractionDigits: 2 } : fixed) };
  if (kind === 'C' && currency) return { style: 'currency', currency, ...fixed };
  // N, and C with no currency known: .NET's N defaults to two decimals.
  return digits === undefined ? { minimumFractionDigits: 2, maximumFractionDigits: 2 } : fixed;
}
