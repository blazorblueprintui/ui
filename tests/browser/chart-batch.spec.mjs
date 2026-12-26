import { test, expect } from '@playwright/test';

// The v4.3 chart additions (#669, #670) as the browser draws them.

const chart = (page, testId) => page.locator(`[data-testid="${testId}"]`);

async function ready(locator) {
    await expect(locator.locator('svg text').first()).toBeAttached({ timeout: 15_000 });
}

/** Bounding boxes of the chart's SVG elements matching a selector, relative to the chart. */
function boxes(locator, selector) {
    return locator.evaluate((host, sel) => {
        const origin = host.getBoundingClientRect();
        return [...host.querySelectorAll(sel)].map(el => {
            const r = el.getBoundingClientRect();
            return {
                left: r.left - origin.left, right: r.right - origin.left, text: el.textContent,
                fill: el.getAttribute('fill'), stroke: el.getAttribute('stroke')
            };
        });
    }, selector);
}

test('#669 a legend on the right sits beside the plot, not over it', async ({ page }) => {
    await page.goto('/charts/bar', { waitUntil: 'networkidle' });
    const host = chart(page, 'legend-right-chart');
    await ready(host);

    const legend = (await boxes(host, 'svg text')).filter(t => /visitors/.test(t.text));
    expect(legend.length).toBe(2);
    // The dashed split lines run across the whole plot.
    const gridLines = await boxes(host, 'svg path[stroke-dasharray]');
    expect(gridLines.length).toBeGreaterThan(0);
    const plotRight = Math.max(...gridLines.map(l => l.right));
    const legendLeft = Math.min(...legend.map(t => t.left));
    expect(legendLeft).toBeGreaterThan(plotRight);
});

test('#670 an outlined bar has a faded fill and a solid outline', async ({ page }) => {
    await page.goto('/charts/bar', { waitUntil: 'networkidle' });
    const host = chart(page, 'outlined-bar-chart');
    await ready(host);

    // The fill is a flat gradient (#689); ECharts' SVG writes a colour's alpha as stop-opacity.
    const bars = await host.evaluate(el => [...el.querySelectorAll('svg path[fill^="url(#"]')].map(path => {
        const stops = el.querySelectorAll(`${path.getAttribute('fill').slice(4, -1)} stop`);
        const last = stops[stops.length - 1];
        return {
            stroke: path.getAttribute('stroke'),
            fill: last.getAttribute('stop-color'), fillOpacity: last.getAttribute('stop-opacity')
        };
    }));
    expect(bars.length).toBe(6);
    expect(Number(bars[0].fillOpacity)).toBeCloseTo(0.25, 2);
    // The outline is the same colour at full strength.
    const channels = c => c.match(/\d+/g).slice(0, 3).join(',');
    expect(channels(bars[0].stroke)).toBe(channels(bars[0].fill));
    expect(bars[0].stroke.startsWith('rgb(')).toBe(true);
});

test('#670 Hidden hides a series as the legend does', async ({ page }) => {
    await page.goto('/charts/bar', { waitUntil: 'networkidle' });
    const host = chart(page, 'hidden-series-chart');
    await ready(host);
    const count = () => host.locator('svg path').count();
    const before = await count();

    await page.locator('#show-mobile').click();
    await expect.poll(count).toBe(before - 6);
    // Its legend entry stays.
    await expect(host.locator('svg text', { hasText: 'Mobile' })).toBeAttached();

    await page.locator('#show-mobile').click();
    await expect.poll(count).toBe(before);
});

test('#670 tooltips carry the bb-chart-tooltip class', async ({ page }) => {
    await page.goto('/charts/bar', { waitUntil: 'networkidle' });
    const host = chart(page, 'outlined-bar-chart');
    await ready(host);
    await host.scrollIntoViewIfNeeded();
    const box = await host.boundingBox();
    await page.mouse.move(box.x + box.width / 2, box.y + box.height / 2);
    await expect(host.locator('.bb-chart-tooltip')).toBeVisible();
});

test('#689 the tooltip dot of a faded bar keeps the full colour', async ({ page }) => {
    await page.goto('/charts/bar', { waitUntil: 'networkidle' });
    const host = chart(page, 'outlined-bar-chart');
    await ready(host);
    await host.scrollIntoViewIfNeeded();
    const box = await host.boundingBox();
    await page.mouse.move(box.x + box.width / 2, box.y + box.height / 2);

    const dot = host.locator('.bb-chart-tooltip span[style*="background-color"]').first();
    await expect(dot).toBeVisible();
    expect(await dot.evaluate(el => getComputedStyle(el).backgroundColor)).toMatch(/^rgb\(/);
});

for (const scheme of ['light', 'dark']) {
    test(`#670 a line's dots are filled with the surface (${scheme})`, async ({ page }) => {
        await page.emulateMedia({ colorScheme: scheme });
        await page.goto('/charts/line', { waitUntil: 'networkidle' });
        await ready(page.locator('[_echarts_instance_]').first());
        // The first charts on the page turn their dots off.
        const host = page.locator('[_echarts_instance_]:has(svg image)').first();

        const dot = await host.evaluate(el => {
            const href = [...el.querySelectorAll('svg image')]
                .map(i => i.getAttribute('href') || i.getAttribute('xlink:href') || '')
                .find(h => h.startsWith('data:image/svg+xml'));
            const svg = decodeURIComponent(href.split(',')[1]);
            return { fill: svg.match(/fill="([^"]+)"/)[1], stroke: svg.match(/stroke="([^"]+)"/)[1] };
        });
        const brightest = Math.max(...dot.fill.match(/\d+/g).slice(0, 3).map(Number));
        // White on a light card, dark on a dark one: never ECharts' fixed white in dark mode.
        if (scheme === 'dark') expect(brightest).toBeLessThan(100);
        else expect(brightest).toBeGreaterThan(200);
        expect(dot.stroke).not.toBe(dot.fill);
    });
}

test('#667 a reference line runs across the plot and the axis grows to show it', async ({ page }) => {
    await page.goto('/charts/bar', { waitUntil: 'networkidle' });
    const host = chart(page, 'reference-line-chart');
    await ready(host);

    const texts = await boxes(host, 'svg text');
    expect(texts.some(t => t.text === 'Target')).toBe(true);
    expect(texts.some(t => t.text === 'Launch')).toBe(true);
    // The highest bar is 305; the axis reaches past the 320 target.
    const ticks = texts.map(t => Number(t.text)).filter(n => !Number.isNaN(n));
    expect(Math.max(...ticks)).toBeGreaterThanOrEqual(320);

    // Not in the tooltip.
    await host.scrollIntoViewIfNeeded();
    const box = await host.boundingBox();
    await page.mouse.move(box.x + box.width / 2, box.y + box.height / 2);
    const tooltip = host.locator('.bb-chart-tooltip');
    await expect(tooltip).toBeVisible();
    await expect(tooltip).toContainText('Desktop');
    await expect(tooltip).not.toContainText('series');
});

test('#666 numbers follow the chart\'s culture', async ({ page }) => {
    await page.goto('/charts/bar', { waitUntil: 'networkidle' });
    const host = chart(page, 'culture-chart');
    await ready(host);
    const texts = async () => (await boxes(host, 'svg text')).map(t => t.text.replace(/[\u00a0\u202f]/g, ' '));

    // en-US: grouped with commas, labels in dollars.
    await expect.poll(texts).toContain('$187,601');
    expect(await texts()).toContain('210,000');

    await page.locator('[data-culture="de-DE"]').click();
    await expect.poll(texts).toContain('187.601 €');
    expect(await texts()).toContain('210.000');

    await host.scrollIntoViewIfNeeded();
    const box = await host.boundingBox();
    await page.mouse.move(box.x + box.width * 0.85, box.y + box.height / 2);
    await expect(host.locator('.bb-chart-tooltip')).toContainText(/187\.600,75\s€/);
});

test('#662 a loading chart shows a skeleton, then the chart', async ({ page }) => {
    await page.goto('/charts/bar', { waitUntil: 'networkidle' });
    const host = chart(page, 'loading-bar-chart');
    await expect(host).toHaveAttribute('aria-busy', 'true');
    const skeleton = host.locator('[data-slot="chart-skeleton"]');
    await expect(skeleton).toBeVisible();
    await expect(skeleton.locator('rect')).toHaveCount(6);
    await expect(page.getByRole('status').filter({ hasText: 'Loading chart' }).first()).toBeAttached();

    await page.locator('#chart-loading').click();
    await expect(skeleton).toHaveCount(0);
    await expect(host).not.toHaveAttribute('aria-busy', /.*/);
    await ready(host);
});
