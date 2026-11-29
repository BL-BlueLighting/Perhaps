/*
doas -su mylife.root
Fast Debugger
*/

namespace Perhaps;

public static class FastDebugger
{
    public static bool EnableDebugger = false;
    static bool Imported;

    public static void Import()
    {
        if (Imported)
            return;
        Imported = true;
        Base.Register("debugger", Debugger);
    }

    static object? Debugger(Arguments args)
    {
        _ = args;
        Base.Print("Perhaps Common Debugger");
        if (!Saving.Save.GotAttr("DebugSwitch"))
        {
            Base.Print("> You haven't enable debugger. Please enable debugger in your game.");
            return null;
        }
        Base.Print("> Pausing...");

        string GetSw(string? _) => FastUtil.SwGet();
        string SetSw(string? param)
        {
            FastUtil.SwSet(param ?? "");
            return $"storyWhere set to {param} successfully.";
        }
        string ShowArchive(string? _)
        {
            Base.Print(Saving.Save.ToJson(4), Markup: false);
            return "";
        }
        string EditArchive(string? param)
        {
            var parts = (param ?? "").Split(' ', 2);
            var key = parts[0];
            var value = parts.Length > 1 ? parts[1] : "";
            Saving.Save.Set(key, value);
            return $"Archive's {key} has been set to {value}.";
        }
        string CrashIt(string? _)
        {
            if (FastUtil.AskYn("Really?> "))
                throw new Exception("Just kidding, nothing happens, and U made this. :-)");
            return "Wow. What coward!";
        }
        string Fallback(string? _) => "This debugger command is not defined.";

        var commands = new Dictionary<string, Func<string?, string>>(StringComparer.Ordinal)
        {
            ["sw"] = GetSw,
            ["ssw"] = SetSw,
            ["sa"] = ShowArchive,
            ["ea"] = EditArchive,
            ["ci"] = CrashIt,
        };

        while (true)
        {
            var ipt = Base.Input("\n> ");
            if (ipt == "e")
                return null;
            if (ipt == "h")
            {
                Base.Print("Help");
                foreach (var pair in commands)
                    Base.Print($"{pair.Key}: {pair.Value.Method.Name}");
            }

            // The Python source does ipt.replace("head", ""), the literal
            // word, not the parsed command.  Kept.
            string? parameters = null;
            var head = ipt.Split(' ')[0];
            if (ipt.Replace("head", "").Length > 0)
                parameters = string.Join(' ', ipt.Split(' ').Skip(1));

            var handler = commands.TryGetValue(head, out var found) ? found : Fallback;
            Base.Print("\n" + handler(parameters));
        }
    }
}
