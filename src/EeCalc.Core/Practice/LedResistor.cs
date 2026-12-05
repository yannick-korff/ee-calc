namespace EeCalc.Core;

/// <summary>
/// The series resistor of one or more LEDs in series on a voltage supply.
/// </summary>
/// <remarks>
/// The resistor takes the rest of the supply voltage at the wanted current: R = (U_s − n·U_F) / I_F.
/// The forward voltage is taken as constant, so the current through a standard resistor is
/// I = (U_s − n·U_F) / R. In reality U_F rises a little with the current, so the real current is a bit lower.
/// </remarks>
public sealed class LedResistor
{
    public LedResistor(double supplyVolt, double forwardVolt, double forwardAmpere, int ledCount)
    {
        Guard.Positive(supplyVolt);
        Guard.Positive(forwardVolt);
        Guard.Positive(forwardAmpere);

        if (ledCount < 1)
        {
            throw new ArgumentOutOfRangeException(nameof(ledCount), ledCount, "At least one LED is needed.");
        }

        SupplyVolt = supplyVolt;
        ForwardVolt = forwardVolt;
        ForwardAmpere = forwardAmpere;
        LedCount = ledCount;

        if (ResistorVolt <= 0)
        {
            throw new ArgumentException("The supply voltage must be higher than the forward voltage of all LEDs together.");
        }
    }

    public double SupplyVolt { get; }

    public double ForwardVolt { get; }

    public double ForwardAmpere { get; }

    public int LedCount { get; }

    public double ResistorVolt => SupplyVolt - LedCount * ForwardVolt;

    public double ExactOhm => ResistorVolt / ForwardAmpere;

    public double CurrentWith(double resistanceOhm)
    {
        Guard.Positive(resistanceOhm);
        return ResistorVolt / resistanceOhm;
    }

    public double ResistorPowerWatt(double resistanceOhm) => Math.Pow(CurrentWith(resistanceOhm), 2) * resistanceOhm;

    public double LedPowerWatt(double resistanceOhm) => LedCount * ForwardVolt * CurrentWith(resistanceOhm);

    /// <summary>
    /// The share of the supply power that reaches the LEDs: n·U_F / U_s. It does not depend on the resistor.
    /// </summary>
    public double Efficiency => LedCount * ForwardVolt / SupplyVolt;
}
