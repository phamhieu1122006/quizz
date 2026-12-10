using System.Text;
using System.Text.RegularExpressions;

namespace quizz.Utilities;

public static class Function
{
    public static string TitleSlugGenerationAlias(string title)
    {
        if (string.IsNullOrWhiteSpace(title)) return string.Empty;
        string s = title.Trim().ToLowerInvariant();
        s = s.Normalize(NormalizationForm.FormD);
        var sb = new StringBuilder();
        foreach (char c in s)
        {
            var uc = System.Globalization.CharUnicodeInfo.GetUnicodeCategory(c);
            if (uc != System.Globalization.UnicodeCategory.NonSpacingMark)
            {
                sb.Append(c == 'đ' ? 'd' : c);
            }
        }
        s = sb.ToString().Normalize(NormalizationForm.FormC);
        s = Regex.Replace(s, @"[^a-z0-9\s-]", "");
        s = Regex.Replace(s, @"\s+", "-").Trim('-');
        return s;
    }
}
