namespace EeCalc.Web.Charts;

/// <summary>
/// One bar of a spectrum: the order of the harmonic (0 for DC, 1 for the fundamental) and its height.
/// </summary>
public readonly record struct SpectrumBar(int Order, double Value);
