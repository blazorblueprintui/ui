// Hides the page behind an open modal from screen readers.
//
// aria-modal="true" alone is not enough: some screen readers ignore it and read on into the page.
// aria-hidden is used rather than inert because inert would also block clicks on third-party
// widgets rendered in <body>, such as payment popups. The focus trap already keeps Tab inside.

// Announcements must still be heard while a modal is open. A live region that holds page content
// rather than announcements opts out with data-bb-live-content.
const liveRegions = '[aria-live]:not([aria-live="off"]):not([data-bb-live-content])';
const portals = '[data-portal-id]';
const neverRendered = new Set(['SCRIPT', 'STYLE', 'LINK', 'TEMPLATE', 'NOSCRIPT']);

// Open modals, oldest first: { container, behind }. Only the newest decides what is hidden, so
// modals can close in any order.
const modals = [];
// Element -> the aria-hidden value it had before this module changed it.
const hidden = new Map();

function isOnScreen(portal) {
    const content = portal.querySelector('[data-portal-content]');
    if (!content) {
        return true;
    }
    const style = getComputedStyle(content);
    return style.display !== 'none' && style.visibility !== 'hidden';
}

function elementsBehind({ container, behind }) {
    const result = [];
    // A portal that was not on screen when the modal opened belongs to the modal, for example the
    // options of a Select inside it.
    const staysExposed = element => element.matches(portals) ? !behind.has(element) : element.matches(liveRegions);

    const collect = element => {
        if (neverRendered.has(element.tagName) || staysExposed(element)) {
            return;
        }
        // An empty wrapper may be where a portal host is about to render a popup.
        if (element.tagName === 'DIV' && element.childElementCount === 0
            && !element.textContent.trim() && !element.hasAttribute('role')) {
            return;
        }
        if (!hidden.has(element) && element.getAttribute('aria-hidden') === 'true') {
            return;
        }
        if ([...element.querySelectorAll(`${portals}, ${liveRegions}`)].some(staysExposed)) {
            [...element.children].forEach(collect);
        } else {
            result.push(element);
        }
    };

    for (let node = container; node && node !== document.body && node.parentElement; node = node.parentElement) {
        for (const sibling of node.parentElement.children) {
            if (sibling !== node) {
                collect(sibling);
            }
        }
    }
    return result;
}

function update() {
    const top = modals.filter(modal => modal.container.isConnected).at(-1);
    const wanted = new Set(top ? elementsBehind(top) : []);

    for (const [element, original] of [...hidden]) {
        if (wanted.has(element)) {
            continue;
        }
        hidden.delete(element);
        // Anything else means the page has changed the attribute since, so it is not ours to undo.
        if (element.getAttribute('aria-hidden') === 'true') {
            if (original === null) {
                element.removeAttribute('aria-hidden');
            } else {
                element.setAttribute('aria-hidden', original);
            }
        }
    }

    for (const element of wanted) {
        if (!hidden.has(element)) {
            hidden.set(element, element.getAttribute('aria-hidden'));
            element.setAttribute('aria-hidden', 'true');
        }
    }
}

/**
 * Hides everything outside a modal from screen readers, except live regions and the popups opened
 * from the modal.
 * @param {HTMLElement} container - The modal's content element
 * @returns {() => void} Shows the page again, or hides what is behind the modal underneath
 */
export function hideBackground(container) {
    const behind = new Set([...document.querySelectorAll(portals)]
        .filter(portal => !portal.contains(container) && isOnScreen(portal)));
    const modal = { container, behind };
    modals.push(modal);
    update();

    return () => {
        const index = modals.indexOf(modal);
        if (index >= 0) {
            modals.splice(index, 1);
            update();
        }
    };
}
