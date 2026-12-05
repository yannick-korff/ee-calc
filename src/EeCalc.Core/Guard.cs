using System.Runtime.CompilerServices;

namespace EeCalc.Core;

/// <summary>
/// Checks method arguments and throws an <see cref="ArgumentOutOfRangeException"/> if they are not valid.
/// The checks are collected here, so every class reports invalid values in the same way.
/// </summary>
/// <remarks>
/// The parameter name is filled in by the compiler, so a call is as short as Guard.Positive(distanceMeter).
/// </remarks>
internal static class Guard
{
    public static void Positive(double value, [CallerArgumentExpression(nameof(value))] string parameterName = "")
    {
        if (!double.IsFinite(value) || value <= 0)
        {
            throw new ArgumentOutOfRangeException(parameterName, value, "The value must be positive and finite.");
        }
    }

    public static void NotNegative(double value, [CallerArgumentExpression(nameof(value))] string parameterName = "")
    {
        if (!double.IsFinite(value) || value < 0)
        {
            throw new ArgumentOutOfRangeException(parameterName, value, "The value must be zero or positive and finite.");
        }
    }

    public static void Finite(double value, [CallerArgumentExpression(nameof(value))] string parameterName = "")
    {
        if (!double.IsFinite(value))
        {
            throw new ArgumentOutOfRangeException(parameterName, value, "The value must be finite.");
        }
    }
}
