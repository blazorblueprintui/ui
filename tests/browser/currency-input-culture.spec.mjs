import { test, expect } from '@playwright/test';

// #666: a currency input with Culture writes, types and pastes amounts in that culture.

const readout = page => page.getByTestId('currency-culture-value');
const normalize = s => s.replace(/[  ]/g, ' ');

async function open(page) {
    await page.goto('/components/currency-input', { waitUntil: 'networkidle' });
    await expect(page.locator('#eur-nl-NL')).toHaveValue('1.234,50', { timeout: 15_000 });
}

/** Focuses the input, waits for its editing text (a render from the server), and selects it. */
async function focusForEditing(input) {
    await input.click();
    await expect(input).not.toHaveValue(/\d[.,\s  ]\d{3}[.,]/);
    await input.evaluate(el => el.select());
}

async function paste(input, text) {
    await focusForEditing(input);
    await input.evaluate((el, value) => {
        const data = new DataTransfer();
        data.setData('text/plain', value);
        el.dispatchEvent(new ClipboardEvent('paste', { clipboardData: data, bubbles: true, cancelable: true }));
    }, text);
    await input.blur();
}

test('euros are written in each culture with its symbol position', async ({ page }) => {
    await open(page);
    await expect(page.locator('#eur-en-IE')).toHaveValue('1,234.50');
    expect(normalize(await page.locator('#eur-fr-FR').inputValue())).toBe('1 234,50');

    // en-IE and nl-NL put the symbol first, fr-FR after the amount.
    const order = await page.evaluate(() => ['en-IE', 'nl-NL', 'fr-FR'].map(n => {
        const input = document.getElementById(`eur-${n}`);
        return input.previousElementSibling?.tagName === 'SPAN' ? 'before' : 'after';
    }));
    expect(order).toEqual(['before', 'before', 'after']);
});

test('an amount pasted in Dutch notation keeps its value', async ({ page }) => {
    await open(page);
    await paste(page.locator('#eur-nl-NL'), '€ 9.876,25');
    await expect(readout(page)).toHaveText('Value: 9876.25');
    await expect(page.locator('#eur-en-IE')).toHaveValue('9,876.25');
});

test('an amount pasted in French notation keeps its value', async ({ page }) => {
    await open(page);
    await paste(page.locator('#eur-fr-FR'), '2 500,75 €');
    await expect(readout(page)).toHaveText('Value: 2500.75');
});
