import { test, expect } from '@playwright/test';

// #652: BbDataMatrix on its demo page.

async function open(page) {
    await page.goto('/components/data-matrix', { waitUntil: 'networkidle' });
    await expect(page.getByTestId('live-symbol')).toBeVisible({ timeout: 15_000 });
}

test('the basic symbol renders as a named image with its value written out', async ({ page }) => {
    await open(page);
    const symbol = page.getByRole('img', { name: 'Data Matrix code for BB-2026-0917' }).first();
    await expect(symbol).toBeVisible();
    await expect(page.getByText('BB-2026-0917', { exact: true }).first()).toBeVisible();
});

test('typing re-encodes the symbol and reports its size and modes', async ({ page }) => {
    await open(page);
    const details = page.getByTestId('live-symbol');
    await expect(details).toContainText('Ascii');

    const input = page.getByRole('textbox', { name: 'Value to encode' });
    await input.fill('ABCDEFGHIJKLMNOPQRSTUVWXYZ0123456789');
    await expect(details).toContainText('C40');
    await expect(details).toContainText('22 × 22');

    await input.fill('日本語');
    await expect(details).toContainText('ECI');
    await expect(details).toContainText('26 (UTF-8)');
});

test('the shapes render at their own aspect ratios', async ({ page }) => {
    await open(page);
    await expect(page.getByText('Square (the default) (18 × 18)')).toBeVisible();
    await expect(page.getByText('Rectangle (12 × 36)')).toBeVisible();
    await expect(page.getByText('Rectangle with DMRE (8 × 48)')).toBeVisible();
});

test('values that cannot be encoded say why', async ({ page }) => {
    await open(page);
    const alerts = page.getByRole('alert');
    await expect(alerts.filter({ hasText: 'The check digit of AI (01) is wrong: it ends in 4, not 3.' })).toBeVisible();
    await expect(alerts.filter({ hasText: 'a 12 x 12 symbol holds 5' })).toBeVisible();
    await expect(alerts.filter({ hasText: 'AI (17) holds a date as YYMMDD, and 261331 is not a real date.' })).toBeVisible();
});

test('the download link carries the SVG', async ({ page }) => {
    await open(page);
    const href = await page.getByRole('link', { name: 'Download the SVG' }).getAttribute('href');
    expect(href).toMatch(/^data:image\/svg\+xml;base64,/);
    const svg = Buffer.from(href.split(',')[1], 'base64').toString('utf8');
    expect(svg).toContain('<svg xmlns="http://www.w3.org/2000/svg"');
});
