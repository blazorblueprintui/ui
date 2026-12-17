import { test, expect } from '@playwright/test';

const demo = '/components/month-picker';
const panel = (page) => page.getByRole('dialog').filter({ has: page.getByRole('grid') });
const cell = (page, name) => page.getByRole('gridcell', { name, exact: true });
const trigger = (page, name) => page.getByRole('combobox', { name, exact: true });

async function open(page, name) {
    await page.goto(demo, { waitUntil: 'networkidle' });
    await trigger(page, name).click();
    await expect(panel(page)).toBeVisible();
}

test('a pick closes the picker and returns focus, every time', async ({ page }) => {
    await open(page, 'From');
    for (const [name, text] of [['May 2026', 'May 2026'], ['June 2026', 'Jun 2026'], ['July 2026', 'Jul 2026']]) {
        await cell(page, name).click();
        await expect(panel(page)).toHaveCount(0);
        await expect(trigger(page, 'From')).toHaveText(text);
        await expect(trigger(page, 'From')).toBeFocused();
        await trigger(page, 'From').click();
        await expect(cell(page, name)).toBeFocused();
        await expect(cell(page, name)).toHaveAttribute('aria-selected', 'true');
    }
});

test('the keyboard opens, moves, picks and closes without scrolling the page', async ({ page }) => {
    await page.setViewportSize({ width: 1280, height: 500 });
    await page.goto(demo, { waitUntil: 'networkidle' });
    const from = trigger(page, 'From');

    for (const key of ['Enter', 'Space', 'ArrowDown']) {
        await from.focus();
        const before = await from.boundingBox();
        await from.press(key);
        await expect(cell(page, 'March 2026')).toBeFocused();
        expect((await from.boundingBox()).y).toBe(before.y);
        await page.keyboard.press('Escape');
        await expect(panel(page)).toHaveCount(0);
        await expect(from).toBeFocused();
    }

    await from.press('Enter');
    await expect(cell(page, 'March 2026')).toBeFocused();
    const before = await from.boundingBox();
    for (const [key, name] of [
        ['ArrowLeft', 'February 2026'], ['ArrowUp', 'November 2025'], ['ArrowDown', 'February 2026'],
        ['End', 'December 2026'], ['ArrowRight', 'January 2027'], ['PageDown', 'January 2028'],
        ['PageUp', 'January 2027'], ['ArrowRight', 'February 2027'], ['Home', 'January 2027'],
    ]) {
        await page.keyboard.press(key);
        await expect(cell(page, name)).toBeFocused();
    }
    expect((await from.boundingBox()).y).toBe(before.y);

    // Tab still leaves the grid: the keys above are the only ones it takes.
    await page.keyboard.press('Tab');
    await expect(page.getByRole('button', { name: 'This month' })).toBeFocused();
    await page.keyboard.press('Shift+Tab');
    await page.keyboard.press('Space');
    await expect(from).toHaveText('Jan 2027');
    await expect(from).toBeFocused();
});

test('the limits hold, and focus stays in the picker when a year arrow runs out', async ({ page }) => {
    await open(page, 'Financial year month');
    await expect(cell(page, 'February 2026')).toBeDisabled();
    await cell(page, 'February 2026').click({ force: true });
    await expect(panel(page)).toBeVisible();

    const next = panel(page).getByRole('button', { name: 'Go to next year' });
    await next.click();
    await expect(next).toBeDisabled();
    await expect(cell(page, 'February 2027')).toBeFocused();
    await page.keyboard.press('ArrowRight');
    await expect(cell(page, 'February 2027')).toBeFocused();

    await panel(page).getByRole('button', { name: '2027, choose a year' }).click();
    await expect(cell(page, '2027')).toBeFocused();
    await cell(page, '2026').click();
    await expect(cell(page, 'March 2026')).toBeFocused();
});

test('typing reads the month, and returns focus to the calendar button', async ({ page }) => {
    await page.goto(demo, { waitUntil: 'networkidle' });
    const input = page.getByRole('textbox', { name: 'Card expiry' });
    await input.scrollIntoViewIfNeeded();
    await input.fill('3/27');
    await input.press('Enter');
    await expect(input).toHaveValue('03/2027');
    await input.fill('2026-12');
    await input.blur();
    await expect(input).toHaveValue('12/2026');

    // The same month again, written another way, is still tidied up; nonsense goes back.
    for (const text of ['2026-12', 'soon']) {
        await input.fill(text);
        await input.press('Enter');
        await expect(input).toHaveValue('12/2026');
    }

    await input.press('ArrowDown');
    await expect(cell(page, 'December 2026')).toBeFocused();
    await cell(page, 'November 2026').click();
    await expect(input).toHaveValue('11/2026');
    await expect(page.locator('div:has(> input[aria-label="Card expiry"]) > button')).toBeFocused();
});

test('in a dialog the picker is whole, and Escape closes it before the dialog', async ({ page }) => {
    await page.setViewportSize({ width: 390, height: 844 });
    await page.goto(demo, { waitUntil: 'networkidle' });
    await page.getByRole('button', { name: 'Open dialog' }).click();
    const dialog = page.getByRole('dialog', { name: 'Run payroll' });
    await trigger(dialog, 'Payroll month').click();

    const focused = panel(page).locator('[role="gridcell"][tabindex="0"]');
    await expect(focused).toBeFocused();
    const box = await panel(page).boundingBox();
    expect(box.x).toBeGreaterThanOrEqual(0);
    expect(box.x + box.width).toBeLessThanOrEqual(390);
    expect(box.y + box.height).toBeLessThanOrEqual(844);

    // Not merely laid out: every corner is what a click there would hit.
    const onTop = await panel(page).evaluate((element) => {
        const r = element.getBoundingClientRect();
        return [[r.left + 8, r.top + 8], [r.right - 8, r.top + 8], [r.left + 8, r.bottom - 8], [r.right - 8, r.bottom - 8]]
            .every(([x, y]) => element.contains(document.elementFromPoint(x, y)));
    });
    expect(onTop).toBe(true);

    await page.keyboard.press('Escape');
    await expect(panel(page)).toHaveCount(0);
    await expect(dialog).toBeVisible();
    await expect(trigger(dialog, 'Payroll month')).toBeFocused();
    await page.keyboard.press('Escape');
    await expect(dialog).toHaveCount(0);
});

test('a required empty month shows its error, and a pick clears it', async ({ page }) => {
    await page.goto('/components/form-field-month-picker', { waitUntil: 'networkidle' });
    const field = trigger(page, 'Report month');
    await page.getByRole('button', { name: 'Submit' }).click();
    await expect(page.locator('[data-slot="field-error"]')).toBeVisible();
    await expect(field).toHaveAttribute('aria-invalid', 'true');
    await expect(field).toHaveAccessibleDescription(/Pick the month to report on\./);

    await field.click();
    await panel(page).getByRole('button', { name: 'This month' }).click();
    await expect(page.locator('[data-slot="field-error"]')).toHaveCount(0);
    await expect(field).not.toHaveAttribute('aria-invalid', 'true');
});

test('it matches the date picker beside it at both sizes', async ({ page }) => {
    const looks = (locator) => locator.evaluate((element) => {
        const style = getComputedStyle(element);
        const keys = ['height', 'width', 'fontSize', 'fontWeight', 'color', 'backgroundColor', 'border', 'borderRadius', 'boxShadow', 'padding'];
        return Object.fromEntries(keys.map((key) => [key, style[key]]));
    });

    for (const dark of [false, true]) {
        await page.emulateMedia({ colorScheme: dark ? 'dark' : 'light' });
        await page.goto(demo, { waitUntil: 'networkidle' });
        expect(await page.evaluate(() => document.documentElement.classList.contains('dark'))).toBe(dark);
        for (const [date, month] of [['Date', 'Month'], ['Small date', 'Small month']]) {
            const theirs = page.getByRole('button', { name: date, exact: true });
            const ours = trigger(page, month);
            await expect.poll(async () => JSON.stringify(await looks(ours))).toBe(JSON.stringify(await looks(theirs)));
        }
    }
});

test('nothing animates when reduced motion is on', async ({ page }) => {
    await page.emulateMedia({ reducedMotion: 'reduce' });
    await open(page, 'From');
    const longest = await panel(page).evaluate((element) => Math.max(...[element, ...element.querySelectorAll('*')]
        .flatMap((e) => [getComputedStyle(e).animationDuration, getComputedStyle(e).transitionDuration])
        .flatMap((value) => value.split(',')).map(parseFloat)));
    expect(longest).toBeLessThan(0.001);
});
