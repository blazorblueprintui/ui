// Focus trap implementation for modal dialogs and overlays
// Based on accessibility best practices for focus management

import { hideBackground } from './modal-background.js';

const focusableSelectors = [
    'a[href]',
    'button:not([disabled])',
    'input:not([disabled])',
    'textarea:not([disabled])',
    'select:not([disabled])',
    '[tabindex]:not([tabindex="-1"])',
    'audio[controls]',
    'video[controls]'
].join(', ');

// The elements the user last focused or pressed, newest first. document.activeElement cannot say
// where the user was when Safari did not focus the button they clicked, when the menu item they
// chose has gone, or when something inside a modal took focus before its trap was made.
const recent = [];
const recentLimit = 5;
// Open traps, oldest first.
const openTraps = [];

function remember(element) {
    if (recent[0] === element) {
        return;
    }
    recent.unshift(element);
    recent.length = Math.min(recent.length, recentLimit);
}

if (typeof document !== 'undefined') {
    document.addEventListener('focusin', e => remember(e.target), true);
    document.addEventListener('pointerdown', e => {
        const pressed = e.target instanceof Element ? e.target.closest(`${focusableSelectors}, [tabindex]`) : null;
        if (pressed) {
            remember(pressed);
        } else {
            // Pressing the page itself leaves the last control behind, as it does for focus.
            recent.length = 0;
        }
    }, true);
}

// Where focus can go when the trap on `container` closes, best first.
function findReturnTargets(container) {
    const outside = [document.activeElement, ...recent]
        .filter(el => el && el !== document.body && !container.contains(el));
    const trigger = container.id
        ? document.querySelector(`[aria-controls~="${CSS.escape(container.id)}"]`)
        : null;
    const [latest, ...older] = outside;

    // Opened from another modal, which may close first or together with this one: go where that
    // one would have gone.
    const parent = latest && openTraps.findLast(trap => trap.container.contains(latest));

    return [...new Set([latest, trigger, ...(parent?.returnTargets ?? []), ...older])].filter(Boolean);
}

function returnFocusTo(targets, container) {
    const active = document.activeElement;
    if (active && active !== document.body && !container.contains(active)) {
        // Focus has already been moved somewhere on purpose.
        return;
    }
    for (const target of targets) {
        if (!target.isConnected || container.contains(target) || target.closest('[aria-hidden="true"]')) {
            continue;
        }
        target.focus({ preventScroll: true });
        if (document.activeElement === target) {
            return;
        }
    }
}

/**
 * Creates a focus trap within the specified container element.
 *
 * The initial focus target is resolved in this order, so that a caller can always win over
 * the default without having to inject a dummy tab stop:
 *   1. an explicit element passed as `initialFocusElement`
 *   2. `[data-autofocus]` within the container - the same convention portal.js already honours
 *   3. `mode`: 'container' focuses the container itself, 'none' leaves focus where it is
 *   4. the first tabbable descendant - the historical behaviour, and still the default
 *
 * @param {HTMLElement} container - The container element to trap focus within
 * @param {'first'|'container'|'none'} [mode='first'] - What to focus when no explicit target
 *   or [data-autofocus] element is present
 * @param {HTMLElement} [initialFocusElement=null] - Explicit element to focus, beating every
 *   other rule
 * While the trap is open and the container has aria-modal="true", the rest of the page is hidden
 * from screen readers.
 *
 * @returns {Object} For IJSObjectReference: `release(returnFocus, fallback)` ends the trap and can
 *   put focus back where it was; `apply` ends it and leaves focus alone
 */
export function createFocusTrap(container, mode = 'first', initialFocusElement = null) {
    if (!container) {
        console.warn('Focus trap: container is null or undefined');
        return { apply: () => {}, release: () => {} };
    }

    // Read before anything below moves focus.
    const trap = { container, returnTargets: findReturnTargets(container) };
    openTraps.push(trap);

    const getFocusableElements = () => {
        return Array.from(container.querySelectorAll(focusableSelectors))
            .filter(el => {
                const style = window.getComputedStyle(el);
                return style.display !== 'none' && style.visibility !== 'hidden';
            });
    };

    const handleKeyDown = (e) => {
        if (e.key !== 'Tab') return;

        const focusableElements = getFocusableElements();
        if (focusableElements.length === 0) {
            e.preventDefault();
            container.focus();
            return;
        }

        const firstElement = focusableElements[0];
        const lastElement = focusableElements[focusableElements.length - 1];

        // Autofocus can target the container or a listbox with tabindex=-1. Those are not
        // in the tab sequence, and WebKit can otherwise jump straight to the page behind
        // the modal. Enter the trapped sequence explicitly in the requested direction.
        if (!focusableElements.includes(document.activeElement)) {
            e.preventDefault();
            (e.shiftKey ? lastElement : firstElement).focus();
            return;
        }

        // Shift + Tab on first element: focus last
        if (e.shiftKey && document.activeElement === firstElement) {
            e.preventDefault();
            lastElement.focus();
        }
        // Tab on last element: focus first
        else if (!e.shiftKey && document.activeElement === lastElement) {
            e.preventDefault();
            firstElement.focus();
        }
    };

    container.addEventListener('keydown', handleKeyDown);

    // Resolve the initial focus target. `container.contains` guards an explicit element that
    // is not actually inside the trap, which would put focus outside the thing being trapped.
    const resolveInitialFocus = () => {
        if (initialFocusElement && container.contains(initialFocusElement)) {
            return initialFocusElement;
        }

        const autofocusTarget = container.matches('[data-autofocus]')
            ? container
            : container.querySelector('[data-autofocus]');
        if (autofocusTarget) {
            return autofocusTarget;
        }

        if (mode === 'none') return null;
        if (mode === 'container') return container;

        return getFocusableElements()[0] ?? null;
    };

    const initialTarget = resolveInitialFocus();
    if (initialTarget) {
        initialTarget.focus();
    }

    // After focus has moved: browsers refuse to hide an element that contains focus.
    const showBackground = container.getAttribute('aria-modal') === 'true' ? hideBackground(container) : null;

    // Ending the trap and returning focus can be two calls: a non-modal sheet lets go of Tab at
    // once, and returns focus when it closes.
    const release = (returnFocus = false, fallback = null) => {
        const index = openTraps.indexOf(trap);
        if (index >= 0) {
            openTraps.splice(index, 1);
            container.removeEventListener('keydown', handleKeyDown);
            showBackground?.();
        }
        if (returnFocus) {
            returnFocusTo([...trap.returnTargets, fallback].filter(Boolean), container);
            trap.returnTargets = [];
        }
    };

    return {
        apply: () => release(),
        release
    };
}

/**
 * Focuses the first focusable element in the container.
 * @param {HTMLElement} container - The container to search
 */
export function focusFirst(container) {
    if (!container) return;

    const focusableElements = Array.from(container.querySelectorAll(focusableSelectors))
        .filter(el => {
            const style = window.getComputedStyle(el);
            return style.display !== 'none' && style.visibility !== 'hidden';
        });

    if (focusableElements.length > 0) {
        focusableElements[0].focus();
    }
}

/**
 * Focuses the last focusable element in the container.
 * @param {HTMLElement} container - The container to search
 */
export function focusLast(container) {
    if (!container) return;

    const focusableElements = Array.from(container.querySelectorAll(focusableSelectors))
        .filter(el => {
            const style = window.getComputedStyle(el);
            return style.display !== 'none' && style.visibility !== 'hidden';
        });

    if (focusableElements.length > 0) {
        focusableElements[focusableElements.length - 1].focus();
    }
}
