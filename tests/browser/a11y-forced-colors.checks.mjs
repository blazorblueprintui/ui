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
        if (!focused || !blurred || focused.equals(blurred)) {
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
        const same = highlighted.equals(moved);
        await record(testInfo, result(route, component, "The highlighted item is visible in High Contrast mode", `Open ${route} with forced colours, open the first example with Enter, press ArrowDown.`, same ? "The item looks the same highlighted and not highlighted" : null));
    });
}
