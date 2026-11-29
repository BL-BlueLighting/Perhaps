/*
doas -su mylife.root
Package model.

The shape mirrors the story's MPMManager metadata enough to be familiar
(Name / Version / Author / Date) but adds the pieces a real package
manager needs: dependencies, conflicts, provides, files, commands and
free-form extra metadata.

笑点解析：我忘了笑点解析的英文怎么打
*/

namespace Perhaps.Pm;

public static class PackagePaths
{
    // Normalize a payload path into a virtual absolute path.
    public static string Normalize(string path)
    {
        var value = path.Replace('\\', '/');
        var parts = new List<string>();
        foreach (var part in value.Split('/', StringSplitOptions.RemoveEmptyEntries))
        {
            if (part == ".")
                continue;
            if (part == "..")
            {
                if (parts.Count > 0)
                    parts.RemoveAt(parts.Count - 1);
                continue;
            }
            parts.Add(part);
        }
        return parts.Count == 0 ? "/" : "/" + string.Join('/', parts);
    }
}

public sealed class PackageFile
{
    // One file/directory/symlink shipped by a package.

    public static readonly PermEnum[] DefaultFilePermissions = { PermEnum.Readable, PermEnum.Listable };
    public static readonly PermEnum[] DefaultDirPermissions = { PermEnum.Readable, PermEnum.Listable, PermEnum.Writable };

    public string Path { get; set; }
    public object Content { get; set; }
    public string Kind { get; set; }
    public string Target { get; set; }
    public string Owner { get; set; }
    public List<PermEnum> Permissions { get; set; }

    public PackageFile(
        string path,
        object? content = null,
        string kind = "file",
        string target = "",
        string owner = "root",
        IEnumerable<PermEnum>? permissions = null)
    {
        Path = PackagePaths.Normalize(path);
        Kind = (kind ?? "file").ToLowerInvariant();
        if (Kind is not ("file" or "directory" or "symlink"))
            throw new ArgumentException($"unknown package file kind: '{Kind}'");
        Target = Kind == "symlink" ? PackagePaths.Normalize(target) : target;
        Owner = owner;
        Permissions = (permissions ?? (Kind == "directory" ? DefaultDirPermissions : DefaultFilePermissions)).ToList();
        if (content is IEnumerable<string> lines)
            Content = lines.ToList();
        else if (content == null)
            Content = new List<string>();
        else
            Content = content.ToString() ?? "";
    }

    public List<string> ContentLines => Content switch
    {
        List<string> lines => lines,
        string text => text.Split('\n').ToList(),
        _ => new List<string> { "" },
    };

    public Dictionary<string, object?> ToDict()
    {
        var data = new Dictionary<string, object?>
        {
            ["path"] = Path,
            ["kind"] = Kind,
            ["owner"] = Owner,
            ["permissions"] = Permissions.Select(item => item.ToString()).ToList(),
        };
        if (Kind == "symlink")
            data["target"] = Target;
        else
            data["content"] = Content;
        return data;
    }
}

public sealed class Dependency
{
    // A package dependency such as ``foo`` or ``bar>=1.2-3``.

    public string Name { get; }
    public string Operator { get; }
    public string Version { get; }
    public string Description { get; }

    public Dependency(string name, string op = "", string version = "", string description = "")
    {
        Name = name;
        Operator = op;
        Version = version;
        Description = description;
    }

    public static Dependency Parse(object? value)
    {
        if (value is Dependency existing)
            return existing;
        var text = (value?.ToString() ?? "").Trim();
        if (text.Length == 0)
            throw new VersionError("empty dependency");
        var description = "";
        if (text.Contains(": ", StringComparison.Ordinal))
        {
            var cut = text.IndexOf(": ", StringComparison.Ordinal);
            description = text[(cut + 2)..].Trim();
            text = text[..cut].Trim();
        }
        foreach (var op in new[] { ">=", "<=", "==", "!=", "=", ">", "<" })
        {
            var at = text.IndexOf(op, StringComparison.Ordinal);
            if (at < 0)
                continue;
            var name = text[..at].Trim();
            var version = text[(at + op.Length)..].Trim();
            if (name.Length == 0)
                throw new VersionError($"invalid dependency: '{value}'");
            return new Dependency(name, op, version, description);
        }
        return new Dependency(text, "", "", description);
    }

    public bool ConstraintSatisfied(string version) => Versions.CheckConstraint(version, Operator, Version);

    public bool SatisfiedBy(Package package)
    {
        if (package.Id == Name || package.Name == Name)
            return ConstraintSatisfied(package.Version);
        foreach (var provided in package.Provides)
        {
            Dependency item;
            try
            {
                item = Parse(provided);
            }
            catch (VersionError)
            {
                continue;
            }
            if (item.Name != Name)
                continue;
            if (Operator.Length == 0)
                return true;
            if (item.Operator.Length > 0 && item.Version.Length > 0)
                return ConstraintSatisfied(item.Version);
        }
        return false;
    }

    public string ToText() => Operator.Length > 0 ? $"{Name}{Operator}{Version}" : Name;
}

public sealed class Package
{
    // A package definition (repository metadata + optional payload).
    // handlers are callables and are not written into JSON.  Same limit
    // as the Python model: a reloaded package keeps files, not functions.

    public string Id { get; set; }
    public string Name { get; set; }
    public string Version { get; set; }
    public string Author { get; set; }
    public string Date { get; set; }
    public string Description { get; set; }
    public string Url { get; set; }
    public string License { get; set; }
    public List<string> Groups { get; set; }
    public List<string> Depends { get; set; }
    public List<string> OptDepends { get; set; }
    public List<string> Conflicts { get; set; }
    public List<string> Provides { get; set; }
    public List<string> Replaces { get; set; }
    public List<PackageFile> Files { get; set; }
    public List<string> Commands { get; set; }
    public List<string> Hooks { get; set; }
    public Dictionary<string, object?> Metadata { get; set; }
    public string Repository { get; set; }

    public Package(
        string id,
        string name,
        string version,
        string author = "",
        string date = "",
        string description = "",
        string url = "",
        string license = "MIT")
    {
        Id = id.Trim();
        Name = name.Trim();
        if (Id.Length == 0 || Name.Length == 0)
            throw new ArgumentException("package id and name must not be empty");
        Version = version;
        Author = author;
        Date = date;
        Description = description;
        Url = url;
        License = license;
        Groups = new();
        Depends = new();
        OptDepends = new();
        Conflicts = new();
        Provides = new();
        Replaces = new();
        Files = new();
        Commands = new();
        Hooks = new();
        Metadata = new();
        Repository = "";
    }

    public string FullName => $"{Name}-{Version}";

    public List<Dependency> Dependencies => Depends.Select(item => Dependency.Parse(item)).ToList();

    public bool Satisfies(object dependency) => Dependency.Parse(dependency).SatisfiedBy(this);

    public Dictionary<string, object?> ToDict(bool includeFiles = true)
    {
        var data = new Dictionary<string, object?>
        {
            ["id"] = Id,
            ["name"] = Name,
            ["version"] = Version,
            ["author"] = Author,
            ["date"] = Date,
            ["description"] = Description,
            ["url"] = Url,
            ["license"] = License,
            ["groups"] = Groups.ToList(),
            ["depends"] = Depends.ToList(),
            ["optdepends"] = OptDepends.ToList(),
            ["conflicts"] = Conflicts.ToList(),
            ["provides"] = Provides.ToList(),
            ["replaces"] = Replaces.ToList(),
            ["commands"] = Commands.ToList(),
            ["hooks"] = Hooks.ToList(),
            ["metadata"] = new Dictionary<string, object?>(Metadata),
        };
        if (includeFiles)
            data["files"] = Files.Select(file => file.ToDict()).ToList();
        if (Repository.Length > 0)
            data["repository"] = Repository;
        return data;
    }

    static List<string> AsList(object? value)
    {
        if (value == null)
            return new List<string>();
        if (value is string text)
            return new List<string> { text };
        if (value is IEnumerable<object?> many)
            return many.Select(item => item?.ToString() ?? "").ToList();
        if (value is System.Collections.IEnumerable enumerable and not string)
        {
            var list = new List<string>();
            foreach (var item in enumerable)
                list.Add(item?.ToString() ?? "");
            return list;
        }
        return new List<string> { value.ToString() ?? "" };
    }

    static string Pick(IReadOnlyDictionary<string, object?> data, string snake, string pascal, string fallback = "")
    {
        if (data.TryGetValue(snake, out var a) && a != null)
            return a.ToString() ?? fallback;
        if (data.TryGetValue(pascal, out var b) && b != null)
            return b.ToString() ?? fallback;
        return fallback;
    }

    // Build a package from MPM-style (Name/Version) or lower-case data.
    public static Package FromDict(IReadOnlyDictionary<string, object?> data, string? packageId = null)
    {
        packageId ??= Pick(data, "id", "Name");
        if (string.IsNullOrEmpty(packageId))
            packageId = Pick(data, "name", "name");
        if (string.IsNullOrEmpty(packageId))
            throw new ArgumentException("package data is missing id/name");
        var package = new Package(
            packageId,
            Pick(data, "name", "Name", packageId),
            Pick(data, "version", "Version", "0"),
            Pick(data, "author", "Author"),
            Pick(data, "date", "Date"),
            Pick(data, "description", "Description"),
            Pick(data, "url", "URL"),
            Pick(data, "license", "License", "MIT"))
        {
            Groups = AsList(data.GetValueOrDefault("groups") ?? data.GetValueOrDefault("Groups")),
            Depends = AsList(data.GetValueOrDefault("depends") ?? data.GetValueOrDefault("Depends")),
            OptDepends = AsList(data.GetValueOrDefault("optdepends") ?? data.GetValueOrDefault("OptDepends")),
            Conflicts = AsList(data.GetValueOrDefault("conflicts") ?? data.GetValueOrDefault("Conflicts")),
            Provides = AsList(data.GetValueOrDefault("provides") ?? data.GetValueOrDefault("Provides")),
            Replaces = AsList(data.GetValueOrDefault("replaces") ?? data.GetValueOrDefault("Replaces")),
            Commands = AsList(data.GetValueOrDefault("commands") ?? data.GetValueOrDefault("Commands")),
            Hooks = AsList(data.GetValueOrDefault("hooks") ?? data.GetValueOrDefault("Hooks")),
            Repository = Pick(data, "repository", "Repository"),
        };
        return package;
    }
}

static class DictExt
{
    public static object? GetValueOrDefault(this IReadOnlyDictionary<string, object?> data, string key)
        => data.TryGetValue(key, out var value) ? value : null;
}
