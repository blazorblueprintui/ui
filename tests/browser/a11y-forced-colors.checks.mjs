import { test } from "@playwright/test";
import { openDemo, record } from "./a11y-support.mjs";

// Windows High Contrast (forced colours) removes shadows and replaces backgrounds, so rings and
// highlights disappear. Screenshots are compared because a computed outline can still be clipped,
// transparent or on an invisible element.

test.use({ forcedColors: "active", reducedMotion: "reduce" });

const margin = 8;
const viewport = { width: 1440, height: 1000 };

async function shot(page, box) {
    const x = Math.max(0, box.x - margin);
    const y = Math.max(0, box.y - margin);
    const width = Math.min(viewport.width, box.x + box.width + margin) - x;
    const height = Math.min(viewport.height, box.y + box.height + margin) - y;
    return width > 0 && height > 0 ? page.screenshot({ clip: { x, y, width, height } }) : null;
}

// Whether a person could see the difference: a few blended edge pixels do not count.
async function looksTheSame(page, first, second) {
    if (first.equals(second)) {
        return true;
    }
    const changed = await page.evaluate(async (images) => {
        const [a, b] = await Promise.all(images.map(async (base64) => {
            const bytes = Uint8Array.from(atob(base64), (c) => c.charCodeAt(0));
            const bitmap = await createImageBitmap(new Blob([bytes], { type: "image/png" }));
            const context = new OffscreenCanvas(bitmap.width, bitmap.height).getContext("2d");
            context.drawImage(bitmap, 0, 0);
            return context.getImageData(0, 0, bitmap.width, bitmap.height);
        }));
        if (a.width !== b.width || a.height !== b.height) {
            return Infinity;
        }
        let count = 0;
        for (let i = 0; i < a.data.length; i += 4) {
            if ([0, 1, 2].some((channel) => Math.abs(a.data[i + channel] - b.data[i + channel]) > 64)) {
                count++;
            }
        }
        return count;
    }, [first.toString("base64"), second.toString("base64")]);
    return changed < 20;
}

// Tabs through the demo and returns the controls that look the same with and without focus.
// Controls that share a tag, role and class list are compared once.
async function invisibleStops(page) {
    await page.locator("#main-content").evaluate((el) => {
        el.tabIndex = -1;
        el.focus();
    });
    const seen = new Set();
    const invisible = [];
    for (let i = 0; i < 80; i++) {
        await page.keyboard.press("Tab");
        const stop = await page.evaluate(async () => {
            const el = document.activeElement;
            if (!el?.closest("#main-content")) {
                return null;
            }
            el.scrollIntoView({ block: "center", behavior: "instant" });
            await new Promise((resolve) => requestAnimationFrame(() => requestAnimationFrame(resolve)));
            const { x, y, width, height } = el.getBoundingClientRect();
            const name = el.getAttribute("aria-label") || el.innerText?.trim().slice(0, 40) || el.id;
            return { box: { x, y, width, height }, key: [el.tagName, el.getAttribute("role") ?? el.type, el.className].join("|"), name: `<${el.tagName.toLowerCase()}> "${name}"` };
        });
        if (!stop) {
            break;
        }
        if (seen.has(stop.key)) {
            continue;
        }
        seen.add(stop.key);
        const focused = await shot(page, stop.box);
        await page.evaluate(() => document.activeElement.blur());
        const blurred = await shot(page, stop.box);
        if (!focused || !blurred || (await looksTheSame(page, focused, blurred))) {
            invisible.push(stop.name);
        }
    }
    if (seen.size === 0) {
        throw new Error("Tab reached nothing in the demo");
    }
    return invisible;
}

const result = (route, component, check, steps, actual) => ({
    kind: "keyboard",
    route,
    component,
    motion: "reduce",
    passed: actual ? [] : [check],
    findings: actual ? [{ kind: "keyboard", component, route, motion: "reduce", check, severity: "serious", steps, actual }] : [],
});

const pages = [
    "accordion", "button", "checkbox", "color-picker", "dashboard-grid", "datagrid", "date-input", "date-picker", "dock",
    "file-upload", "input", "input-group", "input-otp", "list-box", "radio-group", "slider", "switch", "tabs", "tag-input",
    "textarea", "toggle-group", "tree-view",
];

for (const name of pages) {
    test(`high contrast focus /components/${name}`, async ({ page }, testInfo) => {
        const route = `/components/${name}`;
        const component = await openDemo(page, route);
        const invisible = await invisibleStops(page);
        const actual = invisible.length ? `Looks the same with and without focus: ${invisible.join(", ")}` : null;
        await record(testInfo, result(route, component, "Focus is visible in High Contrast mode", `Open ${route} with forced colours, press Tab repeatedly.`, actual));
    });
}

// Components that move a highlight with the arrow keys: the item must look different once it moves on.
const lists = {
    select: '#main-content [role="combobox"]',
    combobox: '#main-content button[role="combobox"]',
    multiselect: '#main-content [role="combobox"]',
    "dropdown-menu": '#main-content button:has-text("Open Menu")',
};

for (const [name, trigger] of Object.entries(lists)) {
    test(`high contrast highlight /components/${name}`, async ({ page }, testInfo) => {
        const route = `/components/${name}`;
        const component = await openDemo(page, route);
        const active = page.locator('[role="option"][data-focused="true"], [role^="menuitem"]:focus');
        await page.locator(trigger).first().focus();
        await page.keyboard.press("Enter");
        await page.waitForTimeout(400);
        await page.keyboard.press("ArrowDown");
        await active.first().waitFor();
        await page.waitForTimeout(200);
        const item = await active.first().boundingBox();
        // The item without the margin shot() adds, since its neighbour is highlighted next.
        const box = { x: item.x + margin, y: item.y + margin, width: item.width - 2 * margin, height: item.height - 2 * margin };
        const highlighted = await shot(page, box);
        await page.keyboard.press("ArrowDown");
        await page.waitForTimeout(200);
        const moved = await shot(page, box);
        const same = await looksTheSame(page, highlighted, moved);
        await record(testInfo, result(route, component, "The highlighted item is visible in High Contrast mode", `Open ${route} with forced colours, open the first example with Enter, press ArrowDown.`, same ? "The item looks the same highlighted and not highlighted" : null));
    });
}

// Each control must look different once its state changes. The pointer and focus are moved away
// first, so that hover and the focus outline do not count.
const states = {
    calendar: { target: '#main-content td[aria-selected="false"]:has(button:enabled)', nth: 12 },
    checkbox: { target: '#main-content [role="checkbox"][aria-checked="false"]' },
    chip: { target: '#main-content button[aria-pressed="false"]' },
    pagination: { target: '#main-content nav button:text-is("3")' },
    "radio-group": { target: '#main-content [role="radio"][aria-checked="false"]' },
    slider: { target: '#main-content [data-orientation="horizontal"]:has([role="slider"])', key: "End" },
    switch: { target: '#main-content [role="switch"][aria-checked="false"]' },
    tabs: { target: '#main-content [role="tab"][aria-selected="false"]' },
    "toggle-group": { target: '#main-content [data-state="off"]' },
    "tree-view": { target: '#main-content [role="treeitem"][aria-selected="false"] > [data-tree-node]' },
};

async function settledShot(page, element) {
    await page.mouse.move(0, 0);
    await page.evaluate(() => document.activeElement?.blur());
    await page.waitForTimeout(300);
    return element.screenshot();
}

for (const [name, { target, nth = 0, key }] of Object.entries(states)) {
    test(`high contrast state /components/${name}`, async ({ page }, testInfo) => {
        const route = `/components/${name}`;
        const component = await openDemo(page, route);
        // A handle, since the locator stops matching once the state changes.
        const element = await page.locator(target).nth(nth).elementHandle();
        await element.scrollIntoViewIfNeeded();
        const before = await settledShot(page, element);
        if (key) {
            await (await element.$('[role="slider"]')).press(key);
        } else {
            await element.click();
        }
        const same = await looksTheSame(page, before, await settledShot(page, element));
        await record(testInfo, result(route, component, "The state is visible in High Contrast mode", `Open ${route} with forced colours, change the state of ${target}.`, same ? "The control looks the same in both states" : null));
    });
}

test("high contrast state /components/progress", async ({ page }, testInfo) => {
    const route = "/components/progress";
    const component = await openDemo(page, route);
    const shotOf = (value) => page.locator(`#main-content [role="progressbar"][aria-valuenow="${value}"]`).first().screenshot();
    const same = await looksTheSame(page, await shotOf(25), await shotOf(75));
    await record(testInfo, result(route, component, "The state is visible in High Contrast mode", `Open ${route} with forced colours, compare the 25% and 75% bars.`, same ? "Both bars look the same" : null));
});
