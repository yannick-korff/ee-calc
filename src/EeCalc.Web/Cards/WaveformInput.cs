namespace EeCalc.Web.Cards;

/// <summary>
/// The choice of a waveform with its parameter, shared by the Fourier and the RMS card: the duty cycle of a pulse
/// and the firing angle of a dimmer are kept apart, so switching the shape does not carry a value into the other.
/// </summary>
public sealed class WaveformInput
{
    public static readonly IReadOnlyList<(WaveformShape Shape, string Name)> Shapes =
    [
        (WaveformShape.Sine, "Sine"),
        (WaveformShape.FullWaveRectified, "Full-wave rectified"),
        (WaveformShape.HalfWaveRectified, "Half-wave rectified"),
        (WaveformShape.Square, "Square"),
        (WaveformShape.Triangle, "Triangle"),
        (WaveformShape.Sawtooth, "Sawtooth"),
        // Short names, so they fit the select on a phone. The duty cycle and the firing angle have their own inputs.
        (WaveformShape.Pulse, "Pulse"),
        (WaveformShape.PhaseControlledSine, "Dimmed sine"),
    ];

    public WaveformInput(WaveformShape shape)
    {
        Shape = shape;
    }

    public WaveformShape Shape { get; set; }

    public string DutyText { get; set; } = "25";

    public string FiringAngleText { get; set; } = "90";

    public bool HasParameter => Shape is WaveformShape.Pulse or WaveformShape.PhaseControlledSine;

    public string ParameterLabel => Shape == WaveformShape.Pulse ? "Duty cycle D (%)" : "Firing angle α (°)";

    public string ParameterText
    {
        get => Shape == WaveformShape.Pulse ? DutyText : FiringAngleText;
        set
        {
            if (Shape == WaveformShape.Pulse)
            {
                DutyText = value;
            }
            else
            {
                FiringAngleText = value;
            }
        }
    }

    public bool TryRead(out Waveform? waveform, out string? message)
    {
        waveform = null;
        message = null;

        switch (Shape)
        {
            case WaveformShape.Pulse:
                if (!InputReader.TryReadFraction(DutyText, "duty cycle D", out double duty, out message))
                {
                    return false;
                }

                waveform = new Waveform(Shape, duty);
                return true;

            case WaveformShape.PhaseControlledSine:
                if (!NumberFormatting.TryParse(FiringAngleText, out double angle))
                {
                    message = InputReader.NotANumberMessage("firing angle α");
                    return false;
                }

                if (!(angle >= 0 && angle < 180))
                {
                    message = "The firing angle α must be at least 0° and less than 180°.";
                    return false;
                }

                waveform = new Waveform(Shape, angle);
                return true;

            default:
                waveform = new Waveform(Shape);
                return true;
        }
    }

    public void Save(ShareValues values)
    {
        values["shape"] = Shape.ToString();
        values["duty"] = DutyText;
        values["firingAngle"] = FiringAngleText;
    }

    public void Load(ShareValues values)
    {
        Shape = values.GetEnum("shape", Shape);
        DutyText = values.Get("duty", DutyText);
        FiringAngleText = values.Get("firingAngle", FiringAngleText);
    }
}
