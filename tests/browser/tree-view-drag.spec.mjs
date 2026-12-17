import { test, expect } from '@playwright/test';

// #671: while dragging, the tree has to show where the node will land.
test('tree view drag shows the drop line and the drop target in the theme colour', async ({ page }) => {
    await page.goto('/components/tree-view', { waitUntil: 'networkidle' });
    const section = page.locator('section').filter({ has: page.getByRole('heading', { name: 'Drag and Drop' }) });
    const tree = section.getByRole('tree');
    const item = name => tree.getByRole('treeitem', { name, exact: false }).filter({ has: page.getByText(name, { exact: true }) }).first();
    const row = name => item(name).locator(':scope > [data-tree-node]');

    const source = row('Write tests');
    await source.scrollIntoViewIfNeeded();
    const from = await source.boundingBox();
    await page.mouse.move(from.x + 20, from.y + from.height / 2);
    await page.mouse.down();
    await page.mouse.move(from.x + 20, from.y + from.height / 2 + 20, { steps: 4 });

    // The dragged item fades through a stylesheet rule on data-dragging, not an inline style.
    const dragged = item('Write tests');
    await expect(dragged).toHaveAttribute('data-dragging', '');
    expect(await dragged.evaluate(el => [el.style.opacity, getComputedStyle(el).opacity])).toEqual(['', '0.5']);

    // Middle of a node: a drop inside it highlights its row.
    const target = row('Build API');
    const to = await target.boundingBox();
    await page.mouse.move(to.x + 40, to.y + to.height / 2, { steps: 6 });
    await expect(item('Build API')).toHaveClass(/bb-tree-drop-target/);
    const highlight = await target.evaluate(el => {
        const s = getComputedStyle(el);
        return { background: s.backgroundColor, shadow: s.boxShadow };
    });
    expect(highlight.background).not.toBe('rgba(0, 0, 0, 0)');
    expect(highlight.shadow).not.toBe('none');

    // Top quarter: a line before the node, painted in the primary colour.
    await page.mouse.move(to.x + 40, to.y + 2, { steps: 4 });
    await expect(item('Build API')).not.toHaveClass(/bb-tree-drop-target/);
    const indicator = page.locator('.bb-tree-drop-indicator');
    await expect(indicator).toBeVisible();
    const primary = await page.evaluate(() => {
        const probe = document.createElement('div');
        probe.style.backgroundColor = 'var(--primary)';
        document.body.appendChild(probe);
        const color = getComputedStyle(probe).backgroundColor;
        probe.remove();
        return color;
    });
    expect(await indicator.evaluate(el => getComputedStyle(el).backgroundColor)).toBe(primary);

    // Bottom quarter of an expanded node: the line goes below its children, since the drop
    // goes after the node rather than becoming its first child.
    const parent = row('In Progress');
    const parentBox = await parent.boundingBox();
    await page.mouse.move(parentBox.x + 40, parentBox.y + parentBox.height - 2, { steps: 4 });
    const childBottom = await row('Build API').boundingBox();
    const lineBox = await indicator.boundingBox();
    expect(lineBox.y).toBeGreaterThanOrEqual(childBottom.y + childBottom.height - 1);

    await page.mouse.up();
    await expect(page.locator('[data-dragging]')).toHaveCount(0);
});
