/*
 * The parts of the navigation that Blazor cannot do on its own:
 * - listening to the keys on the whole page,
 * - scrolling smoothly to a card, and finding the card at the top of the view,
 * - keeping the focus inside an open window and giving it back when the window closes.
 * Everything else, like the selected card, the path, the shortcuts, the pins and the links,
 * is C# in CardNavigator.cs and NavigationShell.razor.
 */
window.eeNavigation = (function () {
    let shell = null;

    // ---------- Keys ----------

    /**
     * Whether the key goes into a field. A checkbox takes no text, so the shortcuts still work after clicking one.
     */
    function isTypingIn(element) {
        if (element.tagName === "INPUT") {
            return element.type !== "checkbox" && element.type !== "radio";
        }

        return element.tagName === "SELECT" || element.tagName === "TEXTAREA" || element.isContentEditable;
    }

    /**
     * Keeps the Tab key inside an open window (search or help), so the focus does not move to the
     * page behind it. After the last element, Tab goes back to the first one, and the other way round.
     */
    function keepFocusInWindow(event) {
        const panel = document.querySelector(".overlay-panel");

        if (panel === null) {
            return;
        }

        const focusable = [...panel.querySelectorAll("input, button")];
        const first = focusable[0];
        const last = focusable[focusable.length - 1];
        const isLeaving = event.shiftKey ? document.activeElement === first : document.activeElement === last;

        if (isLeaving || !panel.contains(document.activeElement)) {
            event.preventDefault();
            (event.shiftKey ? last : first)?.focus();
        }
    }

    const arrowKeys = ["ArrowLeft", "ArrowRight", "ArrowUp", "ArrowDown"];

    /**
     * Passes every key to C#, which decides what it does. Only the default action of the browser has to
     * be stopped here, because that is not possible later: Ctrl+K and "/" open the own search of some browsers,
     * and the arrow keys would scroll the page by a few lines in addition to the jump.
     */
    function onKeyDown(event) {
        // Picking an autofill entry sends a keydown without a key. While an input method composes
        // a character, for example for Chinese, the keys belong to it.
        if (typeof event.key !== "string" || event.isComposing) {
            return;
        }

        if (event.key === "Tab") {
            keepFocusInWindow(event);
            return;
        }

        const isTyping = isTypingIn(event.target);
        const hasCommandKey = event.ctrlKey || event.metaKey;

        // Ctrl+Shift+K is left to the browser, because Firefox opens its console with it.
        const isSearchKey = hasCommandKey
            ? event.key.toLowerCase() === "k" && !event.shiftKey
            : event.key === "/" && !isTyping && !event.altKey;

        // The arrow keys jump between cards, but not in a field, where they move the cursor or change
        // the selection, and not while the search is open, where they move through the results.
        const isJumpArrow = arrowKeys.includes(event.key)
            && !isTyping && !hasCommandKey && !event.altKey && !event.shiftKey
            && document.querySelector(".overlay") === null;

        // In the search field, up and down move through the results. Some browsers would also move
        // the cursor to the start or the end of the text.
        const isResultArrow = (event.key === "ArrowUp" || event.key === "ArrowDown")
            && event.target instanceof Element && event.target.closest(".search-field") !== null;

        if (isSearchKey || isJumpArrow || isResultArrow) {
            event.preventDefault();
        }

        shell?.invokeMethodAsync("OnKeyDown", event.key, hasCommandKey, event.altKey, event.shiftKey, isTyping, event.repeat);
    }

    // ---------- Called by C# ----------

    // The element that had the focus before a window opened, so closing the window gives it back.
    let focusBeforeWindow = null;

    function rememberFocus() {
        focusBeforeWindow = document.activeElement;
    }

    function restoreFocus() {
        if (focusBeforeWindow instanceof HTMLElement && document.contains(focusBeforeWindow)) {
            focusBeforeWindow.focus({ preventScroll: true });
        }

        focusBeforeWindow = null;
    }

    function init(shellReference) {
        shell = shellReference;
        document.addEventListener("keydown", onKeyDown);
    }

    /**
     * Scrolls to a card. Its green border as the selected card comes from Home.razor.
     * The card also gets the focus, so the Tab key continues in this card and not at the old place.
     * With "reduce motion" set in the system, the page jumps instead of scrolling smoothly.
     */
    function scrollToCard(cardId) {
        const slot = document.getElementById(cardId);

        if (slot === null) {
            return;
        }

        const reduceMotion = window.matchMedia("(prefers-reduced-motion: reduce)").matches;
        slot.scrollIntoView({ behavior: reduceMotion ? "auto" : "smooth", block: "start" });
        slot.focus({ preventScroll: true });
    }

    /**
     * The card at the top of the view, for "j" and "l" before any card was selected.
     * With several columns, the left one counts. At the very top of the page, there is none.
     */
    function cardInView() {
        if (window.scrollY < 10) {
            return null;
        }

        const barBottom = document.querySelector(".nav-bar")?.getBoundingClientRect().bottom ?? 0;
        const visible = [...document.querySelectorAll(".card-slot")]
            .filter(slot => slot.getBoundingClientRect().bottom > barBottom);

        visible.sort((a, b) => (a.getBoundingClientRect().top - b.getBoundingClientRect().top)
            || (a.getBoundingClientRect().left - b.getBoundingClientRect().left));

        return visible[0]?.id ?? null;
    }

    function setTitle(title) {
        document.title = title;
    }

    return { init, scrollToCard, cardInView, rememberFocus, restoreFocus, setTitle };
})();
