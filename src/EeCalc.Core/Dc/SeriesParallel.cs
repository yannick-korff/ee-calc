namespace EeCalc.Core;

/// <summary>
/// The kind of the parts that are combined.
/// </summary>
public enum ComponentKind
{
    Resistor,
    Inductor,
    Capacitor,
}

/// <summary>
/// Series and parallel circuits of resistors, inductors (without coupling) or capacitors.
/// </summary>
/// <remarks>
/// Resistors and inductors add in series, and capacitors add in parallel. All three follow one rule if each
/// part is described by its "weight", the size of its impedance: R, L or 1/C. Weights add in series, and their
/// reciprocals add in parallel. In series, the voltage splits in proportion to the weights. In parallel, the
/// current splits in proportion to their reciprocals. For capacitors in series this holds for AC and for
/// capacitors that were charged together from zero. For inductors in parallel it holds for AC and for a current
/// that started from zero.
/// </remarks>
public static class SeriesParallel
{
    public static double Series(ComponentKind kind, IReadOnlyList<double> values)
    {
        return FromWeight(kind, values.Sum(value => Weight(kind, value)));
    }

    public static double Parallel(ComponentKind kind, IReadOnlyList<double> values)
    {
        return FromWeight(kind, 1 / values.Sum(value => 1 / Weight(kind, value)));
    }

    /// <summary>
    /// The voltage across each part when the series circuit has the total voltage.
    /// </summary>
    public static IReadOnlyList<double> SeriesVoltages(ComponentKind kind, IReadOnlyList<double> values, double totalVoltage)
    {
        Guard.Finite(totalVoltage);
        double totalWeight = values.Sum(value => Weight(kind, value));

        return values.Select(value => totalVoltage * Weight(kind, value) / totalWeight).ToList();
    }

    /// <summary>
    /// The current through each part when the parallel circuit carries the total current (current divider).
    /// </summary>
    public static IReadOnlyList<double> ParallelCurrents(ComponentKind kind, IReadOnlyList<double> values, double totalCurrent)
    {
        Guard.Finite(totalCurrent);
        double totalAdmittance = values.Sum(value => 1 / Weight(kind, value));

        return values.Select(value => totalCurrent / Weight(kind, value) / totalAdmittance).ToList();
    }

    /// <summary>
    /// The one part that has to be added in series to reach the target, or null if the parts
    /// already exceed it. For capacitors the target must be smaller than the present value.
    /// </summary>
    public static double? MissingSeriesPart(ComponentKind kind, IReadOnlyList<double> values, double target)
    {
        double missingWeight = Weight(kind, target) - values.Sum(value => Weight(kind, value));
        return missingWeight > 0 ? FromWeight(kind, missingWeight) : null;
    }

    /// <summary>
    /// The one part that has to be added in parallel to reach the target, for example 1 / (1/R_target − 1/R),
    /// or null if that is not possible.
    /// </summary>
    public static double? MissingParallelPart(ComponentKind kind, IReadOnlyList<double> values, double target)
    {
        double missingAdmittance = 1 / Weight(kind, target) - values.Sum(value => 1 / Weight(kind, value));
        return missingAdmittance > 0 ? FromWeight(kind, 1 / missingAdmittance) : null;
    }

    private static double Weight(ComponentKind kind, double value)
    {
        Guard.Positive(value);
        return Invert(kind, value);
    }

    private static double FromWeight(ComponentKind kind, double weight)
    {
        double value = Invert(kind, weight);
        Guard.Positive(value);

        return value;
    }

    /// <summary>
    /// The weight of a capacitor is 1/C. So the same step turns a value into a weight and a weight back into a value.
    /// An unknown kind throws, so it is not silently combined like a resistor.
    /// </summary>
    private static double Invert(ComponentKind kind, double value) => kind switch
    {
        ComponentKind.Resistor or ComponentKind.Inductor => value,
        ComponentKind.Capacitor => 1 / value,
        _ => throw new ArgumentOutOfRangeException(nameof(kind), kind, "Unknown kind of part."),
    };
}
