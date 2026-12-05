namespace EeCalc.Core;

/// <summary>
/// A magnetic circuit of a core with an air gap and a winding with N turns, calculated like a DC circuit:
/// the magnetomotive force Θ = N·I drives the flux Φ through the reluctances of the core and the gap in series.
/// </summary>
/// <remarks>
/// R_m,core = l_Fe / (µ₀·µr·A) and R_m,gap = δ / (µ₀·A), so Φ = N·I / (R_m,core + R_m,gap) and B = Φ / A.
/// The core is linear with a constant µr, so saturation is not included: µr of electrical steel falls above about 1.5 T,
/// and ferrite saturates at about 0.4 T at 100 °C. The flux crosses the gap with the area of the core,
/// so fringing, which makes the gap a little wider and its reluctance smaller, is neglected as well.
/// </remarks>
public sealed class MagneticCircuit
{
    private const double Mu0 = PhysicalConstants.VacuumPermeability;

    public MagneticCircuit(int turns, double crossSectionSquareMeter, double corePathMeter, double relativePermeability, double gapMeter)
    {
        MagneticField.GuardTurns(turns);
        Guard.Positive(crossSectionSquareMeter);
        Guard.NotNegative(corePathMeter);
        Guard.Positive(relativePermeability);
        Guard.NotNegative(gapMeter);

        Turns = turns;
        CrossSectionSquareMeter = crossSectionSquareMeter;
        CorePathMeter = corePathMeter;
        RelativePermeability = relativePermeability;
        GapMeter = gapMeter;

        Guard.Positive(TotalReluctance);
    }

    public int Turns { get; }

    public double CrossSectionSquareMeter { get; }

    public double CorePathMeter { get; }

    public double RelativePermeability { get; }

    public double GapMeter { get; }

    /// <summary>
    /// In 1/H, which is A/Wb.
    /// </summary>
    public double CoreReluctance => CorePathMeter / (Mu0 * RelativePermeability * CrossSectionSquareMeter);

    public double GapReluctance => GapMeter / (Mu0 * CrossSectionSquareMeter);

    public double TotalReluctance => CoreReluctance + GapReluctance;

    /// <summary>
    /// L = N² / R_m.
    /// </summary>
    public double InductanceHenry => Turns * (double)Turns / TotalReluctance;

    /// <summary>
    /// The permeability of a core without a gap that would give the same inductance: µ_e = µr / (1 + µr·δ / l_Fe).
    /// A small gap lowers it a lot, which makes the inductance depend less on the core material.
    /// Ferrite data sheets refer µ_e to the effective path length l_e, which includes the gap. That differs by δ / l_Fe.
    /// </summary>
    public double EffectivePermeability => CorePathMeter / (Mu0 * CrossSectionSquareMeter * TotalReluctance);

    public double FluxDensityTesla(double currentAmpere)
    {
        Guard.Finite(currentAmpere);
        return Turns * currentAmpere / TotalReluctance / CrossSectionSquareMeter;
    }

    /// <summary>
    /// The current that gives the flux density B: I = B·A·R_m / N.
    /// </summary>
    public double CurrentForFluxDensity(double fluxDensityTesla)
    {
        Guard.Finite(fluxDensityTesla);
        return fluxDensityTesla * CrossSectionSquareMeter * TotalReluctance / Turns;
    }

    public double CoreFieldAmperePerMeter(double fluxDensityTesla) => fluxDensityTesla / (Mu0 * RelativePermeability);

    public double GapFieldAmperePerMeter(double fluxDensityTesla) => fluxDensityTesla / Mu0;

    /// <summary>
    /// W = ½·L·I².
    /// </summary>
    public double EnergyJoule(double currentAmpere) => 0.5 * InductanceHenry * currentAmpere * currentAmpere;

    /// <summary>
    /// The share of the energy that is stored in the gap, R_m,gap / R_m. Even a small gap typically holds most of it.
    /// </summary>
    public double GapEnergyShare => GapReluctance / TotalReluctance;

    /// <summary>
    /// The force that pulls the two faces of one gap together: F = B²·A / (2µ₀). It follows from the energy
    /// density B²/(2µ₀) of the gap, which disappears when the gap closes.
    /// </summary>
    public double HoldingForceNewton(double fluxDensityTesla)
    {
        return fluxDensityTesla * fluxDensityTesla * CrossSectionSquareMeter / (2 * Mu0);
    }
}
