using System;
using System.Globalization;
using System.Numerics;
using System.Text.Json;

namespace JsonAssertions;

/// <summary>
/// A JSON number literal in normalized form: the sign, the significant digits with no leading or trailing zero, and
/// the exponent of the last of them. Two literals denote the same value exactly when their normalized forms are
/// equal; zero has one form (positive, no digits). The form is built from the literal's text with no arithmetic on
/// the significand and no power of ten: the significand costs time linear in its length, and only the exponent is
/// parsed as a number, so a hostile literal (a long run of zeros, a huge exponent) cannot hang a comparison.
/// </summary>
/// <param name="Negative">Whether the value is below zero.</param>
/// <param name="Digits">The significant digits.</param>
/// <param name="Exponent">The power of ten of the last significant digit.</param>
internal readonly record struct JsonNumberValue(bool Negative, string Digits, BigInteger Exponent)
{
    /// <summary>Normalizes <paramref name="literal"/>, a valid JSON number literal.</summary>
    /// <param name="literal">The literal, as <see cref="JsonElement.GetRawText"/> returns it.</param>
    /// <returns>The normalized form.</returns>
    public static JsonNumberValue From(string literal)
    {
        var text = literal.AsSpan();
        var negative = text[0] is '-';
        if (negative)
        {
            text = text[1..];
        }

        var exponentAt = text.IndexOfAny('e', 'E');
        var exponent = exponentAt < 0
            ? BigInteger.Zero
            : BigInteger.Parse(text[(exponentAt + 1)..], NumberStyles.AllowLeadingSign, CultureInfo.InvariantCulture);
        var mantissa = exponentAt < 0 ? text : text[..exponentAt];
        var dot = mantissa.IndexOf('.');
        var digits = dot < 0 ? mantissa.ToString() : string.Concat(mantissa[..dot], mantissa[(dot + 1)..]);
        if (dot >= 0)
        {
            exponent -= mantissa.Length - dot - 1;
        }

        var significant = digits.AsSpan().TrimStart('0');
        var trimmed = significant.TrimEnd('0');
        return trimmed.IsEmpty
            ? new JsonNumberValue(Negative: false, string.Empty, BigInteger.Zero)
            : new JsonNumberValue(negative, trimmed.ToString(), exponent + (significant.Length - trimmed.Length));
    }

    /// <summary>Compares the JSON number <paramref name="number"/> with <paramref name="bound"/> exactly, by value: no
    /// literal is rounded to a binary or decimal type first, so <c>9007199254740993</c> is above
    /// <c>9007199254740992</c>, <c>-0.0000001</c> is below <c>0</c>, and <c>1e400</c> is above every
    /// <see cref="long"/>. A number that fits in a <see cref="long"/> compares as one, with no allocation.</summary>
    /// <param name="number">An element whose kind is <see cref="JsonValueKind.Number"/>.</param>
    /// <param name="bound">The value to compare with.</param>
    /// <returns>A negative value when <paramref name="number"/> is below <paramref name="bound"/>, zero when they are
    /// equal, and a positive value when it is above.</returns>
    public static int Compare(JsonElement number, long bound)
        => number.TryGetInt64(out var value)
            ? value.CompareTo(bound)
            : CompareValues(From(number.GetRawText()), From(bound.ToString(CultureInfo.InvariantCulture)));

    /// <summary>Compares <paramref name="left"/> with <paramref name="right"/> exactly: first by sign, then by the
    /// position of the leading digit, then digit by digit. Neither form has a leading or trailing zero, so at the same
    /// position a form whose digits are a prefix of the other's is the smaller magnitude.</summary>
    /// <param name="left">The first value.</param>
    /// <param name="right">The second value.</param>
    /// <returns>A negative value, zero or a positive value as <paramref name="left"/> is below, equal to or above
    /// <paramref name="right"/>.</returns>
    private static int CompareValues(JsonNumberValue left, JsonNumberValue right)
    {
        var sign = SignOf(left);
        if (sign != SignOf(right))
        {
            return sign.CompareTo(SignOf(right));
        }

        if (sign is 0)
        {
            return 0;
        }

        var order = (left.Exponent + left.Digits.Length).CompareTo(right.Exponent + right.Digits.Length);
        var magnitude = order is not 0 ? order : Math.Sign(string.CompareOrdinal(left.Digits, right.Digits));
        return sign * magnitude;
    }

    /// <summary>Gets -1, 0 or 1 as <paramref name="value"/> is below, equal to or above zero.</summary>
    /// <param name="value">The value.</param>
    /// <returns>The sign.</returns>
    private static int SignOf(JsonNumberValue value)
    {
        if (value.Digits.Length is 0)
        {
            return 0;
        }

        return value.Negative ? -1 : 1;
    }
}
