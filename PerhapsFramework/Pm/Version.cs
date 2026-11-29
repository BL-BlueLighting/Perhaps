/*
doas -su mylife.root
Package version helpers.

Pacman-ish version format: ``[epoch:]version[-release]``.

This is intentionally a *foundation*: the comparison below is close to
Arch's vercmp for ordinary numeric/alpha versions.  You know, i love pacman.
*/

using System.Text.RegularExpressions;

namespace Perhaps.Pm;

public sealed record ParsedVersion(string Raw, int Epoch, string Version, string Release)
{
    public string BaseVersion => Release.Length > 0 ? $"{Version}-{Release}" : Version;
}

public static class Versions
{
    static readonly Regex TokenRe = new(@"[0-9]+|[A-Za-z]+", RegexOptions.Compiled);

    public static ParsedVersion Parse(string text)
    {
        if (string.IsNullOrWhiteSpace(text))
            throw new VersionError($"invalid version: '{text}'");
        var value = text.Trim();
        var epoch = 0;
        if (value.Contains(':'))
        {
            var split = value.Split(':', 2);
            if (!int.TryParse(split[0], out epoch))
                throw new VersionError($"invalid epoch in version: '{text}'");
            value = split[1];
        }
        string version;
        string release;
        if (value.Contains('-'))
        {
            var cut = value.LastIndexOf('-');
            version = value[..cut];
            release = value[(cut + 1)..];
        }
        else
        {
            version = value;
            release = "";
        }
        if (version.Length == 0)
            throw new VersionError($"invalid version: '{text}'");
        return new ParsedVersion(text.Trim(), epoch, version, release);
    }

    static int CmpTokens(string left, string right)
    {
        var leftTokens = TokenRe.Matches(left).Select(match => match.Value).ToList();
        var rightTokens = TokenRe.Matches(right).Select(match => match.Value).ToList();
        var count = Math.Min(leftTokens.Count, rightTokens.Count);
        for (var i = 0; i < count; i++)
        {
            var a = leftTokens[i];
            var b = rightTokens[i];
            var aNum = a.All(char.IsDigit);
            var bNum = b.All(char.IsDigit);
            if (aNum && bNum)
            {
                var aInt = int.Parse(a);
                var bInt = int.Parse(b);
                if (aInt != bInt)
                    return aInt > bInt ? 1 : -1;
                continue;
            }
            if (aNum != bNum)
            {
                // Numeric segments sort above alphabetic ones (rpmvercmp habit).
                return aNum ? 1 : -1;
            }
            var cmp = string.CompareOrdinal(a, b);
            if (cmp != 0)
                return cmp > 0 ? 1 : -1;
        }
        if (leftTokens.Count != rightTokens.Count)
            return leftTokens.Count > rightTokens.Count ? 1 : -1;
        return 0;
    }

    // Return -1, 0 or 1 for left compared to right.
    public static int Compare(string left, string right)
    {
        var a = Parse(left);
        var b = Parse(right);
        if (a.Epoch != b.Epoch)
            return a.Epoch > b.Epoch ? 1 : -1;
        var result = CmpTokens(a.Version, b.Version);
        if (result != 0)
            return result;
        return CmpTokens(a.Release, b.Release);
    }

    public static bool Equal(string left, string right) => Compare(left, right) == 0;

    // Does version satisfy operator required?
    public static bool CheckConstraint(string version, string op = "", string required = "")
    {
        if (op.Length == 0)
            return true;
        if (op is not ("=" or "==" or ">=" or "<=" or ">" or "<" or "!="))
            throw new VersionError($"unknown version operator: '{op}'");
        if (required == "")
            return true;
        var comparison = Compare(version, required);
        return op switch
        {
            "=" or "==" => comparison == 0,
            ">=" => comparison >= 0,
            "<=" => comparison <= 0,
            ">" => comparison > 0,
            "<" => comparison < 0,
            "!=" => comparison != 0,
            _ => false,
        };
    }

    // Stable display helper; never raises for user-facing output.
    public static string Format(string version)
    {
        try
        {
            var parsed = Parse(version);
            return parsed.Epoch != 0 ? $"{parsed.Epoch}:{parsed.BaseVersion}" : parsed.BaseVersion;
        }
        catch (VersionError)
        {
            return version;
        }
    }
}
