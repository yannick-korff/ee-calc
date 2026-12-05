/*
 * Masonry layout for the calculator cards: every card is placed into the column that ends highest
 * at that moment, in the order of the page. So there are no gaps between cards of different heights.
 * A wide card (.card-slot.wide) takes two neighboring columns. It goes where it can start highest,
 * so it leaves the smallest gap.
 *
 * The grid in app.css gets rows of 2 px, and every card spans as many rows as it is high. The script
 * sets the column and the first row of every card itself, instead of leaving this to the browser.
 * The browser places the cards one after the other and never goes back, so a wide card would push all
 * following cards below it and leave large gaps. Without JavaScript, the normal grid is used.
 *
 * With only one column, for example on a phone, masonry is switched off. The cards are below
 * each other anyway, and browsers limit the number of grid rows (Firefox to 10 000). A long page
 * in one column would exceed that limit, and the last cards would overlap.
 */
(function () {
    // Must match grid-auto-rows of .calculators.masonry in app.css.
    const rowHeightPixel = 2;

    // The same gap as between the columns in app.css.
    const gapPixel = 8;

    function container() {
        return document.querySelector(".calculators");
    }

    function slots(grid) {
        return [...grid.querySelectorAll(":scope > .card-slot")];
    }

    /**
     * The number of columns, calculated like repeat(auto-fit, minmax(--card-min-width, 1fr)) in app.css.
     * It is not read from the grid, because cards that were placed for a wider window can stand in
     * columns that do not exist anymore, and the browser counts these columns too.
     */
    function columnCount(grid) {
        const style = getComputedStyle(grid);
        const minWidth = parseFloat(style.getPropertyValue("--card-min-width"));
        const gap = parseFloat(style.columnGap);
        const width = grid.clientWidth - parseFloat(style.paddingLeft) - parseFloat(style.paddingRight);

        return Math.max(1, Math.floor((width + gap) / (minWidth + gap)));
    }

    /**
     * The first of several neighboring columns where a card can start highest.
     * If two places are equally high, the left one wins.
     */
    function findHighestStart(columnBottoms, span) {
        let bestColumn = 0;
        let bestStartRow = Infinity;

        for (let column = 0; column + span <= columnBottoms.length; column++) {
            const startRow = Math.max(...columnBottoms.slice(column, column + span));

            if (startRow < bestStartRow) {
                bestColumn = column;
                bestStartRow = startRow;
            }
        }

        return bestColumn;
    }

    function placeCards(grid, columns) {
        const columnBottoms = new Array(columns).fill(0);
        const cards = slots(grid);

        // All heights are read first and the places written afterwards, so the browser
        // only has to lay out the page once and not after every single card.
        const heights = cards.map(card => card.getBoundingClientRect().height);

        cards.forEach((card, index) => {
            const span = card.classList.contains("wide") ? Math.min(2, columns) : 1;
            const rows = Math.ceil((heights[index] + gapPixel) / rowHeightPixel);
            const column = findHighestStart(columnBottoms, span);
            const startRow = Math.max(...columnBottoms.slice(column, column + span));

            card.style.gridColumn = `${column + 1} / span ${span}`;
            card.style.gridRow = `${startRow + 1} / span ${rows}`;

            for (let covered = column; covered < column + span; covered++) {
                columnBottoms[covered] = startRow + rows;
            }
        });
    }

    let placedColumns = 0;

    /**
     * Switches masonry on for several columns and off for one, and places all cards again.
     */
    function updateLayout() {
        const grid = container();

        if (grid === null) {
            return;
        }

        const columns = columnCount(grid);
        const useMasonry = columns > 1;

        // With another number of columns, the old places do not fit anymore: a card could stand in a column
        // that does not exist, and a wide card would be measured with the wrong width. So they are removed
        // first. Meanwhile, the grid keeps its height. Otherwise the page would be short for a moment,
        // and the browser would scroll up to stay inside it.
        if (columns !== placedColumns) {
            grid.style.minHeight = `${grid.offsetHeight}px`;

            for (const card of slots(grid)) {
                card.style.gridColumn = "";
                card.style.gridRow = "";
            }

            grid.classList.toggle("masonry", useMasonry);
        }

        // With the same number of columns, the places stay as they are while the cards are measured,
        // so the page keeps its height and does not jump.
        if (useMasonry) {
            placeCards(grid, columns);
        }

        grid.style.minHeight = "";
        placedColumns = columns;
    }

    // Places the cards at most once per frame, also when several cards change at the same time.
    let isUpdateScheduled = false;

    function scheduleUpdate() {
        if (isUpdateScheduled) {
            return;
        }

        isUpdateScheduled = true;
        requestAnimationFrame(() => {
            isUpdateScheduled = false;
            updateLayout();
        });
    }

    // A card that changes its height can change the places of all cards after it, so all are placed again.
    // The border box is watched, so a change of the padding or the border counts too.
    const resizeObserver = new ResizeObserver(scheduleUpdate);

    // Blazor renders the cards after the page has loaded, so new cards are picked up as they appear.
    function watchNewCards() {
        const grid = container();

        if (grid === null) {
            return;
        }

        const newCards = grid.querySelectorAll(":scope > .card-slot:not([data-masonry])");

        for (const card of newCards) {
            card.dataset.masonry = "";
            resizeObserver.observe(card, { box: "border-box" });
        }

        if (newCards.length > 0) {
            updateLayout();
        }
    }

    // When a card is pinned, Blazor moves it to the top of the grid. The places are set by this script,
    // so they are calculated again whenever the cards of the grid change their order.
    new MutationObserver(mutations => {
        watchNewCards();

        if (mutations.some(mutation => mutation.target === container())) {
            scheduleUpdate();
        }
    }).observe(document.body, { childList: true, subtree: true });

    // The number of columns changes with the window width. As a safety net, all cards are also
    // placed again after loading and after the fonts, in case a height change was missed.
    window.addEventListener("resize", scheduleUpdate);
    window.addEventListener("load", updateLayout);
    document.fonts?.ready.then(updateLayout);
})();
