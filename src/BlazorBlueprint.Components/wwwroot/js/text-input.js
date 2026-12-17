/**
 * Text Input JavaScript interop module.
 * Handles input/change events in JS to minimize C# interop calls.
 *
 * Modes:
 *   - onchange:  JS only calls C# on the native change event (zero interop during typing).
 *                For inputs this fires on blur and Enter; for textareas it fires on blur only.
 *   - immediate: JS batches calls via requestAnimationFrame.
 *   - debounced: JS debounces calls via setTimeout.
 *
 * All modes hold interop back while an IME is composing, then flush once on
 * compositionend. See composition-guard.js for why.
 *
 * The element's text belongs to the user while they are ahead of the server. Every value
 * reported to C# comes back as a render that assigns `element.value`. On Blazor Server that
 * render arrives a round trip later, and assigning it then would replace whatever was typed in
 * the meantime with the older text. So a value the server assigns is held while typed text is
 * still unreported or a report is still unanswered, and only the last one held is applied once
 * the server has caught up. See createServerWriteGate.
 */

import { createCompositionGuard } from './composition-guard.js?assets=2';

const instances = new Map();

// Far longer than any round trip on a circuit that is still usable.
const UNANSWERED_REPORT_TIMEOUT_MS = 10000;

/**
 * Holds values the server assigns to the element while the user is ahead of the server.
 *
 * Blazor's renderer applies a bound value with `element.value = ...`. An own `value` property
 * on the element sees that assignment and nothing else: typing does not go through it, and
 * reads fall through to the browser's own getter.
 *
 * The user is ahead while typed text has not been reported yet (a frame or debounce is
 * pending, or an IME is composing) or while a report has not been answered. A render caused by
 * a report reaches the browser before that report's answer does, so the echo of a report is
 * always held. When the user is no longer ahead, the last held value is the server's current
 * one: it is assigned if it differs from the text, which is how a value the server changed
 * (cleared, replaced or reformatted) still arrives.
 *
 * @param {HTMLElement} element - The input or textarea.
 * @param {() => boolean} isComposing - Whether an IME composition is in progress.
 * @returns {{markTyped: Function, forgetTyped: Function, track: Function, release: Function, dispose: Function}}
 */
function createServerWriteGate(element, isComposing) {
  const inert = { markTyped() {}, forgetTyped() {}, track() {}, release() {}, dispose() {} };

  const prototype = Object.getPrototypeOf(element);
  const native = prototype ? Object.getOwnPropertyDescriptor(prototype, 'value') : null;
  if (!native || !native.get || !native.set || Object.getOwnPropertyDescriptor(element, 'value')) {
    return inert;
  }

  let unanswered = 0;
  let typedSinceReport = false;
  let held = null;

  const userIsAhead = () => unanswered > 0 || typedSinceReport || isComposing();

  const release = () => {
    if (held === null || userIsAhead()) {
      return;
    }
    const value = held.value;
    held = null;
    if (native.get.call(element) !== (value == null ? '' : String(value))) {
      native.set.call(element, value);
    }
  };

  Object.defineProperty(element, 'value', {
    configurable: true,
    enumerable: native.enumerable,
    get() {
      return native.get.call(element);
    },
    set(value) {
      if (userIsAhead()) {
        held = { value };
        return;
      }
      held = null;
      native.set.call(element, value);
    }
  });

  return {
    /** The user changed the text and it has not been reported yet. */
    markTyped() {
      typedSinceReport = true;
    },
    /** A pending report was cancelled without being sent. */
    forgetTyped() {
      typedSinceReport = false;
      release();
    },
    /** Counts a report to C# as unanswered until its promise settles. */
    track(report) {
      typedSinceReport = false;
      unanswered++;
      let counted = true;
      const answered = () => {
        if (!counted) {
          return;
        }
        counted = false;
        clearTimeout(giveUp);
        unanswered--;
        release();
      };
      // A report whose answer never comes (a circuit that died and was replaced) must not
      // leave the element deaf to the server for good.
      const giveUp = setTimeout(answered, UNANSWERED_REPORT_TIMEOUT_MS);
      report.then(answered, answered);
    },
    release,
    dispose() {
      held = null;
      delete element.value;
    }
  };
}

/**
 * Initializes JS event handling for a text input or textarea element.
 * @param {HTMLElement} element - The input or textarea element.
 * @param {DotNetObject} dotNetRef - Reference to the Blazor component.
 * @param {string} instanceId - Unique ID for this instance.
 * @param {object} config - Configuration object.
 * @param {string} config.mode - 'onchange' | 'immediate' | 'debounced'
 * @param {number} config.debounceMs - Debounce interval (debounced mode only).
 * @param {boolean} [config.hasCharacterCount] - Whether to update a character count element.
 * @param {string} [config.characterCountSelector] - CSS selector for the counter element.
 * @param {number|null} [config.maxLength] - Max length for character count display.
 * @param {boolean} [config.notifyOnBlur] - When true, also fires JsOnChange on blur even if value didn't change.
 */
export function initialize(element, dotNetRef, instanceId, config) {
  if (!element || !dotNetRef) {
    return;
  }

  const state = {
    element,
    dotNetRef,
    config,
    debounceTimer: null,
    rafId: null,
    pendingValue: null
  };

  // `guard` is created below, after the handlers it flushes into.
  const gate = createServerWriteGate(element, () => guard.isComposing);

  const report = (method, value) => {
    let answer;
    try {
      answer = dotNetRef.invokeMethodAsync(method, value);
    } catch {
      answer = Promise.resolve();
    }
    gate.track(answer);
  };

  const callOnInput = (value) => report('JsOnInput', value);

  const callOnChange = (value) => report('JsOnChange', value);

  // Handlers read state.config, never the config passed in here, so updateConfig takes effect.
  const updateCharacterCount = () => {
    const { config } = state;
    if (!config.hasCharacterCount || !config.characterCountSelector) {
      return;
    }
    const wrapper = element.closest('[data-textarea-wrapper]');
    if (!wrapper) {
      return;
    }
    const counter = wrapper.querySelector(config.characterCountSelector);
    if (!counter) {
      return;
    }
    const len = element.value.length;
    counter.textContent = config.maxLength
      ? `${len}/${config.maxLength}`
      : `${len}`;
  };

  const cancelPending = () => {
    if (state.debounceTimer) {
      clearTimeout(state.debounceTimer);
      state.debounceTimer = null;
    }
    if (state.rafId) {
      cancelAnimationFrame(state.rafId);
      state.rafId = null;
    }
  };

  const handleInput = () => {
    const { config } = state;
    const value = element.value;

    // The counter tracks the element, not the bound value, so it stays live while composing.
    updateCharacterCount();

    if (config.mode === 'onchange') {
      return;
    }

    // A report is on its way, after the next frame or the debounce. Until it is answered the
    // server's renders are behind this text.
    gate.markTyped();

    // Interop here would write the bound value back mid-composition; guard.onFlush
    // re-runs this once the IME commits.
    if (guard.isComposing) {
      return;
    }

    if (config.mode === 'immediate') {
      if (state.rafId) {
        cancelAnimationFrame(state.rafId);
      }
      state.pendingValue = value;
      state.rafId = requestAnimationFrame(() => {
        state.rafId = null;
        callOnInput(state.pendingValue);
      });
      return;
    }

    if (config.mode === 'debounced') {
      if (state.debounceTimer) {
        clearTimeout(state.debounceTimer);
      }
      state.debounceTimer = setTimeout(() => {
        state.debounceTimer = null;
        callOnInput(value);
      }, config.debounceMs);
    }
  };

  const handleChange = () => {
    cancelPending();
    callOnChange(element.value);
  };

  const guard = createCompositionGuard(element, {
    onFlush: () => {
      handleInput();
      // In onchange mode nothing is reported here, so let a value held during composition in.
      gate.release();
    }
  });

  element.addEventListener('input', handleInput);
  element.addEventListener('change', handleChange);

  const stored = {
    state,
    handleInput,
    handleChange,
    cancelPending,
    guard,
    gate,
    element
  };

  // When notifyOnBlur is true, also listen for blur events so JsOnChange fires
  // even when the value hasn't changed (needed for editing/display toggle in InputField).
  // The change event fires before blur, so use a flag to prevent double-calling.
  if (config.notifyOnBlur) {
    let changeHandledBlur = false;

    const originalHandleChange = handleChange;
    const handleChangeForBlur = () => {
      changeHandledBlur = true;
      originalHandleChange();
    };

    const handleBlur = () => {
      if (!changeHandledBlur) {
        cancelPending();
        callOnChange(element.value);
      }
      changeHandledBlur = false;
    };

    // Replace change listener with dedup version
    element.removeEventListener('change', handleChange);
    element.addEventListener('change', handleChangeForBlur);
    element.addEventListener('blur', handleBlur);

    stored.handleChange = handleChangeForBlur;
    stored.handleBlur = handleBlur;
  }

  instances.set(instanceId, stored);
}

/**
 * Updates the configuration for an existing instance.
 * @param {string} instanceId - The instance to update.
 * @param {object} config - New configuration object.
 */
export function updateConfig(instanceId, config) {
  const stored = instances.get(instanceId);
  if (!stored) {
    return;
  }
  // A timer or frame queued under the old mode would send a stale value after the switch.
  if (stored.state.config.mode !== config.mode) {
    stored.cancelPending();
    stored.gate.forgetTyped();
  }
  stored.state.config = config;
}

/**
 * Removes event handlers and cleans up state.
 * @param {string} instanceId - The instance to dispose.
 */
export function dispose(instanceId) {
  const stored = instances.get(instanceId);
  if (!stored) {
    return;
  }

  stored.element.removeEventListener('input', stored.handleInput);
  stored.element.removeEventListener('change', stored.handleChange);
  stored.guard.dispose();
  stored.gate.dispose();

  if (stored.handleBlur) {
    stored.element.removeEventListener('blur', stored.handleBlur);
  }

  if (stored.state.debounceTimer) {
    clearTimeout(stored.state.debounceTimer);
  }
  if (stored.state.rafId) {
    cancelAnimationFrame(stored.state.rafId);
  }

  instances.delete(instanceId);
}
