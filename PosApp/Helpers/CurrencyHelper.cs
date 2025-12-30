using System;

namespace PosApp.Helpers;

public static class CurrencyHelper
{
    /// <summary>
    /// Formats a decimal value as Philippine Peso currency
    /// </summary>
    public static string FormatCurrency(decimal value)
    {
        return $"₱{value:N2}";
    }

    /// <summary>
    /// Formats a decimal value as Philippine Peso currency without decimal places for whole numbers
    /// </summary>
    public static string FormatCurrencyWhole(decimal value)
    {
        if (value % 1 == 0)
            return $"₱{value:N0}";
        return $"₱{value:N2}";
    }

    /// <summary>
    /// Gets the currency symbol
    /// </summary>
    public static string CurrencySymbol => "₱";
}

