/*
doas -su mylife.root
Base Framework - Perhaps

This module owns the shell, command registry, the inject/patcher extension
points, flags, the bootstrap sequence and the pseudo-user account helpers.

Design notes
------------
* Importing this module must not do I/O or start background services.  The
  boot text is printed by Init (called by the application entry
  point), not at import time.
* An inject callback may return null (do nothing) or a
  Handled / Cancel marker.  Anything else is a programming
  error and is reported by RunInjects.  This replaces the old
  ``(-1, callable)`` magic-list convention which was easy to get wrong.
* Patchers are registered separately from injects and are chained: each
  receives the previous value and may return a new one (null = unchanged).
*/

using System.Security.Cryptography;
using System.Text;
using System.Text.RegularExpressions;
using Org.BouncyCastle.Crypto.Generators;

namespace Perhaps;

public sealed class ShellInterrupt : Exception
{
    public ShellInterrupt() : base("interrupt") { }
}

public sealed class ShellEof : Exception
{
    public ShellEof() : base("eof") { }
}

// Setup writes the account and then asks for a restart.  The Python code
// raised SystemExit(0); the menu treats this the same way.
public sealed class SetupFinished : Exception
{
    public SetupFinished() : base("Please restart to apply.") { }
}

public sealed class MissingArgument : Exception
{
    // Raised when a command accesses a positional argument that is absent.
    // Python subclassed IndexError.  IndexOutOfRangeException is sealed in
    // this runtime, so the shell catches MissingArgument by name instead.
    public MissingArgument(string message) : base(message) { }
}

public sealed class Arguments : IEnumerable<string>
{
    // Arguments passed to commands, plus the upstream pipeline result.

    public List<string> Args { get; }
    public Arguments? TunnelRet { get; }

    public Arguments(IEnumerable<string>? args = null, Arguments? tunnelRet = null)
    {
        Args = args == null ? new List<string>() : new List<string>(args);
        TunnelRet = tunnelRet;
    }

    public object? this[object key]
    {
        get
        {
            if (key is string name && name == "TUNNEL")
                return TunnelRet;
            if (key is int index)
            {
                if (index < 0 || index >= Args.Count)
                    throw new MissingArgument($"missing argument at index {index}");
                return Args[index];
            }
            throw new ArgumentException($"bad argument key '{key}'");
        }
        set
        {
            if (key is not int index)
                throw new ArgumentException($"bad argument key '{key}'");
            Args[index] = value?.ToString() ?? "";
        }
    }

    public int Count => Args.Count;

    public IEnumerator<string> GetEnumerator() => Args.GetEnumerator();

    System.Collections.IEnumerator System.Collections.IEnumerable.GetEnumerator() => GetEnumerator();

    public override string ToString()
        => "Arguments([" + string.Join(", ", Args.Select(arg => "'" + arg + "'")) + "])";
}

public sealed class InjectReport
{
    // Result of running every inject callback registered for a point.

    public List<object?> Values { get; } = new();
    public List<object?> Executed { get; } = new();
    public bool Handled { get; set; }
    public bool Cancelled { get; set; }
}

public class Handled
{
    // Return this from an inject to suppress the framework default action.

    public Action? Callback { get; }

    public Handled(Action? callback = null) => Callback = callback;
}

public sealed class Cancel : Handled
{
    // Return this from ``after_enter`` to skip parsing the current input.

    public Cancel(Action? callback = null) : base(callback) { }
}

public sealed class Command
{
    // Parse and execute a shell command, including ``|`` pipelines.

    public string? Raw { get; }
    readonly List<string>? Tokens;
    public List<string> Data { get; private set; } = new();
    public string Head { get; private set; } = "";
    public List<string> Args { get; private set; } = new();
    public Command? Tunnel { get; private set; }
    public string? ParseError { get; private set; }

    public Command(string command)
    {
        Raw = command;
        Tokens = null;
    }

    public Command(IReadOnlyList<string> command)
    {
        if (command.Any(token => token == null))
            throw new ArgumentException("command must be a string or a sequence of strings");
        Tokens = new List<string>(command);
        Raw = null;
    }

    // Split on unquoted, unescaped ``|`` characters.
    public static List<string> SplitPipeline(string text)
    {
        var parts = new List<string>();
        var buf = new StringBuilder();
        char? quote = null;
        var i = 0;
        while (i < text.Length)
        {
            var ch = text[i];
            if (quote != null)
            {
                buf.Append(ch);
                if (ch == '\\' && quote == '"' && i + 1 < text.Length)
                {
                    i++;
                    buf.Append(text[i]);
                }
                else if (ch == quote)
                {
                    quote = null;
                }
            }
            else
            {
                if (ch == '\\')
                {
                    buf.Append(ch);
                    if (i + 1 < text.Length)
                    {
                        i++;
                        buf.Append(text[i]);
                    }
                }
                else if (ch is '"' or '\'')
                {
                    quote = ch;
                    buf.Append(ch);
                }
                else if (ch == '|')
                {
                    parts.Add(buf.ToString());
                    buf.Clear();
                }
                else
                {
                    buf.Append(ch);
                }
            }
            i++;
        }
        if (quote != null)
            throw new InvalidOperationException("no closing quotation");
        parts.Add(buf.ToString());
        return parts;
    }

    static List<string> ShlexSplit(string segment)
    {
        // Enough of shlex.split for the shell: whitespace, quotes, backslash.
        var tokens = new List<string>();
        var buf = new StringBuilder();
        char? quote = null;
        var i = 0;
        var any = false;
        while (i < segment.Length)
        {
            var ch = segment[i];
            if (quote != null)
            {
                if (ch == '\\' && quote == '"' && i + 1 < segment.Length)
                {
                    i++;
                    buf.Append(segment[i]);
                    any = true;
                }
                else if (ch == quote)
                {
                    quote = null;
                    any = true;
                }
                else
                {
                    buf.Append(ch);
                    any = true;
                }
            }
            else if (ch == '\\' && i + 1 < segment.Length)
            {
                i++;
                buf.Append(segment[i]);
                any = true;
            }
            else if (ch is '"' or '\'')
            {
                quote = ch;
            }
            else if (char.IsWhiteSpace(ch))
            {
                if (any)
                {
                    tokens.Add(buf.ToString());
                    buf.Clear();
                    any = false;
                }
            }
            else
            {
                buf.Append(ch);
                any = true;
            }
            i++;
        }
        if (quote != null)
            throw new InvalidOperationException("no closing quotation");
        if (any)
            tokens.Add(buf.ToString());
        return tokens;
    }

    List<List<string>> ParseString()
    {
        var segments = SplitPipeline(Raw ?? "");
        var groups = new List<List<string>>();
        for (var index = 0; index < segments.Count; index++)
        {
            var tokens = ShlexSplit(segments[index]);
            if (tokens.Count == 0)
            {
                throw new InvalidOperationException(
                    segments.Count > 1 ? "empty command in pipeline" : "empty command");
            }
            groups.Add(tokens);
            if (index == 0 && segments.Count > 1)
            {
                // Keep the raw remainder for a recursive parse: this preserves
                // quoting of a literal ``"|"`` in later pipeline stages.
                Tunnel = new Command(string.Join("|", segments.Skip(1)));
                break;
            }
        }
        return groups;
    }

    List<List<string>> ParseTokens()
    {
        var groups = new List<List<string>> { new() };
        foreach (var token in Tokens!)
        {
            if (token == "|")
                groups.Add(new List<string>());
            else
                groups[^1].Add(token);
        }
        if (groups.Any(group => group.Count == 0))
            throw new InvalidOperationException("empty command in pipeline");
        if (groups.Count > 1)
        {
            var rest = new List<string>();
            for (var index = 0; index < groups.Count - 1; index++)
            {
                var group = groups[index + 1];
                if (index > 0)
                    rest.Add("|");
                rest.AddRange(group);
            }
            Tunnel = new Command(rest);
        }
        return groups;
    }

    // Parse the command and its pipeline.  Never raises for bad input.
    public void Parse()
    {
        Data = new List<string>();
        Head = "";
        Args = new List<string>();
        Tunnel = null;
        ParseError = null;
        List<List<string>> groups;
        try
        {
            groups = Raw != null ? ParseString() : ParseTokens();
        }
        catch (InvalidOperationException exc)
        {
            ParseError = $"humansh: {exc.Message}. please check then try again.";
            return;
        }
        var first = groups[0];
        Head = first[0];
        Args = first.Skip(1).ToList();
        Data = first.Skip(1).ToList();
        if (Tunnel != null)
        {
            Tunnel.Parse();
            if (Tunnel.ParseError != null)
            {
                ParseError = Tunnel.ParseError;
                Tunnel = null;
            }
        }
    }

    public List<Arguments> Call(Arguments? tunnelRet = null) => Execute(tunnelRet);

    static Arguments WrapResult(object? result)
    {
        Arguments ret;
        if (result is Arguments arguments)
            ret = arguments;
        else if (result == null)
            ret = new Arguments(new[] { "0" });
        else if (result is IEnumerable<string> many && result is not string)
            ret = new Arguments(many);
        else
            ret = new Arguments(new[] { result.ToString() ?? "" });
        if (ret.Count == 0)
            ret = new Arguments(new[] { "0" });
        return ret;
    }

    // Execute this command (and its pipeline), returning all results.
    public List<Arguments> Execute(Arguments? tunnelRet = null)
    {
        var returns = new List<Arguments>();
        if (ParseError != null)
        {
            Base.Print(Base.Escape(ParseError));
            return returns;
        }
        if (Head.Length == 0)
        {
            Base.Print("humansh: command not found: ");
            return returns;
        }

        if (!Base.Registry.TryGetValue(Head, out var func) || func == null)
        {
            Base.Print($"humansh: command not found: {Base.Escape(Head)}");
            return returns;
        }

        var ret = WrapResult(func(new Arguments(Args, tunnelRet)));
        if (ret.Count > 0 && Equals(ret[0], Base.CommandNotFound))
        {
            Base.Print($"humansh: command not found: {Base.Escape(Head)}");
            return returns;
        }
        returns.Add(ret);
        if (Tunnel != null)
            returns.AddRange(Tunnel.Call(ret));
        return returns;
    }
}

public sealed class ProgressBar
{
    // Stand-in for the enlighten counter.  common_process_loop only needs
    // Update / Close, plus a place to hang the "manager" the Python code
    // kept alive on the bar.

    public int Total { get; }
    public string Description { get; }
    public string Unit { get; }
    public int Value { get; private set; }
    public object? Manager { get; set; }

    public ProgressBar(int total, string description, string unit)
    {
        Total = total;
        Description = description;
        Unit = unit;
    }

    public void Update(int step = 1)
    {
        Value += step;
        Console.Write($"\r{Description} {Value}/{Total} {Unit}");
    }

    public void Close()
    {
        Console.WriteLine();
    }
}

public static partial class Base
{
    public const string CommandNotFound = "CNF-1";

    public static readonly Dictionary<string, Func<Arguments, object?>> Registry = new(StringComparer.Ordinal);

    static readonly HashSet<char> ControlChars = new("/\\\0\r\n".ToCharArray());

    // Reject names that could escape their directory or break line formats.
    public static bool ValidComponent(string? value)
    {
        if (string.IsNullOrWhiteSpace(value))
            return false;
        if (value is "." or "..")
            return false;
        return !value.Any(ch => ControlChars.Contains(ch));
    }

    #region Logging / crash reports

    const string LoggerName = "Perhaps";
    static bool LoggerConfigured;
    static string? LogFilePath;
    static bool ExcepthookInstalled;
    static readonly object LogGate = new();

    public static bool Truthy(object? value)
    {
        if (value is bool boolean)
            return boolean;
        if (value is int integer)
            return integer != 0;
        if (value is long longer)
            return longer != 0;
        if (value is double number)
            return number != 0;
        if (value is string text)
            return text.Trim().ToLowerInvariant() is "1" or "true" or "yes" or "y" or "on";
        return value != null;
    }

    /*
    Is ``save.DebugSwitch`` currently truthy?

    Only consulted when the built-in save flow is enabled.  The story's
    debugger writes this key, so it is allowed to be a bool or a string.
    */
    public static bool DebugSwitchEnabled()
    {
        if (!Config.SavePatchEnabled)
            return false;
        try
        {
            if (!Saving.Save.GotAttr("DebugSwitch"))
                return false;
            return Truthy(Saving.Save.Get("DebugSwitch"));
        }
        catch
        {
            return false;
        }
    }

    // Should a normal log file be opened right now?
    public static bool LoggingWanted()
    {
        if (Config.LoggingEnabled)
            return true;
        return Config.AutoLoggingFromDebugSwitch && DebugSwitchEnabled();
    }

    /*
    Configure the file logger.  Returns the log path, or null on failure.

    This is safe to call repeatedly; only the first successful call installs
    handlers.  Logging is never configured just by importing this module.
    */
    public static string? ConfigureLogging(string? logDir = null, string? level = null)
    {
        lock (LogGate)
        {
            if (LoggerConfigured)
                return LogFilePath;

            var directory = string.IsNullOrEmpty(logDir) ? Config.LogDir : logDir;
            if (string.IsNullOrEmpty(directory))
                directory = "logs";
            try
            {
                Directory.CreateDirectory(directory);
            }
            catch (Exception exc)
            {
                Console.Error.WriteLine($"Perhaps: cannot create log directory '{directory}': {exc.Message}");
                return null;
            }

            var path = Path.Combine(directory, $"perhaps-{DateTime.Now:yyyy-MM-dd}.log");
            try
            {
                File.AppendAllText(path, "");
            }
            catch (Exception exc)
            {
                Console.Error.WriteLine($"Perhaps: cannot open log file '{path}': {exc.Message}");
                return null;
            }

            LoggerConfigured = true;
            LogFilePath = path;
            WriteLog("INFO", $"logging started: {path}");
            _ = level;
            return path;
        }
    }

    /*
    Open the log file when config/DebugSwitch says so.

    force: true/false overrides config; null follows
    LoggingEnabled / AutoLoggingFromDebugSwitch.
    */
    public static bool EnsureLogging(bool? force = null)
    {
        if (LoggerConfigured)
            return true;
        var enabled = force == null ? LoggingWanted() : force.Value;
        if (!enabled)
            return false;
        return ConfigureLogging() != null;
    }

    static string FormatPy(string message, object?[]? args)
    {
        if (args == null || args.Length == 0)
            return message;
        var index = 0;
        return Regex.Replace(message, "%[-+0-9.]*[sdri]", _ =>
        {
            if (index >= args.Length)
                return "";
            var value = args[index++];
            return value?.ToString() ?? "";
        });
    }

    static void WriteLog(string level, string message)
    {
        if (!LoggerConfigured || LogFilePath == null)
            return;
        var line = $"{DateTime.Now:yyyy-MM-dd HH:mm:ss,fff} | {level,-8} | {LoggerName} | {message}{Environment.NewLine}";
        try
        {
            File.AppendAllText(LogFilePath, line);
        }
        catch
        {
            // A log failure must not take the shell down with it.
        }
        if (Config.LogToConsole)
            Console.Error.WriteLine($"[{level}] {message}");
    }

    public static void Log(string message, int level = 20, params object?[] args)
    {
        EnsureLogging();
        var name = level switch
        {
            <= 10 => "DEBUG",
            <= 20 => "INFO",
            <= 30 => "WARNING",
            _ => "ERROR",
        };
        WriteLog(name, FormatPy(message, args));
    }

    public static void LogDebug(string message, params object?[] args) => Log(message, 10, args);
    public static void LogInfo(string message, params object?[] args) => Log(message, 20, args);
    public static void LogWarning(string message, params object?[] args) => Log(message, 30, args);
    public static void LogError(string message, params object?[] args) => Log(message, 40, args);

    public static void LogException(string message, Exception? exc = null, params object?[] args)
    {
        var text = FormatPy(message, args);
        if (exc != null)
            text += Environment.NewLine + exc;
        LogError(text);
    }

    /*
    Write a complete crash report and return its path.

    The report includes environment information, the exception type/message,
    chained exception information and the full formatted traceback.
    */
    public static string RecordCrash(Exception exc, string? context = null, IDictionary<string, object?>? extra = null)
    {
        var directory = string.IsNullOrEmpty(Config.LogDir) ? "logs" : Config.LogDir;
        try
        {
            Directory.CreateDirectory(directory);
        }
        catch (IOException)
        {
            directory = ".";
        }

        var stamp = DateTime.Now.ToString("yyyy-MM-dd-HH-mm-ss");
        var path = Path.Combine(directory, $"crash-{stamp}.log");
        var suffix = 1;
        while (File.Exists(path))
        {
            suffix++;
            path = Path.Combine(directory, $"crash-{stamp}-{suffix}.log");
        }

        var lines = new List<string>
        {
            "Perhaps Framework crash report",
            new string('=', 40),
            $"time      : {DateTime.Now:O}",
            $"runtime   : {Environment.Version}",
            $"platform  : {Environment.OSVersion}",
            $"cwd       : {Directory.GetCurrentDirectory()}",
            $"argv      : {string.Join(' ', Environment.GetCommandLineArgs())}",
            $"context   : {context ?? "-"}",
            "",
            $"exc type  : {exc.GetType().FullName}",
            $"exc str   : {exc.Message}",
            $"exc repr  : {exc}",
            $"cause     : {exc.InnerException}",
            "",
            "----- traceback -----",
            exc.ToString(),
        };
        if (extra != null)
            lines.Insert(lines.Count - 3, "extra     : " + extra);
        var content = string.Join('\n', lines) + "\n";
        try
        {
            File.WriteAllText(path, content);
        }
        catch (IOException exc2)
        {
            var fallback = $"crash-{stamp}.log";
            File.WriteAllText(fallback, content);
            Console.Error.WriteLine($"Perhaps: could not write '{path}', wrote '{fallback}': {exc2.Message}");
            path = fallback;
        }

        if (LoggerConfigured)
            LogError("crash report written to %s", path);
        return path;
    }

    // Write a crash report, print a short message and terminate the shell.
    public static void CrashExit(Exception exc, string? context = null)
    {
        var path = RecordCrash(exc, context);
        try { Clear(); } catch { /* the screen is a courtesy, the log is the point */ }
        Print("[red]An unexpected exception occurred in your emulator.[/red]");
        Print($"[red]A crash log was written to '{Escape(path)}'.[/red]");
        Print("[red]If you can submit the crash log to the developer, please do; the full traceback is in the file.[/red]");
        Print();
        Print($"Short exception: [red]{Escape(exc.Message)}[/red]");
        Environment.Exit(1);
    }

    // Install a crash-reporting unhandled-exception hook once.
    public static void InstallExcepthook()
    {
        if (ExcepthookInstalled)
            return;
        AppDomain.CurrentDomain.UnhandledException += (_, args) =>
        {
            if (args.ExceptionObject is Exception exc && exc is not SetupFinished)
            {
                try
                {
                    var path = RecordCrash(exc, "uncaught exception");
                    Console.Error.WriteLine($"Perhaps: unhandled exception; crash log: {path}");
                }
                catch
                {
                    // The original hook still runs; we only tried to leave a file.
                }
            }
        };
        ExcepthookInstalled = true;
    }

    #endregion

    #region Injector

    public static readonly Dictionary<string, List<Delegate>> Injects = new(StringComparer.Ordinal);
    public static readonly Dictionary<string, List<Delegate>> Patchers = new(StringComparer.Ordinal);

    // Register func as an inject callback for injectPoint.
    public static T Inject<T>(string injectPoint, T func) where T : Delegate
    {
        if (!Injects.TryGetValue(injectPoint, out var list))
            Injects[injectPoint] = list = new List<Delegate>();
        list.Add(func);
        return func;
    }

    // Register func as a patcher callback for patcherPoint.
    public static T Patcher<T>(string patcherPoint, T func) where T : Delegate
    {
        if (!Patchers.TryGetValue(patcherPoint, out var list))
            Patchers[patcherPoint] = list = new List<Delegate>();
        list.Add(func);
        return func;
    }

    /*
    Run every inject callback registered for injectPoint.

    Callbacks may return null (no effect), Handled() (suppress the
    framework default), or Cancel() (additionally cancel command
    processing for after_enter).  A callback registered as
    Handled(callable) has that callable invoked immediately.
    */
    public static InjectReport RunInjects(string injectPoint, params object?[] args)
    {
        var report = new InjectReport();
        if (!Injects.TryGetValue(injectPoint, out var callbacks))
            return report;
        foreach (var callback in callbacks.ToArray())
        {
            var result = callback.DynamicInvoke(args);
            report.Values.Add(result);
            if (result is Handled handled)
            {
                report.Handled = true;
                if (handled is Cancel)
                    report.Cancelled = true;
                if (handled.Callback != null)
                {
                    handled.Callback();
                    report.Executed.Add(null);
                }
            }
            else if (result != null)
            {
                throw new InvalidOperationException(
                    $"inject callback for '{injectPoint}' returned unsupported value '{result}'; return null, Handled() or Cancel()");
            }
        }
        return report;
    }

    /*
    Chain every patcher registered for patcherPoint.

    Each patcher receives the current value as its first argument and may
    return a replacement; null means "leave unchanged".
    */
    public static object? RunPatcher(string patcherPoint, object? value, params object?[] args)
    {
        if (!Patchers.TryGetValue(patcherPoint, out var callbacks))
            return value;
        foreach (var callback in callbacks.ToArray())
        {
            var invoke = new object?[args.Length + 1];
            invoke[0] = value;
            Array.Copy(args, 0, invoke, 1, args.Length);
            var newValue = callback.DynamicInvoke(invoke);
            if (newValue != null)
                value = newValue;
        }
        return value;
    }

    #endregion

    #region Command Creator

    /*
    Register a command by its invocation name.

    Registering an existing name raises unless Override is true.  Silent
    overrides used to make behaviour depend on import order.
    */
    public static Func<Arguments, object?> Register(
        string command,
        Func<Arguments, object?> func,
        bool Override = false)
    {
        if (string.IsNullOrEmpty(command))
            throw new ArgumentException("command name must be a non-empty string");
        if (Registry.ContainsKey(command) && !Override)
        {
            throw new ArgumentException(
                $"command '{command}' is already registered; pass Override: true if this is intentional");
        }
        Registry[command] = func;
        return func;
    }

    #endregion

    #region Flags / userinfo

    public static string FlagPath(string flagName)
    {
        if (!ValidComponent(flagName))
            throw new ArgumentException($"invalid flag name: '{flagName}'");
        return Path.Combine("flags", flagName);
    }

    public static void AtomicWrite(string path, string text)
    {
        var parent = Path.GetDirectoryName(Path.GetFullPath(path));
        if (string.IsNullOrEmpty(parent))
            parent = Directory.GetCurrentDirectory();
        Directory.CreateDirectory(parent);
        var tmp = Path.Combine(parent, ".drom-" + Guid.NewGuid().ToString("N"));
        try
        {
            File.WriteAllText(tmp, text);
            File.Move(tmp, path, overwrite: true);
        }
        catch
        {
            try { File.Delete(tmp); } catch (FileNotFoundException) { }
            throw;
        }
    }

    // Create or replace a flag file.
    public static void MkFlag(string flagName, string writeln = "") => AtomicWrite(FlagPath(flagName), writeln);

    // Clear console.
    public static void Clear() => Console.Clear();

    // Does a flag file exist?
    public static bool Flags(string flagName)
    {
        try
        {
            return File.Exists(FlagPath(flagName));
        }
        catch (ArgumentException)
        {
            return false;
        }
    }

    // Read flag content; returns "" when the flag is missing.
    public static string RdFlag(string flagName)
    {
        string path;
        try
        {
            path = FlagPath(flagName);
        }
        catch (ArgumentException)
        {
            return "";
        }
        if (!File.Exists(path))
            return "";
        return File.ReadAllText(path);
    }

    /*
    Read ``flags/userinfo`` as (username, password hash, hostname, salt).

    This is intentionally a low-level reader: it does not start setup.  Call
    EnsureInitialized (or Init / MainWhile) first.
    */
    public static (string Username, string PasswordHash, string Hostname, string Salt) ReadUserInfo()
    {
        var path = Path.Combine("flags", "userinfo");
        if (!File.Exists(path))
            throw new InvalidOperationException("flags/userinfo does not exist; the system is not initialized");
        var lines = File.ReadAllLines(path).ToList();
        while (lines.Count > 0 && lines[^1] == "")
            lines.RemoveAt(lines.Count - 1);
        if (lines.Count != 4)
        {
            throw new InvalidOperationException(
                "flags/userinfo must contain exactly 4 lines: username, password hash, hostname, salt");
        }
        return (lines[0].Trim(), lines[1].Trim(), lines[2].Trim(), lines[3].Trim());
    }

    // Has setup completed and left a readable flags/userinfo?
    public static bool IsInitialized()
        => Flags("setuped") && File.Exists(Path.Combine("flags", "userinfo"));

    // Run setup when needed.  Setup exits the process for a restart.
    public static void EnsureInitialized()
    {
        if (IsInitialized())
            return;
        if (Flags("skipsetup"))
        {
            throw new InvalidOperationException(
                "skipsetup is set but the system has no account; run Setup() manually or remove the flag");
        }
        Print("[yellow]System is not initialized. Starting setup...[/yellow]");
        Setup();
        if (!IsInitialized())
            throw new InvalidOperationException("setup did not complete; please restart");
    }

    #endregion

    #region Console

    // Never let user input be interpreted as rich markup.  ``\[`` is a literal bracket.
    public static string Escape(string? text)
    {
        if (string.IsNullOrEmpty(text))
            return "";
        return text.Replace("\\", "\\\\", StringComparison.Ordinal).Replace("[", "\\[", StringComparison.Ordinal);
    }

    readonly record struct Style(bool Bold, bool Dim, bool Italic, string? Color);

    static Style ParseStyle(string tag, Style parent)
    {
        var style = parent;
        foreach (var part in tag.Split(' ', StringSplitOptions.RemoveEmptyEntries))
        {
            switch (part.ToLowerInvariant())
            {
                case "bold": style = style with { Bold = true }; break;
                case "dim": style = style with { Dim = true }; break;
                case "italic": style = style with { Italic = true }; break;
                case "green":
                case "red":
                case "yellow":
                case "cyan":
                case "blue":
                case "white":
                case "magenta":
                case "gray":
                case "grey":
                    style = style with { Color = part.ToLowerInvariant() };
                    break;
            }
        }
        return style;
    }

    static string Ansi(Style style)
    {
        var codes = new List<string> { "0" };
        if (style.Bold) codes.Add("1");
        if (style.Dim) codes.Add("2");
        if (style.Italic) codes.Add("3");
        codes.Add(style.Color switch
        {
            "red" => "31",
            "green" => "32",
            "yellow" => "33",
            "blue" => "34",
            "magenta" => "35",
            "cyan" => "36",
            "white" => "37",
            "gray" or "grey" => "90",
            _ => "39",
        });
        return "\u001b[" + string.Join(';', codes) + "m";
    }

    public static string Render(string? text, bool markup = true)
    {
        if (string.IsNullOrEmpty(text) || !markup)
            return text ?? "";
        var sb = new StringBuilder();
        var stack = new Stack<Style>();
        stack.Push(new Style(false, false, false, null));
        for (var i = 0; i < text.Length; i++)
        {
            if (text[i] == '\\' && i + 1 < text.Length && text[i + 1] == '[')
            {
                sb.Append('[');
                i++;
                continue;
            }
            if (text[i] != '[')
            {
                sb.Append(text[i]);
                continue;
            }
            var end = text.IndexOf(']', i + 1);
            if (end < 0)
            {
                sb.Append(text[i]);
                continue;
            }
            var tag = text.Substring(i + 1, end - i - 1);
            i = end;
            if (tag.StartsWith('/'))
            {
                if (stack.Count > 1)
                    stack.Pop();
            }
            else
            {
                stack.Push(ParseStyle(tag, stack.Peek()));
            }
            sb.Append(Ansi(stack.Peek()));
        }
        sb.Append("\u001b[0m");
        return sb.ToString();
    }

    public static void Print(object? message = null, string End = "\n", bool Markup = true, bool Emoji = true)
    {
        // Emoji shortcodes are left alone.  The story already uses real
        // unicode, and the old bug was markup, not emoji expansion.
        _ = Emoji;
        Console.Write(Render(message?.ToString() ?? "", Markup));
        Console.Write(End);
    }

    public static string Input(string prompt = "")
    {
        if (prompt.Length > 0)
            Console.Write(Render(prompt));
        var line = Console.ReadLine();
        if (line == null)
            throw new ShellEof();
        return line;
    }

    public static string? ReadPassword(string prompt)
    {
        Console.Write(Render(prompt));
        if (Console.IsInputRedirected)
        {
            var redirected = Console.ReadLine();
            return redirected;
        }
        var sb = new StringBuilder();
        while (true)
        {
            ConsoleKeyInfo key;
            try
            {
                key = Console.ReadKey(intercept: true);
            }
            catch (InvalidOperationException)
            {
                return Console.ReadLine();
            }
            if (key.Key == ConsoleKey.Enter)
            {
                Console.WriteLine();
                return sb.ToString();
            }
            if (key.Key == ConsoleKey.C && key.Modifiers.HasFlag(ConsoleModifiers.Control))
            {
                Console.WriteLine();
                return null;
            }
            if (key.Key == ConsoleKey.D && key.Modifiers.HasFlag(ConsoleModifiers.Control) && sb.Length == 0)
            {
                Console.WriteLine();
                return null;
            }
            if (key.Key == ConsoleKey.Backspace)
            {
                if (sb.Length > 0)
                    sb.Length--;
                continue;
            }
            if (!char.IsControl(key.KeyChar))
                sb.Append(key.KeyChar);
        }
    }

    #endregion

    #region Functions

    // Create a progress counter.  The Python version kept its enlighten
    // manager alive on the bar so CommonProcessLoop could stop it.
    public static ProgressBar Process(string desc, int total = 100, string unit = "items")
        => new(total, desc, unit);

    // Calculate an unsalted MD5 hex digest (legacy interface).
    public static string Md5(string text)
        => Convert.ToHexString(MD5.HashData(Encoding.UTF8.GetBytes(text))).ToLowerInvariant();

    // Hash a password with scrypt and return a self-describing string.
    public static string HashPassword(string password, string salt)
    {
        var raw = SCrypt.Generate(
            Encoding.UTF8.GetBytes(password),
            Encoding.UTF8.GetBytes(salt),
            1 << 14,
            8,
            1,
            32);
        return "scrypt$" + Convert.ToHexString(raw).ToLowerInvariant();
    }

    // Verify password against a stored hash (scrypt or legacy MD5).
    public static bool VerifyPassword(string password, string stored, string salt)
    {
        if (stored.StartsWith("scrypt$", StringComparison.Ordinal))
        {
            var candidate = HashPassword(password, salt);
            return CryptographicOperations.FixedTimeEquals(
                Encoding.UTF8.GetBytes(candidate),
                Encoding.UTF8.GetBytes(stored));
        }
        if (stored.Length == 32)
        {
            var legacy = Md5(password + salt);
            return CryptographicOperations.FixedTimeEquals(
                Encoding.UTF8.GetBytes(legacy),
                Encoding.UTF8.GetBytes(stored));
        }
        return false;
    }

    // Return a six digit number (legacy helper).
    public static int RandomNum() => Random.Shared.Next(100000, 1000000);

    public static void Sleep(double seconds)
    {
        if (seconds <= 0)
            return;
        Thread.Sleep(TimeSpan.FromSeconds(seconds));
    }

    /*
    Run a progress loop.

    Both callbacks are optional; the old implementation compared
    ``type(x) != None`` which is always true and crashed on the defaults.
    */
    public static void CommonProcessLoop(
        ProgressBar pbar,
        int tries = 100,
        double delay = 0.09,
        Action<int>? whileDo = null,
        Action? callback = null)
    {
        try
        {
            for (var i = 0; i < tries; i++)
            {
                Sleep(delay);
                whileDo?.Invoke(i);
                pbar.Update();
            }
            callback?.Invoke();
        }
        finally
        {
            try { pbar.Close(); } catch { /* closing a bar is best-effort */ }
        }
    }

    #endregion

    #region Shared progress / auth helpers

    /*
    Prompt for a password once.

    Returns the typed password, or null on interrupt/EOF.
    */
    public static string? AskPasswordOnce(
        (string Username, string PasswordHash, string Hostname, string Salt)? userinfo = null,
        string? requirer = "sudo",
        object? prompt = null)
    {
        var info = userinfo ?? ReadUserInfo();
        string text;
        if (prompt == null)
        {
            text = requirer is not null && requirer != "[No Requirer]"
                ? $"{requirer}: {info.Username}'s password: "
                : $"{info.Username}'s password: ";
        }
        else if (prompt is Func<string, string> builder)
        {
            text = builder(info.Username);
        }
        else
        {
            text = prompt.ToString() ?? "";
        }
        try
        {
            return ReadPassword(text);
        }
        catch (ShellInterrupt)
        {
            Print();
            return null;
        }
        catch (ShellEof)
        {
            Print();
            return null;
        }
    }

    /*
    Low-level password prompt/verify helper.

    userinfo: (username, password hash, hostname, salt); read from
    flags/userinfo when omitted.
    requirer: prefix shown before the password prompt.  null or
    "[No Requirer]" shows only ``<username>'s password: ``.
    attempts: maximum number of tries.
    prompt: custom prompt string, or a function taking the username.
    Returns true on success, false on wrong password/interrupt/EOF.

    ``FastUtil.Login`` is the full-featured backend (adds lockout when a
    virtual file system is available).  For compatibility, ``Login`` is
    also an alias of this function.
    */
    public static bool AskPass(
        (string Username, string PasswordHash, string Hostname, string Salt)? userinfo = null,
        string? requirer = "sudo",
        int attempts = 3,
        object? prompt = null)
    {
        var info = userinfo ?? ReadUserInfo();
        var prefix = requirer is not null && requirer != "[No Requirer]" ? $"{requirer}: " : "";
        for (var i = 0; i < Math.Max(1, attempts); i++)
        {
            var password = AskPasswordOnce(info, requirer, prompt);
            if (password == null)
                return false;
            if (VerifyPassword(password, info.PasswordHash, info.Salt))
                return true;
            Print($"{prefix}incorrect password. please try again.");
        }
        Print($"{prefix}too many incorrect password attempts.");
        return false;
    }

    // Low-level alias; full-featured login lives in FastUtil.
    public static bool Login(
        (string Username, string PasswordHash, string Hostname, string Salt)? userinfo = null,
        string? requirer = "sudo",
        int attempts = 3,
        object? prompt = null)
        => AskPass(userinfo, requirer, attempts, prompt);

    #endregion

    #region Parts

    // First-boot setup: collect user info and write the credential files.
    public static void Setup()
    {
        if (RunInjects("before_setup").Handled)
            return;

        void SetupPhase2(int i)
        {
            if (i == 20)
            {
                Clear();
                Print("\n[cyan]Second[/cyan], setup your hardwares.");
                Print("Eyes Service: [gray]<disabled>[/gray]");
                Print("Nervous Service: [gray]<disabled>[/gray]");
                Print("No services need to setup.");
            }
            else if (i == 50)
            {
                Clear();
                Print("\n[cyan]Third[/cyan], recovery from backups.");
                Print("Backups     | Time | Recoverable | Select");
                Print("<No backups>");
                Print("");
                Print("No backups found or recoverable.");
            }
            else if (i == 70)
            {
                Clear();
                Print("\n[cyan]Fourth[/cyan], write configuration.");
                Print("Please hold on.");
            }
            else if (i == 99)
            {
                Clear();
            }
        }

        void SetupPhase3()
        {
            Clear();
            Print("\n[cyan]Fifth[/cyan], set your personal informations.");
            Print("Please input them.");
            var username = Input("Your username: ").Trim();
            var password = ReadPassword("Password (Hidden): ") ?? "";
            var hostname = Input("Your hostname: ").Trim();
            if (!ValidComponent(username))
                throw new ArgumentException("invalid username");
            if (password.Length == 0)
                throw new ArgumentException("password must not be empty");
            if (!ValidComponent(hostname))
                throw new ArgumentException("invalid hostname");
            var salt = Convert.ToHexString(RandomNumberGenerator.GetBytes(16)).ToLowerInvariant();
            var passwordHash = HashPassword(password, salt);

            MkFlag("setuped", "success");
            AtomicWrite(
                Path.Combine("flags", "userinfo"),
                string.Join('\n', new[] { username, passwordHash, hostname, salt, "" }));
            // New installations ask for the password before opening the shell.
            // Existing installations without this flag keep booting directly.
            MkFlag("login_required");

            Sleep(2);
            Print("\n🎉 All configuration completed!");
            Print("- File writed.");
            Print("- Please restart to apply.");
            Print();
            Input("[dim]Enter to continue[/dim]> ");
            throw new SetupFinished();
        }

        Clear();
        Print("\n[green]Welcome to HumanOS![/green]");
        Print("This is a setup for you to initialize this system.");
        Print("Thank you for your choose.");
        Print();
        Print("[cyan]First[/cyan], let's setup your machine.");
        Print("");
        Print("Detected hard / memory drives");
        Print("    - /dev/sda1 1024PB used 369PB (B)");
        Print("    - /dev/sda2 2048PB used 0PB   (X)");
        Print("[italic](B) Bootable Flag; (X) Selecting; ( ) Unselected[/italic]");
        Print("");
        CommonProcessLoop(Process("Auto Config..."), whileDo: SetupPhase2, callback: SetupPhase3);
    }

    #endregion

    #region Pre-init texts

    // Print the boot text.  Called from Init, not at import time.
    public static void Preload()
    {
        if (Flags("skipload"))
            return;
        if (RunInjects("before_load").Handled)
            return;
        var path = Path.Combine("texts", "initpre.txt");
        if (!File.Exists(path))
            return;
        foreach (var line in File.ReadAllLines(path))
        {
            Print($"[green]{Escape(line.Trim())}[/green]");
            Sleep(0.04);
        }
        Sleep(1);
        Console.WriteLine(".");
        Sleep(1);
        Console.WriteLine(".");
        Sleep(2);
    }

    #endregion

    #region Shell Pre

    // Welcome information.
    public static void Init()
    {
        InstallExcepthook();
        EnsureLogging();
        LogInfo("init: welcome sequence started");
        Clear();
        Preload();
        if (RunInjects("before_shell_pre").Handled)
            return;

        Print("[green]Welcome to HumanOS [/green]([cyan]v7.2.14-nature5-5-nature[/cyan]) !");
        Print();
        Print("[yellow][!][/yellow] [red]Warnings to you[/red]");
        Print("    - This mode is for [bold]EMERGENCY[/bold] use. If you entered this mode as yourself, please quit ASAP.\n    - If you entered this mode without your any actions, please read recovery documents.");
        Print();
        Print("Type 'help' for all commands.");
        Print();
        EnsureInitialized();
    }

    #endregion

    #region Main While

    /*
    Run the doas shell.

    auth: force authentication on/off; null means "require it when the
    login_required flag exists".
    Returns true when the session ended normally, false on auth failure.
    */
    public static bool MainWhile(bool? auth = null)
    {
        InstallExcepthook();
        EnsureLogging();
        if (!IsInitialized())
            EnsureInitialized();
        var (username, passwordHash, hostname, salt) = ReadUserInfo();
        if (auth == null)
            auth = Flags("login_required");
        if (auth.Value && !AskPass((username, passwordHash, hostname, salt)))
        {
            Print("Access denied.");
            LogWarning("authentication failed for user=%s", username);
            return false;
        }

        var directory = "~";
        var prompt = $"{Escape(username)}@{Escape(hostname)}:{Escape(directory)}$ ";
        LogInfo("shell session started user=%s host=%s cwd=%s", username, hostname, Directory.GetCurrentDirectory());

        try
        {
            while (true)
            {
                // ``save.DebugSwitch`` can be toggled at runtime; re-check every
                // loop so debugger > ea DebugSwitch true starts logging at once.
                EnsureLogging();
                RunInjects("while_head");
                RunInjects("userinfo", username, passwordHash, hostname, salt);
                RunInjects("getdir", directory);

                var patchedDirectory = RunPatcher("directory_patcher", directory);
                directory = patchedDirectory?.ToString() ?? "";
                var patchedPrompt = RunPatcher(
                    "prompt_patcher",
                    prompt,
                    (username, passwordHash, hostname, salt),
                    directory);
                prompt = patchedPrompt?.ToString() ?? "";

                string ipt;
                try
                {
                    ipt = Input(prompt);
                }
                catch (Exception ex) when (ex is ShellInterrupt or ShellEof)
                {
                    RunInjects("before_quit");
                    Print("\nLogging out...");
                    LogInfo("shell session ended by interrupt/EOF");
                    return true;
                }

                if (string.IsNullOrWhiteSpace(ipt))
                    continue;
                if (ipt.Trim().Equals("exit", StringComparison.OrdinalIgnoreCase))
                {
                    RunInjects("before_quit");
                    Print("\nLogging out...");
                    LogInfo("shell session ended by exit command");
                    return true;
                }

                LogInfo("command: %s", ipt);
                var report = RunInjects("after_enter", ipt);
                if (report.Cancelled)
                {
                    LogInfo("command cancelled by after_enter inject");
                    continue;
                }

                var cmd = new Command(ipt);
                cmd.Parse();
                if (cmd.ParseError != null)
                {
                    Print(Escape(cmd.ParseError));
                    LogWarning("command parse error: %s", cmd.ParseError);
                    continue;
                }

                RunInjects("before_execute", cmd);
                List<Arguments> returns;
                try
                {
                    returns = cmd.Execute();
                }
                catch (MissingArgument)
                {
                    Print($"{Escape(cmd.Head)}: arguments not enough. May you can use `{Escape(cmd.Head)} help` for information");
                    LogWarning("command '%s' is missing an argument", cmd.Head);
                    continue;
                }
                LogInfo("command '%s' finished with %s result(s)", ipt, returns.Count);
                RunInjects("after_execute", cmd, returns);
            }
        }
        catch (Exception ex) when (ex is ShellInterrupt or ShellEof)
        {
            RunInjects("before_quit");
            Print("\nLogging out...");
            LogInfo("shell session ended by interrupt/EOF");
            return true;
        }
        catch (Exception exc)
        {
            LogException("unhandled exception in main_while", exc);
            CrashExit(exc, $"main_while user='{username}' host='{hostname}'");
            return false;
        }
    }

    #endregion
}
