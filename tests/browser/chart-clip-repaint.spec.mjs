import { test, expect } from '@playwright/test';

// #696: WebKit went on painting the clip from an earlier frame of the opening animation, so the
// line stayed cut off although the DOM was right. Anything repainting near the line hides it,
// such as its dots, so this draws a line without them through the chart renderer.
test('a line is fully painted once its opening animation ends', async ({ page }) => {
    await page.goto('/charts/line', { waitUntil: 'networkidle' });
    await expect(page.locator('[data-slot="line-chart"] svg').first()).toBeAttached({ timeout: 15_000 });

    await page.evaluate(async () => {
        const host = document.createElement('div');
        host.id = 'line-repaint';
        host.style.cssText = 'position:fixed;top:0;left:0;z-index:9999;width:350px;height:200px;background:#fff';
        document.body.append(host);
        const { initialize } = await import('/_content/BlazorBlueprint.Components/js/echarts-renderer.js');
        const data = [3, 5, 4, 6, 8, 7, 9, 6, 5, 7, 8, 6];
        await initialize(host.id, {
            animation: true,
            grid: { left: '12', right: '12', top: '10', bottom: '0', containLabel: true },
            xAxis: { type: 'category', data: data.map((_, index) => `M${index + 1}`) },
            yAxis: { type: 'value' },
            series: [{ type: 'line', data, showSymbol: false, lineStyle: { width: 2, color: '#ff0000' } }]
        });
    });
    const chart = page.locator('#line-repaint');
    const clip = chart.locator('clipPath path');

    // Wait for the reveal to stop growing.
    let last;
    await expect.poll(async () => {
        const previous = last;
        last = await clip.getAttribute('d');
        return last === previous;
    }, { intervals: [500] }).toBe(true);

    const screenshot = (await chart.screenshot()).toString('base64');
    const { painted, expected } = await chart.evaluate(async (host, png) => {
        const image = new Image();
        image.src = `data:image/png;base64,${png}`;
        await image.decode();
        const canvas = Object.assign(document.createElement('canvas'), { width: image.width, height: image.height });
        const context = canvas.getContext('2d');
        context.drawImage(image, 0, 0);
        const { data } = context.getImageData(0, 0, canvas.width, canvas.height);
        const columns = new Set();
        for (let i = 0; i < data.length; i += 4) {
            if (data[i] > 200 && data[i + 1] < 120 && data[i + 2] < 120) columns.add((i / 4) % canvas.width);
        }
        const line = host.querySelector('[clip-path] path, [clip-path] polyline, path[clip-path], polyline[clip-path]');
        return { painted: columns.size / canvas.width * host.offsetWidth, expected: line.getBBox().width };
    }, screenshot);
    expect(expected).toBeGreaterThan(200);
    expect(painted, 'width of the line on screen').toBeGreaterThan(expected * 0.95);
});
