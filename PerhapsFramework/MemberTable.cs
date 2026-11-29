/*
doas -su mylife.root
演出人员表 (credits scroller)

The old implementation measured every character as one or two columns.  That
is wrong for combining marks, ZWJ emoji, variation selectors and tabs.  The
Python file prefers wcwidth when it is installed.  This port uses the same
fallback that file ships for a minimal environment: combining marks take no
columns, wide East-Asian characters take two.
*/

using System.Globalization;
using System.Text;

namespace Perhaps;

public static class MemberTable
{
    public static int ColumnWidth(string text)
    {
        var width = 0;
        foreach (var rune in text.EnumerateRunes())
        {
            if (Rune.GetUnicodeCategory(rune) == UnicodeCategory.NonSpacingMark)
                continue;
            width += IsWide(rune) ? 2 : 1;
        }
        return width;
    }

    static bool IsWide(Rune rune)
    {
        var value = rune.Value;
        return value is >= 0x1100 and <= 0x115F
            or >= 0x2329 and <= 0x232A
            or >= 0x2E80 and <= 0xA4CF
            or >= 0xAC00 and <= 0xD7A3
            or >= 0xF900 and <= 0xFAFF
            or >= 0xFE10 and <= 0xFE19
            or >= 0xFE30 and <= 0xFE6F
            or >= 0xFF00 and <= 0xFF60
            or >= 0xFFE0 and <= 0xFFE6
            or >= 0x1F300 and <= 0x1F64F
            or >= 0x1F900 and <= 0x1F9FF
            or >= 0x20000 and <= 0x3FFFD;
    }

    public static List<string> WrapLine(string text, int width)
    {
        if (width <= 0)
            throw new ArgumentException("wrap width must be positive");
        if (text.Length == 0)
            return new List<string> { "" };
        var expanded = text.Replace("\t", "    ");
        var lines = new List<string>();
        var current = new StringBuilder();
        var currentWidth = 0;
        foreach (var rune in expanded.EnumerateRunes())
        {
            var charWidth = Rune.GetUnicodeCategory(rune) == UnicodeCategory.NonSpacingMark ? 0 : (IsWide(rune) ? 2 : 1);
            if (charWidth == 0)
            {
                current.Append(rune.ToString());
                continue;
            }
            if (currentWidth + charWidth > width)
            {
                lines.Add(current.ToString());
                current.Clear();
                current.Append(rune.ToString());
                currentWidth = charWidth;
            }
            else
            {
                current.Append(rune.ToString());
                currentWidth += charWidth;
            }
        }
        lines.Add(current.ToString());
        return lines;
    }

    // Pad s on both sides to width display columns.
    public static string Center(string text, int width)
    {
        var space = width - ColumnWidth(text);
        if (space <= 0)
            return text;
        var left = space / 2;
        return new string(' ', left) + text + new string(' ', space - left);
    }

    public static List<string> LoadLines(string text, int width)
    {
        var lines = new List<string>();
        foreach (var raw in text.Replace("\r\n", "\n").Split('\n'))
        {
            if (ColumnWidth(raw) <= width)
                lines.Add(raw);
            else
                lines.AddRange(WrapLine(raw, width));
        }
        return lines.Select(line => Center(line, width)).ToList();
    }

    // Scroll text upward over duration seconds.
    public static void Scroll(string text, double duration = 60.0, int fps = 30)
    {
        if (fps <= 0)
            throw new ArgumentException("fps must be positive");
        if (duration < 0)
            throw new ArgumentException("duration must not be negative");
        var delay = 1.0 / fps;
        Console.Write("\u001b[?25l\u001b[2J\u001b[H");
        try
        {
            var width = Math.Max(Console.WindowWidth, 1);
            var height = Math.Max(Console.WindowHeight - 1, 1);
            var lines = LoadLines(text, width);
            var lastWidth = width;
            var total = height + lines.Count;
            var totalFrames = Math.Max((int)(duration * fps), 1);
            var speed = total / (double)totalFrames;
            var offset = (double)height;
            for (var frame = 0; frame < totalFrames + 1; frame++)
            {
                try
                {
                    width = Math.Max(Console.WindowWidth, 1);
                    height = Math.Max(Console.WindowHeight - 1, 1);
                }
                catch (IOException)
                {
                    width = 80;
                    height = 24;
                }
                if (width != lastWidth)
                {
                    lines = LoadLines(text, width);
                    lastWidth = width;
                }
                var integerOffset = (int)offset;
                var buffer = new StringBuilder("\u001b[H");
                for (var y = 0; y < height; y++)
                {
                    var index = y - integerOffset;
                    if (index >= 0 && index < lines.Count)
                        buffer.Append(lines[index]);
                    buffer.Append(y != height - 1 ? "\u001b[K\n" : "\u001b[K");
                }
                buffer.Append("\u001b[J");
                Console.Write(buffer.ToString());
                Base.Sleep(delay);
                offset -= speed;
            }
        }
        catch (ShellInterrupt)
        {
            // Ctrl-C skips the rest of the credits, same as KeyboardInterrupt.
        }
        finally
        {
            Console.Write("\u001b[?25h\u001b[2J\u001b[H");
        }
    }
}
