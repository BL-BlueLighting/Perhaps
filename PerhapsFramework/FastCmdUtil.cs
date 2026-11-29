/*
doas -su mylife.root
Fast command utilities

Base command utilities for the game shell.
*/

namespace Perhaps;

public static class FastCmdUtil
{
    static bool Imported;

    public static void Import()
    {
        if (Imported)
            return;
        Imported = true;

        Base.Register("clear", _ =>
        {
            Base.Clear();
            return null;
        });
        Base.Register("echo", args =>
        {
            // Never let user input be interpreted as rich markup: ``echo '[/]'``
            // used to raise MarkupError and kill the shell.
            Base.Print(string.Join(" ", args.Select(arg => arg.ToString())), Markup: false, Emoji: false);
            return null;
        });
    }
}
