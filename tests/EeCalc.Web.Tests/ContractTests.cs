using CalcKit.Testing;

namespace EeCalc.Web.Tests;

// The shared tests of calc-kit, run against this calculator. CardTests.cs adds the regression cases of its cards.

public class AppTests : AppContract<TestedCalculator>
{
}

public class CardCatalogTests : CardCatalogContract<TestedCalculator>
{
}

public class HomeTests : HomeContract<TestedCalculator>
{
}

public class NavigationShellTests : NavigationShellContract<TestedCalculator>
{
}

public class PageTitleTests : PageTitleContract<TestedCalculator>
{
}
