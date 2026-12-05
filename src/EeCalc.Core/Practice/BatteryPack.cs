namespace EeCalc.Core;

/// <summary>
/// The common cell chemistries with their nominal cell voltage.
/// </summary>
public enum CellChemistry
{
    /// <summary>
    /// Lithium-ion with a cobalt, nickel or manganese cathode, 3.6 V.
    /// </summary>
    LithiumIon,

    /// <summary>
    /// Lithium iron phosphate, LiFePO₄, 3.2 V.
    /// </summary>
    LithiumIronPhosphate,

    /// <summary>
    /// Lead-acid, 2 V per cell.
    /// </summary>
    LeadAcid,

    /// <summary>
    /// Nickel-metal hydride, 1.2 V.
    /// </summary>
    NickelMetalHydride,
}

/// <summary>
/// A battery of equal cells, s in series and p in parallel.
/// </summary>
/// <remarks>
/// The pack has s·U_cell and p·C_cell, and the energy W = U·C. Only the usable depth of discharge is used. The
/// capacity is taken as constant, so the Peukert effect, the voltage curve over the discharge and the temperature are
/// neglected. So the real runtime is shorter at high currents. Lead-acid is rated at C/20 and gives only about
/// 50–60 % of its capacity at 1 C. Li-ion keeps most of its capacity up to about 1 C.
/// </remarks>
public sealed class BatteryPack
{
    public BatteryPack(double cellVolt, double cellAmpereHour, int seriesCount, int parallelCount)
    {
        Guard.Positive(cellVolt);
        Guard.Positive(cellAmpereHour);

        if (seriesCount < 1)
        {
            throw new ArgumentOutOfRangeException(nameof(seriesCount), seriesCount, "The number of cells in series must be at least 1.");
        }

        if (parallelCount < 1)
        {
            throw new ArgumentOutOfRangeException(nameof(parallelCount), parallelCount, "The number of cells in parallel must be at least 1.");
        }

        CellVolt = cellVolt;
        CellAmpereHour = cellAmpereHour;
        SeriesCount = seriesCount;
        ParallelCount = parallelCount;
    }

    public double CellVolt { get; }

    public double CellAmpereHour { get; }

    public int SeriesCount { get; }

    public int ParallelCount { get; }

    public int CellCount => SeriesCount * ParallelCount;

    public double Volt => SeriesCount * CellVolt;

    public double AmpereHour => ParallelCount * CellAmpereHour;

    public double WattHour => Volt * AmpereHour;

    /// <summary>
    /// The runtime in hours at a constant current: C·DoD / I.
    /// </summary>
    public double RuntimeHourAtCurrent(double ampere, double depthOfDischarge)
    {
        Guard.Positive(ampere);
        CheckDepth(depthOfDischarge);

        return AmpereHour * depthOfDischarge / ampere;
    }

    /// <summary>
    /// The runtime in hours at a constant load power behind a converter with the efficiency η: W·DoD·η / P.
    /// </summary>
    public double RuntimeHourAtPower(double watt, double depthOfDischarge, double efficiency)
    {
        Guard.Positive(watt);
        CheckDepth(depthOfDischarge);
        CheckFraction(efficiency, nameof(efficiency));

        return WattHour * depthOfDischarge * efficiency / watt;
    }

    /// <summary>
    /// The C-rate, the current in multiples of the capacity: 1 C empties the pack in one hour.
    /// </summary>
    public double CRate(double ampere)
    {
        Guard.NotNegative(ampere);
        return ampere / AmpereHour;
    }

    /// <summary>
    /// The nominal voltage of one cell: 3.6 V Li-ion, 3.2 V LiFePO₄, 2 V lead-acid and 1.2 V NiMH.
    /// </summary>
    public static double NominalCellVolt(CellChemistry chemistry) => chemistry switch
    {
        CellChemistry.LithiumIon => 3.6,
        CellChemistry.LithiumIronPhosphate => 3.2,
        CellChemistry.LeadAcid => 2,
        CellChemistry.NickelMetalHydride => 1.2,
        _ => throw new ArgumentOutOfRangeException(nameof(chemistry), chemistry, "The chemistry is unknown."),
    };

    /// <summary>
    /// The time to recharge the used capacity at a constant current. The constant-voltage phase at the end of a
    /// lithium or lead-acid charge adds to it.
    /// </summary>
    public double ChargeHour(double chargeAmpere, double depthOfDischarge)
    {
        Guard.Positive(chargeAmpere);
        CheckDepth(depthOfDischarge);

        return AmpereHour * depthOfDischarge / chargeAmpere;
    }

    private static void CheckDepth(double depthOfDischarge) => CheckFraction(depthOfDischarge, nameof(depthOfDischarge));

    private static void CheckFraction(double value, string name)
    {
        if (!(value > 0 && value <= 1))
        {
            throw new ArgumentOutOfRangeException(name, value, "The value must lie above 0 and at most 1.");
        }
    }
}
