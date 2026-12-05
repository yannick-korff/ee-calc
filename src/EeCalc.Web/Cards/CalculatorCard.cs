using Microsoft.AspNetCore.Components;

namespace EeCalc.Web.Cards;

/// <summary>
/// The common frame of a calculator card: calculate on start and after every input,
/// keep an error or a warning, and load and save the inputs of a shared link.
/// </summary>
/// <remarks>
/// A card only writes <see cref="Compute"/>, which reads the inputs and fills the results,
/// and leaves early with <see cref="errorMessage"/> set if an input is not valid.
/// Extreme inputs, for example 1e300 kV, can still overflow in a formula. The formulas then throw an
/// <see cref="ArgumentOutOfRangeException"/>, and the card shows the range message instead of crashing.
/// A result row throws the same for a result that is NaN or infinite by an overflow (see ResultRow).
/// A warning is for an optional input or a doubtful result: it is shown above the results, which stay visible.
/// After an error, the card shows the results of the last valid inputs, greyed out (see <see cref="AreResultsStale"/>).
/// Typing a number passes through invalid states, for example "1e" before "1e3". Without the old results,
/// the card would jump in height at every such keystroke, and the user would lose the values to compare with.
/// </remarks>
public abstract class CalculatorCard : ComponentBase, IShareableCard
{
    protected string? errorMessage;
    protected string? warningMessage;

    /// <summary>
    /// The inputs of the last calculation without an error. Null until the first one succeeds.
    /// </summary>
    private ShareValues? lastValidInputs;

    /// <summary>
    /// True if the results belong to the last valid inputs and not to the inputs on the screen.
    /// </summary>
    protected bool AreResultsStale { get; private set; }

    /// <summary>
    /// Whether the card shows its results: always without an error, and greyed out after one.
    /// </summary>
    protected bool ShowResults => errorMessage is null || AreResultsStale;

    /// <summary>
    /// The class of the element around the results. app.css greys out the stale ones and labels them.
    /// </summary>
    protected string ResultsClass => AreResultsStale ? "results stale" : "results";

    protected override void OnInitialized()
    {
        Calculate();
    }

    /// <summary>
    /// Called by every input of the card after a change.
    /// </summary>
    protected void Calculate()
    {
        AreResultsStale = false;
        Run();

        if (errorMessage is null)
        {
            lastValidInputs = SaveInputs();
        }
        else if (lastValidInputs is not null)
        {
            ShowLastValidResults(lastValidInputs);
        }

        ComputeSections();
    }

    /// <summary>
    /// Computes the results of the last valid inputs and then puts the current inputs back,
    /// so the fields keep what the user typed and the error stays on the screen.
    /// </summary>
    private void ShowLastValidResults(ShareValues lastValid)
    {
        string? error = errorMessage;
        ShareValues current = SaveInputs();

        Load(lastValid);
        Run();
        bool isValid = errorMessage is null;
        Load(current);

        errorMessage = error;
        warningMessage = null;
        AreResultsStale = isValid;

        if (!isValid)
        {
            ClearResults();
        }
    }

    /// <summary>
    /// A part of the card with its own inputs and its own message, for example the winding temperature
    /// of the conductor card. It always uses the inputs on the screen, also while the main part shows stale results.
    /// </summary>
    protected virtual void ComputeSections()
    {
    }

    private void Run()
    {
        errorMessage = null;
        warningMessage = null;
        ClearResults();

        try
        {
            Compute();
        }
        catch (ArgumentOutOfRangeException)
        {
            errorMessage = InputReader.RangeMessage;
        }
        catch (ArgumentException exception)
        {
            // The cards check these cases with their own words before they call the formulas. This is the safety net
            // for a combination of extreme inputs that the check misses: the formula's own message, never a broken card.
            errorMessage = exception.ParamName is null
                ? exception.Message
                : exception.Message.Replace($" (Parameter '{exception.ParamName}')", "");
        }
        catch (InvalidOperationException exception)
        {
            errorMessage = exception.Message;
        }

        if (errorMessage is not null)
        {
            ClearResults();
        }
    }

    /// <summary>
    /// Empties all result lists and charts, so no result of other inputs is left in them.
    /// </summary>
    protected abstract void ClearResults();

    protected abstract void Compute();

    public abstract ShareValues SaveInputs();

    public void LoadInputs(ShareValues values)
    {
        Load(values);
        Calculate();
        StateHasChanged();
    }

    /// <summary>
    /// Sets the inputs from a link. A missing or invalid value keeps the current input.
    /// </summary>
    protected abstract void Load(ShareValues values);

    /// <summary>
    /// Adds a warning to the ones already there, so two warnings of one card are both shown.
    /// </summary>
    protected void AddWarning(string warning)
    {
        warningMessage = warningMessage is null ? warning : $"{warningMessage} {warning}";
    }

    /// <summary>
    /// Prepares a chart. For extreme inputs its axes may not be possible, and then only the chart is left out,
    /// while the results stay. Returns false in that case, so the card can clear the chart.
    /// </summary>
    protected static bool TryDraw(Action draw)
    {
        try
        {
            draw();
            return true;
        }
        catch (ArgumentOutOfRangeException)
        {
            return false;
        }
    }

    /// <summary>
    /// The value of an option in a select between two choices. Blazor leaves out an attribute whose value is false,
    /// so value="@false" would give the option no value and it could not be chosen again. The select therefore binds
    /// to a text property that turns "true" and "false" into the bool.
    /// </summary>
    protected static string ToChoice(bool value) => value ? "true" : "false";

    /// <summary>
    /// Whether a result can be shown. A formula can give NaN or ∞ without throwing,
    /// for example 1e200 · 1e200, and such a value is reported as out of range.
    /// </summary>
    protected bool CheckFinite(params double[] values)
    {
        if (values.All(double.IsFinite))
        {
            return true;
        }

        errorMessage = InputReader.RangeMessage;
        return false;
    }
}
