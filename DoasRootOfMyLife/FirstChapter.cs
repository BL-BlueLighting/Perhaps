/*
doas -su mylife.root
Chapter: 1 (first)

First chapter, Repent, then Recreate
What adventure more?
*/

using System.Diagnostics;
using Perhaps;
using Perhaps.Pm;

namespace DoasRootOfMyLife;

public static class FirstChapter
{
    static FileSystem Fs = new(new Dictionary<string, ProtectedList>(), new List<string>());
    static MpmManager? Mpm;
    static MpmController? MpmCli;

    static readonly Dictionary<string, Dictionary<string, object?>> MpmPackages = new()
    {
        ["mpm"] = new Dictionary<string, object?>
        {
            ["Name"] = "Memory Package Manager",
            ["Version"] = "6.0.0.3106",
            ["Author"] = "Holy Selbrights / BL.BlueLighting",
            ["Date"] = "2026/11/17 15:56:53",
        },
        ["perhaps-framework"] = new Dictionary<string, object?>
        {
            ["Name"] = "Perhaps Framework",
            ["Version"] = "1.0.1",
            ["Author"] = "BL.BlueLighting",
            ["Date"] = "2026/11/17 15:57:53",
        },
    };

    static readonly Dictionary<string, List<string>> MpmRegistrys = new()
    {
        ["mpm"] = new List<string> { "mpm" },
        ["perhaps-framework"] = new List<string>
        {
            "reboot", "ls", "cd", "cat", "manAI", "models", "clear",
            // and a lot, much, many!! i don't want to list it. LET'S DESTROY WORLDDDDDDD!
        },
    };

    public static void Run()
    {
        Framework.Import();
        FileUtil.Import();
        ManAi.Import();
        FastDebugger.Import();

        // Python 里这是模块级 enableDebugger = True，并不会写入 save.DebugSwitch。
        // debugger 命令仍要存档里的 DebugSwitch 才肯干活。
        FastDebugger.EnableDebugger = true;

        if (!Base.Flags("defaultslot"))
            FastUtil.SvSlot(1);

        if (Saving.Save.GotAttr("fileSystem"))
        {
            Fs = new FileSystem(new Dictionary<string, ProtectedList>(), new List<string>());
            Fs = FastUtil.FsInitialize(Fs);
        }
        else
        {
            Fs = MakeFilesAndDirectories();
        }

        Base.Patcher<Func<string, (string, string, string, string), string, string>>("prompt_patcher", (prompt, userinfo, dire) =>
        {
            if (FastUtil.SwGet() == "1001")
            {
                Base.Print("Fixing Help: systemutil, systemfixer");
                return "[red]EmergencyShell[/red]# ";
            }
            return FileUtil.PromptPatch(prompt, (userinfo.Item1, userinfo.Item2, userinfo.Item3, userinfo.Item4), dire);
        });

        ManAi.AiReg("1000", () =>
        {
            FastUtil.APrint("(-_-) zzZ");
            FastUtil.APrint("(-_+) 干嘛... 谁啊？");
            FastUtil.APrint("(!_!) Silenter! 是你诶");
            FastUtil.APrint("[cyan](^_^) I'M[/cyan] BACK!");
            FastUtil.APrint("(-_-) 不过现在我们应该干啥🤔");
            FastUtil.APrint("[cyan](@_@)[/cyan] 我不到啊");
            FastUtil.APrint("(⇀‸↼) ...");
            FastUtil.APrint("(≧▽≦) 我有一计！");
            FastUtil.APrint("       不如看看你 AI 化到哪了！");
            FastUtil.APrint("[cyan](?_?) 何[/cyan]意味...");
            FastUtil.APrint("");
            if (!FastUtil.AskPerm("执行命令", "models list", "列出所有模型"))
            {
                FastUtil.APrint("(?_?) 诶嘞？不同意？");
                FastUtil.APrint("(qwq) 你不同意就不能继续了诶...");
                return null;
            }
            FastUtil.APrint(":: Command Executing...");
            FastUtil.APrint("Executed. ErrCode=0, Result:");
            FastUtil.APrint("HumanOS AI System: Show model list.");
            FastUtil.APrint("   - manAI: 9182 billions data, training status: [TRAIN_SUCCESSFULLY]");
            FastUtil.APrint($"   - {FastUtil.UserInfoGet()[0]}: 5000+ billions data, training status: [MIGRATING_NERVOUS], arguments: 70%");
            FastUtil.APrint("   - (... use models initialize <ggufs> to add model)");
            FastUtil.APrint("(^_^) 70%!");
            FastUtil.APrint("[cyan](>﹏<)[/cyan] 痛！痛...嘶——哈——");
            FastUtil.APrint("(°□°;) 别吓我！");
            FastUtil.APrint("===== (你昏倒了过去)");
            Base.Sleep(2);
            Base.Print($"[red]{EmergencyBanner}[/red]");
            Base.Print();
            Base.Print("[red]EMERGENCY MODE -- RECOVERY[/red]");
            Base.Print("[yellow][!][/yellow]");
            Base.Print("We have detected your body is now in emergency mode. To recovery your body, we have opened an emergency shell.");
            Base.Print("Emergency shell user is high permission user, please be careful.");
            Base.Print("Emergency shell will boot in 5 seconds.....");
            FastUtil.APrint("Emergency shell will boot in 4 seconds....", delay: 1);
            FastUtil.APrint("Emergency shell will boot in 3 seconds...", delay: 1);
            FastUtil.APrint("Emergency shell will boot in 2 seconds..", delay: 1);
            FastUtil.APrint("Emergency shell will boot in 1 second.", delay: 1);
            FastUtil.APrint("\nEmergency shell is opening now...", delay: 0.5);
            return "1001";
        });

        Base.Register("systemutil", SystemUtil);
        // FAQ♂
        Base.Register("modprobe", ModProbe);

        ManAi.AiReg("1002", () =>
        {
            // print("FAQ♂")
            FastUtil.APrint("(   ) Only feels like nothing could be better when I am with you...");
            FastUtil.APrint("      When I am with you...");
            FastUtil.APrint("      Dance dance all night weaving we together");
            FastUtil.APrint("      It's a breakthrough, it's a breakthrough...");
            Base.Print();
            FastUtil.APrint("[cyan](?_?) 何意味... 为什么要唱 Xterfusion...[/cyan]");
            FastUtil.APrint("(-_-) zzZ");
            FastUtil.APrint("[cyan](@_@) (⚡ Flash Thinking...)[/cyan]");
            FastUtil.APrint("      好何意味。");
            FastUtil.APrint("      感觉不是唱的... 不是大哥你睡觉听 Xterfusion?");
            Base.Print();
            FastUtil.APrint("(-_+) 有人？");
            FastUtil.APrint("(^_^) yay! 是 Silenter");
            FastUtil.APrint("      给你带个好消息：在你昏迷的这段时间，HumanOS Modeler 加快了 AI 化进程，现在应该已经完成了！");
            if (!FastUtil.AskPerm("执行命令", "models list", "列出所有模型"))
            {
                FastUtil.APrint("(?_?) 诶嘞？不同意？");
                FastUtil.APrint("(qwq) 你不同意就不能继续了诶...");
                return null;
            }
            FastUtil.APrint(":: Command Executing...", delay: 2);
            Base.Print("Executed. ErrCode=0, Result:");
            Base.Print("HumanOS AI System: Show model list.");
            Base.Print("   - manAI: 9182 billions data, training status: [TRAIN_SUCCESSFULLY]");
            Base.Print($"   - {FastUtil.UserInfoGet()[0]}: 11225 billions data, training status: [MIGRATED], arguments: 100%");
            Base.Print("   - (... use models initialize <ggufs> to add model)");
            // it's sudden......
            if (!FastUtil.AskPerm("执行命令", "models add-util mpm --model 1", "添加 Memory Package Manager 到你的 utils 里"))
            {
                FastUtil.APrint(":: Command Executing...", delay: 4);
                Base.Print("Executed. ErrCode=0, Result:");
                Base.Print("HumanOS AI System: Add Util");
                Base.Print("    - Fetching remote resource /dev/enp2s1:brainet://huosai.humanos.com/api/models/add-util/util-fetch?name=mpm...");
                Base.Print("    - Fetched remote resource: Memory Package Manager (mpm) by Holy Selbrights");
                Base.Print("    - Downloading...");
                Base.Print("      ———————————————————————— 19.8MiB/19.8MiB 2.5MiB/s");
                Base.Print("    - Verifying remote resource hashes...");
                Base.Print("    = mpm.tar.gz SHA256:94c250f507a97d5e5fd1926157a766111d92f71b95397eee2850de43394202a5");
                Base.Print("    = mpm.sh SHA256:SKIP MD5:SKIP B64:TVBN");
                Base.Print("    - Creating soft-links...");
                Base.Print("    - Registering utils table...");
                Base.Print("    - Restarting AI model...");
                Base.Print("    - Failed to restart: Device or resources are busy");
                FastUtil.APrint("(O_O) Emm... 看起来似乎你得，呃，手动重启？");
                Saving.Save.Set("NeedReboot", true);
                FastUtil.SaveIt();
                return "1003";
            }
            return null;
        });

        ManAi.AiReg("1003", () =>
        {
            if (Saving.Save.Get("NeedReboot") is true)
            {
                FastUtil.APrint("(?_?) 啊嘞？不重启就想要加载 MPM 吗？");
                return "1003";
            }
            FastUtil.APrint("(^_^) yay!");
            FastUtil.APrint("      现在来试试 mpm!");
            Saving.Save.Set("MPMActivated", true);
            return "1004";
        });

        Base.Register("mpm", args =>
        {
            if (!Saving.Save.GotAttr("MPMActivated") || Saving.Save.Get("MPMActivated") is not true)
                return Base.CommandNotFound;
            return Controller().Run(args.Select(arg => arg.ToString()).ToList());
        });

        Base.Register("reboot", args =>
        {
            _ = args;
            Saving.Save.Set("NeedReboot", false);
            FastUtil.SaveIt();
            var exe = Environment.ProcessPath;
            if (exe != null)
            {
                Process.Start(new ProcessStartInfo(exe)
                {
                    UseShellExecute = false,
                    WorkingDirectory = Directory.GetCurrentDirectory(),
                });
            }
            // what great reboot way!
            Environment.Exit(0);
            return null;
        });

        ManAi.AiReg("1004", () =>
        {
            FastUtil.APrint("(^_^) yay!");
            FastUtil.APrint("      现在来试试 mpm!");
            Saving.Save.Set("MPMActivated", true);
            FastUtil.SaveIt();
            return null;
        });

        Base.Init();
        FastUtil.MkAchieve("Chapter 1: Repent, then Recreate", "游玩 Chapter 1。", "chapter1_played");
        Base.MainWhile();
    }

    static FileSystem MakeFilesAndDirectories()
    {
        Fs = FileUtil.InitBaseFileSystem();

        #region manAI

        FileUtil.CreateFile("WHEN_U_BACK.txt", fileContent: new[] { "Remember me! Use manAI!" }, fileParent: "~");
        FileUtil.CreateDirectory(fullPath: "/home/perhaps/models");
        FileUtil.CreateDirectory(fullPath: "/home/perhaps/models/trainingDatas");
        FileUtil.CreateDirectory(fullPath: "/home/perhaps/models/teacherModel");
        FileUtil.CreateDirectory(fullPath: "/home/perhaps/models/teacherModel/deepseek-v4-flash");
        FileUtil.CreateFile("configuration.toml", fileContent: new[]
        {
            "[official_api]",
            "endpoint=https://api.deepseek.com/chat/completions",
            "method=openai_v1",
            "api_key=sk-kfcCrazyThursdayVme50NotRealkeys",
            "[eula]",
            "agree=true",
        }, fileParent: "/home/perhaps/models/teacherModel/deepseek-v4-flash");
        FileUtil.CreateFile("configuration.toml", fileContent: new[]
        {
            "[settings]",
            "eula_agree=true",
            "model=deepseek-v4-flash/configuration.toml",
        }, fileParent: "/home/perhaps/models/teacherModel");
        for (var i = 0; i < 10; i++)
        {
            FileUtil.CreateFile(
                $"data_{i}.gguf",
                fileContent: new[] { "<BINARY>" },
                fileParent: "/home/perhaps/models/trainingDatas",
                fileOwner: "Perhaps",
                filePermission: new[] { PermEnum.Listable, PermEnum.AccessDenied, PermEnum.Unwritable });
        }
        FileUtil.CreateFile("prehot.py", fileContent: new[]
        {
            "from HumanOSmanAI import *",
            "aiObject = manAI()",
            "aiObject.create('./*.gguf')",
            "aiObject.fill()",
            "aiObject.prehot()",
            "aiObject.initialize()",
        }, fileParent: "/home/perhaps/models/trainingDatas/", fileOwner: "Perhaps",
            filePermission: new[] { PermEnum.Listable, PermEnum.Runnable, PermEnum.Readable });
        FileUtil.CreateFile("server.py", fileContent: new[]
        {
            "from .prehot import *",
            "import huOSsocket as socket",
            "sock = socket.socket(socket.ApiSock, socket.PostSock)",
            "sock.server()",
            "sock.bind('/dev/manAI')",
            "sock.mainloop = manAISocket()",
            "sock.mainloop.start()",
            "sock.start()",
            "print('manAI service started.')",
        }, fileParent: "/home/perhaps/models/trainingDatas/", fileOwner: "Perhaps",
            filePermission: new[] { PermEnum.Listable, PermEnum.Runnable, PermEnum.Readable });

        #endregion

        #region Stories
        #endregion

        #region Saving

        FastUtil.FsWriteSave(Fs);
        FastUtil.SaveIt();

        #endregion

        return Fs;
    }

    static MpmController Controller()
    {
        if (MpmCli == null)
        {
            Mpm = MpmManager.FromMpm(MpmPackages, MpmRegistrys);
            MpmCli = new MpmController(Mpm, "mpm");
        }
        return MpmCli;
    }

    static object? SystemUtil(Arguments args)
    {
        if (FastUtil.SwGet() != "1001")
        {
            Base.Print("HumanOS SystemUTIL");
            Base.Print(":: Undetected troubles. systemutils are not enabled.");
            return null;
        }
        if (args.Count < 1)
        {
            Base.Print("HumanOS SystemUTIL");
            Base.Print("systemutil shell: Open system utils shell");
            Base.Print();
            Base.Print("(humansh cannot use advanced syntaxes.)");
            return null;
        }
        if (args[0]?.ToString() != "shell")
            return null;

        Base.Print("HumanOS SystemUTIL Shell");
        Base.Print(":: Initializing...");
        Base.Print();
        Base.Print("Type ':h' or 'help' to list all commands.");
        while (true)
        {
            string ipt;
            try
            {
                ipt = Base.Input("> ");
            }
            catch (ShellInterrupt)
            {
                Base.Print(":: Shutting down...");
                continue;
            }
            var parts = ipt.Split(' ');
            var head = parts[0];
            // Python 用 str(list) ，所以 "h" in params 是子串判断。breatheMixer 里也有 h。原样留下。
            string? parameters = parts.Length > 1
                ? "[" + string.Join(", ", parts.Skip(1).Select(part => "'" + part + "'")) + "]"
                : null;

            if (head.StartsWith('!'))
            {
                try
                {
                    var cmdi = new Command(head[1..] + (parameters ?? ""));
                    cmdi.Parse();
                    cmdi.Execute();
                }
                catch
                {
                    Base.Print("Unexcepted exception.");
                }
            }

            if (head is "help" or "h")
            {
                Base.Print("HumanOS SystemUTIL");
                Base.Print(":h / :help / h / help - Help");
                Base.Print(":s / :status - Show statuses");
                Base.Print(":hmSocket / :hm / :hms - HumanOS HumanMod Socket connector middle component.");
                Base.Print(":rec / :r / :recovery - Run auto recovery");
            }
            else if (head is ":s" or ":status")
            {
                Base.Print(StatusText);
                Base.Print("\nOverall assessment: [bold red]Need to fix.[/bold red]");
                Base.Print("For fix, you should initialize HumanMod.");
                Base.Print("Execute '!modprobe hmos.HumanMod' to initialize.");
                Base.Print("After initialize, run ':hmSocket connect'.");
            }
            else if (head is ":hmSocket" or ":hm" or ":hms")
            {
                if (Saving.Save.Get("HumanModProbe") is not true)
                {
                    Base.Print("hmsocket: Cannot connect to HumanMod Service. Does it stopped?");
                    return null;
                }
                Base.Print("hmsocket: Connection established.");
                Base.Print("hmsocket: HumanMod utils enabled.");
                if (parameters == null)
                {
                    Base.Print("hmsocket: need arguments.");
                    Base.Print("          use :hm help / :hm h to list all HumanMod utils.");
                    return null;
                }
                if (parameters.Contains('h') || parameters.Contains("help"))
                {
                    Base.Print("hmsocket: HumanMod utils");
                    Base.Print("          :hm bpmReseter");
                    Base.Print("          :hm bpmTester");
                    Base.Print("          :hm breatheMixer");
                    Base.Print("          :hm oxygSlider");
                }
                else if (parameters.Contains("bpmReseter"))
                {
                    Base.Print("hmsocket: Hang up...");
                    Base.Print("          HumanMod is executing. Please do not do anything.");
                    Base.Print("[ HumanMod Broadcast ]");
                    Base.Print(":: Heart rate detected: 15BPM");
                    Base.Print(":: 15BPM < Too Low Deadline...");
                    Base.Print("   BPM Correction is running");
                    Base.Print();
                    FastUtil.APrint("[ [green]SUCCESS[/green] ] Heart daemon respond, setting to normal state...", delay: 3);
                    FastUtil.APrint("            Reset finished. Sending finish packet to socket...", delay: 2);
                    Base.Print("HumanMod BPMReset Finished.");
                    Base.Print();
                    Base.Print("hmsocket: Finish packet received. ");
                    Base.Print("          BPMReset process finished successfully.");
                    Saving.Save.Set("hmSock_BPMreset", true);
                    return null;
                }
                else if (parameters.Contains("bpmTester"))
                {
                    Base.Print("hmsocket: Creating request...");
                    Base.Print("          Request received...");
                    Base.Print("          Establishing connection...");
                    Base.Print("          Connected!");
                    Base.Print();
                    var testerList = new List<int>();
                    int BeatRandomer() => Random.Shared.Next(15, 125);
                    var count = Random.Shared.Next(1, 21);
                    for (var i = 0; i < count; i++)
                    {
                        var br = BeatRandomer();
                        Base.Print($"{i + 1} {br}"); // fstring 神力
                        testerList.Add(br);
                    }
                    var deadline = BeatRandomer();
                    var lowOrHigh = Random.Shared.Next(0, 2) == 1;
                    Base.Print("[ HumanMod BPM Tester ]");
                    Base.Print($"Select out BPMs {(lowOrHigh ? "higher" : "lower")} than {deadline} (equals no)");
                    string bpmslist;
                    try
                    {
                        bpmslist = Base.Input("Input number indexes, use space to split> ");
                    }
                    catch (FormatException)
                    {
                        Base.Print("Incorrect BPMs. Please try again.");
                        return null;
                    }
                    var bpms = bpmslist.Split(' ', StringSplitOptions.RemoveEmptyEntries);
                    if (bpms.Length < testerList.Count)
                    {
                        Base.Print("Incorrect BPMs. Please try again.");
                        return null;
                    }
                    var solves = new List<int>();
                    foreach (var beat in testerList)
                        solves.Add(lowOrHigh ? (beat > deadline ? beat : 0) : (beat < deadline ? beat : 0));
                    // Python 把玩家输入的字符串列表和整数列表直接比，永远不相等。
                    // 这里按数字比，不然这关没有正确解。0 仍然表示“不是要选的那一拍”。
                    var expected = solves.Where(beat => beat != 0).OrderBy(beat => beat).ToList();
                    var given = new List<int>();
                    foreach (var token in bpms)
                    {
                        if (!int.TryParse(token, out var number))
                        {
                            Base.Print("Incorrect BPMs. Please try again.");
                            return null;
                        }
                        given.Add(number);
                    }
                    given.Sort();
                    if (!given.SequenceEqual(expected))
                    {
                        Base.Print("Incorrect BPMs. Please try again.");
                        return null;
                    }
                    Base.Print("BPM Trouble found!");
                    Base.Print("Reseting...");
                    Base.Print("hmsocket: Reset packet received. Task finished successfully.");
                    Saving.Save.Set("hmSock_BPMTrouble", true);
                    return null;
                }
                else
                {
                    // 我懒了，不写
                    Base.Print("hmsocket: Access Denied.");
                    return null;
                }
            }
            else if (head is ":r" or ":rec" or ":recovery")
            {
                Base.Print("HumanOS SystemUTIL Auto Recovery");
                if (!Saving.Save.GotAttr("hmSock_BPMTrouble") || !Saving.Save.GotAttr("hmSock_BPMreset"))
                {
                    Base.Print(":: Detected unautomatic-recoverable troubles.");
                    Base.Print("   Please fix them first.");
                    return null;
                }
                Base.Print("Proceeding Auto Recovery...");
                Base.Print("Don't force shutdown or do anything...");
                for (var i = 0; i < 30; i++)
                {
                    Base.Print(".", End: "");
                    Base.Sleep(i);
                }
                Base.Print();
                Base.Print("Auto Recovery finished.");
                // 草好潦草的结尾
                // Python 源码这里写成了 swset(1002)。整数过不了类型检查，剧情键是 "1002"。
                FastUtil.SwSet("1002");
                return null;
            }
        }
    }

    static object? ModProbe(Arguments args)
    {
        void HumanMod()
        {
            Base.Print("HumanMod Service Initialized.");
            Base.Print("Socket service listening on /dev/hmsocket:*");
            Base.Print("Waiting devices...");
            Saving.Save.Set("HumanModProbe", true);
            FastUtil.SaveIt();
        }
        void Fallback() => Base.Print("modprobe: mod not found");

        var mods = new Dictionary<string, Action>(StringComparer.Ordinal)
        {
            ["hmos.HumanMod"] = HumanMod,
        };
        if (args.Count <= 0)
        {
            Base.Print("modprobe: need mod name");
            return null;
        }
        (mods.TryGetValue(args[0]?.ToString() ?? "", out var mod) ? mod : Fallback)();
        return null;
    }

    const string EmergencyBanner = """
███████╗███╗   ███╗███████╗██████╗  ██████╗ ███████╗███╗   ██╗ ██████╗██╗   ██╗    ███╗   ███╗ ██████╗ ██████╗ ███████╗
██╔════╝████╗ ████║██╔════╝██╔══██╗██╔════╝ ██╔════╝████╗  ██║██╔════╝╚██╗ ██╔╝    ████╗ ████║██╔═══██╗██╔══██╗██╔════╝
█████╗  ██╔████╔██║█████╗  ██████╔╝██║  ███╗█████╗  ██╔██╗ ██║██║      ╚████╔╝     ██╔████╔██║██║   ██║██║  ██║█████╗  
██╔══╝  ██║╚██╔╝██║██╔══╝  ██╔══██╗██║   ██║██╔══╝  ██║╚██╗██║██║       ╚██╔╝      ██║╚██╔╝██║██║   ██║██║  ██║██╔══╝  
███████╗██║ ╚═╝ ██║███████╗██║  ██║╚██████╔╝███████╗██║ ╚████║╚██████╗   ██║       ██║ ╚═╝ ██║╚██████╔╝██████╔╝███████╗
╚══════╝╚═╝     ╚═╝╚══════╝╚═╝  ╚═╝ ╚═════╝ ╚══════╝╚═╝  ╚═══╝ ╚═════╝   ╚═╝       ╚═╝     ╚═╝ ╚═════╝ ╚═════╝ ╚══════╝
                                                                                                                       
""";

    const string StatusText = """
HumanOS Body Statuses

- Vital Signs:
    :: Body Temperature - [red]Too Low[/red]: 10 C
    :: Heart Rate - [red]Too Low[/red]: 15 BPM
    :: Respiratory Rhythm - Unstable
    :: Blood Pressure - [red]Too High[/red]
    :: Oxygen Saturation - [red]Too Low[/red] - 56%
- Neurological and Sensory:
    :: Consciousness Level - [yellow]Low[/yellow]
    :: Vision - [dim]Unactive[/dim]
    :: Hearing - [dim]Unactive[/dim]
    :: Touch Sensation - [dim]Unactive[/dim]
    :: Balance - [dim]Active[/dim]
    :: Pain Sensation - [red]Brain, Breathe, Hand, Thinking, Brain Cell[/red]
- Musculoskeletal System:
    :: Muscle Strength - [yellow]Too Low[/yellow]
    :: Muscle Tone - Active
    :: Joint Range of Motion - Brisk
    :: Standing Balance - Active
    :: Gait - Brisk
- Respiratory and Circulatory:
    :: Pulmonary Ventilation - [yellow]Unstable[/yellow]
    :: Cardiac Pumping - [red]Too Slow[/red]
    :: Peripheral Circulation - Active
- Digestive and Metabolic:
    :: Appetite - Active
    :: Gastrointestinal Motility - Doing Something
    :: Urination - Nothing
    :: Defecation - Nothing
    :: Blood Glucose Regulation - Active
    :: Water and Electrolyte Balance - Active
- Endocrine and Immune:
    :: Thyroid Function - Active
    :: Adrenal Function - Active
    :: Immune Defense - Active
    :: Inflammatory Response - Nothing
- Skin and Thermoregulation:
    :: Skin Integrity - Active
    :: Sweating - [yellow]Too Much[/yellow]
    :: Thermoregulation - [bold red]UNCONTROLLABLE[/bold red]
- Sleep and Energy:
    :: Wakefulness - [dim]No response[/dim]
    :: Sleep Rhythm - Stable
    :: Physical Stamina - Active
    :: Fatigue Sensation - Nothing
""";
}

sealed class MpmController : CliController
{
    // Memory Package Manager CLI，底层换成 Perhaps PM。

    public MpmController(PackageManager manager, string name) : base(manager, name) { }

    public override void PrintVersion()
    {
        // 雷霆大汉堡，来自 asciiart.website, by Ric Hotchkiss
        Base.Print(
"""

                    _____________
           ._===~~~\~' .K!.r  .L,~~~~==__
        _=~'  j-!+  =-  /-:L _  _ .=  =- ~\=_
     .=~.= !+_   -f_ ~\_   ./.=`\r       ~X  ~\
    :'j-    ` .  ~~'+' -=/'`~ __ ._ !@:, `' +, \
   .@      ~' ~) -r-  L  /f.L  j  ._`  ',  :    \
   |          `   ~-  `  \  :L ! ,'`- :!'-= '   `;
  .d,                        /=  ~-    '         \
/~L+t_                                         _=+\
D~.j/\f=\__                                ._=*~~Z~t\;
b/VGf\qr===MMmm____                  .__=q/V*5\_Z=\d,)
b !, | !r==| \ ~~G+*#P~Zrqm=====q=fT7'    \NL,\`*mL_~
 ~\+LGW#W_  |d  .Df~.t/ W\/;    `@~K4;      bZ8   .!
 -b`tL    \+P/\=f~\=d   #+7|     b4' `\    .*/M; /'
 |#P\=*Gmr_d +__    t__4d)G#qmmmm'!_, `\__q)K/K#~
  #bd /  `~~~~~~~*@*+~P#@|| Tf \==q==+*****T~/|##b
  VN(5N\__,       |.__b*!`~=d_d__|        |_bW5t5
   b\TqNLL(T5T5T5T5\=_,        `~T855T5T5X#N5\*/
   |\L\\T5NqNqNLLLLLXK=,     .(bLLGqN5T\L)/' |
   |  Y+LL\\\\\\\\\\\\\\5T\r~~Vt5\\LL+=f~'   :'
   \     `~~\=+\LLLLLLLLLLLb .+=+=~~'         :'
    t-\_                   !_/            _=.='
     \ ~~==\__             '         /==T/='
       ~~===__,~~~~~\========/~~~~~ .__=~'
              `~~======\____======~~'
              
    Memory Package Manager - What delicious!
    Version 6.0.0.3106 - by Holy Selbrights
    
    (c) Copyright 2023~2025 BL.BlueLighting
    (c) Copyright 2025~now Holy Selbrights
    
    This program can redistribute under MIT License.
""", Markup: false);
    }
}
