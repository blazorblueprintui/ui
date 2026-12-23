import { test, expect } from "@playwright/test";

// Where focus goes when a modal closes, and what a screen reader can reach while one is open.
// getByRole skips anything inside aria-hidden, so it stands in for the screen reader here.

test.beforeEach(({}, testInfo) => {
    test.skip(!testInfo.project.name.startsWith("server"), "The same script runs in every host");
});

async function open(page, route) {
    await page.goto(`/components/${route}`, { waitUntil: "networkidle" });
    await expect(page.locator("#main-content h1").first()).toBeVisible();
}

const example = (page, heading, target) =>
    page.locator(`xpath=//*[@id="main-content"]//h2[starts-with(normalize-space(), "${heading}")]/following::*`).and(target).first();
const button = (page, name) => page.getByRole("button", { name, exact: true });
const pageHeading = (page) => page.getByRole("heading", { level: 1 });
const hiddenElements = (page) => page.locator('[aria-hidden="true"]:not(svg)').count();
const overlay = (page) => page.mouse.click(5, 5);

const modals = [
    { name: "dialog", route: "dialog", heading: "Dialog with Footer", trigger: "Edit Profile", closers: ["Escape", "Close", "overlay"] },
    { name: "alert dialog", route: "alert-dialog", heading: "Basic Example", trigger: "Show Dialog", role: "alertdialog", closers: ["Cancel"] },
    { name: "dialog opened by code", route: "alert-dialog", heading: "Controlled State", trigger: "Open Dialog", role: "alertdialog", closers: ["Close"] },
    { name: "sheet", route: "sheet", heading: "Side: Right", trigger: "Open Sheet", closers: ["Escape", "Close", "overlay"] },
    { name: "drawer", route: "drawer", heading: "Basic Example", trigger: "Open Drawer", closers: ["Escape", "Cancel", "overlay"] },
    { name: "DialogService dialog", route: "dialog", heading: "Confirm Service", trigger: "Delete Item", role: "alertdialog", closers: ["Escape", "Cancel", "overlay"] },
    { name: "animated dialog", route: "dialog", heading: "Animations", trigger: "Fade", closers: ["Escape"] },
];

for (const { name, route, heading, trigger: triggerName, role = "dialog", closers } of modals) {
    test(`${name}: hides the page and returns focus`, async ({ page }) => {
        await open(page, route);
        const trigger = example(page, heading, page.locator("button").filter({ hasText: new RegExp(`^\\s*${triggerName}\\s*$`) }));
        const modal = page.getByRole(role);
        const before = await hiddenElements(page);
        for (const closer of closers) {
            // Clicked rather than focused: Safari does not focus a clicked button.
            await trigger.click();
            await expect(modal).toBeVisible();
            await expect(pageHeading(page)).toHaveCount(0);
            await expect.poll(() => modal.evaluate((el) => el.contains(document.activeElement))).toBe(true);
            if (closer === "Escape") {
                await page.keyboard.press("Escape");
            } else if (closer === "overlay") {
                await overlay(page);
            } else {
                await modal.getByRole("button", { name: closer, exact: true }).click();
            }
            await expect(modal).toBeHidden();
            await expect(trigger, `after ${closer}`).toBeFocused();
            await expect(pageHeading(page)).toHaveCount(1);
            await expect.poll(() => hiddenElements(page)).toBe(before);
        }
    });
}

test("closing a nested dialog returns to the one below it", async ({ page }) => {
    await open(page, "dialog");
    const trigger = button(page, "Open Outer Dialog");
    await trigger.click();
    const inner = button(page, "Open Inner Dialog");
    await inner.click();
    await expect(button(page, "Close Inner")).toBeVisible();
    // The outer dialog is behind the inner one, so it is hidden too.
    await expect(inner).toHaveCount(0);
    await button(page, "Close Inner").click();
    await expect(inner).toBeFocused();
    await expect(pageHeading(page)).toHaveCount(0);
    await button(page, "Close Outer").click();
    await expect(trigger).toBeFocused();
    await expect(pageHeading(page)).toHaveCount(1);
});

test("a dialog opened from a menu item returns to the menu button", async ({ page }) => {
    await page.goto("/guides/nested-overlays", { waitUntil: "networkidle" });
    const trigger = button(page, "Open actions");
    const dialog = page.getByRole("dialog");
    for (const keyboard of [true, false]) {
        if (keyboard) {
            await trigger.focus();
            await page.keyboard.press("Enter");
            await page.getByRole("menuitem", { name: "Rename" }).press("Enter");
        } else {
            await trigger.click();
            await page.getByRole("menuitem", { name: "Rename" }).click();
        }
        await expect(dialog).toBeVisible();
        await expect.poll(() => dialog.evaluate((el) => el.contains(document.activeElement))).toBe(true);
        await page.keyboard.press("Escape");
        await expect(dialog).toBeHidden();
        await expect.poll(() => trigger.evaluate((el) => el.contains(document.activeElement) || document.activeElement?.contains(el) && document.activeElement !== document.body)).toBe(true);
    }
});

test("a native dialog still returns focus by itself", async ({ page }) => {
    await open(page, "dialog");
    const trigger = example(page, "Native Dialog", page.locator("button"));
    await trigger.focus();
    await page.keyboard.press("Enter");
    const dialog = page.locator("dialog[open]");
    await expect(dialog).toBeVisible();
    await expect(page.locator("#main-content").and(page.locator('[aria-hidden="true"]'))).toHaveCount(0);
    await page.keyboard.press("Escape");
    await expect(dialog).toHaveCount(0);
    await expect(trigger).toBeFocused();
});

test("popups opened from a dialog, and notifications, stay readable", async ({ page }) => {
    await open(page, "dialog");
    await button(page, "Open Dialog with Dropdowns").click();
    const dialog = page.getByRole("dialog");
    const select = dialog.getByRole("combobox").first();
    await select.click();
    await page.getByRole("option", { name: "Banana", exact: true }).click();
    await expect(select).toHaveText(/Banana/);
    await expect(select).toBeFocused();
    await dialog.getByRole("combobox").nth(1).click();
    await expect(page.getByRole("option").first()).toBeVisible();
    await expect(pageHeading(page)).toHaveCount(0);
    const announced = await page.locator('section[aria-live="polite"]').evaluateAll((els) => els.map((el) => !el.closest('[aria-hidden="true"]')));
    expect(announced).toEqual([true]);
});

test("a non-modal sheet leaves the page readable and returns focus", async ({ page }) => {
    await open(page, "sheet");
    const trigger = page.getByTestId("non-modal-trigger");
    await trigger.click();
    const sheet = page.getByTestId("non-modal-sheet");
    await expect.poll(() => sheet.evaluate((el) => el.contains(document.activeElement))).toBe(true);
    await expect(pageHeading(page)).toHaveCount(1);
    await page.keyboard.press("Escape");
    await expect(sheet).toBeHidden();
    await expect.poll(() => trigger.evaluate((el) => el === document.activeElement || el.parentElement === document.activeElement)).toBe(true);
});

test("closing a non-modal sheet by using the page leaves focus where the user put it", async ({ page }) => {
    await open(page, "sheet");
    await page.getByTestId("non-modal-trigger").click();
    const sheet = page.getByTestId("non-modal-sheet");
    await expect.poll(() => sheet.evaluate((el) => el.contains(document.activeElement))).toBe(true);
    await page.evaluate(() => {
        const field = document.createElement("input");
        field.id = "elsewhere";
        document.querySelector('[data-testid="non-modal-page"]').prepend(field);
    });
    await page.locator("#elsewhere").click();
    await expect(sheet).toBeHidden();
    await page.waitForTimeout(300);
    await expect(page.locator("#elsewhere")).toBeFocused();
});

test("navigating away with a dialog open does not move focus", async ({ page }) => {
    await open(page, "dialog");
    // An element that outlives the page, so there is somewhere for focus to wrongly go back to.
    const layoutButton = page.locator("header button").first();
    await layoutButton.focus();
    await page.locator("button", { hasText: "Open Outer Dialog" }).evaluate((el) => el.click());
    await expect(button(page, "Close Outer")).toBeVisible();
    await expect(pageHeading(page)).toHaveCount(0);
    await page.evaluate(() => window.Blazor.navigateTo("/components/separator"));
    await expect(page).toHaveURL(/separator/);
    await expect(pageHeading(page)).toHaveText(/Separator/);
    await page.waitForTimeout(300);
    await expect(layoutButton).not.toBeFocused();
    expect(await page.locator('#main-content').evaluate((el) => !!el.closest('[aria-hidden="true"]'))).toBe(false);
});
