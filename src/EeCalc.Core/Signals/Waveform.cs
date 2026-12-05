namespace EeCalc.Core;

/// <summary>
/// Periodic waveforms with the peak value Û. "Symmetric" ones swing between −Û and +Û.
/// </summary>
public enum WaveformShape
{
    Sine,

    /// <summary>
    /// |sin|, the output of a bridge rectifier without smoothing.
    /// </summary>
    FullWaveRectified,

    /// <summary>
    /// The positive half waves only, the output of a single diode.
    /// </summary>
    HalfWaveRectified,

    /// <summary>
    /// Symmetric, +Û for the first half period and −Û for the second.
    /// </summary>
    Square,

    /// <summary>
    /// Symmetric, rising from 0 to +Û in the first quarter period.
    /// </summary>
    Triangle,

    /// <summary>
    /// Symmetric, rising linearly from −Û to +Û over the period, then falling back at once.
    /// </summary>
    Sawtooth,

    /// <summary>
    /// Û for the duty cycle D of the period, 0 for the rest. Not symmetric: it has the mean value D·Û.
    /// </summary>
    Pulse,

    /// <summary>
    /// A sine whose half waves start only at the firing angle α, as behind a triac dimmer (leading-edge phase control).
    /// </summary>
    PhaseControlledSine,
}

/// <summary>
/// The characteristic values of a periodic waveform: RMS value, rectified mean, mean, form factor and crest factor.
/// All values are relative to the peak Û, so a waveform with Û = 325 V is these factors times 325 V.
/// </summary>
/// <remarks>
/// RMS value U = √(1/T·∫u² dt), rectified mean |u|‾ = 1/T·∫|u| dt, mean (DC value) ū = 1/T·∫u dt.
/// Form factor F = U / |u|‾, crest factor C = Û / U. A meter that measures the rectified mean and is calibrated for a
/// sine shows <see cref="SineFormFactor"/>·|u|‾. That is the RMS value only for a waveform with the form factor of a
/// sine, such as the sine and |sin|.
/// </remarks>
public sealed class Waveform
{
    /// <summary>
    /// A waveform without a parameter. The pulse and the phase-controlled sine need their duty cycle or firing angle,
    /// so they are rejected here instead of getting a silent default.
    /// </summary>
    public Waveform(WaveformShape shape)
        : this(shape, shape is WaveformShape.Pulse or WaveformShape.PhaseControlledSine
            ? throw new ArgumentException($"The shape {shape} needs its parameter, the duty cycle or the firing angle.", nameof(shape))
            : 0)
    {
    }

    /// <summary>
    /// A waveform with the duty cycle D of a pulse (0 &lt; D ≤ 1) or the firing angle α of a phase-controlled sine
    /// (0° ≤ α &lt; 180°). The other shapes ignore the parameter.
    /// </summary>
    public Waveform(WaveformShape shape, double parameter)
    {

        if (shape == WaveformShape.Pulse && !(parameter > 0 && parameter <= 1))
        {
            throw new ArgumentOutOfRangeException(nameof(parameter), parameter, "The duty cycle must lie between 0 and 1.");
        }

        if (shape == WaveformShape.PhaseControlledSine && !(parameter >= 0 && parameter < 180))
        {
            throw new ArgumentOutOfRangeException(nameof(parameter), parameter, "The firing angle must lie between 0° and 180°.");
        }

        Shape = shape;
        Parameter = parameter;
    }

    public WaveformShape Shape { get; }

    /// <summary>
    /// The duty cycle D (0 to 1) of a pulse, or the firing angle α in degrees of the phase-controlled sine.
    /// Ignored by the other shapes.
    /// </summary>
    public double Parameter { get; }

    /// <summary>
    /// The form factor of a sine, π/(2√2) ≈ 1.1107, with which average-responding meters are calibrated.
    /// </summary>
    public static readonly double SineFormFactor = Math.PI / (2 * Math.Sqrt(2));

    private double FiringAngleRadian => Phasor.ToRadian(Parameter);

    /// <summary>
    /// The conduction angle π − α of the dimmer. The RMS value and the mean are written with it, because near α = 180°
    /// the usual form 1 − α/π + sin 2α/(2π) subtracts nearly equal numbers and loses all its digits.
    /// </summary>
    private double ConductionRadian => Phasor.ToRadian(180 - Parameter);

    /// <summary>
    /// x − sin x, with its series for small x, where the difference would cancel.
    /// </summary>
    private static double XMinusSine(double x)
    {
        if (x > 1e-2)
        {
            return x - Math.Sin(x);
        }

        double square = x * x;
        return x * square / 6 * (1 - square / 20 * (1 - square / 42));
    }

    public double RmsFactor => Shape switch
    {
        WaveformShape.Sine or WaveformShape.FullWaveRectified => 1 / Math.Sqrt(2),
        WaveformShape.HalfWaveRectified => 0.5,
        WaveformShape.Square => 1,
        WaveformShape.Triangle or WaveformShape.Sawtooth => 1 / Math.Sqrt(3),
        WaveformShape.Pulse => Math.Sqrt(Parameter),
        _ => Math.Sqrt(XMinusSine(2 * ConductionRadian) / (4 * Math.PI)),
    };

    public double RectifiedMeanFactor => Shape switch
    {
        WaveformShape.Sine or WaveformShape.FullWaveRectified => 2 / Math.PI,
        WaveformShape.HalfWaveRectified => 1 / Math.PI,
        WaveformShape.Square => 1,
        WaveformShape.Triangle or WaveformShape.Sawtooth => 0.5,
        WaveformShape.Pulse => Parameter,
        _ => 2 * Math.Pow(Math.Sin(ConductionRadian / 2), 2) / Math.PI,
    };

    public double MeanFactor => Shape switch
    {
        WaveformShape.FullWaveRectified => 2 / Math.PI,
        WaveformShape.HalfWaveRectified => 1 / Math.PI,
        WaveformShape.Pulse => Parameter,
        _ => 0,
    };

    /// <summary>
    /// Peak to peak relative to Û: 2 for the symmetric shapes, 1 for the ones that do not go below zero.
    /// </summary>
    public double PeakToPeakFactor => Shape switch
    {
        WaveformShape.FullWaveRectified or WaveformShape.HalfWaveRectified or WaveformShape.Pulse => 1,
        WaveformShape.PhaseControlledSine => 2 * ControlledPeakFactor,
        _ => 2,
    };

    /// <summary>
    /// The highest value relative to the peak of the sine. A firing angle above 90° cuts the crest of the sine off,
    /// so the highest value is then sin α = sin(180° − α), written with the conduction angle to stay precise near 180°.
    /// </summary>
    public double ControlledPeakFactor => Shape == WaveformShape.PhaseControlledSine && Parameter > 90
        ? Math.Sin(ConductionRadian)
        : 1;

    /// <summary>
    /// The RMS value of the AC part alone, √(U² − ū²), which an AC-coupled true-RMS meter shows.
    /// </summary>
    public double AcRmsFactor => Math.Sqrt(Math.Max(0, RmsFactor * RmsFactor - MeanFactor * MeanFactor));

    /// <summary>
    /// The rectified mean of the AC part alone, 1/T·∫|u − ū| dt, which an AC-coupled average-responding meter measures.
    /// The AC part has the mean 0, so this is 2/T·∫(u − ū) dt over the time where u > ū.
    /// </summary>
    /// <remarks>
    /// The symmetric shapes have ū = 0. The pulse is 1 − D for the time D·T and −D for the rest, which gives 2D(1 − D).
    /// For the rectified sines, the area of sin θ above the level m on one half wave is 2·cos θ₀ − m·(π − 2θ₀) with
    /// θ₀ = arcsin m. |sin| repeats every π and the half-wave rectified sine every 2π.
    /// </remarks>
    public double AcRectifiedMeanFactor => Shape switch
    {
        WaveformShape.FullWaveRectified => 2 / Math.PI * AreaAboveLevel(MeanFactor),
        WaveformShape.HalfWaveRectified => AreaAboveLevel(MeanFactor) / Math.PI,
        WaveformShape.Pulse => 2 * Parameter * (1 - Parameter),
        _ => RectifiedMeanFactor,
    };

    /// <summary>
    /// ∫(sin θ − m) dθ over the part of 0 ≤ θ ≤ π where sin θ > m.
    /// </summary>
    private static double AreaAboveLevel(double level)
    {
        double start = Math.Asin(level);
        return 2 * Math.Cos(start) - level * (Math.PI - 2 * start);
    }

    public double FormFactor => RmsFactor / RectifiedMeanFactor;

    /// <summary>
    /// The highest value over the RMS value. For a dimmer above 90°, the highest value is below Û.
    /// </summary>
    public double CrestFactor => ControlledPeakFactor / RmsFactor;

    /// <summary>
    /// The value at the fraction x of the period (0 ≤ x &lt; 1), relative to Û.
    /// </summary>
    public double ValueAt(double periodFraction)
    {
        double x = periodFraction - Math.Floor(periodFraction);
        double sine = Math.Sin(2 * Math.PI * x);

        return Shape switch
        {
            WaveformShape.Sine => sine,
            WaveformShape.FullWaveRectified => Math.Abs(sine),
            WaveformShape.HalfWaveRectified => Math.Max(0, sine),
            WaveformShape.Square => x < 0.5 ? 1 : -1,
            WaveformShape.Triangle => x < 0.25 ? 4 * x : x < 0.75 ? 2 - 4 * x : 4 * x - 4,
            WaveformShape.Sawtooth => 2 * x - 1,
            WaveformShape.Pulse => x < Parameter ? 1 : 0,
            _ => (x % 0.5) * 2 * Math.PI >= FiringAngleRadian ? sine : 0,
        };
    }
}
