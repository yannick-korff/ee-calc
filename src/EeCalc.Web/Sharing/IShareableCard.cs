namespace EeCalc.Web.Sharing;

/// <summary>
/// A card whose inputs can be shared as a link. The page calls these methods for the "share" button
/// and when a shared link is opened. A card without this interface has no "share" button.
/// </summary>
public interface IShareableCard
{
    /// <summary>
    /// All inputs of the card, each with a short name.
    /// </summary>
    ShareValues SaveInputs();

    /// <summary>
    /// Sets the inputs from a shared link and calculates the results again.
    /// </summary>
    void LoadInputs(ShareValues values);
}
