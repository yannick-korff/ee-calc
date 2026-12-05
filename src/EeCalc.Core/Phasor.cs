using System.Numerics;

namespace EeCalc.Core;

/// <summary>
/// Helpers for complex phasors and impedances. Angles are given in degrees, as on a nameplate or in a textbook,
/// while <see cref="Complex"/> itself works in radians.
/// </summary>
public static class Phasor
{
    public static double ToRadian(double angleDegree) => angleDegree * Math.PI / 180;

    public static double ToDegree(double angleRadian) => angleRadian * 180 / Math.PI;

    /// <summary>
    /// A phasor from its magnitude and its angle in degrees, for example 230 V ∠ −120°.
    /// </summary>
    public static Complex FromPolar(double magnitude, double angleDegree)
    {
        Guard.Finite(magnitude);
        Guard.Finite(angleDegree);

        return Complex.FromPolarCoordinates(magnitude, ToRadian(angleDegree));
    }

    /// <summary>
    /// The angle in degrees between −180° and +180°.
    /// </summary>
    public static double AngleDegree(Complex value) => ToDegree(value.Phase);

    /// <summary>
    /// Two impedances in parallel. An open circuit drops out, and a short circuit shorts the pair, also 0 ∥ 0.
    /// Two non-zero impedances with z₁ + z₂ = 0, such as L and C at resonance, give an open circuit (infinite impedance).
    /// </summary>
    public static Complex Parallel(Complex first, Complex second)
    {
        if (IsOpen(first))
        {
            return second;
        }

        if (IsOpen(second))
        {
            return first;
        }

        if (first == Complex.Zero || second == Complex.Zero)
        {
            return Complex.Zero;
        }

        Complex sum = first + second;

        // The product divided by zero would be NaN in Complex arithmetic, not infinity.
        return sum == Complex.Zero ? new Complex(double.PositiveInfinity, 0) : first * second / sum;
    }

    /// <summary>
    /// Whether a value stands for an open circuit, which is written as an infinite impedance.
    /// </summary>
    public static bool IsOpen(Complex impedance) => double.IsInfinity(impedance.Real) || double.IsInfinity(impedance.Imaginary);

    public static bool IsFinite(Complex value) => double.IsFinite(value.Real) && double.IsFinite(value.Imaginary);
}
