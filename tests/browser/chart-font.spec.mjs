import { test, expect } from '@playwright/test';

// #668: charts draw their text in the page's font, not ECharts' default.
test('charts follow the font of the element they sit in', async ({ page }) => {
    await page.goto('/charts/bar', { waitUntil: 'networkidle' });
    const svgText = page.locator('[_echarts_instance_] svg text').first();
    await expect(svgText).toBeAttached({ timeout: 15_000 });

    const result = await page.evaluate(() => {
        const host = document.querySelector('[_echarts_instance_]');
        const text = host.querySelector('svg text');
        return { page: getComputedStyle(host).fontFamily, text: getComputedStyle(text).fontFamily };
    });
    expect(result.text).toBe(result.page);
    expect(result.text).not.toMatch(/^"?Microsoft YaHei"?$|^sans-serif$/);

    // A font set in CSS on the chart's element is picked up the next time the chart's styles
    // are resolved (here a theme change).
    await page.evaluate(() => {
        document.querySelector('[_echarts_instance_]').style.fontFamily = 'Georgia, serif';
        document.documentElement.dispatchEvent(new Event('bb-theme-changed'));
    });
    await expect.poll(() => page.evaluate(() =>
        getComputedStyle(document.querySelector('[_echarts_instance_] svg text')).fontFamily)).toBe('Georgia, serif');
});
