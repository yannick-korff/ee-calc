using CalcKit.Testing;

namespace EeCalc.Web.Tests;

/// <summary>
/// This calculator for the contract tests of calc-kit, which run through the small classes in ContractTests.cs.
/// </summary>
public sealed class TestedCalculator : ICalculatorUnderTest
{
    public static CalcKitOptions Options => CalculatorApp.Options;

    public static string WebProject => "src/EeCalc.Web";

    public static string FirstCard => "ohms-law";

    public static string SecondCard => "voltage-drop";

    public static IReadOnlyList<(string Query, string CardId)> Searches => [("rlc", "rlc-step"), ("THD", "harmonics"), ("three-phase trans", "transformer")];

    public static string EnumValueExample => "ThreePhase";
}
