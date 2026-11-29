/*
doas -su mylife.root
MPM compatibility facade.

The story's original MPMManager was a tiny dict holder:

- packages: package id -> metadata
- registrys: package id -> declared command names
- CheckRegistry: verify declared commands exist

Real MPM registries also contain story-only command names that are never
implemented ("models", "systemutil", ...).  This facade therefore treats
missing registrations as informational by default; only strict=true
raises UnregisteredCommand.

FAQ♂
*/

namespace Perhaps.Pm;

public class MpmManager : PackageManager
{
    // Story-compatible view over the new package manager.

    public MpmManager(IPackageStore? store = null) : base(store: store) { }

    public Dictionary<string, Dictionary<string, object?>> Packages
    {
        get
        {
            var result = new Dictionary<string, Dictionary<string, object?>>(StringComparer.Ordinal);
            foreach (var (repository, package) in Repositories.AllPackages())
                result[package.Id] = Metadata(package, repository.Name);
            foreach (var record in Database.Installed.Values)
                result[record.Id] = Metadata(record.Package, "local");
            return result;
        }
    }

    public Dictionary<string, List<string>> Registrys
    {
        get
        {
            var result = new Dictionary<string, List<string>>(StringComparer.Ordinal);
            foreach (var (_, package) in Repositories.AllPackages())
                result[package.Id] = package.Commands.ToList();
            foreach (var record in Database.Installed.Values)
                result[record.Id] = record.Package.Commands.ToList();
            return result;
        }
    }

    static Dictionary<string, object?> Metadata(Package package, string repository)
    {
        return new Dictionary<string, object?>
        {
            ["Name"] = package.Name,
            ["Version"] = package.Version,
            ["Author"] = package.Author,
            ["Date"] = package.Date,
            ["Description"] = package.Description,
            ["Depends"] = package.Depends.ToList(),
            ["Provides"] = package.Provides.ToList(),
            ["Repository"] = repository.Length > 0 ? repository : package.Repository,
        };
    }

    /*
    Return declared commands that are not registered in the shell.

    Missing names are normally story-only fakes, so this is not an error
    unless strict is true.
    */
    public List<string> CheckRegistry(bool strict = false)
    {
        var missing = new List<(string PackageId, string Command)>();
        foreach (var (packageId, commands) in Registrys)
        {
            foreach (var command in commands)
            {
                if (!Base.Registry.ContainsKey(command))
                    missing.Add((packageId, command));
            }
        }
        if (strict && missing.Count > 0)
        {
            var rendered = string.Join(", ", missing.Select(item => $"{item.PackageId}:{item.Command}"));
            throw new UnregisteredCommand("Package command(s) did not register: " + rendered);
        }
        return missing.Select(item => item.Command).ToList();
    }

    // Story-style wrapper; lenient by default.  Returns true, like the Python one.
    public bool CheckRegistryCamel(bool strict = false)
    {
        CheckRegistry(strict);
        return true;
    }

    // Import the story's MPM dicts as an ordinary repository.
    public Repository AddMpmPackages(
        IReadOnlyDictionary<string, Dictionary<string, object?>> packages,
        IReadOnlyDictionary<string, List<string>>? registrys = null,
        string repository = "mpm")
    {
        var parsed = new Dictionary<string, Package>();
        foreach (var (packageId, metadata) in packages)
        {
            var package = Package.FromDict(metadata, packageId);
            if (registrys != null && registrys.TryGetValue(packageId, out var commands))
                package.Commands = commands.ToList();
            package.Repository = repository;
            parsed[package.Id] = package;
        }
        var repo = new Repository(repository, parsed, priority: 100);
        Repositories.Add(repo);
        Store.SaveRepository(repo);
        return repo;
    }

    public static MpmManager FromMpm(
        IReadOnlyDictionary<string, Dictionary<string, object?>> packages,
        IReadOnlyDictionary<string, List<string>>? registrys = null)
    {
        var manager = new MpmManager();
        manager.AddMpmPackages(packages, registrys);
        return manager;
    }
}
