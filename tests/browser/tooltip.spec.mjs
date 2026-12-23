import { test, expect } from "@playwright/test";

// WCAG 1.4.13: a tooltip can be dismissed without moving, and the pointer can move onto it.

test.beforeEach(({}, testInfo) => {
    test.skip(!testInfo.project.name.startsWith("server"), "The same script runs in every host");
});

async function openInDialog(page) {
    await page.goto("/guides/nested-overlays", { waitUntil: "networkidle" });
    await page.getByRole("button", { name: "Open dialog with tooltip" }).click();
    const dialog = page.getByRole("dialog");
    await expect(dialog).toBeVisible();
    return { dialog, trigger: dialog.getByRole("button", { name: "Send invite" }), tip: page.getByRole("tooltip") };
}

const centre = async (locator) => {
    const box = await locator.boundingBox();
    return [box.x + box.width / 2, box.y + box.height / 2];
};

for (const how of ["focus", "hover"]) {
    test(`Escape hides a tooltip opened by ${how} and leaves its dialog open`, async ({ page }) => {
        const { dialog, trigger, tip } = await openInDialog(page);
        await trigger[how]();
        await expect(tip).toBeVisible();
        await page.keyboard.press("Escape");
        await expect(tip).toBeHidden();
        await expect(dialog).toBeVisible();
        if (how === "focus") {
            await expect(trigger).toBeFocused();
        }
        await page.keyboard.press("Escape");
        await expect(dialog).toBeHidden();
    });
}

test("the pointer can move onto a tooltip, rest there and come back", async ({ page }) => {
    const { trigger, tip } = await openInDialog(page);
    await trigger.hover();
    await expect(tip).toBeVisible();
    await page.mouse.move(...(await centre(tip)), { steps: 8 });
    await page.waitForTimeout(800);
    await expect(tip).toBeVisible();

    // Clicking its text takes focus nowhere and must not hide it.
    await page.mouse.down();
    await page.mouse.up();
    await page.waitForTimeout(400);
    await expect(tip).toBeVisible();

    await page.mouse.move(...(await centre(trigger)), { steps: 8 });
    await page.waitForTimeout(800);
    await expect(tip).toBeVisible();

    await page.mouse.move(5, 5);
    await expect(tip).toBeHidden();
});

test("clicking a focused trigger's tooltip does not hide it", async ({ page }) => {
    await page.goto("/components/tooltip", { waitUntil: "networkidle" });
    const trigger = page.locator('[id$="-trigger"]', { hasText: "Hover me" }).first();
    const tip = page.getByRole("tooltip");
    await trigger.focus();
    await expect(tip).toBeVisible();
    await page.mouse.move(...(await centre(tip)), { steps: 4 });
    await page.waitForTimeout(200);
    await page.mouse.down();
    await page.mouse.up();
    await page.waitForTimeout(600);
    await expect(tip).toBeVisible();
    await page.mouse.move(5, 5);
    await expect(tip).toBeHidden();
});

test("a pointer that only passes through opens nothing", async ({ page }) => {
    const { trigger, tip } = await openInDialog(page);
    await trigger.hover();
    await page.mouse.move(5, 5);
    await page.waitForTimeout(800);
    await expect(tip).toHaveCount(0);
});
