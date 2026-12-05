namespace EeCalc.Core;

public enum RectifierCircuit
{
    /// <summary>
    /// One diode, which conducts on the positive half waves only.
    /// </summary>
    HalfWave,

    /// <summary>
    /// Four diodes in a bridge, two of them in the path at any time.
    /// </summary>
    Bridge,

    /// <summary>
    /// Two diodes on a transformer with a center tap. The voltage is the one of each half winding.
    /// </summary>
    CenterTap,
}

/// <summary>
/// A mains rectifier with a smoothing capacitor and a constant load current.
/// </summary>
/// <remarks>
/// The capacitor charges to the peak Û = √2·U − n·U_F and then supplies the load alone until the next peak. Taken
/// over the whole period 1/f_r, this gives the usual estimate ΔU = I / (f_r·C) of the peak-to-peak ripple
/// (Tietze/Schenk, Halbleiter-Schaltungstechnik, mains rectifiers). The estimate is a little too high and so on the
/// safe side. The resistance of the transformer and the diodes is neglected.
/// </remarks>
public sealed class Rectifier
{
    public Rectifier(RectifierCircuit circuit, double rmsVolt, double frequencyHz, double diodeVolt, double loadAmpere)
    {
        Guard.Positive(rmsVolt);
        Guard.Positive(frequencyHz);
        Guard.NotNegative(diodeVolt);
        Guard.NotNegative(loadAmpere);

        Circuit = circuit;
        RmsVolt = rmsVolt;
        FrequencyHz = frequencyHz;
        DiodeVolt = diodeVolt;
        LoadAmpere = loadAmpere;

        if (!(PeakVolt > 0))
        {
            throw new ArgumentException("The diode voltage takes all of the peak voltage, so the output stays at zero.");
        }
    }

    public RectifierCircuit Circuit { get; }

    public double RmsVolt { get; }

    public double FrequencyHz { get; }

    public double DiodeVolt { get; }

    public double LoadAmpere { get; }

    public int DiodesInPath => Circuit == RectifierCircuit.Bridge ? 2 : 1;

    /// <summary>
    /// The frequency of the ripple: f for a half-wave rectifier, 2f for the two others.
    /// </summary>
    public double RippleHz => Circuit == RectifierCircuit.HalfWave ? FrequencyHz : 2 * FrequencyHz;

    public double PeakVolt => Math.Sqrt(2) * RmsVolt - DiodesInPath * DiodeVolt;

    /// <summary>
    /// The highest reverse voltage across a diode: √2·U in a bridge, 2·√2·U in the two others, where the blocking diode
    /// sees the charged capacitor plus the opposite peak of the winding.
    /// </summary>
    public double ReverseVolt => Circuit == RectifierCircuit.Bridge ? Math.Sqrt(2) * RmsVolt : 2 * Math.Sqrt(2) * RmsVolt;

    /// <summary>
    /// The mean current of one diode: the full load current in a half-wave rectifier, half of it in the two others.
    /// </summary>
    public double DiodeMeanAmpere => Circuit == RectifierCircuit.HalfWave ? LoadAmpere : LoadAmpere / 2;

    /// <summary>
    /// ΔU = I / (f_r·C), peak to peak.
    /// </summary>
    public double RippleVolt(double capacitanceFarad)
    {
        Guard.Positive(capacitanceFarad);
        return LoadAmpere / (RippleHz * capacitanceFarad);
    }

    /// <summary>
    /// The mean output voltage with a sawtooth ripple: Û − ΔU/2.
    /// </summary>
    public double MeanVolt(double capacitanceFarad) => PeakVolt - RippleVolt(capacitanceFarad) / 2;

    /// <summary>
    /// C = I / (f_r·ΔU) for the wanted peak-to-peak ripple.
    /// </summary>
    public double CapacitanceFor(double rippleVolt)
    {
        Guard.Positive(rippleVolt);
        return LoadAmpere / (RippleHz * rippleVolt);
    }

    /// <summary>
    /// The RMS value of a sawtooth ripple, ΔU / (2·√3), for example for the input of a following regulator.
    /// </summary>
    public static double RippleRmsVolt(double rippleVolt) => rippleVolt / (2 * Math.Sqrt(3));
}
