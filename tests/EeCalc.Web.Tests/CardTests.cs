using Bunit;
using CalcKit.Testing;
using Microsoft.AspNetCore.Components;

namespace EeCalc.Web.Tests;

/// <summary>
/// The contract renders every card of the catalog. Here come the links that once broke a card of this calculator.
/// </summary>
public class CardTests : CardContract<TestedCalculator>
{
    [Theory]
    [InlineData("unbalanced", "connection=StarWithoutNeutral&impedance1Form=Cartesian&impedance1=0&impedance1Second=10&impedance2Form=Cartesian&impedance2=0&impedance2Second=-10&impedance3=&impedance3Second=")]
    [InlineData("unbalanced", "impedance1=&impedance1Second=&impedance2=&impedance2Second=&impedance3=&impedance3Second=")]
    [InlineData("transformer", "loadFactor=1e300")]
    [InlineData("transformer", "shortCircuitImpedance=1&loadLoss=1e300")]
    [InlineData("fourier", "shape=PhaseControlledSine&firingAngle=179.9999&highestOrder=99")]
    [InlineData("rms", "shape=Pulse&duty=1e-300")]
    [InlineData("rlc-step", "resistance=0&inductance=1e-300&inductanceUnit=H")]
    [InlineData("rc-rl", "time=1e300&timeUnit=s&targetVoltage=11.999999999")]
    [InlineData("harmonics", "order1=3&harmonicCurrent1=1e300&percent=0")]
    [InlineData("resonance", "resistance=1e10")]
    [InlineData("resonance", "find=Capacitance&resonanceFrequency=1e-300&resonanceFrequencyUnit=Hz&inductance=1e-300&inductanceUnit=H")]
    [InlineData("resonance", "find=Inductance&resonanceFrequency=1e300&capacitance=1e300&capacitanceUnit=pF")]
    [InlineData("resonance", "circuit=CoilParallelCapacitor&find=Capacitance&resonanceFrequency=1e-300&resistance=1e300")]
    [InlineData("unbalanced", "loadGivenAs=Power&power1=1e-300&powerFactor1=1e-300&powerUnit=W")]
    [InlineData("unbalanced", "loadGivenAs=Power&power1=1e300&power2=1e300&power3=1e300")]
    [InlineData("resonance", "resistance=0")]
    [InlineData("resonance", "circuit=CoilParallelCapacitor&resistance=90")]
    [InlineData("impedance", "circuit=CoilParallelCapacitor&resistance=&inductance=")]
    [InlineData("phasor", "firstNumber=1.5e308&firstNumberSecond=1.5e308")]
    [InlineData("filter-bode", "frequency=1e300")]
    [InlineData("led-resistor", "supplyVoltage=2.0000000000000004&forwardVoltage=2&ledsPerString=1&forwardCurrent=1e307&forwardCurrentUnit=A")]
    [InlineData("capacitor", "shape=Coaxial&innerDiameter=2e-300&outerDiameter=2.5e-300")]
    [InlineData("series-parallel", "parallel=1&part1=1e-300&partUnit=Ω")]
    [InlineData("three-phase", "lineVoltage=1e300")]
    [InlineData("wire-gauge", "fromAwg=0&crossSection=1e-300")]
    [InlineData("wire-gauge", "fromAwg=0&crossSection=1e300")]
    [InlineData("fault-loop", "length=1e300")]
    [InlineData("fault-loop", "supplyLoopImpedance=1e300&ratedCurrent=1e-300")]
    [InlineData("motor", "speed=1e300&frequency=1e-300")]
    [InlineData("motor", "ratedOutput=1e300&voltage=1e-300&powerFactor=1e-300")]
    [InlineData("rectifier", "loadCurrent=0&ripple=1")]
    [InlineData("rectifier", "frequency=1e300&capacitance=1e300")]
    [InlineData("battery", "cellCapacity=1e300&cellsInSeries=1000&cellsInParallel=1000&loadPower=1e-300")]
    [InlineData("battery", "byPower=0&loadCurrent=1e300&chargeCurrent=1e-300")]
    [InlineData("color-code", "fromColors=0&resistance=1e300")]
    [InlineData("color-code", "fromColors=0&resistance=0.0999&resistanceUnit=Ω")]
    [InlineData("color-code", "firstDigit=White&secondDigit=White&thirdDigit=White&multiplier=White&tolerance=Silver&temperatureCoefficient=Grey")]
    [InlineData("color-code", "firstDigit=Black&secondDigit=Black")]
    [InlineData("battery", "cellCapacity=1e300&chargeCurrent=1e-300")]
    [InlineData("rectifier", "loadCurrent=1e-300&loadCurrentUnit=A&ripple=1e308")]
    [InlineData("motor", "speed=1500&frequency=")]
    public void ExtremeLinksDoNotBreakTheCard(string cardId, string inputs)
    {
        CardEntry entry = CalculatorApp.Catalog.Find(cardId)!;
        IRenderedComponent<DynamicComponent> card = RenderCard(entry);

        LoadInputs(card, ShareValues.Parse(inputs));

        AssertNoBrokenNumber(card, $"{cardId}: {inputs}");
    }
}
