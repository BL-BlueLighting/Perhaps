/*
doas -su mylife.root
Menu File

The game lives in this project.  Perhaps Framework is the library next
door; this file only starts chapters.  Take the ProjectReference away
and the framework is no longer in the game.  Take this project away
and the framework still builds.
*/

using Perhaps;

namespace DoasRootOfMyLife;

public static class Program
{
    // EasyCliMenu 库开发者出来挨打！
    // 示例和文档写的不一样！
    // 文档里的导入名是 cli_menu，实际安装后是 climenu。
    // 这边不引那个库，上下键菜单自己画，行为对齐原来的菜单。

    static readonly Dictionary<string, (string Name, string Description)> Chapters = new()
    {
        ["pre"] = ("序章 - Unexcepted Corruptions: 未知差错", "你从昏迷中醒来，发现自己处于 Emergency Mode (应急恢复模式，又称 CLI Mode)，与 manAI 一起拯救你自己。"),
        ["first"] = ("第一章 - Repent, then Recreate: 回头，然后重建", "<懒得写>"),
    };

    public static int Main()
    {
        Console.OutputEncoding = System.Text.Encoding.UTF8;
        Console.InputEncoding = System.Text.Encoding.UTF8;
        // flags/ 和 texts/ 都相对启动目录。跟 Python 里 chdir 到 Story/ 是一回事，
        // 这样框架不用知道游戏装在哪。
        Directory.SetCurrentDirectory(AppContext.BaseDirectory);

        try
        {
            return Menu();
        }
        catch (Exception ex) when (ex is ShellInterrupt or ShellEof)
        {
            Base.Clear();
            Base.Print("\n正在退出游戏 ...");
            return 0;
        }
    }

    static int Menu()
    {
        Base.Clear();
        var logo = File.Exists(Path.Combine("texts", "logo.txt"))
            ? File.ReadAllText(Path.Combine("texts", "logo.txt"))
            : "";
        Base.Print("[white]" + logo + "[/white]");
        Base.Print();
        Base.Print("doas -su mylife.root");
        Base.Print("Version 1.0.0");
        Base.Print("[italic]C# Version[/italic]");
        Base.Print();

        while (true)
        {
            var key = ChooseChapter(logo);
            if (key == null)
            {
                Base.Clear();
                Base.Print("正在退出游戏 ...");
                return 0;
            }
            RunChapter(key);
            // Python 的 run_chapter 跑完一章就 exit()。这里同样只进一章。
            return 0;
        }
    }

    static string? ChooseChapter(string logo)
    {
        var items = Chapters.ToList();
        var options = items.Select(item => item.Value.Name).Append("退出菜单").ToList();
        var header = logo.TrimEnd('\n') + "\n\ndoas -su mylife.root  |  Version 1.0.0  |  C# Version";
        var index = 0;
        while (true)
        {
            Base.Clear();
            Base.Print(header, Markup: false);
            Base.Print();
            Base.Print("[dim]↑/↓ 选择章节，Enter 确认，q / Esc 退出[/dim]");
            Base.Print();
            for (var i = 0; i < options.Count; i++)
            {
                if (i == index)
                    Base.Print($"[cyan]> {options[i]}[/cyan]");
                else
                    Base.Print($"  {options[i]}");
            }
            var key = Console.ReadKey(intercept: true);
            if (key.Key == ConsoleKey.UpArrow)
                index = (index - 1 + options.Count) % options.Count;
            else if (key.Key == ConsoleKey.DownArrow)
                index = (index + 1) % options.Count;
            else if (key.Key is ConsoleKey.Q or ConsoleKey.Escape)
                return null;
            else if (key.Key == ConsoleKey.Enter)
            {
                if (index == items.Count)
                    return null;
                return items[index].Key;
            }
        }
    }

    static void RunChapter(string chapterKey)
    {
        var chapter = Chapters[chapterKey];
        Base.Clear();
        Base.Print($"[bold cyan]{chapter.Name}[/bold cyan]");
        Base.Print($"[dim]{chapter.Description}[/dim]");
        Base.Print();
        Base.Input("[dim]按 Enter 开始游戏[/dim]");
        try
        {
            if (chapterKey == "pre")
                PreChapter.Run();
            else if (chapterKey == "first")
                FirstChapter.Run();
        }
        catch (SetupFinished)
        {
            // 初次设置写完账号就要求重启。菜单外面还会再退一次，和 Python 的 SystemExit 一样。
        }
        catch (Exception ex) when (ex is ShellInterrupt or ShellEof)
        {
            Base.Print("\n[yellow]章节已中断。[/yellow]");
        }
        catch (Exception)
        {
            Console.Error.WriteLine("章节运行失败。");
            throw;
        }
    }
}
