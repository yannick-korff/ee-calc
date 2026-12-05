namespace EeCalc.Web.Cards;

/// <summary>
/// The warning for an optional input that cannot be read, for example a check frequency that is not a number.
/// The main results stay, so it is a warning and not an error. All cards word it the same way: the reason
/// from InputReader, then what the card leaves out because of it.
/// </summary>
public static class OptionalInputWarning
{
    /// <summary>
    /// For example "The frequency is not a number. Without it, the card leaves out the values at f."
    /// </summary>
    /// <param name="readMessage">The message of InputReader, which says what is wrong and what is allowed.</param>
    /// <param name="leftOut">The results that need the input, for example "the values at f".</param>
    public static string For(string readMessage, string leftOut)
    {
        return $"{readMessage} Without it, the card leaves out {leftOut}.";
    }
}
