using System.Text;

namespace EeCalc.Web.Components;

/// <summary>
/// Splits a text like "Corner f_c" into plain parts and lowered indices, so labels, results and charts
/// show the index as a subscript. The code writes an index with "_" as in LaTeX, because Unicode has
/// no subscript for most letters, for example the c in f_c or the L in R_L.
/// </summary>
/// <remarks>
/// The index ends at the first character that is not a letter or a digit, so "R ∥ R_L" and "0.5/t_r"
/// work as expected. An "_" without a letter or digit after it stays as it is.
/// </remarks>
public static class Subscript
{
    public static IReadOnlyList<(string Text, bool IsSubscript)> Split(string text)
    {
        var parts = new List<(string Text, bool IsSubscript)>();
        var plainText = new StringBuilder();
        int position = 0;

        while (position < text.Length)
        {
            bool startsIndex = text[position] == '_'
                && position + 1 < text.Length
                && char.IsLetterOrDigit(text[position + 1]);

            if (!startsIndex)
            {
                plainText.Append(text[position]);
                position++;
                continue;
            }

            if (plainText.Length > 0)
            {
                parts.Add((plainText.ToString(), false));
                plainText.Clear();
            }

            int indexEnd = position + 1;

            while (indexEnd < text.Length && char.IsLetterOrDigit(text[indexEnd]))
            {
                indexEnd++;
            }

            parts.Add((text[(position + 1)..indexEnd], true));
            position = indexEnd;
        }

        if (plainText.Length > 0)
        {
            parts.Add((plainText.ToString(), false));
        }

        return parts;
    }
}
