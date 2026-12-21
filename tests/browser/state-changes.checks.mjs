import { test, expect } from '@playwright/test';
import { startSlowProxy } from './slow-proxy.mjs';

test.beforeEach(async ({ page }) => {
    await page.goto('/');
    // Charts initialize only after the interactive circuit is ready.
    await expect(page.locator('#chart-callback svg')).toBeVisible();
});

test('mobile date range presets follow bound ranges, custom lists and external resets', async ({ page }) => {
    await page.setViewportSize({ width: 390, height: 844 });
    const trigger = page.getByRole('button', { name: 'Report dates', exact: true });
    const select = page.locator('[data-drp-presets-select] select:visible');
    const selected = () => select.locator('option:checked');
    const load = async name => {
        await page.keyboard.press('Escape');
        await expect(page.locator('[data-drp]')).toHaveCount(0);
        await page.getByRole('button', { name, exact: true }).click();
        await trigger.click();
        await expect(select).toBeVisible();
    };
    await trigger.click();
    await expect(selected()).toHaveText('Custom');
    await load('Load today');
    await expect(selected()).toHaveText('Today');
    await load('Load yesterday');
    await expect(selected()).toHaveText('Yesterday');
    await load('Load last week');
    await expect(selected()).toHaveText('Last 7 days');
    await load('Load stored range');
    await expect(selected()).toHaveText('Custom');
    await load('Use custom presets');
    await expect(selected()).toHaveText('Stored report');
    await load('Load today');
    await expect(selected()).toHaveText('Today');
    await expect(select).toHaveValue('2');
    await load('Use default presets');
    await expect(selected()).toHaveText('Today');
    await expect(select).toHaveValue('0');
    await load('Reset report');
    await expect(page.locator('#report-range')).toHaveText('empty');
    await expect(selected()).toHaveText('Select date range');
    await select.selectOption({ label: 'Today' });
    await expect(selected()).toHaveText('Today');
    await page.locator('[data-drp]').getByRole('button', { name: 'Apply', exact: true }).click();
    await expect(page.locator('#report-range')).not.toHaveText('empty');
});

test('restoring strokes awaits the drawn pad when starting or returning from typed mode', async ({ page }) => {
    const signature = page.locator('#signature');
    await expect(signature.locator('canvas')).toHaveCount(0);
    for (let restored = 1; restored <= 2; restored++) {
        await signature.getByRole('button', { name: 'Restore strokes', exact: true }).click();
        await expect(page.locator('#restore-count')).toHaveText(String(restored));
        await expect(page.locator('#signature-kind')).toHaveText('Drawn');
        await signature.getByRole('button', { name: 'Read strokes', exact: true }).click();
        await expect(page.locator('#stroke-count')).toHaveText('1');
        await expect(signature.locator('canvas')).toBeVisible();
        if (restored === 1) {
            await signature.getByRole('radio', { name: 'Type', exact: true }).click();
            await expect(signature.locator('canvas')).toHaveCount(0);
        }
    }
});

test('pivot parent labels redraw even when leaf labels and aggregate values stay the same', async ({ page }) => {
    const pivot = page.locator('#pivot');
    await expect(pivot).toContainText('North');
    await pivot.getByRole('button').click();
    await expect(pivot).toContainText('South');
    await expect(pivot).not.toContainText('North');
    await expect(pivot).toContainText('City');
    await expect(pivot).toContainText('10');
});

test('gantt redraws nonworking bands without changing its date range', async ({ page }) => {
    const bands = () => page.locator('#working-gantt div').evaluateAll(nodes =>
        nodes.filter(node => node.classList.contains('bb:bg-muted/50')).map(node => node.getAttribute('style')));
    await expect.poll(bands).not.toEqual([]);
    const before = await bands();
    await page.getByRole('button', { name: 'Change nonworking days' }).click();
    await expect.poll(bands).not.toEqual(before);
    expect((await bands()).every(style => style.includes('width:34px'))).toBe(true);
});

test('gantt displays an initial build error and recovers when data is corrected', async ({ page }) => {
    const gantt = page.locator('#invalid-gantt');
    await expect(gantt).toContainText("Two tasks share the identifier 'Task'");
    await gantt.getByRole('button', { name: 'Toggle invalid data' }).click();
    await expect(gantt).not.toContainText('Two tasks share');
    await expect(gantt.locator('tbody tr')).toHaveCount(1);
    await gantt.getByRole('button', { name: 'Toggle invalid data' }).click();
    await expect(gantt).toContainText("Two tasks share the identifier 'Task'");
});

test('ListBox has its visible accessible label and navigation never consumes the next Tab', async ({ page }) => {
    const list = page.getByRole('listbox', { name: 'Probe list', exact: true });
    await list.focus();
    await list.press('End');
    await expect(list).toHaveAttribute('aria-activedescendant', /-option-2$/);
    await list.press('Tab');
    // WebKit's native focus policy may skip ordinary buttons; Tab must still leave the list.
    await expect(list).not.toBeFocused();
    await list.focus();
    await list.press('Home');
    await expect(list).toHaveAttribute('aria-activedescendant', /-option-0$/);
    await list.press('Shift+Tab');
    await expect(page.getByRole('textbox', { name: 'Before list' })).toBeFocused();
});

test('checkbox activates once per key and slider navigation leaves Tab available', async ({ page }) => {
    const checkbox = page.getByRole('checkbox', { name: 'Probe checkbox' });
    await checkbox.focus();
    await checkbox.press(' ');
    await expect(checkbox).toBeChecked();
    await checkbox.press('Enter');
    await expect(checkbox).not.toBeChecked();
    await checkbox.press(' ');
    await expect(checkbox).toBeChecked();
    await checkbox.press('Tab');
    const slider = page.getByRole('slider');
    await expect(slider).toBeFocused();
    const before = Number(await slider.getAttribute('aria-valuenow'));
    await slider.press('ArrowRight');
    await expect.poll(async () => Number(await slider.getAttribute('aria-valuenow'))).toBeGreaterThan(before);
    await slider.press('Tab');
    await expect(slider).not.toBeFocused();
});

test('chart callbacks can be added, replaced and removed without remounting or changing data', async ({ page }) => {
    const fire = () => page.evaluate(async () => {
        const echarts = await import('/_content/BlazorBlueprint.Components/lib/echarts/echarts.min.js');
        const chart = echarts.getInstanceByDom(document.querySelector('#chart-callback [data-slot=map-chart]'));
        chart.trigger('click', { seriesType: 'map', seriesName: 'Visitors', seriesIndex: 0,
            dataIndex: 0, data: { bbSourceIndex: 0 }, name: 'United States of America', value: 5 });
    });
    await page.getByRole('button', { name: 'Enable chart handler' }).click();
    await expect(page.locator('#chart-listening')).toHaveText('True');
    // The callback is installed asynchronously after the parent's render.
    // Wait for the actual subscription before emitting one event, avoiding duplicate test clicks.
    const subscribed = () => page.evaluate(async () => {
        const echarts = await import('/_content/BlazorBlueprint.Components/lib/echarts/echarts.min.js');
        return !echarts.getInstanceByDom(document.querySelector('#chart-callback [data-slot=map-chart]')).isSilent('click');
    });
    await expect.poll(subscribed).toBe(true);
    await fire();
    await expect(page.locator('#chart-clicks')).toHaveText('1');
    await page.getByRole('button', { name: 'Replace chart handler' }).click();
    await expect(page.locator('#chart-alternate')).toHaveText('True');
    await fire();
    await expect(page.locator('#chart-clicks')).toHaveText('11');
    await page.getByRole('button', { name: 'Disable chart handler' }).click();
    await expect.poll(subscribed).toBe(false);
    await fire();
    await expect(page.locator('#chart-clicks')).toHaveText('11');
    await page.getByRole('button', { name: 'Enable chart handler' }).click();
    await expect.poll(subscribed).toBe(true);
    await fire();
    await expect(page.locator('#chart-clicks')).toHaveText('21');
});

test('explicit null clears bound files while an omitted Files parameter retains selections', async ({ page }) => {
    const file = { name: 'state-change.txt', mimeType: 'text/plain', buffer: Buffer.from('regression') };
    const bound = page.locator('#upload');
    await bound.locator('input[type=file]').setInputFiles(file);
    await expect(page.locator('#file-count')).toHaveText('1');
    await expect(bound).toContainText(file.name);
    await bound.getByRole('button', { name: 'Reset files to null' }).click();
    await expect(page.locator('#file-count')).toHaveText('null');
    await expect(bound).not.toContainText(file.name);
    await bound.locator('input[type=file]').setInputFiles(file);
    await expect(page.locator('#file-count')).toHaveText('1');
    await bound.getByRole('button', { name: 'Reset files to empty' }).click();
    await expect(bound).not.toContainText(file.name);
    const uncontrolled = page.locator('#uncontrolled-upload');
    await uncontrolled.locator('input[type=file]').setInputFiles(file);
    await expect(uncontrolled).toContainText(file.name);
    await uncontrolled.getByRole('button', { name: 'Unrelated render' }).click();
    await expect(page.locator('#unrelated-renders')).toHaveText('1');
    await expect(uncontrolled).toContainText(file.name);
});

test('radar tooltips display untrusted labels as text', async ({ page }) => {
    const payload = '<img src="/missing-tooltip-image" onerror="window.tooltipExecuted=true">';
    const formatter = await page.evaluate(async payload => {
        const renderer = await import('/_content/BlazorBlueprint.Components/js/echarts-renderer.js');
        const element = document.createElement('div');
        element.id = 'tooltip-fixture';
        element.style = 'width:500px;height:350px';
        document.body.append(element);
        await renderer.initialize(element.id, {
            radar: { indicator: [{ name: '{a|1}{b|' + payload + '}', max: 100 }, { name: 'B', max: 100 }, { name: 'C', max: 100 }] },
            tooltip: { show: true },
            series: [{ type: 'radar', name: payload, data: [{ value: [50, 60, 70] }] }],
        });
        const echarts = await import('/_content/BlazorBlueprint.Components/lib/echarts/echarts.min.js');
        const chart = echarts.getInstanceByDom(element);
        chart.dispatchAction({ type: 'showTip', seriesIndex: 0, dataIndex: 0 });
        return chart.getOption().tooltip[0].formatter({ marker: '<span>marker</span>', seriesName: payload, value: [payload, 60, 70] });
    }, payload);
    expect(formatter).not.toContain('<img');
    expect(formatter).toContain('&lt;img');
    expect(formatter).toContain('<span>marker</span>');
    const tooltip = page.locator('#tooltip-fixture div').filter({ hasText: payload }).last();
    await expect(tooltip).toBeVisible();
    await expect(page.locator('#tooltip-fixture img')).toHaveCount(0);
    expect(await page.evaluate(() => window.tooltipExecuted)).toBeUndefined();
});

test('Escape in a MultiSelect inside a dialog closes only the list, after typing or after clicking an option', async ({ page }) => {
    const section = page.locator('#multiselect-dialog');
    const dialogOpen = page.locator('#picker-dialog-open');
    const list = page.locator('[role=listbox][aria-multiselectable=true]');
    const trigger = page.getByRole('combobox', { name: 'Picker', exact: true });
    await section.getByRole('button', { name: 'Open picker dialog' }).click();
    await expect(dialogOpen).toHaveText('True');

    // Typed in the search box: the input's own handler takes Escape.
    await trigger.click();
    await expect(list).toBeVisible();
    const search = page.locator('input[id$="-search"]');
    await expect(search).toBeFocused();
    await search.pressSequentially('Be');
    await page.keyboard.press('Escape');
    await expect(list).toHaveCount(0);
    await expect(dialogOpen).toHaveText('True');

    // Clicked an option: focus has left the search box, so the open list must take Escape itself.
    await trigger.click();
    await expect(list).toBeVisible();
    await list.getByRole('option', { name: 'Alpha' }).click();
    await expect(page.locator('#picker-values')).toHaveText('a');
    await page.keyboard.press('Escape');
    await expect(list).toHaveCount(0);
    await expect(dialogOpen).toHaveText('True');
    await expect(page.locator('#picker-values')).toHaveText('a');
    await expect(trigger).toBeVisible();

    // With the list closed, Escape goes back to closing the dialog.
    await page.keyboard.press('Escape');
    await expect(dialogOpen).toHaveText('False');
});

test('a label names the Combobox and MultiSelect triggers, opens them, and focus returns to their own id', async ({ page }) => {
    await expect(page.getByTestId('breakfast')).toHaveAttribute('id', 'breakfast-trigger');
    await expect(page.getByTestId('breakfast')).toHaveAttribute('aria-invalid', 'true');
    for (const [name, id] of [['Breakfast', 'breakfast-trigger'], ['Lunch', 'lunch-trigger']]) {
        const trigger = page.getByRole('combobox', { name, exact: true });
        await expect(trigger).toHaveAttribute('id', id);
        await page.locator(`label[for="${id}"]`).click();
        await expect(trigger).toHaveAttribute('aria-expanded', 'true');
        await page.keyboard.press('Escape');
        await expect(trigger).toHaveAttribute('aria-expanded', 'false');
        await expect(trigger).toBeFocused();
    }
});

test('overlays open and dismiss without crypto.randomUUID, as on a plain-HTTP site', async ({ page }) => {
    // Browsers define randomUUID only in a secure context: https, or localhost. A site on plain
    // HTTP and any other host has none, so remove it before any of the page's scripts run.
    await page.addInitScript(() => { delete Crypto.prototype.randomUUID; });
    const errors = [];
    page.on('console', message => { if (message.type() === 'error') errors.push(message.text()); });
    await page.reload();
    await expect(page.locator('#chart-callback svg')).toBeVisible();
    expect(await page.evaluate(() => typeof crypto.randomUUID)).toBe('undefined');

    const outside = page.locator('h1');
    const overlays = [
        [page.getByRole('button', { name: 'Open popover', exact: true }), page.getByText('Popover body')],
        [page.getByRole('combobox', { name: 'Fruit', exact: true }), page.getByRole('option', { name: 'Apple' })],
        [page.getByRole('button', { name: 'Open menu', exact: true }), page.getByRole('menu')],
    ];
    for (const [trigger, content] of overlays) {
        await trigger.click();
        await expect(content).toBeVisible();
        await page.keyboard.press('Escape');
        await expect(content).toBeHidden();

        await trigger.click();
        await expect(content).toBeVisible();
        await outside.click();
        await expect(content).toBeHidden();
    }

    // A dialog, with a list opened and dismissed inside it.
    const dialogOpen = page.locator('#picker-dialog-open');
    const list = page.locator('[role=listbox][aria-multiselectable=true]');
    await page.getByRole('button', { name: 'Open picker dialog' }).click();
    await expect(dialogOpen).toHaveText('True');
    await page.getByRole('combobox', { name: 'Picker', exact: true }).click();
    await expect(list).toBeVisible();
    await page.keyboard.press('Escape');
    await expect(list).toHaveCount(0);
    await page.keyboard.press('Escape');
    await expect(dialogOpen).toHaveText('False');

    expect(errors.filter(text => /overlay|randomUUID/.test(text))).toEqual([]);
});

// Each keystroke the server echoes back must not overwrite what was typed after it (#663).
// The proxy adds 100 ms each way, so an echo lands about three keystrokes late.
test.describe('typing faster than the server answers', () => {
    let proxy;
    test.beforeEach(async ({ page, baseURL }) => {
        proxy = await startSlowProxy(Number(new URL(baseURL).port), 100);
        await page.goto(proxy.url);
        await expect(page.locator('#chart-callback svg')).toBeVisible({ timeout: 20_000 });
    });
    test.afterEach(async () => { await proxy.close(); });

    const fields = [
        ['Immediate text', '#immediate-text'],
        ['Debounced text', '#debounced-text'],
        ['Immediate notes', '#immediate-notes'],
        ['Immediate field', '#immediate-field'],
        ['Immediate group text', '#immediate-group-text'],
    ];
    for (const [label, output] of fields) {
        test(`${label} keeps every character`, async ({ page }) => {
            const input = page.getByRole('textbox', { name: label, exact: true });
            await input.click();
            await input.pressSequentially('Kontantkunde 10000568', { delay: 60 });
            await expect(page.locator(output)).toHaveText('Kontantkunde 10000568');
            await expect(input).toHaveValue('Kontantkunde 10000568');
        });
    }

    // #665: typing into the middle of the text used to throw the caret to the end.
    for (const [label, output] of [['Immediate notes', '#immediate-notes'], ['Immediate text', '#immediate-text']]) {
        test(`${label} keeps the caret when typing mid-text`, async ({ page }) => {
            const input = page.getByRole('textbox', { name: label, exact: true });
            await input.click();
            await input.pressSequentially('Hello world', { delay: 60 });
            await expect(page.locator(output)).toHaveText('Hello world');
            await input.evaluate(el => el.setSelectionRange(5, 5));
            await input.pressSequentially(' there, big', { delay: 60 });
            await expect(page.locator(output)).toHaveText('Hello there, big world');
            await expect(input).toHaveValue('Hello there, big world');
            expect(await input.evaluate(el => [el.selectionStart, el.selectionEnd])).toEqual([16, 16]);
        });
    }

    test('a value set from code still replaces the text, including back to empty', async ({ page }) => {
        const input = page.getByRole('textbox', { name: 'Immediate text', exact: true });
        const output = page.locator('#immediate-text');
        await input.click();
        await input.pressSequentially('abc', { delay: 60 });
        await expect(output).toHaveText('abc');
        await page.getByRole('button', { name: 'Clear typed text' }).click();
        await expect(input).toHaveValue('');
        await input.pressSequentially('xy', { delay: 60 });
        await expect(output).toHaveText('xy');
        await page.getByRole('button', { name: 'Preset typed text' }).click();
        await expect(input).toHaveValue('preset');
        await expect(output).toHaveText('preset');
    });

    test('a value the server changes while typing arrives once typing stops', async ({ page }) => {
        const input = page.getByRole('textbox', { name: 'Upper-case text', exact: true });
        await input.click();
        await input.pressSequentially('kontantkunde', { delay: 60 });
        await expect(input).toHaveValue('KONTANTKUNDE');
        await expect(page.locator('#upper-text')).toHaveText('KONTANTKUNDE');
    });
});

test('preselected MultiSelect remains interactive after a full page reload', async ({ page }) => {
    const errors = [];
    page.on('pageerror', error => errors.push(error.message));
    await page.reload();
    await expect(page.locator('#chart-callback svg')).toBeVisible();

    const trigger = page.getByRole('combobox', { name: 'Prerendered skills' });
    const picker = trigger.locator('..');
    const remove = picker.getByRole('button', { name: 'Remove Alpha', exact: true });
    const clear = picker.getByRole('button', { name: 'Clear', exact: true });
    await expect(remove).toBeVisible();
    await expect(trigger.getByRole('button')).toHaveCount(0);

    await trigger.press('Enter');
    const list = page.locator(`[id="${await trigger.getAttribute('aria-controls')}"]`);
    await expect(list.getByRole('option', { name: /Alpha/ })).toHaveAttribute('aria-selected', 'true');
    await expect(page.getByRole('textbox', { name: 'Search', exact: false }).filter({ visible: true })).toBeFocused();
    await page.keyboard.press('Escape');
    await expect(list).toBeHidden();
    await expect(trigger).toBeFocused();

    await trigger.press('Tab');
    await expect(remove).toBeFocused();
    await remove.press('Enter');
    await expect(remove).toHaveCount(0);

    await trigger.press('Enter');
    await list.getByRole('option', { name: /Alpha/ }).click();
    await list.getByRole('option', { name: /Beta/ }).click();
    await page.keyboard.press('Escape');
    await expect(trigger).toBeFocused();
    await expect(picker.getByRole('button', { name: /^Remove / })).toHaveCount(2);
    await clear.press('Enter');
    await expect(picker.getByRole('button', { name: /^Remove / })).toHaveCount(0);
    await expect(clear).toHaveCount(0);
    expect(errors).toEqual([]);
});
