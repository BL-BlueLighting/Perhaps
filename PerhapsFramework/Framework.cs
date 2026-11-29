/*
doas -su mylife.root
Framework Library File

Touching ``Framework.Import`` is the stand-in for ``import Perhaps``.
It brings in the shell, save state, save-slot helpers and the tiny
``clear`` / ``echo`` built-ins from FastCmdUtil.  ``ManAi`` is *not*
imported automatically: it adds a dialogue command and should be
imported explicitly by the story that uses it.

Importing this library must not do I/O by itself.  ``Import`` is what
the game calls, the same way Python ran the package ``__init__``.
*/

namespace Perhaps;

public static class Framework
{
    static bool Imported;

    public static void Import()
    {
        if (Imported)
            return;
        Imported = true;

        // Touch the switches and the shared save first.  FastUtil's import
        // then does the historical "load the default slot" step.  Still no
        // boot text: that stays inside Base.Init.
        _ = Config.SavePatchEnabled;
        _ = Saving.Save;
        FastUtil.Import();
        FastCmdUtil.Import();
        _ = MemberTable.ColumnWidth(" ");
    }
}
