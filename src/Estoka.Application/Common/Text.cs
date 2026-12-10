namespace Estoka.Application.Common;

internal static class Text
{
    /// <summary>ILIKE pattern with escaped wildcards.</summary>
    public static string Like(string term)
        => "%" + term.Trim().Replace("\\", "\\\\").Replace("%", "\\%").Replace("_", "\\_") + "%";
}
