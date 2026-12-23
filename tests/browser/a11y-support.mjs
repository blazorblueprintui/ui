import { expect } from "@playwright/test";
import { compare, loadBaseline } from "./a11y-baseline.mjs";

const modes = ["report", "baseline", "update", "enforce"];
export const mode = process.env.BB_A11Y_MODE || "report";
if (!modes.includes(mode)) {
    throw new Error(`BB_A11Y_MODE is "${mode}"; use one of ${modes.join(", ")}`);
}

// Opens a demo page and returns its heading, which names the component in the report.
export async function openDemo(page, route) {
    await page.goto(route, { waitUntil: "networkidle" });
    const heading = page.locator("#main-content h1").first();
    await expect(heading).toBeVisible();
    return (await heading.innerText()).trim();
}

// Attaches one page's results for the reporter. Baseline mode fails on findings that are not in
// a11y-baseline.json, enforce mode on any.
export async function record(testInfo, result) {
    await testInfo.attach("a11y", {
        body: JSON.stringify(result),
        contentType: "application/json",
    });
    if (mode === "baseline") {
        const { added } = compare(result, loadBaseline());
        expect(added, `${added.length} new accessibility finding(s) on ${result.route}`).toEqual([]);
    }
    if (mode === "enforce") {
        expect(
            result.findings.map((f) => `${f.rule ?? f.check}: ${f.actual}`),
            `${result.findings.length} accessibility finding(s) on ${result.route}`,
        ).toEqual([]);
    }
}
