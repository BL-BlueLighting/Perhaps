/*
doas -su mylife.root
Package manager facade.

PackageManager wires together the database, repositories and the store.
Everything that the Python facade let you replace is still a constructor
argument here: database, repositories, store.

The default manager is quiet.  Call Load when you want to read persisted
state, and Save after changes.

Dear user, I am your package manager. 😎
(以防你不知道这句话我其实想模仿破壁人来着)

Nothing is auto-registered on import.  A game wires the shell command
itself, same as ``pm.register_commands("mpm")``.
*/

namespace Perhaps.Pm;

public class PackageManager
{
    public PackageDatabase Database { get; }
    public RepositorySet Repositories { get; }
    public IPackageStore Store { get; }
    public bool AllowUnownedOverwrite { get; }

    public PackageManager(
        PackageDatabase? database = null,
        RepositorySet? repositories = null,
        IPackageStore? store = null,
        bool allowUnownedOverwrite = false)
    {
        Database = database ?? new PackageDatabase();
        Repositories = repositories ?? new RepositorySet();
        // Python's default backend is the virtual file system.  MemoryStore
        // is what you pass when you want the manager with no HumanOS disk.
        Store = store ?? new VirtualFsStore();
        AllowUnownedOverwrite = allowUnownedOverwrite;
    }

    public void Load()
    {
        var data = Store.LoadLocal();
        _ = data;
        foreach (var name in Store.RepositoryNames())
        {
            var raw = Store.LoadRepository(name);
            if (raw == null)
                continue;
            if (raw.TryGetValue("name", out var repoName) && raw.TryGetValue("packages", out var packagesObj) && packagesObj is Dictionary<string, object?> packages)
            {
                var parsed = new Dictionary<string, Package>();
                foreach (var pair in packages)
                {
                    if (pair.Value is Dictionary<string, object?> body)
                        parsed[pair.Key] = Package.FromDict(body, pair.Key);
                }
                var priority = raw.TryGetValue("priority", out var p) ? Convert.ToInt32(p) : 0;
                Repositories.Add(new Repository(repoName?.ToString() ?? name, parsed, priority));
            }
        }
    }

    public void Save()
    {
        Store.SaveLocal(Database.ToDict());
        foreach (var repository in Repositories.Repositories.Values)
            Store.SaveRepository(repository);
    }

    public Package AddPackage(Package package, string repository = "local", int priority = 50, bool persist = true)
    {
        if (!Repositories.Repositories.TryGetValue(repository, out var repo))
        {
            repo = new Repository(repository, priority: priority);
            Repositories.Add(repo);
        }
        repo.Packages[package.Id] = package;
        package.Repository = repository;
        if (persist)
            Store.SaveRepository(repo);
        return package;
    }

    public PackageRecord? FindInstalled(string name) => Database.FindByName(name);

    public (Repository Repo, Package Package)? FindAvailable(string name) => Repositories.Find(name);

    public List<(Repository Repo, Package Package)> Search(string query)
    {
        var value = query.ToLowerInvariant();
        return Repositories.AllPackages()
            .Where(item =>
                item.Package.Id.Contains(value, StringComparison.OrdinalIgnoreCase)
                || item.Package.Name.Contains(value, StringComparison.OrdinalIgnoreCase)
                || item.Package.Description.Contains(value, StringComparison.OrdinalIgnoreCase))
            .ToList();
    }

    public PackageRecord? Owner(string path)
    {
        var id = Database.OwnerOf(path);
        return id == null ? null : Database.FindByName(id);
    }

    public Dictionary<string, List<Package>> Groups(bool installed = true)
    {
        var grouped = new Dictionary<string, List<Package>>(StringComparer.Ordinal);
        IEnumerable<Package> source = installed
            ? Database.Installed.Values.Select(record => record.Package)
            : Repositories.AllPackages().Select(item => item.Package);
        foreach (var package in source)
        {
            foreach (var group in package.Groups)
            {
                if (!grouped.TryGetValue(group, out var list))
                    grouped[group] = list = new List<Package>();
                list.Add(package);
            }
        }
        return grouped;
    }

    public List<string> Validate() => new();

    public List<string> CheckDependencies()
    {
        var missing = new List<string>();
        foreach (var record in Database.Installed.Values)
        {
            foreach (var dependency in record.Package.Dependencies)
            {
                if (Database.FindSatisfier(dependency) == null)
                    missing.Add($"{record.Package.Name}: {dependency.ToText()}");
            }
        }
        return missing;
    }

    public void Refresh()
    {
        // Sources are optional in this port.  Repositories already in memory
        // stay; a game that wants a network refresh overrides this.
    }

    public TransactionResult Install(IEnumerable<string> targets, bool needed = false, bool allowDowngrade = false, bool save = true)
    {
        _ = allowDowngrade;
        var result = new TransactionResult();
        foreach (var target in targets)
        {
            var found = FindAvailable(target);
            if (found == null)
            {
                result.Problems.Add($"package not found: {target}");
                result.Success = false;
                continue;
            }
            var package = found.Value.Package;
            var existing = Database.FindByName(package.Id);
            if (existing != null && needed && Versions.Compare(existing.Version, package.Version) >= 0)
                continue;
            try
            {
                foreach (var dependency in package.Dependencies)
                {
                    if (Database.FindSatisfier(dependency) == null)
                    {
                        var dep = FindAvailable(dependency.Name);
                        if (dep == null)
                            throw new DependencyError($"{package.Name}: missing {dependency.ToText()}");
                        Database.Add(dep.Value.Package, "dependency", replace: Database.FindByName(dep.Value.Package.Id) != null);
                        result.Installed.Add(dep.Value.Package.Id);
                    }
                }
                Database.Add(package, "explicit", replace: existing != null);
                result.Installed.Add(package.Id);
            }
            catch (PackageError exc)
            {
                result.Problems.Add(exc.Message);
                result.Success = false;
                result.RolledBack = true;
            }
        }
        if (save)
            Save();
        return result;
    }

    public TransactionResult Remove(IEnumerable<string> targets, bool cascade = false, bool recursive = false, bool save = true)
    {
        var result = new TransactionResult();
        foreach (var target in targets.ToList())
        {
            var record = Database.FindByName(target);
            if (record == null)
            {
                result.Problems.Add($"package not found: {target}");
                result.Success = false;
                continue;
            }
            if (cascade)
            {
                foreach (var dependent in record.RequiredBy.ToList())
                {
                    Database.Remove(dependent, missingOk: true);
                    result.Removed.Add(dependent);
                }
            }
            else if (record.RequiredBy.Count > 0)
            {
                result.Problems.Add($"{record.Name} is required by {string.Join(", ", record.RequiredBy)}");
                result.Success = false;
                continue;
            }
            Database.Remove(record.Id, missingOk: true);
            result.Removed.Add(record.Id);
            if (recursive)
            {
                foreach (var orphan in Database.Orphans().ToList())
                {
                    Database.Remove(orphan.Id, missingOk: true);
                    result.Removed.Add(orphan.Id);
                }
            }
        }
        if (save)
            Save();
        return result;
    }

    public TransactionResult Upgrade(bool allowDowngrade = false)
    {
        _ = allowDowngrade;
        var targets = new List<string>();
        foreach (var record in Database.Installed.Values)
        {
            var found = FindAvailable(record.Id);
            if (found != null && Versions.Compare(found.Value.Package.Version, record.Version) > 0)
                targets.Add(record.Id);
        }
        if (targets.Count == 0)
            return new TransactionResult();
        return Install(targets);
    }

    public TransactionResult InstallFile(string path, bool save = true)
    {
        if (!File.Exists(path))
            throw new FileNotFoundException(path);
        var text = File.ReadAllText(path);
        var data = JsonSerializerToDict(text);
        var package = Package.FromDict(data);
        AddPackage(package, repository: "local");
        return Install(new[] { package.Id }, save: save);
    }

    static Dictionary<string, object?> JsonSerializerToDict(string text)
    {
        using var document = System.Text.Json.JsonDocument.Parse(text);
        if (Perhaps.Save.Normalize(document.RootElement) is not Dictionary<string, object?> data)
            throw new PackageError("package file must be a JSON object");
        return data;
    }
}
