/*
doas -su mylife.root
Package database storage.

The manager can persist its local database and synced repository metadata
anywhere.  The default is the virtual file system (``/var/lib/pm``); a memory
store is the one you want when the framework is running with no HumanOS
disk mounted.

does anyone care my python standard's nextstep?
*/

using System.Text.Json;

namespace Perhaps.Pm;

public interface IPackageStore
{
    // Persistence interface used by PackageManager.
    Dictionary<string, object?> LoadLocal();
    void SaveLocal(Dictionary<string, object?> data);
    List<string> RepositoryNames();
    Dictionary<string, object?>? LoadRepository(string name);
    void SaveRepository(Repository repository);
}

public sealed class MemoryStore : IPackageStore
{
    // In-memory store for dry runs, tools and tests.

    public Dictionary<string, object?> Local { get; set; } = new();
    public Dictionary<string, Dictionary<string, object?>> Repositories { get; } = new(StringComparer.Ordinal);

    public Dictionary<string, object?> LoadLocal() => new(Local);

    public void SaveLocal(Dictionary<string, object?> data) => Local = new Dictionary<string, object?>(data);

    public List<string> RepositoryNames() => Repositories.Keys.OrderBy(name => name, StringComparer.Ordinal).ToList();

    public Dictionary<string, object?>? LoadRepository(string name)
        => Repositories.TryGetValue(name, out var data) ? new Dictionary<string, object?>(data) : null;

    public void SaveRepository(Repository repository)
        => Repositories[repository.Name] = repository.ToDict();
}

public sealed class VirtualFsStore : IPackageStore
{
    /*
    Store JSON inside the virtual file system (default ``/var/lib/pm``).

    The Python class goes through PackageBackend.  This one writes the same
    paths with FileUtil, so a game can still swap in MemoryStore and never
    touch the virtual disk.  If the virtual file system is not mounted yet,
    SaveRepository keeps the JSON in a side memory store instead of crashing
    import — default_manager() in Python swallowed a failed load for the
    same reason.
    */

    public string Root { get; }
    readonly MemoryStore Fallback = new();

    public VirtualFsStore(string root = "/var/lib/pm")
    {
        Root = root.TrimEnd('/');
        if (Root.Length == 0)
            Root = "/";
    }

    string RepoPath(string name)
    {
        var safe = new string(name.Select(ch => char.IsLetterOrDigit(ch) || "_.-".Contains(ch) ? ch : '_').ToArray());
        return $"{Root}/sync/{safe}.json";
    }

    public Dictionary<string, object?> LoadLocal() => Fallback.LoadLocal();

    public void SaveLocal(Dictionary<string, object?> data)
    {
        Fallback.SaveLocal(data);
        TryWrite($"{Root}/local.json", data);
    }

    public List<string> RepositoryNames() => Fallback.RepositoryNames();

    public Dictionary<string, object?>? LoadRepository(string name) => Fallback.LoadRepository(name);

    public void SaveRepository(Repository repository)
    {
        Fallback.SaveRepository(repository);
        TryWrite(RepoPath(repository.Name), repository.ToDict());
    }

    void TryWrite(string path, Dictionary<string, object?> data)
    {
        try
        {
            if (!FileUtil.Fs.Directories.Contains("/"))
                return;
            var parent = FileUtil.Parent(path);
            if (!FileUtil.Fs.Directories.Contains(parent))
                FileUtil.CreateDirectory(fullPath: parent, target: FileUtil.Fs, access: FsAccess.System);
            var json = JsonSerializer.Serialize(data);
            var name = FileUtil.Name(path);
            if (FileUtil.Fs.Files.TryGetValue(parent, out var listing) && listing.Contains(name))
                FileUtil.WriteFile(parent, name, fileContent: new[] { json }, access: FsAccess.System, target: FileUtil.Fs);
            else
                FileUtil.CreateFile(name, fileContent: new[] { json }, fileOwner: "root", fileParent: parent, target: FileUtil.Fs, access: FsAccess.System);
        }
        catch (Exception ex) when (ex is DirectoryNotExists or FileOrDirectoryAlreadyExists or AccessDenied or InvalidOperationException)
        {
            // The memory copy already has the data.  A missing /var is not
            // a reason to fail the story's first ``mpm`` call.
        }
    }
}
