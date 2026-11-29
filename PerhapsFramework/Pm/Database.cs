/*
doas -su mylife.root
Package database and repositories.

PackageDatabase is the local installed set (what pacman keeps in
/var/lib/pacman/local); RepositorySet is the sync set (what pacman
keeps under /var/lib/pacman/sync).  Both serialize to plain JSON-friendly
dicts so any storage backend can persist them.

I LOVE PACMAN ❤️
*/

namespace Perhaps.Pm;

public sealed class PackageRecord
{
    // One installed package plus local bookkeeping.

    public Package Package { get; }
    public string Reason { get; set; }
    public string InstallDate { get; set; }
    public HashSet<string> RequiredBy { get; } = new(StringComparer.Ordinal);

    public PackageRecord(Package package, string reason = "explicit")
    {
        Package = package;
        Reason = reason;
        InstallDate = DateTime.Now.ToString("s");
    }

    public string Id => Package.Id;
    public string Name => Package.Name;
    public string Version => Package.Version;
    public List<string> Files => Package.Files.Select(file => file.Path).ToList();
}

public sealed class PackageDatabase
{
    // Local installed-package database.

    public Dictionary<string, PackageRecord> Installed { get; } = new(StringComparer.Ordinal);
    public Dictionary<string, string> FileOwners { get; } = new(StringComparer.Ordinal);
    public Dictionary<string, string> CommandOwners { get; } = new(StringComparer.Ordinal);

    public int Count => Installed.Count;

    public PackageRecord Get(string packageId)
    {
        if (!Installed.TryGetValue(packageId, out var record))
            throw new PackageNotFound(packageId);
        return record;
    }

    public PackageRecord? FindByName(string name)
    {
        foreach (var record in Installed.Values)
        {
            if (record.Package.Id == name || record.Package.Name == name)
                return record;
        }
        return null;
    }

    public PackageRecord? FindSatisfier(object dependency)
    {
        var parsed = Dependency.Parse(dependency);
        foreach (var record in Installed.Values)
        {
            if (parsed.SatisfiedBy(record.Package))
                return record;
        }
        return null;
    }

    public string? OwnerOf(string path) => FileOwners.TryGetValue(path, out var owner) ? owner : null;

    public List<PackageRecord> Search(string query)
    {
        var value = query.ToLowerInvariant();
        return Installed.Values
            .Where(record =>
                record.Package.Id.Contains(value, StringComparison.OrdinalIgnoreCase)
                || record.Package.Name.Contains(value, StringComparison.OrdinalIgnoreCase)
                || record.Package.Description.Contains(value, StringComparison.OrdinalIgnoreCase))
            .OrderBy(record => record.Package.Name, StringComparer.Ordinal)
            .ToList();
    }

    public List<PackageRecord> Orphans()
        => Installed.Values.Where(record => record.RequiredBy.Count == 0 && record.Reason == "dependency").ToList();

    public Dictionary<string, List<PackageRecord>> Groups()
    {
        var grouped = new Dictionary<string, List<PackageRecord>>(StringComparer.Ordinal);
        foreach (var record in Installed.Values)
        {
            foreach (var group in record.Package.Groups)
            {
                if (!grouped.TryGetValue(group, out var list))
                    grouped[group] = list = new List<PackageRecord>();
                list.Add(record);
            }
        }
        foreach (var records in grouped.Values)
            records.Sort((a, b) => string.CompareOrdinal(a.Package.Name, b.Package.Name));
        return grouped;
    }

    public PackageRecord Add(Package package, string reason = "explicit", bool replace = false)
    {
        if (Installed.ContainsKey(package.Id) && !replace)
            throw new PackageAlreadyInstalled(package.Id);
        if (replace)
            Remove(package.Id, missingOk: true);
        foreach (var file in package.Files)
        {
            if (FileOwners.TryGetValue(file.Path, out var owner) && owner != package.Id)
                throw new FileConflict($"file '{file.Path}' is already owned by package '{owner}'");
        }
        var record = new PackageRecord(package, reason);
        Installed[package.Id] = record;
        foreach (var file in package.Files)
            FileOwners[file.Path] = package.Id;
        foreach (var command in package.Commands)
            CommandOwners[command] = package.Id;
        RecomputeRequiredBy();
        return record;
    }

    public PackageRecord? Remove(string packageId, bool missingOk = false)
    {
        if (!Installed.Remove(packageId, out var record))
        {
            if (missingOk)
                return null;
            throw new PackageNotFound(packageId);
        }
        foreach (var file in record.Files)
        {
            if (FileOwners.TryGetValue(file, out var owner) && owner == packageId)
                FileOwners.Remove(file);
        }
        foreach (var command in record.Package.Commands)
        {
            if (CommandOwners.TryGetValue(command, out var owner) && owner == packageId)
                CommandOwners.Remove(command);
        }
        RecomputeRequiredBy();
        return record;
    }

    public void SetReason(string packageId, string reason) => Get(packageId).Reason = reason;

    public void RecomputeRequiredBy()
    {
        foreach (var record in Installed.Values)
            record.RequiredBy.Clear();
        foreach (var record in Installed.Values)
        {
            foreach (var dependency in record.Package.Dependencies)
            {
                var satisfier = FindSatisfier(dependency);
                if (satisfier != null && satisfier.Id != record.Id)
                    satisfier.RequiredBy.Add(record.Id);
            }
        }
    }

    public Dictionary<string, object?> ToDict()
    {
        return new Dictionary<string, object?>
        {
            ["installed"] = Installed.ToDictionary(
                pair => pair.Key,
                pair => (object?)new Dictionary<string, object?>
                {
                    ["package"] = pair.Value.Package.ToDict(),
                    ["reason"] = pair.Value.Reason,
                    ["install_date"] = pair.Value.InstallDate,
                    ["required_by"] = pair.Value.RequiredBy.OrderBy(item => item).ToList(),
                }),
        };
    }
}

public sealed class Repository
{
    public string Name { get; set; }
    public Dictionary<string, Package> Packages { get; } = new(StringComparer.Ordinal);
    public int Priority { get; set; }
    public string Server { get; set; }

    public Repository(string name, IDictionary<string, Package>? packages = null, int priority = 0, string server = "")
    {
        Name = name;
        Priority = priority;
        Server = server;
        if (packages != null)
        {
            foreach (var pair in packages)
                Packages[pair.Key] = pair.Value;
        }
    }

    public Dictionary<string, object?> ToDict(bool includeFiles = true)
    {
        return new Dictionary<string, object?>
        {
            ["name"] = Name,
            ["priority"] = Priority,
            ["server"] = Server,
            ["packages"] = Packages.ToDictionary(pair => pair.Key, pair => (object?)pair.Value.ToDict(includeFiles)),
        };
    }
}

public sealed class RepositorySet
{
    public Dictionary<string, Repository> Repositories { get; } = new(StringComparer.Ordinal);

    public void Add(Repository repository) => Repositories[repository.Name] = repository;

    public IEnumerable<(Repository Repo, Package Package)> AllPackages()
    {
        foreach (var repository in Repositories.Values)
        {
            foreach (var package in repository.Packages.Values)
                yield return (repository, package);
        }
    }

    public (Repository Repo, Package Package)? Find(string name)
    {
        (Repository Repo, Package Package)? best = null;
        foreach (var repository in Repositories.Values.OrderByDescending(item => item.Priority))
        {
            foreach (var package in repository.Packages.Values)
            {
                var named = package.Id == name || package.Name == name || package.Satisfies(name);
                if (!named)
                    continue;
                if (best == null || Versions.Compare(package.Version, best.Value.Package.Version) > 0)
                    best = (repository, package);
            }
        }
        return best;
    }
}

public sealed class TransactionResult
{
    public bool Success { get; set; } = true;
    public List<string> Installed { get; } = new();
    public List<string> Removed { get; } = new();
    public List<string> Problems { get; } = new();
    public bool RolledBack { get; set; }
}
