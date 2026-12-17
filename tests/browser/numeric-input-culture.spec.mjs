import { test, expect } from '@playwright/test';

// #666: a numeric input with Culture shows, types and pastes numbers in that culture.

const readout = page => page.getByTestId('culture-value');

async function open(page) {
    await page.goto('/components/numeric-input', { waitUntil: 'networkidle' });
    await expect(page.locator('#amount-nl-NL')).toHaveValue('1.234,50', { timeout: 15_000 });
}

/** Focuses the input, waits for its editing text (a render from the server), and selects it. */
async function focusForEditing(input) {
    await input.click();
    await expect(input).not.toHaveValue(/\d\.\d{3},/);
    await input.evaluate(el => el.select());
}

async function paste(page, selector, text) {
    const input = page.locator(selector);
    await focusForEditing(input);
    await input.evaluate((el, value) => {
        const data = new DataTransfer();
        data.setData('text/plain', value);
        el.dispatchEvent(new ClipboardEvent('paste', { clipboardData: data, bubbles: true, cancelable: true }));
    }, text);
    await input.blur();
}

test('each culture shows the value in its own notation', async ({ page }) => {
    await open(page);
    await expect(page.locator('#amount-en-US')).toHaveValue('1,234.50');
    await expect(page.locator('#amount-fr-FR')).toHaveValue(/^1\s234,50$/);
});

test('editing uses the decimal comma without grouping', async ({ page }) => {
    await open(page);
    await page.locator('#amount-nl-NL').focus();
    await expect(page.locator('#amount-nl-NL')).toHaveValue('1234,5');
});

test('a number pasted in Dutch notation keeps its value', async ({ page }) => {
    await open(page);
    await paste(page, '#amount-nl-NL', '9.876,25');
    await expect(readout(page)).toHaveText('Value: 9876.25');
    await expect(page.locator('#amount-nl-NL')).toHaveValue('9.876,25');
    await expect(page.locator('#amount-en-US')).toHaveValue('9,876.25');
});

test('an English number pasted into the Dutch input is read as English', async ({ page }) => {
    await open(page);
    await paste(page, '#amount-nl-NL', '1,234.5');
    await expect(readout(page)).toHaveText('Value: 1234.5');
});

test('a full stop typed in the Dutch input becomes its decimal comma', async ({ page }) => {
    await open(page);
    const input = page.locator('#amount-nl-NL');
    await focusForEditing(input);
    await input.pressSequentially('12.5');
    await expect(input).toHaveValue('12,5');
    await input.blur();
    await expect(readout(page)).toHaveText('Value: 12.5');
});
