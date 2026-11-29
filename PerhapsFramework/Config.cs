/*
doas -su mylife.root
Framework behavior switches.

Most values are read at call time, so a game may override them at runtime
(for example ``Config.AutoSaveOnExit = false``) before starting the
shell.  ``AutoLoadOnStart`` is evaluated while ``FastUtil`` is first
imported, so change it here in the file (or set ``Config`` first,
before importing the rest of the framework).  The save-flow patch is
enabled by default; disable it or its parts to take over loading/saving
yourself.

- ``SavePatchEnabled``: master switch for the save-flow patch.
- ``AutoLoadOnStart``: load the current slot while importing FastUtil when
  no ``flags/defaultslot`` is configured.
- ``AutoLoadOnSlotSelect``: ``SvSlot(n)`` loads slot ``n`` after setting it.
- ``AutoSaveOnExit``: save the active slot when the shell exits normally
  (``exit`` / Ctrl-D / Ctrl-C), through the ``before_quit`` inject point.
  The auto-save initializes ``storyWhere`` to ``"1000"`` when the story has
  not touched it yet, so every save carries the current story position.
- ``DefaultSlot``: initial save slot.

Logging:

- ``LoggingEnabled``: enable the normal ``logs/perhaps-YYYY-MM-DD.log`` file.
- ``LogDir``: directory for normal and crash logs (created on demand).
- ``LogLevel``: file log level (``DEBUG`` / ``INFO`` / ``WARNING`` ...).
- ``LogToConsole``: also write normal logs to the console.
- ``AutoLoggingFromDebugSwitch``: when the built-in save system is
  enabled (``SavePatchEnabled``) and ``save.DebugSwitch`` is truthy, turn
  logging on automatically.  Set this to ``false`` to ignore DebugSwitch.
*/

namespace Perhaps;

public static class Config
{
    public static bool SavePatchEnabled = true;
    public static bool AutoLoadOnStart = true;
    public static bool AutoLoadOnSlotSelect = true;
    public static bool AutoSaveOnExit = true;
    public static int DefaultSlot = 0;

    // --------------------------------------------------------------------- logging
    public static bool LoggingEnabled = false;
    public static string LogDir = "logs";
    public static string LogLevel = "INFO";
    public static bool LogToConsole = false;
    public static bool AutoLoggingFromDebugSwitch = true;
}
