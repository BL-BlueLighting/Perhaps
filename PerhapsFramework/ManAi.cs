/*
doas -su mylife.root
manAI utils
*/

namespace Perhaps;

public static class ManAi
{
    // storyWhere value -> list of callables for the manAI dialog.
    public static readonly Dictionary<string, List<Func<object?>>> Talks = new(StringComparer.Ordinal);

    static bool Imported;

    public static void Import()
    {
        if (Imported)
            return;
        Imported = true;
        Base.Register("manAI", ManAiCommand);
    }

    static object? ManAiCommand(Arguments args)
    {
        _ = args;
        var storyWhere = FastUtil.SwGet();
        if (!Talks.TryGetValue(storyWhere, out var callables) || callables.Count == 0)
        {
            Base.Print("(._.) To be continued...");
            return null;
        }
        foreach (var call in callables.ToArray())
        {
            var result = call();
            if (result == null)
                continue;
            if (result is string next)
            {
                // Returning a storyWhere string advances the story.
                FastUtil.SwSet(next);
                continue;
            }
            if (result is IList<string> pair)
            {
                if (pair.Count != 2)
                {
                    throw new InvalidOperationException(
                        $"manAI talk list must be [storyWhere, text]; got {result}");
                }
                FastUtil.SwSet(pair[0]);
                Base.Print($"[dim]! {pair[1]} ![/dim]");
                continue;
            }
            throw new InvalidOperationException(
                "manAI talk callables must return null, a storyWhere string, or [storyWhere, text]; got " + result);
        }
        return null;
    }

    // Register a manAI dialog function for a storyWhere value.
    public static Func<object?> AiReg(string storyWhere, Func<object?> func)
    {
        if (!Talks.TryGetValue(storyWhere, out var list))
            Talks[storyWhere] = list = new List<Func<object?>>();
        list.Add(func);
        return func;
    }
}
