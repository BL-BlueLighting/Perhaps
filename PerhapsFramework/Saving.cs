/*
doas -su mylife.root
Saving System

A tiny JSON-backed key/value store used by FastUtil for save slots and by
the virtual file system for its serialized state.

The store deliberately does **not** protect against save tampering: a local
player can always edit their own save file.  What it *does* guarantee is:

- missing attributes raise (so typos are not silently turned into null);
- values are checked to be JSON serializable before anything is written;
- writes go to a temporary file in the same directory and are then moved
  into place (no truncated half-saves);
- paths must be relative and must not contain ``..``.
*/

using System.Dynamic;
using System.Text.Encodings.Web;
using System.Text.Json;

namespace Perhaps;

public sealed class Save : DynamicObject
{
    /*
    A dict-like JSON save state.

    ``save.Foo = 1`` stores the value under key ``Foo``;
    ``save.Foo`` reads it back.  ``Load`` / ``SaveTo`` do file I/O.

    The Python object let any attribute through.  This one does the same
    via ``dynamic``, and the explicit ``Get`` / ``Set`` / ``GotAttr``
    methods are there for the framework itself, which should not need
    the runtime binder.
    */

    const string EncodingName = "utf-8";

    public Dictionary<string, object?> Statuses { get; private set; } = new(StringComparer.Ordinal);

    public static string CheckRelativePath(string file)
    {
        // Reject absolute paths and ``..`` components.
        if (file == null)
            throw new ArgumentException("save path must be a string");
        if (file == "")
            throw new ArgumentException("save path must not be empty");
        if (Path.IsPathRooted(file))
            throw new ArgumentException($"save path must be relative: '{file}'");
        foreach (var part in file.Split(Path.DirectorySeparatorChar, Path.AltDirectorySeparatorChar))
        {
            if (part == "..")
                throw new ArgumentException($"save path must not contain '..': '{file}'");
        }
        return file;
    }

    public object? this[string key]
    {
        get
        {
            if (!Statuses.TryGetValue(key, out var value))
                throw new KeyNotFoundException(key);
            return value;
        }
        set => Statuses[key] = value;
    }

    public bool GotAttr(string name) => Statuses.ContainsKey(name);

    public object? Get(string name, object? Default = null)
        => Statuses.TryGetValue(name, out var value) ? value : Default;

    public void Set(string name, object? value) => Statuses[name] = value;

    public override bool TryGetMember(GetMemberBinder binder, out object? result)
    {
        // Only called when the runtime looks up a missing member.  Never
        // invent a null: that would hide typos, same as the Python
        // __getattr__ which raises AttributeError.
        if (Statuses.TryGetValue(binder.Name, out result))
            return true;
        result = null;
        return false;
    }

    public override bool TrySetMember(SetMemberBinder binder, object? value)
    {
        Statuses[binder.Name] = value;
        return true;
    }

    public override bool TryDeleteMember(DeleteMemberBinder binder)
    {
        if (!Statuses.Remove(binder.Name))
            return false;
        return true;
    }

    public string ToJson(int indent = -1)
    {
        // Python's default indent=-1 is rejected by json.dumps.  A negative
        // indent here means "do not pretty-print", so SaveTo can actually
        // write a file.
        try
        {
            var options = new JsonSerializerOptions
            {
                Encoder = JavaScriptEncoder.UnsafeRelaxedJsonEscaping,
                WriteIndented = indent > 0,
            };
            return JsonSerializer.Serialize(Statuses, options);
        }
        catch (NotSupportedException exc)
        {
            throw new InvalidOperationException($"save state is not JSON serializable: {exc.Message}", exc);
        }
    }

    public void LoadJson(string dump)
    {
        JsonDocument document;
        try
        {
            document = JsonDocument.Parse(dump);
        }
        catch (JsonException exc)
        {
            throw new InvalidOperationException($"invalid save JSON: {exc.Message}", exc);
        }

        using (document)
        {
            if (document.RootElement.ValueKind != JsonValueKind.Object)
                throw new InvalidOperationException("save JSON must contain an object at the top level");
            var data = new Dictionary<string, object?>(StringComparer.Ordinal);
            foreach (var property in document.RootElement.EnumerateObject())
                data[property.Name] = Normalize(property.Value);
            Statuses = data;
        }
    }

    public static object? Normalize(JsonElement element)
    {
        switch (element.ValueKind)
        {
            case JsonValueKind.String:
                return element.GetString();
            case JsonValueKind.True:
                return true;
            case JsonValueKind.False:
                return false;
            case JsonValueKind.Null:
            case JsonValueKind.Undefined:
                return null;
            case JsonValueKind.Number:
                if (element.TryGetInt64(out var integer))
                    return integer;
                return element.GetDouble();
            case JsonValueKind.Array:
                var list = new List<object?>();
                foreach (var item in element.EnumerateArray())
                    list.Add(Normalize(item));
                return list;
            case JsonValueKind.Object:
                var map = new Dictionary<string, object?>(StringComparer.Ordinal);
                foreach (var property in element.EnumerateObject())
                    map[property.Name] = Normalize(property.Value);
                return map;
            default:
                return element.GetRawText();
        }
    }

    public void Load(string file)
    {
        // Load state from *file*; missing file raises FileNotFoundException.
        var path = CheckRelativePath(file);
        LoadJson(File.ReadAllText(path));
    }

    public void SaveTo(string file)
    {
        // Atomically write the state to *file*.
        var path = CheckRelativePath(file);
        var dump = ToJson();
        var parent = Path.GetDirectoryName(Path.GetFullPath(path));
        if (string.IsNullOrEmpty(parent))
            parent = Directory.GetCurrentDirectory();
        Directory.CreateDirectory(parent);
        var tmp = Path.Combine(parent, ".save-" + Guid.NewGuid().ToString("N"));
        try
        {
            File.WriteAllText(tmp, dump);
            File.Move(tmp, path, overwrite: true);
        }
        catch
        {
            try { File.Delete(tmp); } catch (FileNotFoundException) { }
            throw;
        }
    }

    /*
    Compatibility interface.

    ``save(file, "r")`` loads *file*, ``save(file, "w")`` stores *file*,
    and ``save()`` returns the current state as JSON.
    */
    public string Call(string file = "", string act = "")
    {
        if (file == "")
        {
            if (act is not ("" or "r" or "w"))
                throw new ArgumentException($"unknown save action: '{act}'");
            return ToJson();
        }
        if (act == "r")
            Load(file);
        else if (act == "w")
            SaveTo(file);
        else
            throw new ArgumentException($"unknown save action: '{act}'");
        return ToJson();
    }

    public override string ToString() => ToJson();
}

public static class Saving
{
    // Process-wide save state (FastUtil and FileUtil share this object).
    public static readonly Save Save = new();
}
