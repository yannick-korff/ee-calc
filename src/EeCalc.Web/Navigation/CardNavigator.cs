using System.Text.Json;
using Microsoft.AspNetCore.Components;
using Microsoft.JSInterop;

namespace EeCalc.Web.Navigation;

/// <summary>
/// The navigation between the cards: which card is selected, which cards are pinned,
/// jumping to a card and copying links. The page, the path in the bar and the keyboard
/// shortcuts all use this one object, so they always agree.
/// </summary>
/// <remarks>
/// The browser parts are direct calls into the browser: localStorage for the pins, the clipboard
/// and the address without a new history entry. js/navigation.js does the scrolling and finds the card
/// at the top of the view, and through NavigationShell it reports the pressed keys.
/// </remarks>
public sealed class CardNavigator(IJSRuntime js, NavigationManager navigation)
{
    private const string PinsStorageKey = "ee-calc.pinned";

    /// <summary>
    /// The title of the page without a selected card. index.html has the same text in its title element,
    /// so the tab and a search engine show it before the app has loaded. A test keeps both equal.
    /// </summary>
    public const string HomeTitle = "EE Calc – Electrical engineering calculators in the browser";

    /// <summary>
    /// The title of the tab for a card, for example "Resonant circuit – EE Calc". The card comes first,
    /// because a browser cuts long tab titles off at the right, and several tabs of EE Calc stay apart.
    /// </summary>
    public static string TitleFor(CardEntry? card) => card is null ? HomeTitle : $"{card.Title} – EE Calc";

    private readonly HashSet<string> pinnedIds = [];

    // The part after the # that was set last, so the same address is not set again on every click.
    private string? currentHash;

    // The title that was set last, for the same reason. index.html starts with the title of the home page.
    private string currentTitle = HomeTitle;

    /// <summary>
    /// Raised when another card is selected, so its border lights up and the path in the bar follows.
    /// </summary>
    public event Action? SelectedCardChanged;

    /// <summary>
    /// The card that was chosen last: by a link, a jump, the search or a click into it.
    /// It keeps a green border, the path in the bar shows it, and "j" and "l" go on from it.
    /// Scrolling does not change it.
    /// </summary>
    public CardEntry? SelectedCard { get; private set; }

    /// <summary>
    /// Pinned cards first, then all others, both in the order of the catalog. This is the order of the page.
    /// </summary>
    public IEnumerable<CardEntry> OrderedEntries =>
        CardCatalog.All.Where(entry => IsPinned(entry.Id))
            .Concat(CardCatalog.All.Where(entry => !IsPinned(entry.Id)));

    public bool IsPinned(string cardId) => pinnedIds.Contains(cardId);

    // ---------- Selecting ----------

    /// <summary>
    /// Selects a card without scrolling, after a click into it or on one of its buttons.
    /// </summary>
    public async Task SelectAsync(string cardId)
    {
        await SelectCardAsync(cardId);
    }

    /// <summary>
    /// Every way to choose a card ends here: a click, a jump with a key, the search, the path or a link.
    /// The card turns green, and the address and the title of the tab name it, for example …/#resonance.
    /// </summary>
    private async Task<bool> SelectCardAsync(string cardId)
    {
        CardEntry? card = CardCatalog.All.FirstOrDefault(entry => entry.Id == cardId);

        if (card is null)
        {
            return false;
        }

        if (card != SelectedCard)
        {
            SelectedCard = card;
            SelectedCardChanged?.Invoke();
        }

        await SetAddressAsync(CardLink.Hash(cardId));
        await SetTitleAsync(TitleFor(SelectedCard));
        return true;
    }

    // ---------- Jumping ----------

    /// <summary>
    /// Counts the jumps, so a delayed jump can see whether the user jumped somewhere else in the meantime.
    /// </summary>
    public int JumpCount { get; private set; }

    /// <summary>
    /// Selects a card and scrolls to it.
    /// </summary>
    public async Task JumpToAsync(string cardId)
    {
        if (!await SelectCardAsync(cardId))
        {
            return;
        }

        JumpCount++;
        await js.InvokeVoidAsync("eeNavigation.scrollToCard", cardId);
    }

    /// <summary>
    /// Jumps to the first card of a group. A pinned card of that group is skipped,
    /// because it sits at the top of the page and not in its group.
    /// </summary>
    public async Task JumpToGroupAsync(string group)
    {
        List<CardEntry> inGroup = OrderedEntries.Where(entry => entry.Group == group).ToList();
        CardEntry? target = inGroup.FirstOrDefault(entry => !IsPinned(entry.Id)) ?? inGroup.FirstOrDefault();

        if (target is not null)
        {
            await JumpToAsync(target.Id);
        }
    }

    /// <summary>
    /// Jumps to the next card (step 1) or the previous card (step -1) in the order of the page,
    /// starting from the selected card, or from the card at the top of the view if none is selected yet.
    /// At the very top of the page, the next card is the first one, and there is no previous one.
    /// </summary>
    public async Task JumpByAsync(int step)
    {
        CardEntry? startCard = SelectedCard ?? await FindCardInViewAsync();

        if (startCard is null && step < 0)
        {
            return;
        }

        List<CardEntry> entries = OrderedEntries.ToList();
        int index = startCard is null ? -1 : entries.IndexOf(startCard);
        int nextIndex = Math.Clamp(index + step, 0, entries.Count - 1);

        await JumpToAsync(entries[nextIndex].Id);
    }

    private async Task<CardEntry?> FindCardInViewAsync()
    {
        string? cardId = await js.InvokeAsync<string?>("eeNavigation.cardInView");
        return CardCatalog.All.FirstOrDefault(entry => entry.Id == cardId);
    }

    // ---------- Address and links ----------

    /// <summary>
    /// Copies a link like …/#voltage-drop or …/#voltage-drop?system=ThreePhase to the clipboard.
    /// This does not change the address, which always names the selected card.
    /// </summary>
    public async Task<bool> CopyLinkAsync(string hash)
    {
        try
        {
            await js.InvokeVoidAsync("navigator.clipboard.writeText", navigation.BaseUri + "#" + hash);
            return true;
        }
        catch (JSException)
        {
            // The clipboard is not available, for example on pages without HTTPS.
            return false;
        }
    }

    /// <summary>
    /// Puts a card into the address without a new entry in the browser history.
    /// </summary>
    /// <remarks>
    /// Browsers limit how often the address may change. Safari allows about 100 changes in 30 seconds.
    /// Above that, the address stays as it is, and everything else still works.
    /// </remarks>
    private async Task SetAddressAsync(string hash)
    {
        if (hash == currentHash)
        {
            return;
        }

        try
        {
            await js.InvokeVoidAsync("history.replaceState", null, "", "#" + hash);
            currentHash = hash;
        }
        catch (JSException)
        {
            // The address is only a convenience, so a refused change is not an error.
        }
    }

    /// <summary>
    /// The address and the title change together, so a bookmark or a tab always names the card
    /// that the address points to.
    /// </summary>
    private async Task SetTitleAsync(string title)
    {
        if (title == currentTitle)
        {
            return;
        }

        try
        {
            await js.InvokeVoidAsync("eeNavigation.setTitle", title);
            currentTitle = title;
        }
        catch (JSException)
        {
            // Like the address, the title is a convenience. A failed change leaves the old title.
        }
    }

    // ---------- Pins ----------

    /// <summary>
    /// The pinned cards are saved in the browser only. If storage is blocked, for example in a
    /// private window, pinning still works until the page is closed.
    /// </summary>
    public async Task LoadPinsAsync()
    {
        string? saved;

        try
        {
            saved = await js.InvokeAsync<string?>("localStorage.getItem", PinsStorageKey);
        }
        catch (JSException)
        {
            return;
        }

        string[] savedIds = ParseSavedIds(saved);
        pinnedIds.Clear();
        pinnedIds.UnionWith(savedIds.Where(id => CardCatalog.All.Any(entry => entry.Id == id)));
    }

    public async Task TogglePinAsync(string cardId)
    {
        if (!pinnedIds.Remove(cardId))
        {
            pinnedIds.Add(cardId);
        }

        try
        {
            await js.InvokeVoidAsync("localStorage.setItem", PinsStorageKey, JsonSerializer.Serialize(pinnedIds.ToArray()));
        }
        catch (JSException)
        {
            // Storage is blocked, so the pins are only kept until the page is closed.
        }
    }

    /// <summary>
    /// The pins are saved as a JSON array of card IDs. Anything else, for example an edited entry, counts as no pins.
    /// </summary>
    private static string[] ParseSavedIds(string? saved)
    {
        if (string.IsNullOrEmpty(saved))
        {
            return [];
        }

        try
        {
            return JsonSerializer.Deserialize<string[]>(saved) ?? [];
        }
        catch (JsonException)
        {
            return [];
        }
    }
}
