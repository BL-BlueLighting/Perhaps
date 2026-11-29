/*
doas -su mylife.root
Pacman-flavoured command line for the package manager.

This is the part that mirrors the story's MPM command surface:

    mpm {-h --help}
    mpm {-V --version}
    mpm {-D --database} <options> <package>
    mpm {-F --files}    [options] [file]
    mpm {-Q --query}    [options] [package]
    mpm {-R --remove}   [options] <package>
    mpm {-S --sync}     [options] [package]
    mpm {-T --deptest}  [options] [package]
    mpm {-U --upgrade}  [options] <file>

The controller is extensible: AddAction("X", handler) registers a new
operation.  A handler receives CliRequest and returns an integer exit code.

btw i study British English
*/

namespace Perhaps.Pm;

public sealed class CliRequest
{
    public string? Action { get; set; }
    public List<string> Targets { get; } = new();
    public HashSet<string> Options { get; } = new(StringComparer.Ordinal);
    public HashSet<string> LongOptions { get; } = new(StringComparer.Ordinal);
    public bool Help { get; set; }
    public bool Version { get; set; }

    public bool Has(params string[] names)
        => names.Any(name => Options.Contains(name) || LongOptions.Contains(name));
}

public class CliParseError : Exception
{
    public CliParseError(string message) : base(message) { }
}

public class CliController
{
    public const string PmVersion = "1.0.0";

    static readonly HashSet<char> ActionShort = new("QSRUTDF".ToCharArray());
    static readonly Dictionary<string, string> ActionLong = new(StringComparer.Ordinal)
    {
        ["query"] = "Q",
        ["sync"] = "S",
        ["remove"] = "R",
        ["upgrade"] = "U",
        ["deptest"] = "T",
        ["database"] = "D",
        ["files"] = "F",
    };
    static readonly Dictionary<char, string> ShortOptions = new()
    {
        ['i'] = "info", ['l'] = "list", ['o'] = "owner", ['s'] = "search",
        ['q'] = "quiet", ['c'] = "cascade", ['d'] = "deps", ['t'] = "unrequired",
        ['e'] = "explicit", ['g'] = "groups", ['p'] = "print", ['y'] = "refresh",
        ['u'] = "sysupgrade", ['n'] = "nosave", ['w'] = "downloadonly",
        ['k'] = "check", ['v'] = "verbose", ['f'] = "force",
    };
    static readonly Dictionary<string, string> LongOptions = new(StringComparer.Ordinal)
    {
        ["info"] = "info", ["list"] = "list", ["owner"] = "owner", ["search"] = "search",
        ["quiet"] = "quiet", ["cascade"] = "cascade", ["clean"] = "clean", ["deps"] = "deps",
        ["unrequired"] = "unrequired", ["explicit"] = "explicit", ["groups"] = "groups",
        ["print"] = "print", ["refresh"] = "refresh", ["sysupgrade"] = "sysupgrade",
        ["unneeded"] = "unneeded", ["nosave"] = "nosave", ["downloadonly"] = "downloadonly",
        ["check"] = "check", ["verbose"] = "verbose", ["force"] = "force",
        ["needed"] = "needed", ["recursive"] = "recursive", ["noconfirm"] = "noconfirm",
        ["asdeps"] = "asdeps", ["asexplicit"] = "asexplicit", ["dbonly"] = "dbonly",
    };

    public PackageManager Manager { get; }
    public string Name { get; }
    public Dictionary<string, Func<CliRequest, int>> Actions { get; } = new(StringComparer.Ordinal);

    public CliController(PackageManager manager, string name = "mpm")
    {
        Manager = manager;
        Name = name;
        Actions["Q"] = Query;
        Actions["S"] = Sync;
        Actions["R"] = Remove;
        Actions["U"] = Upgrade;
        Actions["T"] = DepTest;
        Actions["D"] = DatabaseOp;
        Actions["F"] = Files;
    }

    // Register a custom one-letter operation (e.g. "X").
    public void AddAction(string action, Func<CliRequest, int> handler)
    {
        if (action.Length != 1)
            throw new ArgumentException("action must be a single character");
        Actions[action] = handler;
    }

    protected void Error(string message) => Base.Print($"[red]error:[/red] {Base.Escape(message)}");
    protected void Warning(string message) => Base.Print($"[yellow]warning:[/yellow] {Base.Escape(message)}");

    public virtual void PrintHelp()
    {
        Base.Print(
            "Usage: " + Name + " <operation> [...]\n" +
            "Operations:\n" +
            "    " + Name + " {-h --help}\n" +
            "    " + Name + " {-V --version}\n" +
            "    " + Name + " {-D --database} <options> <package>\n" +
            "    " + Name + " {-F --files}    [options] [file]\n" +
            "    " + Name + " {-Q --query}    [options] [package]\n" +
            "    " + Name + " {-R --remove}   [options] <package>\n" +
            "    " + Name + " {-S --sync}     [options] [package]\n" +
            "    " + Name + " {-T --deptest}  [options] [package]\n" +
            "    " + Name + " {-U --upgrade}  [options] <file>\n" +
            "\n" +
            "Common options:\n" +
            "    -i, --info          show package information\n" +
            "    -l, --list          list files\n" +
            "    -o, --owner         show owner of a file\n" +
            "    -s, --search        search by name/description\n" +
            "    -q, --quiet         minimal output\n" +
            "    -y, --refresh       refresh repositories\n" +
            "    -u, --sysupgrade    upgrade installed packages (with -S)\n" +
            "    -c, --cascade       remove dependents too (with -R)\n" +
            "    -n, --nosave        do not save the local database\n" +
            "    -t, --unrequired    list packages not required by anything\n" +
            "    -e, --explicit      explicit packages only\n" +
            "    -d, --deps          dependency packages only\n" +
            "    -g, --groups        list groups\n" +
            "    -k, --check         check integrity\n" +
            "    --needed            skip reinstall of up-to-date packages\n" +
            "    --asdeps            mark packages as dependencies\n" +
            "    --asexplicit        mark packages as explicit\n" +
            "\n" +
            "Use '" + Name + " {-h --help}' together with an operation for more options.\n",
            Markup: false);
    }

    public virtual void PrintVersion()
    {
        Base.Print($"Memory Package Manager {PmVersion} - Perhaps PM");
        Base.Print("(c) Copyright BL.BlueLighting / Perhaps Framework");
    }

    public static CliRequest ParseArgs(IReadOnlyList<string> argv, ISet<string>? extraActions = null)
    {
        var request = new CliRequest();
        var positionalOnly = false;
        foreach (var token in argv)
        {
            if (positionalOnly)
            {
                request.Targets.Add(token);
                continue;
            }
            if (token == "--")
            {
                positionalOnly = true;
                continue;
            }
            if (token is "-h" or "--help")
            {
                request.Help = true;
                continue;
            }
            if (token is "-V" or "--version")
            {
                request.Version = true;
                continue;
            }
            if (token.StartsWith("--", StringComparison.Ordinal))
            {
                var body = token[2..];
                var eq = body.IndexOf('=');
                var name = eq < 0 ? body : body[..eq];
                if (ActionLong.TryGetValue(name, out var action))
                {
                    if (request.Action != null && request.Action != action)
                        throw new CliParseError("only one operation may be used at a time");
                    request.Action = action;
                }
                else if (LongOptions.TryGetValue(name, out var option))
                {
                    request.LongOptions.Add(option);
                    request.Options.Add(option);
                }
                else if (name == "help")
                    request.Help = true;
                else if (name == "version")
                    request.Version = true;
                else
                    throw new CliParseError($"invalid option '--{name}'");
                continue;
            }
            if (token.StartsWith('-') && token.Length > 1)
            {
                foreach (var ch in token[1..])
                {
                    var asText = ch.ToString();
                    var allowed = ActionShort.Contains(ch) || (extraActions?.Contains(asText) ?? false);
                    if (allowed)
                    {
                        if (request.Action != null && request.Action != asText)
                            throw new CliParseError("only one operation may be used at a time");
                        request.Action = asText;
                    }
                    else if (ShortOptions.TryGetValue(ch, out var option))
                    {
                        request.Options.Add(option);
                    }
                    else if (ch == 'h')
                        request.Help = true;
                    else if (ch == 'V')
                        request.Version = true;
                    else
                        throw new CliParseError($"invalid option '-{ch}'");
                }
                continue;
            }
            request.Targets.Add(token);
        }
        Normalize(request);
        return request;
    }

    // Give context-dependent short options their pacman meaning.
    static void Normalize(CliRequest request)
    {
        if (request.Action == "R")
        {
            if (request.Options.Remove("search"))
                request.Options.Add("recursive");
            if (request.Options.Remove("sysupgrade"))
                request.Options.Add("unneeded");
        }
        else if (request.Action == "S")
        {
            if (request.Options.Remove("cascade"))
                request.Options.Add("clean");
        }
    }

    public int Run(IReadOnlyList<string> argv)
    {
        CliRequest request;
        try
        {
            request = ParseArgs(argv, Actions.Keys.ToHashSet());
        }
        catch (CliParseError exc)
        {
            Error(exc.Message);
            return 1;
        }
        if (request.Help)
        {
            PrintHelp();
            return 0;
        }
        if (request.Version)
        {
            PrintVersion();
            return 0;
        }
        if (request.Action == null)
        {
            PrintHelp();
            return 0;
        }
        if (!Actions.TryGetValue(request.Action, out var action))
        {
            Error($"operation '{request.Action}' is not available");
            return 1;
        }
        try
        {
            return action(request);
        }
        catch (PackageError exc)
        {
            Error(exc.Message);
            return 1;
        }
        catch (FileNotFoundException exc)
        {
            Error(exc.Message);
            return 1;
        }
    }

    void ShowPackage(Package package, string repository = "")
    {
        var prefix = repository.Length > 0 ? repository + "/" : "";
        Base.Print($"[bold cyan]{prefix}{package.Name} {package.Version}[/bold cyan]");
        if (package.Description.Length > 0)
            Base.Print("    " + Base.Escape(package.Description));
        if (package.Author.Length > 0)
            Base.Print("    Author: " + Base.Escape(package.Author));
        if (package.Date.Length > 0)
            Base.Print("    Date: " + Base.Escape(package.Date));
        if (package.Depends.Count > 0)
            Base.Print("    Depends: " + string.Join(", ", package.Depends.Select(Base.Escape)));
        if (package.Commands.Count > 0)
            Base.Print("    Commands: " + string.Join(", ", package.Commands.Select(Base.Escape)));
    }

    void ShowInstalled(PackageRecord record)
    {
        var package = record.Package;
        Base.Print($"[bold cyan]{package.Name} {package.Version}[/bold cyan]");
        if (package.Description.Length > 0)
            Base.Print("    " + Base.Escape(package.Description));
        Base.Print($"    Reason: {record.Reason}");
        if (record.InstallDate.Length > 0)
            Base.Print("    Installed: " + Base.Escape(record.InstallDate));
        if (record.RequiredBy.Count > 0)
            Base.Print("    Required by: " + string.Join(", ", record.RequiredBy.OrderBy(item => item)));
    }

    int Report(TransactionResult result)
    {
        foreach (var problem in result.Problems)
            Error(problem);
        if (result.RolledBack)
            Warning("transaction rolled back");
        foreach (var packageId in result.Installed)
            Base.Print($":: installed {Base.Escape(packageId)}");
        foreach (var packageId in result.Removed)
            Base.Print($":: removed {Base.Escape(packageId)}");
        return result.Success ? 0 : 1;
    }

    public int Query(CliRequest request)
    {
        var database = Manager.Database;
        if (request.Has("owner"))
        {
            if (request.Targets.Count == 0)
            {
                Error("no file specified");
                return 1;
            }
            var result = 0;
            foreach (var path in request.Targets)
            {
                var owner = Manager.Owner(path);
                if (owner == null)
                {
                    Error($"no package owns {path}");
                    result = 1;
                }
                else
                {
                    Base.Print($"{owner.Package.Name} {owner.Package.Version} owns {path}");
                }
            }
            return result;
        }
        if (request.Has("search"))
        {
            foreach (var record in database.Search(string.Join(' ', request.Targets)))
                Base.Print(request.Has("quiet") ? record.Package.Name : $"{record.Package.Name} {record.Package.Version}");
            return 0;
        }
        if (request.Has("info"))
        {
            if (request.Targets.Count == 0)
            {
                foreach (var record in database.Installed.Values)
                    ShowInstalled(record);
                return 0;
            }
            var result = 0;
            foreach (var target in request.Targets)
            {
                var record = database.FindByName(target);
                if (record == null)
                {
                    Error($"package not found: {target}");
                    result = 1;
                }
                else
                {
                    ShowInstalled(record);
                }
            }
            return result;
        }
        var records = database.Installed.Values.ToList();
        if (request.Has("explicit"))
            records = records.Where(record => record.Reason == "explicit").ToList();
        if (request.Has("deps"))
            records = records.Where(record => record.Reason == "dependency").ToList();
        if (request.Has("unrequired"))
            records = database.Orphans();
        if (request.Targets.Count > 0)
        {
            var wanted = request.Targets.ToHashSet();
            records = records.Where(record => wanted.Contains(record.Package.Id) || wanted.Contains(record.Package.Name)).ToList();
        }
        records.Sort((a, b) => string.CompareOrdinal(a.Package.Name, b.Package.Name));
        foreach (var record in records)
            Base.Print(request.Has("quiet") ? record.Package.Name : $"{record.Package.Name} {record.Package.Version}");
        return 0;
    }

    public int Sync(CliRequest request)
    {
        if (request.Has("refresh"))
        {
            Manager.Refresh();
            if (request.Targets.Count == 0 && !request.Has("sysupgrade"))
                return 0;
        }
        if (request.Has("clean"))
        {
            Base.Print(":: no cache to clean");
            return 0;
        }
        if (request.Has("sysupgrade"))
            return Report(Manager.Upgrade(request.Has("force")));
        if (request.Has("search"))
        {
            var query = string.Join(' ', request.Targets);
            if (query.Length == 0)
            {
                Error("no search query specified");
                return 1;
            }
            foreach (var (repository, package) in Manager.Search(query))
            {
                if (request.Has("quiet"))
                    Base.Print(package.Name);
                else
                {
                    Base.Print($"{repository.Name}/{package.Name} {package.Version}");
                    if (package.Description.Length > 0)
                        Base.Print("    " + Base.Escape(package.Description));
                }
            }
            return 0;
        }
        if (request.Has("info"))
        {
            if (request.Targets.Count == 0)
            {
                Error("no package specified");
                return 1;
            }
            var status = 0;
            foreach (var target in request.Targets)
            {
                var found = Manager.FindAvailable(target);
                if (found == null)
                {
                    var record = Manager.FindInstalled(target);
                    if (record == null)
                    {
                        Error($"package not found: {target}");
                        status = 1;
                    }
                    else
                    {
                        ShowInstalled(record);
                    }
                }
                else
                {
                    ShowPackage(found.Value.Package, found.Value.Repo.Name);
                }
            }
            return status;
        }
        if (request.Targets.Count == 0)
        {
            Error("no targets specified");
            return 1;
        }
        return Report(Manager.Install(request.Targets, needed: request.Has("needed"), allowDowngrade: request.Has("force"), save: !request.Has("nosave")));
    }

    public int Remove(CliRequest request)
    {
        var targets = request.Targets.ToList();
        if (request.Has("unneeded") && targets.Count == 0)
        {
            targets = Manager.Database.Orphans().Select(record => record.Id).ToList();
            if (targets.Count == 0)
            {
                Base.Print(":: nothing to remove");
                return 0;
            }
        }
        if (targets.Count == 0)
        {
            Error("no targets specified");
            return 1;
        }
        return Report(Manager.Remove(targets, cascade: request.Has("cascade"), recursive: request.Has("recursive"), save: !request.Has("nosave")));
    }

    public int Upgrade(CliRequest request)
    {
        if (request.Targets.Count == 0)
        {
            Error("no package file specified");
            return 1;
        }
        var status = 0;
        foreach (var path in request.Targets)
        {
            try
            {
                status = Math.Max(status, Report(Manager.InstallFile(path, save: !request.Has("nosave"))));
            }
            catch (PackageError exc)
            {
                Error(exc.Message);
                status = 1;
            }
        }
        return status;
    }

    public int DepTest(CliRequest request)
    {
        var missing = new List<string>();
        if (request.Targets.Count == 0)
        {
            missing = Manager.CheckDependencies();
        }
        else
        {
            foreach (var target in request.Targets)
            {
                var record = Manager.Database.FindByName(target);
                Package? package = record?.Package;
                if (package == null)
                {
                    var found = Manager.FindAvailable(target);
                    package = found?.Package;
                }
                if (package == null)
                {
                    missing.Add($"target not found: {target}");
                    continue;
                }
                foreach (var dependency in package.Dependencies)
                {
                    if (Manager.Database.FindSatisfier(dependency) == null)
                        missing.Add($"{package.Name}: {dependency.ToText()}");
                }
            }
        }
        foreach (var problem in missing)
            Base.Print(problem);
        return missing.Count > 0 ? 1 : 0;
    }

    public int DatabaseOp(CliRequest request)
    {
        if (request.Has("check"))
        {
            var problems = Manager.Validate();
            foreach (var problem in problems)
                Error(problem);
            return problems.Count > 0 ? 1 : 0;
        }
        if (request.Has("asdeps") || request.Has("asexplicit"))
        {
            var reason = request.Has("asdeps") ? "dependency" : "explicit";
            if (request.Targets.Count == 0)
            {
                Error("no package specified");
                return 1;
            }
            var result = 0;
            foreach (var target in request.Targets)
            {
                var record = Manager.Database.FindByName(target);
                if (record == null)
                {
                    Error($"package not found: {target}");
                    result = 1;
                    continue;
                }
                Manager.Database.SetReason(record.Id, reason);
            }
            Manager.Save();
            return result;
        }
        PrintHelp();
        return 0;
    }

    public int Files(CliRequest request)
    {
        if (request.Has("owner"))
        {
            if (request.Targets.Count == 0)
            {
                Error("no file specified");
                return 1;
            }
            var result = 0;
            foreach (var path in request.Targets)
            {
                var record = Manager.Owner(path);
                if (record == null)
                {
                    Error($"no package owns {path}");
                    result = 1;
                }
                else
                {
                    Base.Print($"{record.Package.Name} {record.Package.Version} owns {path}");
                }
            }
            return result;
        }
        if (request.Has("search"))
        {
            var query = string.Join(' ', request.Targets);
            if (query.Length == 0)
            {
                Error("no search query specified");
                return 1;
            }
            foreach (var pair in Manager.Database.FileOwners.OrderBy(item => item.Key, StringComparer.Ordinal))
            {
                if (pair.Key.Contains(query, StringComparison.Ordinal))
                    Base.Print($"{pair.Value} {pair.Key}");
            }
            return 0;
        }
        if (request.Has("list"))
        {
            foreach (var pair in Manager.Database.FileOwners.OrderBy(item => item.Key, StringComparer.Ordinal))
                Base.Print($"{pair.Value} {pair.Key}");
            return 0;
        }
        PrintHelp();
        return 0;
    }
}
