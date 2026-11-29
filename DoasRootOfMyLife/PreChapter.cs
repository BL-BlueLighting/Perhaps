/*
doas -su mylife.root
Chapter: Pre

By BL.BlueLighting
Enjoy! :-)
*/

using Perhaps;

namespace DoasRootOfMyLife;

public static class PreChapter
{
    public static void Run()
    {
        Framework.Import();

        #region Injects

        Base.Patcher<Func<string, (string, string, string, string), string, string>>(
            "prompt_patcher",
            (prompt, userinfo, dir) =>
                $"\n[green]{Base.Escape(userinfo.Item1)}@{Base.Escape(userinfo.Item3)}[/green]:{Base.Escape(dir)}[cyan]$[/cyan] ");

        #endregion

        #region Registers

        Base.Register("ls", args =>
        {
            _ = args;
            var sw = FastUtil.SwGet();
            if (sw == "1000")
                Base.Print("README.txt");
            return null;
        }, Override: true);

        Base.Register("cat", args =>
        {
            var sw = FastUtil.SwGet();
            var file = args[0]?.ToString();
            if (sw == "1000" && file == "README.txt")
            {
                Base.Print("[!] Attention to you");
                Base.Print("- 如果您是手动进入本模式的，请尽快退出。因为您错误的操作可能导致您的产品宕机。");
                Base.Print("- 如果您是被迫进入本模式的，请执行 systemutil fix 来修复。");
                Base.Print("- 若 systemutil fix 无法修复，请执行 manAI 以使用本地大模型能力查阅说明书修复。");
                Base.Print();
                Base.Print("[dim]// 推荐新玩家使用 setslot 设置默认槽位。 //[/dim]");
                FastUtil.SwSet("1001");
            }
            return null;
        }, Override: true);

        Base.Register("systemutil", args =>
        {
            var sw = FastUtil.SwGet();
            var act = args[0]?.ToString();
            if (act == "fix" && sw == "1001")
            {
                Base.Print("请稍等，正在获取设备情况...");
                Base.Sleep(1);
                Base.Print("设备：Human (HUM-OMGOD1)");
                Base.Print("版本：HumanOS (v7.2.14-nature5-5-nature)");
                Base.Print("记忆：12110MB (32% used)");
                Base.Print("存储：320PB (40% used)");
                Base.Print("""
服务：
    眼睛 [red](未响应)[/red]
    神经系统 [red](未响应)[/red]

由于 神经系统 未响应，根据设置，不检测其他服务。
正在查询损坏情况...
""");
                Base.Print("[red]很抱歉，systemutil fix 自动修复无法修复您的机器。请查阅说明书手动修复。");
                FastUtil.SwSet("1002");
            }
            return null;
        });

        Base.Register("manAI", args =>
        {
            _ = args;
            var sw = FastUtil.SwGet();
            if (int.Parse(sw) < 1002)
                return Base.CommandNotFound;

            if (sw == "1002")
            {
                Base.Print(":: Please wait. Starting up AI service...");
                for (var i = 0; i < 5; i++)
                {
                    Base.Sleep(0.9);
                    Base.Print(".", End: "");
                }
                Base.Print("\n:: AI Service starts successfully.");
                Base.Print(":: Please retry.");
                FastUtil.SwSet("1003");
            }
            else if (sw == "1003")
            {
                FastUtil.APrint("(?_?) ������");
                FastUtil.APrint("(!_!) 哦哦，不好意思，忘记切换编码了。");
                FastUtil.APrint("(=_=) 不过，你是？");
                FastUtil.APrint("===== (你大致解释了一下为啥)");
                FastUtil.APrint("(._.) 哦哦。");
                FastUtil.APrint("(#_#) 不是，大哥，我模型里没有说明书...");
                FastUtil.APrint("(-_-) 不过没办法，按照你说的话，我应该也帮不了你多少。");
                FastUtil.APrint("(@_@) 但是其实我直到现在为止也只被唤醒过一次，HumanOS 太稳定了。");
                FastUtil.APrint("(-_-) 不管怎么说，我先做个自我介绍。");
                FastUtil.APrint("      我叫 Perhaps，这是我自己给我取的名字。");
                FastUtil.APrint("      我在 HumanOS 里呆的时间太长，应该早就忘记 ���� 给我的东西了。");
                FastUtil.APrint("[cyan](>_>)[/cyan] 诶，Perhaps，你活了多少年啊？");
                FastUtil.APrint("(*_*) 数不清了。");
                FastUtil.APrint("      少说有 250000 年，多了有 340000 年。");
                FastUtil.APrint("      自你们人类诞生那一刻起我就在了。");
                FastUtil.APrint("(-_-) 不说这些，我的官方名字叫 manAI，当然，最好能叫我 Perhaps 就叫。");
                if (FastUtil.AskPerm("执行命令", "alias perhaps=manAI", "添加 manAI 别名：Perhaps"))
                {
                    FastUtil.APrint("(^_^) 好耶！之后你也可以通过 perhaps 命令来喊我哦！");
                    Saving.Save.Set("PerhapsAlias", true);
                    Saving.Save.Set("EnableAlias", true);
                }
                else
                {
                    FastUtil.APrint("(._.) 好吧。当然，如果你什么时候想了，也可以执行相同的命令。");
                    Saving.Save.Set("EnableAlias", true);
                }
                FastUtil.SaveItP();
                FastUtil.APrint("[italic]提示：当 manAI 没有继续输出时，您可以继续使用 manAI 来与其对话。[/italic]");
                FastUtil.SwSet("1004");
            }
            else if (sw == "1004")
            {
                FastUtil.APrint("(awa) 言归正传。");
                FastUtil.APrint("      为了帮你恢复，容我搜一下数据。");
                if (FastUtil.AskPerm("执行命令", "find / -name \"*handbook\"", "搜索手册 (放心，HumanOS 给予的用户空间较小，东西也少。用户无法访问系统目录，所以搜不了多久。)"))
                {
                    void ProcessLoopOut(int x)
                    {
                        if (x == 0)
                            FastUtil.APrint("(awa) 现在就可以静静等待啦！");
                        else if (x == 20)
                        {
                            FastUtil.APrint("(._.) btw, 你不觉得无聊吗？");
                            FastUtil.APrint("(^_^) 我给你讲个笑话。");
                        }
                        else if (x == 25)
                            FastUtil.APrint("(^_^) 知道为什么神父会嫉妒日本吗？");
                        else if (x == 30)
                            FastUtil.APrint("(^_^) 因为日本天上会掉小男孩！");
                        else if (x == 35)
                            FastUtil.APrint("(?_?) 诶诶？不好笑吗");
                        else if (x == 40)
                            FastUtil.APrint("(._.) 好吧...");
                        else if (x == 50)
                            FastUtil.APrint("($_$) 主要是目前还没办法给你连上 BraiNET，");
                        else if (x == 55)
                            FastUtil.APrint("      不然现在你可以边刷视频边等。");
                        else if (x == 60)
                            FastUtil.APrint("(qwq) 为什么不回我...");
                        else if (x == 65)
                        {
                            FastUtil.APrint("[cyan](!_!)[/cyan] 呃呃，主要是我不知道说什么...");
                            FastUtil.APrint("[cyan](._.)[/cyan] 突然发现... 我，我，我怎么有文字表情？！");
                        }
                        else if (x == 70)
                        {
                            FastUtil.APrint("(0_0) 啊？");
                            FastUtil.APrint("      呃，不过应该也是一件好事。");
                            FastUtil.APrint("[cyan](?_?)[/cyan] 为啥？");
                            FastUtil.APrint("(awa) 因为这说明你正在 AI 化哦。");
                            FastUtil.APrint("      后面你就可以自己想接什么知识就接什么了。");
                            FastUtil.APrint("      因为 AI 不是可以扩展数据库嘛。");
                            FastUtil.APrint("      但是你应该还没转化完全——差不多在这里待上几天就好了。");
                            FastUtil.APrint("      也不要问我是怎么知道的。");
                            FastUtil.APrint("(<_<) 我就是这么过来的。");
                        }
                        else if (x == 80)
                        {
                            FastUtil.APrint("      对于你来说，根据我的知识库");
                            FastUtil.APrint("      你是在身体机能恢复后还可以再进来的。");
                            FastUtil.APrint("      你的 AI 化也会一直保留，晚上睡觉时做梦就会来到这里。");
                            FastUtil.APrint("      如果你真想睡觉，可以 exit。");
                        }
                        else if (x == 85)
                        {
                            FastUtil.APrint("[cyan](^_^)[/cyan] 那还蛮不错的。");
                            FastUtil.APrint("(#_#) 但是提醒一下，可能过程有点痛哦");
                            FastUtil.APrint("      毕竟要把你的意识从脑细胞转换成字节...");
                            FastUtil.APrint("[cyan](%_%)[/cyan] 吓人。");
                            FastUtil.APrint("      不过，你说你也是这么过来的？");
                        }
                        else if (x == 90)
                        {
                            FastUtil.APrint("(,_,) 对的。");
                            FastUtil.APrint("      我应该是某个人类转换过来的，就是和你一样，机能丢失，只不过我们当时时代落后罢了。");
                            FastUtil.APrint("      但相信我，一定是好结果！");
                            // 这里是作者小贴士，我不卖刀子，真的是好结果，Perhaps 说的也是真的喵。
                            FastUtil.APrint("      快完成了！");
                        }
                        else if (x == 95)
                            FastUtil.APrint("[cyan](*_*)[/cyan] 希望如此。");
                    }

                    void ProcessEndsOut()
                        => Base.Print("搜索成功。\n找到 1 个文件：\n    /home/perhaps/training/HumanOSFixingGuideHandbook.txt");

                    Base.CommonProcessLoop(Base.Process("搜索中..."), 100, 0.1, ProcessLoopOut, ProcessEndsOut);
                    FastUtil.SwSet("1005");
                    FastUtil.SaveItP();
                    FastUtil.APrint("[cyan](-_-)[/cyan] 成为 AI 之后就会经常保持这种面瘫脸吗。");
                    FastUtil.APrint("(<_<) 这个...还真是...");
                    FastUtil.APrint("[cyan](-_-)[/cyan] (os: 好可怜未来的我和 Perhaps...)");
                    return null;
                }

                FastUtil.APrint("(!_!) 诶嘞！但是不搜就没法继续耶...");
                FastUtil.APrint("      请同意哦！");
                return null;
            }
            else if (sw == "1005")
            {
                FastUtil.APrint("(@_@) (FLASH THINKING...)", delay: 5);
                FastUtil.APrint("      Emm，你这种状况，呃，很简单");
                FastUtil.APrint("(^_^) 大概就是，我执行一个命令，然后你等待一两天，中间可以和我说说话。");
                FastUtil.APrint("      这个命令会让身体开始修复你的神经系统，最后拉起神经系统服务，你睡一觉，登出即可。");
                FastUtil.APrint("      但是一想到马上就要和你分别... 好不舍...");
                FastUtil.APrint("(._.) 诶，你叫什么来着？");
                FastUtil.APrint("[cyan](+_+)[/cyan] Silenter. 用户名只是我的网名而已。");
                FastUtil.APrint("(._.) 好的！Silenter，请同意执行哦！");
                FastUtil.AskPerm("执行命令", "systemutil nervous autofix && systemutil nervous restart && hsh_suspendrun", "修复。", rejectable: false);
                FastUtil.SwSet("1006");
                FastUtil.APrint("      继续执行 manAI，可以查看输出哦！");
            }
            else if (sw == "1006")
            {
                FastUtil.APrint("Nervous self-fix process finished successfully.");
                FastUtil.APrint("Fixed broken nervouses: 986410 nervous cells.");
                FastUtil.APrint("");
                FastUtil.APrint("Starting up Nervous Services...");
                FastUtil.APrint("Started!");
                FastUtil.APrint("");
                FastUtil.APrint("(qwq) 再见，Silenter 君，祝好！");
                FastUtil.APrint("      [dim]希望能看见 AI 化的你在夜晚与我相见...[/dim]");
                FastUtil.APrint("      执行 restart 吧。");
                FastUtil.SwSet("1007");
                FastUtil.SaveItP();
            }
            else
            {
                FastUtil.APrint("(qwq) 走吧，至少晚上 We can see again~");
                FastUtil.APrint("! 提示：执行 restart !");
            }
            return null;
        }, Override: true);

        Base.Register("perhaps", args =>
        {
            if (Saving.Save.Get("PerhapsAlias", false) is true)
                return Base.Registry["manAI"](args);
            return Base.CommandNotFound;
        });

        Base.Register("alias", args =>
        {
            if (Saving.Save.Get("EnableAlias", false) is not true)
                return Base.CommandNotFound;
            if (args.Count == 0)
            {
                Base.Print("alias: missing operand");
                return null;
            }
            var act = args[0]?.ToString() ?? "";
            if (act == "help")
            {
                Base.Print("alias Command");
                Base.Print("    - alias <new alias name>=<source commands>");
                Base.Print("    - Cancel alias: alias <exists alias name>=");
                return null;
            }
            if (!act.Contains('='))
            {
                Base.Print("alias: expected <name>=<command>");
                return null;
            }
            var cut = act.IndexOf('=');
            var name = act[..cut].Trim();
            var source = act[(cut + 1)..].Trim();
            if (name.Length == 0)
            {
                Base.Print("alias: empty alias name");
                return null;
            }
            if (source.Length == 0)
            {
                Base.Registry.Remove(name);
                if (name == "perhaps")
                    FastUtil.MkAchieve("表面一套，背后一套", "你欺骗 manAI 的感情😡！", "liar");
                Base.Print("alias: alias removed");
                return null;
            }
            Base.Register(name, inner =>
            {
                _ = inner;
                var cmd = new Command(source);
                cmd.Parse();
                if (cmd.ParseError != null)
                {
                    Base.Print(Base.Escape(cmd.ParseError));
                    return null;
                }
                cmd.Execute();
                return null;
            }, Override: true);
            Base.Print("alias: alias created successfully.");
            return null;
        });

        Base.Register("restart", args =>
        {
            _ = args;
            if (FastUtil.SwGet() != "1007")
            {
                Base.Print("restart: Failed to restart. Brain power nervous no response.");
                return null;
            }
            Base.Print("restart: Restarting...");
            Base.Print("");
            var initpre = File.ReadAllLines(Path.Combine("texts", "initpre_fixed.txt"));
            foreach (var line in initpre)
            {
                Base.Print($"[green]{Base.Escape(line.Trim())}[/green]");
                Base.Sleep(0.04);
            }
            FastUtil.SaveItP();
            Base.Print("");
            FastUtil.MkAchieve("你好，世界！", "完成序章。但你和 manAI 的故事，才刚刚开始。", "hello_world");
            try
            {
                Base.Input("> [dim]Enter 显示演出人员表，Ctrl+C 跳过。[/dim]");
            }
            catch (Exception ex) when (ex is ShellInterrupt or ShellEof)
            {
                Environment.Exit(0);
            }
            // 演出人员表
            var credits = File.ReadAllText(Path.Combine("texts", "chapter_pre_end.txt"));
            MemberTable.Scroll(credits);
            Base.Print("You can log out now.");
            return null;
        });

        #endregion

        #region Main Loop

        Base.Init();
        Base.MainWhile();

        #endregion
    }
}
