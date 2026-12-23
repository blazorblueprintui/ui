import { existsSync, readFileSync, writeFileSync } from "node:fs";
import { fileURLToPath } from "node:url";

// The findings that were there when the audit joined CI. BB_A11Y_MODE=baseline fails on anything
// beyond them. An axe entry is a node count, not selectors: those contain generated ids and change
// with unrelated markup.
//
// { "axe": { route: { rule: nodes } }, "keyboard": { route: { check: [motion] } } }
const file = fileURLToPath(new URL("./a11y-baseline.json", import.meta.url));

export function loadBaseline() {
    return existsSync(file) ? JSON.parse(readFileSync(file, "utf8")) : { axe: {}, keyboard: {} };
}

// The layout scan shares its route with a component page, so it has a key of its own.
const keyOf = (result) => (result.component === "Demo layout" ? "layout" : result.route);

const countsOf = (result) => Object.fromEntries(result.findings.map((f) => [f.rule, f.nodes.length]));

// What one page's result adds to the baseline, and what it no longer has, as lines to print.
export function compare(result, baseline) {
    const key = keyOf(result);
    const known = baseline[result.kind]?.[key] ?? {};
    const added = [];
    const fixed = [];
    if (result.kind === "axe") {
        const now = countsOf(result);
        for (const f of result.findings) {
            const before = known[f.rule] ?? 0;
            if (now[f.rule] > before) {
                const targets = f.nodes.slice(0, 5).map((n) => n.target).join(", ");
                added.push(`${key}: ${f.rule} on ${now[f.rule]} element(s), baseline ${before}. ${f.help} (${f.helpUrl}). Elements: ${targets}`);
            }
        }
        for (const [rule, before] of Object.entries(known)) {
            if ((now[rule] ?? 0) < before) {
                fixed.push(`${key}: ${rule} on ${now[rule] ?? 0} element(s), baseline ${before}`);
            }
        }
        return { added, fixed };
    }
    for (const f of result.findings) {
        if (!known[f.check]?.includes(result.motion)) {
            added.push(`${key}: ${f.check} (prefers-reduced-motion: ${result.motion}). ${f.actual}. ${f.steps}`);
        }
    }
    // Only a check that ran and passed is fixed: one that was not reached says nothing.
    for (const check of result.passed) {
        if (known[check]?.includes(result.motion)) {
            fixed.push(`${key}: ${check} (prefers-reduced-motion: ${result.motion})`);
        }
    }
    return { added, fixed };
}

const sorted = (object) => Object.fromEntries(Object.entries(object).sort(([a], [b]) => (a < b ? -1 : 1)));

// Replaces the entries of the pages that ran and keeps the rest, so a filtered run can update one page.
export function saveBaseline(results) {
    const { axe, keyboard } = loadBaseline();
    for (const result of results.filter((r) => r.kind === "axe")) {
        axe[keyOf(result)] = sorted(countsOf(result));
    }
    const pages = Map.groupBy(results.filter((r) => r.kind === "keyboard"), keyOf);
    for (const [key, runs] of pages) {
        const ran = runs.map((r) => r.motion);
        const checks = Object.fromEntries(
            Object.entries(keyboard[key] ?? {}).map(([check, motions]) => [check, motions.filter((m) => !ran.includes(m))]),
        );
        for (const f of runs.flatMap((r) => r.findings)) {
            (checks[f.check] ??= []).push(f.motion);
        }
        keyboard[key] = sorted(Object.fromEntries(Object.entries(checks).filter(([, m]) => m.length).map(([c, m]) => [c, m.sort()])));
    }
    const kept = (group) => sorted(Object.fromEntries(Object.entries(group).filter(([, entries]) => Object.keys(entries).length)));
    writeFileSync(file, `${JSON.stringify({ axe: kept(axe), keyboard: kept(keyboard) }, null, 2)}\n`);
}
