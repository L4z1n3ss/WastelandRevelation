using Microsoft.Data.Sqlite;
using NuGet.Protocol.Plugins;
using System;
using System.Collections.Generic;
using System.Data;
using System.Reflection;
using Terraria;
using TerrariaApi.Server;
using TShockAPI;

namespace WastelandRevelation
{
    [ApiVersion(2, 1)]
    public class Task : TerrariaPlugin
    {
        //定义插件的作者名称
        public override string Author => "Laziness";

        //插件的一句话描述
        public override string Description => "荒原启示录任务系统";

        //插件的名称
        public override string Name => "TaskSystem";

        //插件的版本
        public override Version Version => Assembly.GetExecutingAssembly().GetName().Version;

        public static MainTasks mainTasks = new MainTasks();
        public static TaskDB taskDb;
        public static IDbConnection connection { get; private set; }
        public Task(Main game) : base(game)
        {
        }

        //插件加载时执行的代码
        public override void Initialize()
        {
            bool flag = !Directory.Exists(Path.Combine(TShock.SavePath, @"WastelandRevelation/TaskSystem"));
            if (flag)
            {
                Directory.CreateDirectory(Path.Combine(TShock.SavePath, @"WastelandRevelation/TaskSystem"));
                TShock.Log.ConsoleError("为找到荒原启示录任务系统文件夹,已创建");
            }

            MainTasks.LoadConfig();
            mainTasks = MainTasks.Read(MainTasks.path);

            connection = new SqliteConnection($"Data Source={TaskDB.dbPath}");
            taskDb = new TaskDB(connection);

            Commands.ChatCommands.Add(new Command("rpg",ShowTaskInfo,"taskinfo","任务信息","任务"));
            Commands.ChatCommands.Add(new Command("rpg",FinishTask,"完成任务","完成","finish"));

            ServerApi.Hooks.NetGreetPlayer.Register(this, OnGreetPlayer);
            ServerApi.Hooks.NpcKilled.Register(this, CheckNpcKilled);
            GetDataHandlers.PlayerUpdate += CheckInv;
            GetDataHandlers.PlayerUpdate += CheckUsing;
        }

        public void ShowTaskInfo(CommandArgs args)
        {
            TSPlayer plr = args.Player;
            if (!args.Player.IsLoggedIn)
            {
                plr.SendErrorMessage("你还没登录,无法使用此指令");
            }
            else
            {
                TaskDB.PlayerTaskInfo info = taskDb.QueryPlayer(plr.Name);

                if (info != null && mainTasks.主线 != null)
                {

                    plr.SendInfoMessage("===当前任务信息===");
                    plr.SendInfoMessage($"任务序号: [c/00FFFF:{info.MainIndex}]");



                    switch (mainTasks.主线[info.MainIndex].类型)
                    {
                        case 0:
                            {
                                plr.SendInfoMessage($"拥有 [c/00FFFF:{mainTasks.主线[info.MainIndex].数量}] 个 [i/s1:{mainTasks.主线[info.MainIndex].ID}] [[c/00FFFF:{Lang.GetItemName(mainTasks.主线[info.MainIndex].ID)}]]");
                                break;
                            }

                        case 1:
                            {
                                plr.SendInfoMessage($"击杀 [c/00FFFF:{mainTasks.主线[info.MainIndex].数量}] 个 [[c/00FFFF:{Lang.GetNPCName(mainTasks.主线[info.MainIndex].ID)}]]");
                                break;
                            }
                        case 2:
                            {
                                plr.SendInfoMessage($"使用 [c/00FFFF:1] 个[i/s1:{mainTasks.主线[info.MainIndex].ID}] [[c/00FFFF:{Lang.GetItemName(mainTasks.主线[info.MainIndex].ID)}]]");
                                break;
                            }
                    }

                    if (mainTasks.主线[info.MainIndex].进度限制 == "" || mainTasks.主线[info.MainIndex].进度限制 == null)
                    {
                        plr.SendInfoMessage($"进度限制: [c/00FFFF:无]");
                    }
                    else
                    {
                        plr.SendInfoMessage($"进度限制: [c/00FFFF:{mainTasks.主线[info.MainIndex].进度限制}]");
                    }

                    plr.SendInfoMessage($"任务描述: [c/00FFFF:{mainTasks.主线[info.MainIndex].描述}]");
                    string itemIcons = "奖励物品: ";
                    foreach(var item in mainTasks.主线[info.MainIndex].奖励物品)
                    {
                        itemIcons += $"[i/s{item.堆叠}:{item.ID}] ";
                    }
                    args.Player.SendInfoMessage(itemIcons);
                    string buffNames = "";
                    foreach (var buff in mainTasks.主线[info.MainIndex].奖励BUFF)
                    {
                        buffNames += $"[c/00FFFF:{Lang.GetBuffName(buff)}]] ";
                    }
                    args.Player.SendInfoMessage($"奖励BUFF: " + buffNames);

                    plr.SendInfoMessage($"你已完成 ([c/00FFFF:{info.MainTargetCmpltNum}]/{mainTasks.主线[info.MainIndex].数量})");

                }
                else
                {
                    plr.SendErrorMessage("暂无当前任务信息");
                    return;
                }


            }
        }
        //插件卸载时执行的代码
        public void CheckInv(object sender ,GetDataHandlers.PlayerUpdateEventArgs args)
        {
            TSPlayer plr = args.Player;
            TaskDB.PlayerTaskInfo info = taskDb.QueryPlayer(plr.Name);
            if (info != null)
            {
                if (mainTasks.主线.Count == info.MainIndex)
                {
                    if (mainTasks.主线[info.MainIndex].类型 == 0)
                    {


                        foreach (var item in plr.Inventory)
                        {
                            if (item.netID == mainTasks.主线[info.MainIndex].ID)
                            {
                                if (info.MainTargetCmpltNum < item.stack && item.stack <= mainTasks.主线[info.MainIndex].数量)
                                {
                                    taskDb.UpdatePlayer(plr.Name, "MainTargetCmpltNum", item.stack);
                                    CorePlugin.SetStatus(args.Player);
                                    /*  plr.SendInfoMessage($"当前任务: 拥有 [c/00FFFF:{mainTasks.主线[info.MainIndex].数量}] 个 [i/s1:{mainTasks.主线[info.MainIndex].ID}] 已完成([c/00FFFF:{item.stack}]/{mainTasks.主线[info.MainIndex].数量})");*/
                                }
                                else if (item.stack > mainTasks.主线[info.MainIndex].数量)
                                {
                                    taskDb.UpdatePlayer(plr.Name, "MainTargetCmpltNum", mainTasks.主线[info.MainIndex].数量);
                                    CorePlugin.SetStatus(args.Player);
                                    /*plr.SendInfoMessage($"当前任务: 拥有 [c/00FFFF:{mainTasks.主线[info.MainIndex].数量}] 个 [i/s1:{mainTasks.主线[info.MainIndex].ID}] 已完成([c/00FFFF:{mainTasks.主线[info.MainIndex].数量}]/{mainTasks.主线[info.MainIndex].数量})");*/
                                }

                            }
                        }


                    }
                }
            }
        }

        public void CheckUsing(object sender, GetDataHandlers.PlayerUpdateEventArgs args)
        {
            TSPlayer plr = args.Player;
            TaskDB.PlayerTaskInfo info = taskDb.QueryPlayer(plr.Name);
            if (info != null)
            {
                if (args.Control.IsUsingItem && args.Player.TPlayer.HeldItem.netID == mainTasks.主线[info.MainIndex].ID)
                {

                   if(info.MainTargetCmpltNum < mainTasks.主线[info.MainIndex].数量)
                    {
                        taskDb.UpdatePlayer(plr.Name, "MainTargetCmpltNum", info.MainTargetCmpltNum + 1);
                        plr.SendInfoMessage($"当前任务: 使用 [c/00FFFF:{mainTasks.主线[info.MainIndex].数量}] 个 [[c/00FFFF:{Lang.GetItemName(mainTasks.主线[info.MainIndex].ID)}]] 已完成([c/00FFFF:{info.MainTargetCmpltNum + 1}]/{mainTasks.主线[info.MainIndex].数量})");

                        CorePlugin.SetStatus(args.Player);
                    }
                    else
                    {
                        taskDb.UpdatePlayer(plr.Name, "MainTargetCmpltNum", mainTasks.主线[info.MainIndex].数量);
                        plr.SendInfoMessage($"当前任务: 使用 [c/00FFFF:{mainTasks.主线[info.MainIndex].数量}] 个 [[c/00FFFF:{Lang.GetItemName(mainTasks.主线[info.MainIndex].ID)}]] 已完成([c/00FFFF:{mainTasks.主线[info.MainIndex].数量}]/{mainTasks.主线[info.MainIndex].数量})");

                        CorePlugin.SetStatus(args.Player);
                    }
                }
            }
        }

      

        public void CheckNpcKilled(NpcKilledEventArgs args)
        {
            if (args.npc.lastInteraction == 255 || args.npc.lastInteraction < 0 || !TShock.Players[args.npc.lastInteraction].IsLoggedIn)
            {
                return;
            }
            TSPlayer plr = TShock.Players[args.npc.lastInteraction];
            TaskDB.PlayerTaskInfo info = taskDb.QueryPlayer(plr.Name);
            if(info != null)
            {
                if (mainTasks.主线[info.MainIndex].ID == args.npc.netID)
                {
                    if(info.MainTargetCmpltNum < mainTasks.主线[info.MainIndex].数量)
                    {
                        taskDb.UpdatePlayer(plr.Name, "MainTargetCmpltNum", info.MainTargetCmpltNum + 1);
                        plr.SendInfoMessage($"当前任务: 击杀 [c/00FFFF:{mainTasks.主线[info.MainIndex].数量}] 个 [[c/00FFFF:{Lang.GetNPCName(mainTasks.主线[info.MainIndex].ID)}]] 已完成([c/00FFFF:{info.MainTargetCmpltNum + 1}]/{mainTasks.主线[info.MainIndex].数量})");
                    }
                    else if(info.MainTargetCmpltNum == mainTasks.主线[info.MainIndex].数量)
                    {
                        taskDb.UpdatePlayer(plr.Name, "MainTargetCmpltNum", info.MainTargetCmpltNum);
                        plr.SendInfoMessage($"当前任务: 击杀 [c/00FFFF:{mainTasks.主线[info.MainIndex].数量}] 个 [[c/00FFFF:{Lang.GetNPCName(mainTasks.主线[info.MainIndex].ID)}]] 已完成([c/00FFFF:{mainTasks.主线[info.MainIndex].数量}]/{mainTasks.主线[info.MainIndex].数量})");
                    }
                }

            }



        }

        public void FinishTask(CommandArgs args)
        {
            TSPlayer plr = args.Player;
            TaskDB.PlayerTaskInfo info = taskDb.QueryPlayer(plr.Name);
            if (!args.Player.IsLoggedIn)
            {
                plr.SendErrorMessage("你还没登录,无法使用此指令");
            }
            else if(info.MainIndex > Task.mainTasks.主线.Count - 1){

                plr.SendErrorMessage("你已经做完了全部任务!");

            }

            else
            {
                List<string> currentProg = Progress();
                

                foreach (var boss in currentProg)
                {
                    if(mainTasks.主线[info.MainIndex].进度限制 == "" || mainTasks.主线[info.MainIndex].进度限制 == null)
                    {
                        if (info.MainTargetCmpltNum >= mainTasks.主线[info.MainIndex].数量)
                        {
                            foreach (var cmd in mainTasks.主线[info.MainIndex].触发指令)
                            {
                                Utils.HandleCmd(cmd, args);
                            }
                            taskDb.UpdatePlayer(plr.Name, "MainIndex", info.MainIndex + 1);
                            taskDb.UpdatePlayer(plr.Name, "MainTargetCmpltNum", 0);
                            taskDb.UpdatePlayer(plr.Name, "MainCmpltNum", info.MainCmpltNum+1);
                            plr.SendSuccessMessage("你成功完成了当前任务!");
                            return;
                        }
                        else
                        {
                            plr.SendErrorMessage($"你未达到任务目标数量 还差 [c/00FFFF:{mainTasks.主线[info.MainIndex].数量 - info.MainTargetCmpltNum}] 个");
                            return;
                        }

                    }
                    else if(mainTasks.主线[info.MainIndex].进度限制 == boss)
                    {
                        if(info.MainTargetCmpltNum >= mainTasks.主线[info.MainIndex].数量)
                        {
                            foreach(var cmd in mainTasks.主线[info.MainIndex].触发指令)
                            {
                                Utils.HandleCmd(cmd,args);
                            }
                            taskDb.UpdatePlayer(plr.Name, "MainIndex", info.MainIndex + 1);
                            taskDb.UpdatePlayer(plr.Name, "MainTargetCmpltNum", 0);
                            plr.SendSuccessMessage("你成功完成了当前任务!");
                            return;
                        }
                        else
                        {
                            plr.SendErrorMessage($"你未达到任务目标数量 还差 [c/00FFFF:{mainTasks.主线[info.MainIndex].数量 - info.MainTargetCmpltNum}] 个");
                            return;
                        }
                    }
                    else
                    {

                    }
                    
                }

                plr.SendErrorMessage($"此任务进度限制为 [[c/00FFFF:{mainTasks.主线[info.MainIndex].进度限制}]] 无法完成此任务");
            }
        }

        public void OnGreetPlayer(GreetPlayerEventArgs args)
        {
            TaskDB.PlayerTaskInfo info = taskDb.QueryPlayer(TShock.Players[args.Who].Name);

            if (info == null)
            {
                taskDb.AddPlayer(TShock.Players[args.Who].Name);
            }
            else
            {

                TShock.Players[args.Who].SendSuccessMessage("您已经完成了" + info.MainCmpltNum + "个任务");
            }

        }
        protected override void Dispose(bool disposing)
        {
            if (disposing)
            {
                //移除所有由本插件添加的所有指令

           
            }
            base.Dispose(disposing);
        }



        //执行指令时对指令进行处理的方法
        public static List<string> Progress()//获取进度详情

        {
            List<string> list = new List<string>();
            if (NPC.downedSlimeKing)//史莱姆王
            {
                list.Add("史莱姆王");
            }
            else
            {
                list.Add("");
            }
            if (NPC.downedBoss1)//克苏鲁之眼
            {
                list.Add("克苏鲁之眼");
            }
            else
            {
                list.Add("");
            }
            if (NPC.downedBoss2)//世界吞噬者 或 克苏鲁之脑
            {
                list.Add("世界吞噬者,克苏鲁之脑");
            }
            else
            {
                list.Add("");
            }
            if (NPC.downedQueenBee)//蜂后
            {
                list.Add("蜂王");
            }
            else
            {
                list.Add("");
            }
            if (NPC.downedBoss3)//骷髅王
            {
                list.Add("骷髅王");
            }
            else
            {
                list.Add("");
            }
            if (NPC.downedDeerclops)//独眼巨鹿
            {
                list.Add("独眼巨鹿");
            }
            else
            {
                list.Add("");
            }
            if (Main.hardMode)
            {
                list.Add("血肉墙");
            }
            else
            {
                list.Add("");
            }

            if (NPC.downedQueenSlime)
            {
                list.Add("史莱姆皇后");
            }
            else
            {
                list.Add("");
            }
            if (NPC.downedMechBoss2)
            {
                list.Add("双子魔眼");
            }
            else
            {
                list.Add("");
            }
            if (NPC.downedMechBoss1)
            {
                list.Add("毁灭者");
            }
            else
            {
                list.Add("");
            }
            if (NPC.downedMechBoss3)
            {
                list.Add("机械骷髅王");
            }
            else
            {
                list.Add("");
            }
            if (NPC.downedPlantBoss)
            {
                list.Add("世纪之花");
            }
            else
            {
                list.Add("");
            }
            if (NPC.downedGolemBoss)
            {
                list.Add("石巨人");
            }
            else
            {
                list.Add("");
            }
            if (NPC.downedFishron)
            {
                list.Add("猪龙鱼公爵");
            }
            else
            {
                list.Add("");
            }
            if (NPC.downedEmpressOfLight)
            {
                list.Add("光之女皇");
            }
            else
            {
                list.Add("");
            }
            if (NPC.downedAncientCultist)
            {
                list.Add("拜月教邪教徒");
            }
            else
            {
                list.Add("");
            }
            if (NPC.downedMoonlord)
            {
                list.Add("月亮领主");
            }
            else
            {
                list.Add("");
            }
            if (NPC.downedGoblins)
            {
                list.Add("哥布林军队");
            }
            else
            {
                list.Add("");
            }
            if (NPC.downedPirates)
            {
                list.Add("海盗入侵");
            }
            else
            {
                list.Add("");
            }
            if (NPC.downedChristmasTree && NPC.downedChristmasSantank && NPC.downedChristmasIceQueen)
            {
                list.Add("霜月");
            }
            else
            {
                list.Add("");
            }
            if (NPC.downedHalloweenTree && NPC.downedHalloweenKing)
            {
                list.Add("南瓜月");
            }
            else
            {
                list.Add("");
            }
            if (NPC.downedMartians)
            {
                list.Add("火星暴乱");
            }
            else
            {
                list.Add("");
            }
            if (NPC.downedTowerSolar)
            {
                list.Add("日耀柱");
            }
            else
            {
                list.Add("");
            }
            if (NPC.downedTowerVortex)
            {
                list.Add("星旋柱");
            }
            else
            {
                list.Add("");
            }
            if (NPC.downedTowerNebula)
            {
                list.Add("星云柱");
            }
            else
            {
                list.Add("");
            }
            if (NPC.downedTowerStardust)
            {
                list.Add("星尘柱");
            }
            else
            {
                list.Add("");
            }
            return list;
        }
    }
}