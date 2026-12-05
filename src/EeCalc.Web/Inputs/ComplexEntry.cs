using System.Numerics;

namespace EeCalc.Web.Inputs;

public enum ComplexForm
{
    /// <summary>
    /// Real and imaginary part, for example 3 + j4.
    /// </summary>
    Cartesian,

    /// <summary>
    /// Magnitude and angle in degrees, for example 5 ∠ 53.13°.
    /// </summary>
    Polar,
}

/// <summary>
/// The two text fields of a complex input, for example an impedance, and the form they are written in.
/// </summary>
/// <remarks>
/// A card keeps one entry per complex input and passes it to <see cref="ComplexInput"/>.
/// The texts stay as the user typed them, so switching the form converts the value once
/// instead of changing what the user sees on every keystroke.
/// </remarks>
public sealed class ComplexEntry
{
    public ComplexEntry(ComplexForm form, string firstText, string secondText)
    {
        Form = form;
        FirstText = firstText;
        SecondText = secondText;
    }

    public ComplexForm Form { get; set; }

    /// <summary>
    /// The real part or the magnitude.
    /// </summary>
    public string FirstText { get; set; }

    /// <summary>
    /// The imaginary part or the angle in degrees.
    /// </summary>
    public string SecondText { get; set; }

    /// <summary>
    /// Reads the value. A negative magnitude is not allowed, because the angle already gives the direction.
    /// </summary>
    public bool TryRead(string name, out Complex value, out string? message)
    {
        value = Complex.Zero;

        if (Form == ComplexForm.Cartesian)
        {
            if (!InputReader.TryReadNumber(FirstText, $"real part of {name}", out double real, out message)
                || !InputReader.TryReadNumber(SecondText, $"imaginary part of {name}", out double imaginary, out message))
            {
                return false;
            }

            value = new Complex(real, imaginary);
            return true;
        }

        if (!InputReader.TryReadNumber(FirstText, $"magnitude of {name}", out double magnitude, out message)
            || !InputReader.TryReadNumber(SecondText, $"angle of {name}", out double angleDegree, out message))
        {
            return false;
        }

        if (magnitude < 0)
        {
            message = $"The magnitude of {name} must not be negative. The angle gives the direction.";
            return false;
        }

        value = WithoutRoundingNoise(Phasor.FromPolar(magnitude, angleDegree), magnitude);
        return true;
    }

    /// <summary>
    /// cos 90° and sin 180° are about 6e-17 in floating point. So 10∠−90° would get a tiny real part, which a load
    /// check reads as negative and a power calculation shows as pW. Parts that small are exactly zero as typed.
    /// </summary>
    private static Complex WithoutRoundingNoise(Complex value, double magnitude)
    {
        double noise = 1e-12 * magnitude;
        return new Complex(Math.Abs(value.Real) < noise ? 0 : value.Real, Math.Abs(value.Imaginary) < noise ? 0 : value.Imaginary);
    }

    /// <summary>
    /// Switches to the other form and writes the current value into the fields, if it can be read.
    /// Otherwise the texts are kept, so nothing the user typed is lost.
    /// </summary>
    public void SwitchTo(ComplexForm form)
    {
        if (form == Form)
        {
            return;
        }

        bool canConvert = TryRead("value", out Complex value, out _);
        Form = form;

        if (!canConvert)
        {
            return;
        }

        if (form == ComplexForm.Cartesian)
        {
            FirstText = NumberFormatting.FormatInput(value.Real, 6);
            SecondText = NumberFormatting.FormatInput(value.Imaginary, 6);
        }
        else
        {
            FirstText = NumberFormatting.FormatInput(value.Magnitude, 6);
            SecondText = NumberFormatting.FormatInput(Phasor.AngleDegree(value), 6);
        }
    }

    /// <summary>
    /// Writes the form and both texts into a link, for example "zForm=Polar&amp;z=10&amp;zSecond=-36.87".
    /// </summary>
    public void Save(ShareValues values, string name)
    {
        values[$"{name}Form"] = Form.ToString();
        values[name] = FirstText;
        values[$"{name}Second"] = SecondText;
    }

    public void Load(ShareValues values, string name)
    {
        Form = values.GetEnum($"{name}Form", Form);
        FirstText = values.Get(name, FirstText);
        SecondText = values.Get($"{name}Second", SecondText);
    }
}
