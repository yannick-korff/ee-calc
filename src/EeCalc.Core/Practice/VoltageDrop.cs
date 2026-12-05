namespace EeCalc.Core;

/// <summary>
/// The kind of circuit a cable feeds.
/// </summary>
public enum SupplySystem
{
    /// <summary>
    /// Two conductors. The current flows out and back.
    /// </summary>
    DirectCurrent,

    /// <summary>
    /// Line and neutral. The current flows out and back.
    /// </summary>
    SinglePhase,

    /// <summary>
    /// Three lines with a balanced load, so no current flows back in the neutral. The voltage is line to line.
    /// </summary>
    ThreePhase,
}

/// <summary>
/// The voltage drop of a cable from its length, cross-section and load.
/// </summary>
/// <remarks>
/// The formula is the one of IEC 60364-5-52, Annex G (also HD 60364-5-52, DIN VDE 0100-520):
/// u = b·(ρ·L/S·cos φ + λ·L·sin φ)·I, with b = 2 for a single-phase or DC circuit and b = 1 for a three-phase circuit,
/// where u is then the drop between a line and the neutral. Here the three-phase drop is given between the lines,
/// √3 times as large, so that both give the same percentage of the nominal voltage. λ is the reactance per length,
/// about 0.08 mΩ/m for multi-core cables. The formula neglects the small angle between the voltages at both ends,
/// which is common practice and errs on the safe side.
/// </remarks>
public sealed class VoltageDrop
{
    /// <summary>
    /// The standard cross-sections of IEC 60228 in mm².
    /// </summary>
    public static IReadOnlyList<double> StandardCrossSections { get; } =
    [
        0.5, 0.75, 1, 1.5, 2.5, 4, 6, 10, 16, 25, 35, 50, 70, 95, 120, 150, 185, 240, 300, 400, 500, 630,
    ];

    /// <summary>
    /// ρ₁ of IEC 60364-5-52, Annex G: 1.25 times the resistivity at 20 °C, given there as 0.0225 Ω·mm²/m for copper and
    /// 0.036 Ω·mm²/m for aluminium. With the ρ₂₀ and α₂₀ of this app they match about 98 °C and 88 °C.
    /// </summary>
    public static double AnnexGResistivity(ConductorMaterial material)
    {
        if (material == ConductorMaterial.Copper)
        {
            return 0.0225;
        }

        if (material == ConductorMaterial.Aluminium)
        {
            return 0.036;
        }

        throw new ArgumentException("Annex G gives a resistivity only for copper and aluminium.", nameof(material));
    }

    public VoltageDrop(
        SupplySystem system,
        double nominalVolt,
        double currentAmpere,
        double powerFactor,
        double lengthMeter,
        double crossSectionSquareMillimeter,
        double resistivityOhmSquareMillimeterPerMeter,
        double reactanceOhmPerMeter)
    {
        Guard.Positive(nominalVolt);
        Guard.NotNegative(currentAmpere);
        Guard.Positive(lengthMeter);
        Guard.Positive(crossSectionSquareMillimeter);
        Guard.Positive(resistivityOhmSquareMillimeterPerMeter);
        Guard.NotNegative(reactanceOhmPerMeter);

        // DC ignores cos φ, so any value is accepted there.
        if (system != SupplySystem.DirectCurrent)
        {
            CheckPowerFactor(powerFactor);
        }

        System = system;
        NominalVolt = nominalVolt;
        CurrentAmpere = currentAmpere;

        // A DC circuit has neither a phase angle nor an inductive drop.
        PowerFactor = system == SupplySystem.DirectCurrent ? 1 : powerFactor;
        LengthMeter = lengthMeter;
        CrossSectionSquareMillimeter = crossSectionSquareMillimeter;
        ResistivityOhmSquareMillimeterPerMeter = resistivityOhmSquareMillimeterPerMeter;
        ReactanceOhmPerMeter = system == SupplySystem.DirectCurrent ? 0 : reactanceOhmPerMeter;
    }

    public SupplySystem System { get; }

    public double NominalVolt { get; }

    public double CurrentAmpere { get; }

    public double PowerFactor { get; }

    public double LengthMeter { get; }

    public double CrossSectionSquareMillimeter { get; }

    public double ResistivityOhmSquareMillimeterPerMeter { get; }

    public double ReactanceOhmPerMeter { get; }

    /// <summary>
    /// The resistance of one conductor over the length of the cable.
    /// </summary>
    public double ConductorOhm => ResistivityOhmSquareMillimeterPerMeter * LengthMeter / CrossSectionSquareMillimeter;

    public double DropVolt => DropFactor(System) * CurrentAmpere * LengthMeter * PerMeterTerm(CrossSectionSquareMillimeter);

    public double DropPercent => DropVolt / NominalVolt * 100;

    public double LoadVolt => NominalVolt - DropVolt;

    /// <summary>
    /// The power lost in all current-carrying conductors: two for DC and single-phase, three for three-phase.
    /// </summary>
    public double LossWatt => ConductorCount(System) * CurrentAmpere * CurrentAmpere * ConductorOhm;

    /// <summary>
    /// The smallest standard cross-section whose drop stays within the limit, or null if even 630 mm² is not enough.
    /// </summary>
    public double? SmallestCrossSectionFor(double limitPercent)
    {
        Guard.Positive(limitPercent);

        foreach (double crossSection in StandardCrossSections)
        {
            double dropPercent = DropFactor(System) * CurrentAmpere * LengthMeter * PerMeterTerm(crossSection) / NominalVolt * 100;

            if (dropPercent <= limitPercent)
            {
                return crossSection;
            }
        }

        return null;
    }

    /// <summary>
    /// The longest cable with this cross-section that stays within the limit.
    /// </summary>
    public double LongestLengthMeterFor(double limitPercent)
    {
        Guard.Positive(limitPercent);

        double dropPerMeter = DropFactor(System) * CurrentAmpere * PerMeterTerm(CrossSectionSquareMillimeter);
        return dropPerMeter > 0 ? limitPercent / 100 * NominalVolt / dropPerMeter : double.PositiveInfinity;
    }

    /// <summary>
    /// The current of a load with the power P: P/U for DC, P/(U·cos φ) for single-phase, P/(√3·U·cos φ) for three-phase.
    /// </summary>
    public static double CurrentForPower(SupplySystem system, double powerWatt, double nominalVolt, double powerFactor)
    {
        Guard.NotNegative(powerWatt);
        Guard.Positive(nominalVolt);

        if (system != SupplySystem.DirectCurrent)
        {
            CheckPowerFactor(powerFactor);
        }

        return system switch
        {
            SupplySystem.DirectCurrent => powerWatt / nominalVolt,
            SupplySystem.SinglePhase => powerWatt / (nominalVolt * powerFactor),
            _ => powerWatt / (Math.Sqrt(3) * nominalVolt * powerFactor),
        };
    }

    /// <summary>
    /// R'·cos φ + X'·sin φ in Ω/m for a cross-section.
    /// </summary>
    private double PerMeterTerm(double crossSection)
    {
        double sine = Math.Sqrt(1 - PowerFactor * PowerFactor);
        return ResistivityOhmSquareMillimeterPerMeter / crossSection * PowerFactor + ReactanceOhmPerMeter * sine;
    }

    /// <summary>
    /// 2 for the way out and back, √3 for the drop between two lines of a balanced three-phase circuit.
    /// </summary>
    private static double DropFactor(SupplySystem system) => system == SupplySystem.ThreePhase ? Math.Sqrt(3) : 2;

    private static int ConductorCount(SupplySystem system) => system == SupplySystem.ThreePhase ? 3 : 2;

    private static void CheckPowerFactor(double powerFactor)
    {
        if (!(powerFactor > 0 && powerFactor <= 1))
        {
            throw new ArgumentOutOfRangeException(nameof(powerFactor), powerFactor, "cos φ must be greater than 0 and at most 1.");
        }
    }
}
