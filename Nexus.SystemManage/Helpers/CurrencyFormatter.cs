using System.Globalization;

namespace Nexus.SystemManage.Helpers;

public static class CurrencyFormatter
{
    private static readonly CultureInfo Invariant = CultureInfo.InvariantCulture;

    public static string Format(decimal amount)
    {
        var rounded = Math.Round(amount, 0, MidpointRounding.AwayFromZero);
        return "$" + rounded.ToString("N0", Invariant);
    }
}

