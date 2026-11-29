/*
doas -su mylife.root
Framework: virtual file system utilities
*/

namespace Perhaps;

#region Enums

public enum PermEnum
{
    Readable = 0,
    Writable = 1,
    Listable = 2,
    AccessDenied = 3,
    Unlistable = 4,
    Unwritable = 5,
    Runnable = 6,
}

#endregion

#region Exceptions

public class DirectoryNotExists : Exception
{
    public DirectoryNotExists(string message) : base(message) { }
}

public class FileOrDirectoryAlreadyExists : Exception
{
    public FileOrDirectoryAlreadyExists(string message) : base(message) { }
}

public class InvalidAttributes : Exception
{
    public InvalidAttributes(string message) : base(message) { }
}

public class AccessDenied : Exception
{
    public AccessDenied(string message) : base(message) { }
}

#endregion

public enum FsAccess
{
    System,
    User,
    ManAi,
}

public sealed class FileAttribute
{
    public string AttrName { get; }
    public List<object?> AttrList { get; }

    public FileAttribute(string attrname, IEnumerable<object?> attrlist)
    {
        AttrName = attrname;
        AttrList = attrlist.ToList();
    }

    public bool Contains(object? item)
    {
        foreach (var value in AttrList)
        {
            if (value is IEnumerable<object?> nested && value is not string)
            {
                if (nested.Contains(item))
                    return true;
            }
            else if (Equals(value, item))
            {
                return true;
            }
        }
        return false;
    }

    public override string ToString() => $"FileAttribute('{AttrName}', ...)";
}

public sealed class AttributeList
{
    public List<FileAttribute> Items { get; }

    public AttributeList(IEnumerable<FileAttribute> give) => Items = give.ToList();

    public FileAttribute this[string name]
    {
        get
        {
            foreach (var attr in Items)
            {
                if (attr.AttrName == name)
                    return attr;
            }
            throw new KeyNotFoundException($"Can't find attribute '{name}' in list.");
        }
    }

    public bool Contains(string name) => Items.Any(attr => attr.AttrName == name);
}

public sealed class FileInformation
{
    public static readonly string[] MustNeededAttributes = { "Permission", "Time", "Owner", "Contents" };

    public string FileName { get; }
    public AttributeList FileAttributes { get; }

    public FileInformation(string fileName, AttributeList fileAttributes)
    {
        if (fileName == null)
            throw new ArgumentException("fileName must be a string");
        FileName = fileName;
        FileAttributes = fileAttributes;
        var names = new HashSet<string>(fileAttributes.Items.Select(attribute => attribute.AttrName));
        if (MustNeededAttributes.Any(attr => !names.Contains(attr)))
        {
            throw new InvalidAttributes(
                $"File '{fileName}' doesn't have enough attributes: {string.Join(", ", MustNeededAttributes)}");
        }
    }
}

public sealed class ProtectedList
{
    // List of files that enforces file permissions for string/int access.

    readonly List<FileInformation> Items = new();

    public ProtectedList(IEnumerable<FileInformation>? give = null)
    {
        if (give != null)
            Items.AddRange(give);
    }

    public int Count => Items.Count;

    public void Add(FileInformation file) => Items.Add(file);

    static int IndexOf(ProtectedList container, object? value)
    {
        if (value is bool)
            throw new ArgumentException("bool is not a valid file index");
        if (value is int index)
            return index;
        if (value is FileInformation info)
        {
            for (var i = 0; i < container.Items.Count; i++)
            {
                if (ReferenceEquals(container.Items[i], info) || container.Items[i].FileName == info.FileName)
                    return i;
            }
            throw new InvalidOperationException($"Can't find file '{info.FileName}' in list.");
        }
        if (value is string name)
        {
            for (var i = 0; i < container.Items.Count; i++)
            {
                if (container.Items[i].FileName == name)
                    return i;
            }
            throw new InvalidOperationException($"Can't find file '{name}' in list.");
        }
        throw new ArgumentException("File must be a file name, a FileInformation, or an index.");
    }

    public bool Contains(object? value)
    {
        if (value is FileInformation info)
            return Items.Any(file => file.FileName == info.FileName);
        if (value is string name)
            return Items.Any(file => file.FileName == name);
        return false;
    }

    public FileInformation Get(object key, bool sudo = false)
    {
        var index = IndexOf(this, key);
        var file = Items[index];
        if (!sudo && !FileUtil.Visible(file))
            throw new AccessDenied($"Access denied to file '{file.FileName}'");
        return file;
    }

    public IEnumerable<FileInformation> Iterate(bool sudo = false)
    {
        foreach (var file in Items)
        {
            if (sudo || FileUtil.Visible(file))
                yield return file;
        }
    }

    public bool Remove(FileInformation value, bool sudo = false)
    {
        var index = IndexOf(this, value);
        var current = Items[index];
        if (!sudo)
            FileUtil.Require(current, "write");
        Items.RemoveAt(index);
        return true;
    }
}

public sealed class FileSystem
{
    public Dictionary<string, ProtectedList> Files { get; }
    public List<string> Directories { get; }

    public FileSystem(Dictionary<string, ProtectedList> files, List<string> directories)
    {
        Files = files ?? throw new ArgumentException("FileSystem expects a dict of files and a list of directories");
        Directories = directories ?? throw new ArgumentException("FileSystem expects a dict of files and a list of directories");
    }

    public FileInformation Entry(string path, FsAccess access = FsAccess.User)
    {
        var p = FileUtil.Normalize(path);
        var parent = FileUtil.Parent(p);
        var name = FileUtil.Name(p);
        if (!Files.TryGetValue(parent, out var listing))
            throw new DirectoryNotExists($"The directory '{parent}' is not found in file system.");
        try
        {
            return listing.Get(name, access == FsAccess.System);
        }
        catch (InvalidOperationException)
        {
            throw new FileNotFoundException($"'{name}' is not exists in '{parent}'");
        }
    }

    void RequireDirWritable(string directory, FsAccess access)
    {
        var path = FileUtil.Normalize(directory);
        if (path == "/")
            return;
        var entry = Entry(path, access);
        FileUtil.Require(entry, "write", access);
    }

    public int AddFile(string parentDirectoryPath, FileInformation fileInformation, FsAccess access = FsAccess.User)
    {
        parentDirectoryPath = FileUtil.Normalize(parentDirectoryPath);
        if (!Directories.Contains(parentDirectoryPath))
        {
            throw new DirectoryNotExists(
                $"The directory '{parentDirectoryPath}' is not found in file system registering place. Please check your code.");
        }
        RequireDirWritable(parentDirectoryPath, access);
        if (!Files.TryGetValue(parentDirectoryPath, out var listing))
            Files[parentDirectoryPath] = listing = new ProtectedList();
        if (listing.Contains(fileInformation.FileName))
            throw new FileOrDirectoryAlreadyExists($"There's already a file named '{fileInformation.FileName}'.");
        listing.Add(fileInformation);
        return listing.Count - 1;
    }

    public int AddDirectory(
        string directoryPath,
        IReadOnlyList<PermEnum>? permissions = null,
        IReadOnlyList<string>? owner = null,
        IReadOnlyList<string>? time = null,
        FsAccess access = FsAccess.User)
    {
        var path = FileUtil.Normalize(directoryPath);
        if (Directories.Contains(path))
            throw new FileOrDirectoryAlreadyExists($"There's already a directory named '{path}'");
        permissions ??= new[] { PermEnum.Listable, PermEnum.Readable, PermEnum.Writable };
        owner ??= new[] { "System" };
        time ??= new[] { DateTime.Now.ToString() };

        if (path == "/")
        {
            Directories.Add(path);
            Files[path] = new ProtectedList();
            return Directories.IndexOf(path);
        }

        var parentPath = FileUtil.Parent(path);
        if (!Directories.Contains(parentPath))
        {
            throw new DirectoryNotExists(
                $"The directory '{parentPath}' is not found in file system registering place. Please check your code.");
        }
        RequireDirWritable(parentPath, access);
        if (Files.TryGetValue(parentPath, out var parentListing) && parentListing.Contains(FileUtil.Name(path)))
            throw new FileOrDirectoryAlreadyExists($"There's already a file named '{FileUtil.Name(path)}'.");

        var dirfile = new FileInformation(
            FileUtil.Name(path),
            new AttributeList(new[]
            {
                new FileAttribute("Permission", new object?[] { permissions.ToList() }),
                new FileAttribute("Time", time.Cast<object?>()),
                new FileAttribute("Owner", owner.Cast<object?>()),
                new FileAttribute("Contents", new object?[] { "<DIRECTORY>" }),
                new FileAttribute("Directory", new object?[] { "yes" }),
            }));
        if (!Files.TryGetValue(parentPath, out parentListing))
            Files[parentPath] = parentListing = new ProtectedList();
        parentListing.Add(dirfile);
        Directories.Add(path);
        Files[path] = new ProtectedList();
        return Directories.IndexOf(path);
    }

    public bool RemoveFile(string parentDirectoryPath, object file, FsAccess access = FsAccess.User)
    {
        parentDirectoryPath = FileUtil.Normalize(parentDirectoryPath);
        if (!Directories.Contains(parentDirectoryPath))
            throw new DirectoryNotExists($"The directory '{parentDirectoryPath}' is not found in file system.");
        if (!Files.TryGetValue(parentDirectoryPath, out var files))
            Files[parentDirectoryPath] = files = new ProtectedList();
        try
        {
            files.Remove(files.Get(file, true), access == FsAccess.System);
        }
        catch (InvalidOperationException)
        {
            return false;
        }
        return true;
    }

    public bool RemoveDirectory(string path, FsAccess access = FsAccess.User)
    {
        var directoryPath = FileUtil.Normalize(path);
        if (!Directories.Contains(directoryPath))
            throw new DirectoryNotExists($"The directory '{directoryPath}' is not found in file system.");
        if (directoryPath == "/")
            throw new ArgumentException("Refusing to remove the root directory");

        FileUtil.Require(Entry(directoryPath, access), "write", access);
        var prefix = directoryPath.TrimEnd('/') + "/";
        var subtree = Directories
            .Where(directory => directory == directoryPath || directory.StartsWith(prefix, StringComparison.Ordinal))
            .ToList();
        foreach (var directory in subtree)
        {
            if (!Files.TryGetValue(directory, out var listing))
                continue;
            foreach (var file in listing.Iterate(true))
                FileUtil.Require(file, "write", access);
        }

        var parent = FileUtil.Parent(directoryPath);
        if (Files.TryGetValue(parent, out var parentListing))
        {
            foreach (var file in parentListing.Iterate(true).ToList())
            {
                if (file.FileName == FileUtil.Name(directoryPath))
                {
                    parentListing.Remove(file, access == FsAccess.System);
                    break;
                }
            }
        }
        foreach (var directory in subtree)
        {
            Directories.Remove(directory);
            Files.Remove(directory);
        }
        return true;
    }

    public object ReadFile(string path, string require = "str", FsAccess access = FsAccess.User)
    {
        var file = Entry(path, access);
        FileUtil.Require(file, "read", access);
        var contents = file.FileAttributes["Contents"].AttrList;
        var lines = contents.Select(line => line?.ToString() ?? "").ToList();
        var content = string.Join('\n', lines);
        if (require is "str" or "string")
            return content;
        if (require is "bytes")
            return System.Text.Encoding.UTF8.GetBytes(content);
        if (require is "list")
            return lines;
        throw new ArgumentException($"Read file only can return str, bytes, and list[str]. {require} is not supported.");
    }

    public ProtectedList ListDirectory(string path, FsAccess access = FsAccess.User)
    {
        var directoryPath = FileUtil.Normalize(path);
        if (!Directories.Contains(directoryPath))
            throw new DirectoryNotExists($"The directory '{directoryPath}' is not found in file system.");
        if (directoryPath != "/")
            FileUtil.Require(Entry(directoryPath, access), "list", access);
        if (!Files.TryGetValue(directoryPath, out var files))
            files = new ProtectedList();
        if (access == FsAccess.System)
            return new ProtectedList(files.Iterate(true));
        return new ProtectedList(files.Iterate(false));
    }

    static object? EncodeAttr(object? value)
    {
        if (value is PermEnum perm)
            return new Dictionary<string, object?> { ["__perm__"] = perm.ToString() };
        if (value is IEnumerable<object?> list && value is not string)
            return list.Select(EncodeAttr).ToList();
        if (value is IEnumerable<PermEnum> perms)
            return perms.Select(item => EncodeAttr(item)).ToList();
        return value;
    }

    static object? DecodeAttr(object? value)
    {
        if (value is Dictionary<string, object?> map && map.Count == 1 && map.ContainsKey("__perm__"))
        {
            var name = map["__perm__"]?.ToString() ?? "";
            if (!Enum.TryParse<PermEnum>(name, out var perm))
                throw new InvalidOperationException($"unknown permission: '{name}'");
            return perm;
        }
        if (value is List<object?> list)
            return list.Select(DecodeAttr).ToList();
        return value;
    }

    public Dictionary<string, object?> ToDict()
    {
        var files = new Dictionary<string, object?>();
        foreach (var (directory, protectedList) in Files)
        {
            var entries = new List<object?>();
            foreach (var file in protectedList.Iterate(true))
            {
                var attributes = new Dictionary<string, object?>();
                foreach (var attribute in file.FileAttributes.Items)
                    attributes[attribute.AttrName] = EncodeAttr(attribute.AttrList);
                entries.Add(new Dictionary<string, object?>
                {
                    ["name"] = file.FileName,
                    ["attributes"] = attributes,
                });
            }
            files[directory] = entries;
        }
        return new Dictionary<string, object?>
        {
            ["version"] = 1,
            ["files"] = files,
            ["directories"] = Directories.ToList(),
        };
    }

    // Serialize the whole file system to JSON.
    public string DumpToFile()
    {
        return System.Text.Json.JsonSerializer.Serialize(ToDict());
    }

    // Load state from JSON produced by DumpToFile.
    public void LoadFromFile(string dump)
    {
        System.Text.Json.JsonDocument document;
        try
        {
            document = System.Text.Json.JsonDocument.Parse(dump);
        }
        catch (System.Text.Json.JsonException exc)
        {
            throw new InvalidOperationException($"invalid file system dump: {exc.Message}", exc);
        }
        using (document)
        {
            if (document.RootElement.ValueKind != System.Text.Json.JsonValueKind.Object)
                throw new InvalidOperationException("file system dump must be a JSON object");
            var root = (Dictionary<string, object?>)Save.Normalize(document.RootElement)!;
            if (!root.TryGetValue("version", out var version) || version is not long and not int || Convert.ToInt32(version) != 1)
                throw new InvalidOperationException($"unsupported file system dump version: '{root.GetValueOrDefault("version")}'");
            if (root.GetValueOrDefault("files") is not Dictionary<string, object?> rawFiles
                || root.GetValueOrDefault("directories") is not List<object?> rawDirs)
                throw new InvalidOperationException("file system dump is missing files/directories");

            var newFiles = new Dictionary<string, ProtectedList>();
            foreach (var (directory, entriesObj) in rawFiles)
            {
                if (entriesObj is not List<object?> entries)
                    throw new InvalidOperationException("invalid files section");
                var protectedList = new ProtectedList();
                foreach (var entryObj in entries)
                {
                    if (entryObj is not Dictionary<string, object?> entry)
                        throw new InvalidOperationException("invalid file entry");
                    if (entry.GetValueOrDefault("name") is not string name
                        || entry.GetValueOrDefault("attributes") is not Dictionary<string, object?> attributes)
                        throw new InvalidOperationException("invalid file entry");
                    var attributesList = new AttributeList(attributes.Select(pair =>
                        new FileAttribute(pair.Key, AsList(DecodeAttr(pair.Value)))));
                    protectedList.Add(new FileInformation(name, attributesList));
                }
                newFiles[directory] = protectedList;
            }

            Files.Clear();
            foreach (var pair in newFiles)
                Files[pair.Key] = pair.Value;
            Directories.Clear();
            foreach (var directory in rawDirs)
            {
                if (directory is not string text)
                    throw new InvalidOperationException("directories must be strings");
                Directories.Add(text);
            }
        }
    }

    static List<object?> AsList(object? value)
    {
        if (value is List<object?> list)
            return list;
        if (value is IEnumerable<object?> many && value is not string)
            return many.ToList();
        return new List<object?> { value };
    }

    public void WriteFile(string parentDirectoryPath, string fileName, FileInformation fileInformation, FsAccess executor = FsAccess.User)
    {
        parentDirectoryPath = FileUtil.Normalize(parentDirectoryPath);
        if (!Directories.Contains(parentDirectoryPath))
            throw new DirectoryNotExists($"The directory '{parentDirectoryPath}' is not found in file system.");
        if (!Files.TryGetValue(parentDirectoryPath, out var files))
            Files[parentDirectoryPath] = files = new ProtectedList();
        if (files.Contains(fileName))
        {
            var current = files.Get(fileName, true);
            FileUtil.Require(current, "write", executor);
            files.Remove(current, executor == FsAccess.System);
        }
        files.Add(fileInformation);
    }
}

public static class FileUtil
{
    #region Permission helpers

    public static List<PermEnum> PermissionValues(FileInformation fileInformation)
    {
        var attribute = fileInformation.FileAttributes["Permission"];
        if (attribute.AttrList.Count == 0)
            return new List<PermEnum>();
        var first = attribute.AttrList[0];
        if (first is IEnumerable<PermEnum> typed)
            return typed.ToList();
        if (first is IEnumerable<object?> nested && first is not string)
        {
            return nested.Select(item => item is PermEnum perm ? perm : Enum.Parse<PermEnum>(item?.ToString() ?? "")).ToList();
        }
        return attribute.AttrList.Select(item => item is PermEnum perm ? perm : Enum.Parse<PermEnum>(item?.ToString() ?? "")).ToList();
    }

    public static bool Visible(FileInformation fileInformation)
    {
        var permissions = PermissionValues(fileInformation);
        if (permissions.Contains(PermEnum.Listable))
            return true;
        return !permissions.Contains(PermEnum.AccessDenied) && !permissions.Contains(PermEnum.Unlistable);
    }

    public static void Require(FileInformation fileInformation, string action, FsAccess access = FsAccess.User)
    {
        if (access == FsAccess.System)
            return;
        var permissions = PermissionValues(fileInformation);
        if (action == "list")
        {
            // ``Listable`` intentionally overrides ``AccessDenied`` / ``Unlistable``
            // for directory listings; reading still requires Readable.
            if (permissions.Contains(PermEnum.Listable))
                return;
            if (permissions.Contains(PermEnum.AccessDenied) || permissions.Contains(PermEnum.Unlistable))
                throw new AccessDenied($"Directory '{fileInformation.FileName}' is not listable");
            return;
        }
        if (permissions.Contains(PermEnum.AccessDenied))
            throw new AccessDenied($"Access denied to file '{fileInformation.FileName}'");
        if (action == "read")
        {
            if (!permissions.Contains(PermEnum.Readable))
                throw new AccessDenied($"File '{fileInformation.FileName}' is not readable");
        }
        else if (action == "write")
        {
            if (permissions.Contains(PermEnum.Unwritable) || !permissions.Contains(PermEnum.Writable))
                throw new AccessDenied($"File '{fileInformation.FileName}' is not writable");
        }
        else if (action == "execute")
        {
            if (!permissions.Contains(PermEnum.Runnable))
                throw new AccessDenied($"File '{fileInformation.FileName}' is not runnable");
        }
    }

    #endregion

    // Current user's virtual home directory (falls back to ``/home``).
    public static string HomeDir()
    {
        var username = Base.RdFlag("userinfo").Split('\n')[0].Trim();
        return username.Length > 0 ? $"/home/{username}" : "/home";
    }

    public static string Normalize(string path)
    {
        if (path == "~")
            path = HomeDir();
        else if (path.StartsWith("~/", StringComparison.Ordinal))
            path = HomeDir() + path[1..];
        var absolute = path.StartsWith('/');
        var parts = new List<string>();
        foreach (var part in path.Split('/', StringSplitOptions.RemoveEmptyEntries))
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
        if (absolute)
            return parts.Count == 0 ? "/" : "/" + string.Join('/', parts);
        return parts.Count == 0 ? "." : string.Join('/', parts);
    }

    public static string Parent(string path)
    {
        var normal = Normalize(path);
        if (normal == "/" || normal == "." || !normal.Contains('/'))
            return normal.StartsWith('/') ? "/" : ".";
        var slash = normal.LastIndexOf('/');
        if (slash <= 0)
            return "/";
        return normal[..slash];
    }

    public static string Name(string path)
    {
        var normal = Normalize(path);
        if (normal == "/")
            return "";
        var slash = normal.LastIndexOf('/');
        return slash < 0 ? normal : normal[(slash + 1)..];
    }

    public static string JoinPath(string? basePath, string path)
    {
        if (path.StartsWith('/') || path == "~" || path.StartsWith("~/", StringComparison.Ordinal))
            return path;
        var root = string.IsNullOrEmpty(basePath) ? "/" : basePath;
        if (root.EndsWith('/'))
            return root + path;
        return root + "/" + path;
    }

    static string Cwd()
    {
        // ``cd`` updates cdDirectory immediately; prefer it so the first command
        // after ``cd`` already sees the new directory (getdir runs one step later).
        foreach (var key in new[] { "cdDirectory", "directory" })
        {
            var directory = Saving.Save.Get(key);
            if (directory is string text && text.Length > 0)
                return text;
        }
        return "~";
    }

    public static Dictionary<string, ProtectedList> Files = new();
    public static List<string> Directories = new();
    public static FileSystem Fs = new(Files, Directories);

    static bool Imported;

    public static void Import()
    {
        if (Imported)
            return;
        Imported = true;

        Base.Inject<Action<string>>("getdir", directory =>
        {
            Saving.Save.Set("directory", directory);
            if (!Saving.Save.GotAttr("cdDirectory") || Saving.Save.Get("cdDirectory") == null)
                Saving.Save.Set("cdDirectory", directory);
        });
        Base.Patcher<Func<string, string>>("directory_patcher", directory =>
        {
            var cdDirectory = Saving.Save.Get("cdDirectory");
            return cdDirectory is string text && text.Length > 0 ? text : directory;
        });

        Base.Register("ls", Ls);
        Base.Register("cat", Cat);
        Base.Register("cd", Cd);
    }

    // Drop all virtual files and return a fresh global file system.
    public static FileSystem ResetFilesystem()
    {
        Files = new Dictionary<string, ProtectedList>();
        Directories = new List<string>();
        Fs = new FileSystem(Files, Directories);
        return Fs;
    }

    // Make fileSystem the process-wide file system used by commands.
    public static FileSystem UseFilesystem(FileSystem fileSystem)
    {
        Fs = fileSystem;
        Files = fileSystem.Files;
        Directories = fileSystem.Directories;
        return Fs;
    }

    // Create the standard HumanOS directory tree and return the global FS.
    public static FileSystem InitBaseFileSystem()
    {
        Import();
        Base.EnsureInitialized();
        var fileSystem = ResetFilesystem();
        var (username, _, hostname, _) = Base.ReadUserInfo();
        if (username.Length == 0 || username.Contains('/') || username.Contains('\\') || username is "." or "..")
            throw new ArgumentException($"invalid username in flags/userinfo: '{username}'");

        var standardDirs = new[]
        {
            "/", "/bin", "/boot", "/dev", "/etc", "/home", "/home/perhaps", $"/home/{username}",
            "/lib", "/lib64", "/media", "/mnt", "/opt", "/proc", "/root", "/run", "/sbin", "/srv",
            "/sys", "/tmp", "/usr", "/usr/bin", "/usr/include", "/usr/lib", "/usr/lib64",
            "/usr/local", "/usr/local/bin", "/usr/sbin", "/usr/share", "/var", "/var/cache",
            "/var/lib", "/var/log", "/var/tmp", "/etc/faillocks",
        };
        foreach (var directory in standardDirs.Distinct())
            fileSystem.AddDirectory(directory, access: FsAccess.System);

        CreateFile("humansh", fileContent: new[] { "<BINARY>" }, fileOwner: "root", fileParent: "/bin", target: fileSystem, access: FsAccess.System);
        CreateFile("hostname", fileContent: new[] { hostname }, fileOwner: "root", fileParent: "/etc", target: fileSystem, access: FsAccess.System);
        CreateFile("hosts", fileContent: new[] { "127.0.0.1 localhost", "::1 localhost ip6-localhost ip6-loopback" }, fileOwner: "root", fileParent: "/etc", target: fileSystem, access: FsAccess.System);
        CreateFile("passwd", fileContent: new[]
        {
            "root:x:0:0:root:/root:/bin/humansh",
            "perhaps:x:1000:1000:Perhaps:/home/perhaps:/bin/humansh",
            $"{username}:x:1000:1000:{username}:/home/{username}:/bin/humansh",
        }, fileOwner: "root", fileParent: "/etc", target: fileSystem, access: FsAccess.System);
        CreateFile("group", fileContent: new[] { "root:x:0:", "perhaps:x:1000:", $"{username}:x:1000:" }, fileOwner: "root", fileParent: "/etc", target: fileSystem, access: FsAccess.System);
        CreateFile("fstab", fileContent: new[] { "/dev/sda1 / ext4 defaults 0 1", "tmpfs /tmp tmpfs defaults 0 0" }, fileOwner: "root", fileParent: "/etc", target: fileSystem, access: FsAccess.System);
        CreateFile("resolv.conf", fileContent: new[] { "nameserver 127.0.0.1" }, fileOwner: "root", fileParent: "/etc", target: fileSystem, access: FsAccess.System);
        CreateFile("os-release", fileContent: new[]
        {
            "NAME=\"HumanOS\"",
            "PRETTY_NAME=\"HumanOS v7.2.14-nature5-5-nature\"",
            "ID=humanos",
            "VERSION_ID=7.2.14",
        }, fileOwner: "root", fileParent: "/etc", target: fileSystem, access: FsAccess.System);
        CreateFile("shadow", filePermission: new[] { PermEnum.AccessDenied }, fileContent: new[]
        {
            "root:*:19000:0:99999:7:::",
            "perhaps:*:19000:0:99999:7:::",
            $"{username}:*:19000:0:99999:7:::",
        }, fileOwner: "root", fileParent: "/etc", target: fileSystem, access: FsAccess.System);
        CreateFile("messages", fileContent: new[] { "HumanOS boot log initialized" }, fileOwner: "root", fileParent: "/var/log", target: fileSystem, access: FsAccess.System);
        CreateFile("syslog", fileContent: new[] { "HumanOS syslog initialized" }, fileOwner: "root", fileParent: "/var/log", target: fileSystem, access: FsAccess.System);
        return fileSystem;
    }

    public static string PromptPatch(string prompt, (string Username, string PasswordHash, string Hostname, string Salt) userinfo, string dir)
    {
        _ = prompt;
        return $"\n[green]{Base.Escape(userinfo.Username)}@{Base.Escape(userinfo.Hostname)}[/green]:{Base.Escape(dir)}[cyan]$[/cyan] ";
    }

    static object? Ls(Arguments args)
    {
        var path = args.Count == 0 ? Cwd() : JoinPath(Cwd(), args[0]?.ToString() ?? "");
        ProtectedList entries;
        try
        {
            entries = Fs.ListDirectory(Normalize(path));
        }
        catch (DirectoryNotExists)
        {
            Base.Print($"ls: cannot access '{Base.Escape(path)}': No such directory");
            return null;
        }
        catch (AccessDenied)
        {
            Base.Print($"ls: cannot access '{Base.Escape(path)}': Access denied");
            return null;
        }
        foreach (var fileInfo in entries.Iterate())
        {
            var color = "white";
            if (fileInfo.FileAttributes.Contains("Directory"))
                color = "blue";
            var permissions = PermissionValues(fileInfo);
            if (permissions.Contains(PermEnum.AccessDenied))
                color = "red";
            if (permissions.Contains(PermEnum.Runnable) && color != "blue")
                color = "green";
            Base.Print($"[{color}]{Base.Escape(fileInfo.FileName)}[/{color}]");
        }
        return null;
    }

    static object? Cat(Arguments args)
    {
        if (args.Count == 0)
        {
            Base.Print("cat: missing operand");
            return null;
        }
        var path = Normalize(JoinPath(Cwd(), args[0]?.ToString() ?? ""));
        if (Fs.Directories.Contains(path))
        {
            Base.Print("cat: it's directory");
            return null;
        }
        try
        {
            var content = Fs.ReadFile(path);
            Base.Print(content, Markup: false, Emoji: false);
        }
        catch (DirectoryNotExists)
        {
            Base.Print($"cat: cannot access '{Base.Escape(args[0]?.ToString())}': No such directory");
        }
        catch (FileNotFoundException)
        {
            Base.Print($"cat: cannot access '{Base.Escape(args[0]?.ToString())}': No such file");
        }
        catch (AccessDenied)
        {
            Base.Print($"cat: cannot access '{Base.Escape(args[0]?.ToString())}': Access denied");
        }
        return null;
    }

    static object? Cd(Arguments args)
    {
        if (args.Count == 0)
        {
            Base.Print("cd: missing operand");
            return null;
        }
        var path = Normalize(JoinPath(Cwd(), args[0]?.ToString() ?? ""));
        try
        {
            Fs.ListDirectory(path);
        }
        catch (DirectoryNotExists)
        {
            Base.Print("cd: no such directory");
            return null;
        }
        catch (AccessDenied)
        {
            Base.Print("cd: access denied");
            return null;
        }
        Saving.Save.Set("cdDirectory", path);
        Saving.Save.Set("directory", path);
        return null;
    }

    #region Help Functions

    /*
    Create a file in the virtual file system.

    fileOwner: a string or a sequence of strings.
    Returns the index of the new file in its parent directory.
    */
    public static int CreateFile(
        string fileName,
        IReadOnlyList<PermEnum>? filePermission = null,
        IReadOnlyList<string>? fileContent = null,
        IReadOnlyList<string>? fileDate = null,
        object? fileOwner = null,
        string fileParent = "~",
        FileSystem? target = null,
        FsAccess access = FsAccess.User)
    {
        filePermission ??= new[] { PermEnum.Writable, PermEnum.Readable, PermEnum.Listable };
        fileContent ??= new[] { "" };
        fileDate ??= new[] { DateTime.Now.ToString() };
        var owners = fileOwner switch
        {
            null => new[] { "System" },
            string one => new[] { one },
            IEnumerable<string> many => many.ToArray(),
            _ => new[] { fileOwner.ToString() ?? "System" },
        };
        var fileSystem = target ?? Fs;
        var fileinfo = new FileInformation(
            fileName,
            new AttributeList(new[]
            {
                new FileAttribute("Permission", new object?[] { filePermission.ToList() }),
                new FileAttribute("Time", fileDate.Cast<object?>()),
                new FileAttribute("Owner", owners.Cast<object?>()),
                new FileAttribute("Contents", fileContent.Cast<object?>()),
            }));
        return fileSystem.AddFile(fileParent, fileinfo, access);
    }

    /*
    Create a directory.

    Pass either fullPath or directoryName + directoryParent.
    */
    public static int CreateDirectory(
        string directoryName = "",
        string directoryParent = "~",
        string fullPath = "",
        IReadOnlyList<PermEnum>? permissions = null,
        IReadOnlyList<string>? date = null,
        object? owner = null,
        FileSystem? target = null,
        FsAccess access = FsAccess.User)
    {
        string path;
        if (fullPath.Length > 0)
            path = Normalize(fullPath);
        else
            path = Normalize(JoinPath(directoryParent.Length == 0 ? "~" : directoryParent, directoryName));
        var owners = owner switch
        {
            null => new[] { "System" },
            string one => new[] { one },
            IEnumerable<string> many => many.ToArray(),
            _ => new[] { owner.ToString() ?? "System" },
        };
        var fileSystem = target ?? Fs;
        return fileSystem.AddDirectory(path, permissions, owners, date, access);
    }

    // Update an existing file; null arguments mean "keep unchanged".
    public static void WriteFile(
        string fileParent,
        string fileSourceName,
        string? fileName = null,
        IReadOnlyList<PermEnum>? filePermission = null,
        IReadOnlyList<string>? fileContent = null,
        IReadOnlyList<string>? fileDate = null,
        object? fileOwner = null,
        bool isDirectory = false,
        FsAccess access = FsAccess.User,
        FileSystem? target = null)
    {
        var fileSystem = target ?? Fs;
        var parent = Normalize(fileParent);
        if (!fileSystem.Files.TryGetValue(parent, out var files))
            throw new DirectoryNotExists($"The directory '{parent}' is not found in file system.");
        var sourceFile = files.Get(fileSourceName, true);
        var attributes = new Dictionary<string, FileAttribute>();
        foreach (var attribute in sourceFile.FileAttributes.Items)
            attributes[attribute.AttrName] = attribute;
        if (filePermission != null)
            attributes["Permission"] = new FileAttribute("Permission", new object?[] { filePermission.ToList() });
        if (fileContent != null)
            attributes["Contents"] = new FileAttribute("Contents", fileContent.Cast<object?>());
        if (fileDate != null)
            attributes["Time"] = new FileAttribute("Time", fileDate.Cast<object?>());
        if (fileOwner != null)
        {
            var owners = fileOwner is string one ? new[] { one } : ((IEnumerable<string>)fileOwner).ToArray();
            attributes["Owner"] = new FileAttribute("Owner", owners.Cast<object?>());
        }
        if (isDirectory)
            attributes["Directory"] = new FileAttribute("Directory", new object?[] { "yes" });
        var newName = fileName ?? sourceFile.FileName;
        var newFile = new FileInformation(newName, new AttributeList(attributes.Values));
        fileSystem.WriteFile(parent, fileSourceName, newFile, access);
    }

    #endregion
}
