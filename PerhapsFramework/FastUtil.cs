/*
doas -su mylife.root
Fast baseutils

Save slots, password verification, achievement helpers and convenience
wrappers around the virtual file system.
*/

namespace Perhaps;

public static class FastUtil
{
    public static int Slot = Config.DefaultSlot;
    static bool Imported;

    public static bool IsDigit(object? x)
    {
        try
        {
            _ = Convert.ToInt32(x);
            return true;
        }
        catch
        {
            return false;
        }
    }

    // Ask for input and retry until it matches the requested type/validator.
    public static string AskInput(
        string prompt,
        string? wantsType = null,
        string failureRetry = "输入格式错误，请重试。",
        Func<string, bool>? validator = null)
    {
        while (true)
        {
            string ipt;
            try
            {
                ipt = Base.Input(prompt);
            }
            catch (Exception ex) when (ex is ShellInterrupt or ShellEof)
            {
                Base.Print();
                throw;
            }
            if (wantsType == "int")
            {
                if (!int.TryParse(ipt, out _))
                {
                    Base.Print(failureRetry);
                    continue;
                }
            }
            else if (wantsType == "bool")
            {
                var low = ipt.Trim().ToLowerInvariant();
                if (low is "y" or "yes" or "true" or "1")
                    ipt = "True";
                else if (low is "n" or "no" or "false" or "0")
                    ipt = "False";
                else
                {
                    Base.Print(failureRetry);
                    continue;
                }
            }
            else if (wantsType != null && wantsType != "str")
            {
                throw new ArgumentException($"unsupported wantsType: '{wantsType}'");
            }
            if (validator != null && !validator(ipt))
            {
                Base.Print(failureRetry);
                continue;
            }
            return ipt;
        }
    }

    // Ask a yes/no question.  Empty input uses defaultAnswer.
    public static bool AskYn(string prompt = "确定吗？[Y/n]", string defaultAnswer = "y")
    {
        string res;
        try
        {
            res = Base.Input(prompt).Trim().ToLowerInvariant();
        }
        catch (Exception ex) when (ex is ShellInterrupt or ShellEof)
        {
            Base.Print();
            return false;
        }
        if (res == "")
            return defaultAnswer.Trim().ToLowerInvariant() == "y";
        if (res is "y" or "yes")
            return true;
        if (res is "n" or "no")
            return false;
        return defaultAnswer.Trim().ToLowerInvariant() == "y";
    }

    /*
    Set the active save slot.

    load: null follows Config.AutoLoadOnSlotSelect; pass false for callers
    that are about to write the slot instead (SvSSlot / SvOSlot / SvDSlot).
    */
    public static void SvSlot(int x, bool? load = null)
    {
        if (x < 0)
            throw new ArgumentException("save slot must be a non-negative integer");
        Slot = x;
        if (load == null)
            load = Config.SavePatchEnabled && Config.AutoLoadOnSlotSelect;
        if (load.Value)
            SvReload();
    }

    public static string SlotFile(int? x = null)
        => Path.Combine("flags", (x ?? Slot).ToString());

    // Load the active save slot.  A missing slot starts from an empty save.
    public static void SvReload()
    {
        try
        {
            Saving.Save.Load(SlotFile());
        }
        catch (FileNotFoundException)
        {
            Saving.Save.Statuses.Clear();
        }
        catch (Exception exc) when (exc is IOException or InvalidOperationException or ArgumentException)
        {
            Base.Print($":: [yellow]存档无法读取，已从空存档开始：{Base.Escape(exc.Message)}[/yellow]");
            Saving.Save.Statuses.Clear();
        }
    }

    static List<int> ListSlots()
    {
        if (!Directory.Exists("flags"))
            return new List<int>();
        var slots = new List<int>();
        foreach (var entry in Directory.GetFiles("flags"))
        {
            var name = Path.GetFileName(entry);
            if (int.TryParse(name, out var number))
                slots.Add(number);
        }
        slots.Sort();
        return slots;
    }

    static int ChooseSlot(string promptText, Func<string, bool>? validator = null)
    {
        Directory.CreateDirectory("flags");
        foreach (var entry in ListSlots())
            Base.Print($"[{entry}] 槽位 {entry}");
        var raw = AskInput(promptText, "int", "请输入正确的槽位数。请重试。", validator);
        return int.Parse(raw);
    }

    // Save the current in-memory state to a slot.
    public static bool SvSSlot()
    {
        Base.Clear();
        Base.Print("doas -su mylife.root");
        Base.Print("保存存档 - Save archive / save");
        Base.Print("");
        var chosen = ChooseSlot("[dim]输入您所需要选择的槽位 >[/dim] ");
        if (File.Exists(SlotFile(chosen)))
        {
            if (!AskYn(":: 检测到该槽位已有存档，仍要覆盖吗？[Y/n]", "n"))
            {
                Base.Print(":: 已取消操作。");
                return false;
            }
        }
        SvSlot(chosen, load: false);
        SaveItP();
        return true;
    }

    // Load a save slot.
    public static bool SvOSlot()
    {
        Base.Clear();
        Base.Print("doas -su mylife.root");
        Base.Print("加载存档 - Load archive / save");
        Base.Print("");
        var chosen = ChooseSlot("[dim]输入您所需要选择的槽位 >[/dim] ");
        Base.Print(":: [red]请注意，您加载存档后，目前内存中的存档将被覆盖。[/red]");
        if (AskYn(":: 继续吗？[Y/n] ", "y"))
        {
            Base.Print(":: 稍等，正在加载...");
            SvSlot(chosen, load: false);
            SvReload();
            Base.Print(":: 存档加载成功。");
            Base.Input("[dim]Enter 继续游戏 >[/dim] ");
            return true;
        }
        if (AskYn(":: 是否要保存内存存档到新的槽位中继续？[Y/n]", "y"))
        {
            if (SvSSlot())
            {
                Base.Print(":: 正在加载槽位...");
                SvSlot(chosen, load: false);
                SvReload();
                Base.Print(":: 存档加载成功。");
                Base.Input("[dim]Enter 继续游戏 >[/dim] ");
                return true;
            }
        }
        Base.Print(":: 取消保存存档，正在退出...");
        return false;
    }

    // Choose the default save slot.
    public static bool SvDSlot()
    {
        Base.Clear();
        Base.Print("doas -su mylife.root");
        Base.Print("选择默认存档 - Select default archive / save");
        Base.Print("");
        bool Validator(string s) => int.TryParse(s, out var n) && File.Exists(SlotFile(n));
        var chosen = ChooseSlot("[dim]输入您所需要选择的槽位 >[/dim] ", Validator);
        Base.Print(":: 稍等，正在切换存档...");
        Base.MkFlag("defaultslot", chosen.ToString());
        if (AskYn(":: 是否要立即加载该存档槽位？[Y/n]", "n"))
        {
            SvSlot(chosen, load: false);
            SvReload();
            Base.Print(":: 存档加载成功。");
            Base.Input("[dim]Enter 继续游戏 >[/dim] ");
            return true;
        }
        return false;
    }

    // Read storyWhere.
    public static string SwGet()
    {
        var value = Saving.Save.Get("storyWhere");
        if (value is not string text)
        {
            Saving.Save.Set("storyWhere", "1000");
            return "1000";
        }
        return text;
    }

    // Write storyWhere.
    public static void SwSet(string sw)
    {
        if (sw == null)
            throw new ArgumentException("storyWhere must be a string");
        Saving.Save.Set("storyWhere", sw);
    }

    // Print and wait (manAI style).
    public static void APrint(string text, double delay = 0.4)
    {
        Base.Print(text);
        Base.Sleep(delay);
    }

    // Ask the user for a permission.
    public static bool AskPerm(
        string permissionName,
        string permissionCommand,
        string permDesc,
        bool rejectable = true,
        string who = "manAI")
    {
        Base.Print($":: [cyan][索要权限][/cyan] {who} 申请{Base.Escape(permissionName)}。");
        Base.Print("   [dim]它将要执行：[/dim]");
        Base.Print($"       {Base.Escape(permissionCommand)}");
        Base.Print($"   [dim]作用：{Base.Escape(permDesc)}[/dim]");
        if (!rejectable)
        {
            Base.Print(":: 无法取消，已经过 Unrejectable Command 审查。");
            return true;
        }
        Base.Print(":: 是否同意？[Y/n] ", End: "");
        try
        {
            var yn = Base.Input().Trim().ToLowerInvariant();
            if (yn == "")
                return true;
            return yn is "y" or "yes";
        }
        catch (Exception ex) when (ex is ShellInterrupt or ShellEof)
        {
            Base.Print();
            return false;
        }
    }

    // Save the active slot without extra output.
    public static void SaveIt()
    {
        Directory.CreateDirectory("flags");
        Saving.Save.SaveTo(SlotFile());
    }

    // Save the active slot and announce it.
    public static void SaveItP()
    {
        Base.Print("[cyan][!][/cyan] 存档已保存！");
        SaveIt();
    }

    // Unlock an achievement once.
    public static void MkAchieve(string achieveName, string achieveDesc, string achieveId)
    {
        if (Base.Flags(achieveId))
            return;
        Base.Print($"[cyan][!][/cyan] 获得成就：{achieveName}");
        Base.Print($"    [dim]{achieveDesc}[/dim]");
        Base.MkFlag(achieveId, $":: 成就：{achieveName}\n    - {achieveDesc}");
    }

    // Store ifs in the in-memory save state.
    public static void FsWriteSave(FileSystem ifs) => Saving.Save.Set("fileSystem", ifs.DumpToFile());

    // Rebuild a file system from the in-memory save state.
    public static FileSystem FsFromSave()
    {
        var dump = Saving.Save.Get("fileSystem");
        if (dump is not string text || text.Length == 0)
            throw new InvalidOperationException("save state has no serialized file system");
        var ifs = new FileSystem(new Dictionary<string, ProtectedList>(), new List<string>());
        ifs.LoadFromFile(text);
        return ifs;
    }

    // Load saved file system state into ifs (or save ifs when empty).
    public static FileSystem FsInitialize(FileSystem ifs)
    {
        if (Saving.Save.GotAttr("fileSystem"))
        {
            try
            {
                var loaded = FsFromSave();
                ifs.Files.Clear();
                foreach (var pair in loaded.Files)
                    ifs.Files[pair.Key] = pair.Value;
                ifs.Directories.Clear();
                ifs.Directories.AddRange(loaded.Directories);
            }
            catch (Exception exc) when (exc is IOException or InvalidOperationException or ArgumentException)
            {
                Base.Print($":: [yellow]文件系统存档损坏，已重新初始化：{Base.Escape(exc.Message)}[/yellow]");
                FsWriteSave(ifs);
            }
        }
        else
        {
            FsWriteSave(ifs);
        }
        FileUtil.UseFilesystem(ifs);
        return ifs;
    }

    // Read the four userinfo fields as a list.
    public static List<string> UserInfoGet()
    {
        var info = Base.ReadUserInfo();
        return new List<string> { info.Username, info.PasswordHash, info.Hostname, info.Salt };
    }

    // Return true when the user is currently locked out.
    public static bool PasswdFaillock(IReadOnlyList<string> userinfo, FileSystem ifs)
    {
        string content;
        try
        {
            content = (string)ifs.ReadFile("/etc/faillocks/faillock", "str", FsAccess.System);
        }
        catch (Exception ex) when (ex is DirectoryNotExists or FileNotFoundException or AccessDenied)
        {
            return false;
        }
        var username = userinfo[0];
        var lines = content.Split('\n').Where(line => line.Trim().Length > 0).ToList();
        for (var index = 0; index < lines.Count; index++)
        {
            var columns = lines[index].Split('|');
            if (columns.Length < 5 || columns[0] != username)
                continue;
            if (!DateTime.TryParse(columns[3], out var lockedAt) || !int.TryParse(columns[4], out var duration))
                continue;
            if (lockedAt.AddSeconds(duration) > DateTime.Now)
                return true;
            lines.RemoveAt(index);
            var remaining = lines.Count > 0 ? lines : new List<string> { "" };
            FileUtil.WriteFile("/etc/faillocks", "faillock", fileContent: remaining, access: FsAccess.System, target: ifs);
            return false;
        }
        return false;
    }

    static void AddLock(IReadOnlyList<string> userinfo, FileSystem ifs, string requirer, int duration = 60)
    {
        var lockLine = string.Join("|", new[] { userinfo[0], requirer, "faillock", DateTime.Now.ToString("O"), duration.ToString() });
        string existing;
        try
        {
            existing = (string)ifs.ReadFile("/etc/faillocks/faillock", "str", FsAccess.System);
        }
        catch (Exception ex) when (ex is DirectoryNotExists or FileNotFoundException or AccessDenied)
        {
            existing = "";
        }
        var lines = existing.Split('\n')
            .Where(line => line.Trim().Length > 0 && line.Split('|')[0] != userinfo[0])
            .ToList();
        lines.Add(lockLine);
        var permissions = new[] { PermEnum.AccessDenied, PermEnum.Listable };
        try
        {
            if (!ifs.ListDirectory("/etc/faillocks", FsAccess.System).Contains("faillock"))
            {
                FileUtil.CreateFile("faillock", permissions, lines, fileOwner: new[] { "root" }, fileParent: "/etc/faillocks", target: ifs, access: FsAccess.System);
            }
            else
            {
                FileUtil.WriteFile("/etc/faillocks", "faillock", fileContent: lines, access: FsAccess.System, target: ifs);
            }
        }
        catch (DirectoryNotExists)
        {
            FileUtil.CreateDirectory(fullPath: "/etc/faillocks", target: ifs, access: FsAccess.System);
            FileUtil.CreateFile("faillock", permissions, lines, fileOwner: new[] { "root" }, fileParent: "/etc/faillocks", target: ifs, access: FsAccess.System);
        }
    }

    /*
    Full-featured login backend.

    This is the configurable counterpart of AskPass (similar to how
    FileSystem.AddFile is the explicit counterpart of CreateFile).
    It optionally applies the virtual file system's faillock record.
    */
    public static bool Login(
        IReadOnlyList<string>? userinfo = null,
        FileSystem? ifs = null,
        string? requirer = "sudo",
        int maxAttempts = 5,
        object? prompt = null,
        int lockDuration = 60)
    {
        var info = userinfo ?? UserInfoGet();
        if (info.Count < 4)
            throw new ArgumentException("userinfo must contain username, hash, hostname and salt");
        if (ifs != null && PasswdFaillock(info, ifs))
        {
            Base.Print($"{requirer ?? ""}: account is locked, please wait.");
            return false;
        }

        var prefix = requirer is not null && requirer != "[No Requirer]" ? $"{requirer}: " : "";
        var tuple = (info[0], info[1], info[2], info[3]);
        for (var i = 0; i < Math.Max(1, maxAttempts); i++)
        {
            var password = Base.AskPasswordOnce(tuple, requirer, prompt);
            if (password == null)
            {
                // Ctrl-C / EOF is a cancellation, not a failed attempt.
                return false;
            }
            if (Base.VerifyPassword(password, info[1], info[3]))
                return true;
            Base.Print($"{prefix}incorrect password. please try again.");
        }

        if (ifs != null)
        {
            AddLock(info, ifs, requirer ?? "sudo", lockDuration);
            Base.Print($"{prefix}too many incorrect password attempts; locked for {lockDuration} seconds.");
        }
        return false;
    }

    // Simplified login: default requirer/attempts/prompt, optional lockout.
    public static bool AskPass(IReadOnlyList<string>? userinfo = null, FileSystem? ifs = null)
        => Login(userinfo, ifs);

    // Backwards-compatible alias for the old passwd_checker name.
    public static bool PasswdChecker(
        IReadOnlyList<string>? userinfo = null,
        FileSystem? ifs = null,
        string? requirer = "sudo",
        int maxAttempts = 5,
        object? prompt = null,
        int lockDuration = 60)
        => Login(userinfo, ifs, requirer, maxAttempts, prompt, lockDuration);

    public static void Import()
    {
        if (Imported)
            return;
        Imported = true;

        Base.Register("setslot", _ => { SvDSlot(); return null; });
        Base.Register("openslot", _ => { SvOSlot(); return null; });
        Base.Register("loadslot", _ =>
        {
            if (AskYn(":: [yellow][ ! 警告 ][/yellow] 加载当前槽位存档后，内存中存档信息将会丢失。继续吗？[y/N]", "n"))
            {
                Base.Print(":: 稍等，存档加载中...");
                SvReload();
                Base.Print(":: 存档加载完毕。");
            }
            else
            {
                Base.Print(":: 用户拒绝，正在退出...");
            }
            return null;
        });
        Base.Register("resaveslot", _ => { SvSSlot(); return null; });
        Base.Register("saveslot", _ =>
        {
            if (AskYn(":: [yellow][ ! 警告 ][/yellow] 保存当前槽位存档后，文件中存档信息将会丢失。继续吗？[y/N]", "n"))
                SaveItP();
            else
                Base.Print(":: 用户拒绝，正在退出...");
            return null;
        });

        Base.Inject<Action>("before_quit", () =>
        {
            // Save the active slot when the shell exits normally.
            if (!(Config.SavePatchEnabled && Config.AutoSaveOnExit))
                return;
            // storyWhere is a core save key; initialize it even when the story has
            // not touched it yet, so every save carries the current story position.
            if (!Saving.Save.GotAttr("storyWhere"))
                Saving.Save.Set("storyWhere", "1000");
            try
            {
                SaveIt();
            }
            catch (Exception exc) when (exc is IOException or InvalidOperationException or ArgumentException)
            {
                Base.Print($":: [yellow]自动存档失败：{Base.Escape(exc.Message)}[/yellow]");
            }
        });

        // The historical behaviour was "load the default slot while importing
        // Perhaps.fastutil".  Keep it, but never let a broken slot crash the import.
        if (!LoadDefaultSlot())
        {
            if (Config.SavePatchEnabled && Config.AutoLoadOnStart && File.Exists(SlotFile()))
                SvReload();
        }
    }

    // Load flags/defaultslot if it exists and points at a valid slot.
    public static bool LoadDefaultSlot()
    {
        if (!Base.Flags("defaultslot"))
            return false;
        try
        {
            var chosen = int.Parse(Base.RdFlag("defaultslot").Trim());
            SvSlot(chosen, load: false);
            SvReload();
            return true;
        }
        catch (Exception exc) when (exc is FormatException or InvalidOperationException or IOException or ArgumentException)
        {
            Base.Print($":: [yellow]默认存档槽位无效，已忽略：{Base.Escape(exc.Message)}[/yellow]");
            return false;
        }
    }
}
