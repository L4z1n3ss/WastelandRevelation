using IL.ReLogic.Content.Sources;
using Microsoft.Data.Sqlite;
using Microsoft.Xna.Framework;
using Newtonsoft.Json;
using NuGet.Protocol.Plugins;
using System;
using System.Collections.Generic;
using System.Data;
using System.Reflection;
using System.Text.Json.Nodes;
using Terraria;
using Terraria.Localization;
using TerrariaApi.Server;
using TShockAPI;
using TShockAPI.DB;
using TShockAPI.Hooks;
using static WastelandRevelation.DB;
using System.Timers;
using OTAPI;
using System.Threading.Tasks;
using static TShockAPI.Hooks.PlayerHooks;
using EnchanceSystem;

namespace WastelandRevelation
{
    [ApiVersion(2, 1)]
    public class CorePlugin : TerrariaPlugin
    {
        //定义插件的作者名称
        public override string Author => "Laz1n3ss";

        //插件的一句话描述
        public override string Description => "荒原启示录MMORPG";

        //插件的名称
        public override string Name => "WastelandRevelation";

        //插件的版本
        public override Version Version => Assembly.GetExecutingAssembly().GetName().Version;

        public static DB db;

        public static IDbConnection connection { get; private set; }
        //插件的构造器
        public CorePlugin(Main game) : base(game)
        {
        }

        public static Config config = new Config();
        
        public static JobConfig jobConfig = new JobConfig();
        public override void Initialize()

        {

            base.Order = 1;
            Commands.ChatCommands.Add(new Command("rpg", SetSideBar, "sidebar", "侧边栏", "面板"));
            Commands.ChatCommands.Add(new Command("rpg" , Rank, "升级", "rank" ));
            Commands.ChatCommands.Add(new Command("rpg" , Advance, "进阶", "transjob","advance","转职" ));
            Commands.ChatCommands.Add(new Command("rpg" , ResetJob, "重置职业", "resetjob","重置等级","重置" ,"reset"));
            Commands.ChatCommands.Add(new Command("rpg" , ShowInfo, "信息", "info","查询"));
            Commands.ChatCommands.Add(new Command("rpg" , JobPreview, "预览", "preview"));

            bool flag = !Directory.Exists(Path.Combine(TShock.SavePath, @"WastelandRevelation"));
            if (flag)
            {
                Directory.CreateDirectory(Path.Combine(TShock.SavePath, @"WastelandRevelation"));
                TShock.Log.ConsoleError("为找到荒原启示录数据文件夹,已创建");
            }


            GeneralHooks.ReloadEvent += OnReload;
            ServerApi.Hooks.NetGreetPlayer.Register(this, OnGreetPlayer);
            ServerApi.Hooks.NpcKilled.Register(this, new HookHandler<NpcKilledEventArgs>(this.OnNpcKill));
            GetDataHandlers.KillMe += OnPlayerDie;
            PlayerHooks.PlayerChat += new PlayerChatD(OnChat);
            // ServerApi.Hooks.ServerChat.Register(this, OnChat);

            Config.LoadConfig();
            JobConfig.LoadConfig();
            
            config = Config.Read(Config.path);
            jobConfig = JobConfig.Read(JobConfig.path);

            connection = new SqliteConnection($"Data Source={DB.dbPath}");
            db = new DB(connection);
        }

        //插件卸载时执行的代码

        protected override void Dispose(bool disposing)
        {
            if (disposing)
            {
                //移除所有由本插件添加的所有指令

                GetDataHandlers.KillMe -= OnPlayerDie;
                GeneralHooks.ReloadEvent -= OnReload;
                ServerApi.Hooks.NetGreetPlayer.Deregister(this, OnGreetPlayer);
                ServerApi.Hooks.NpcKilled.Deregister(this, new HookHandler<NpcKilledEventArgs>(this.OnNpcKill));
            }
            base.Dispose(disposing);
        }

       
        public void  OnNpcKill(NpcKilledEventArgs args)
        {
            if(args.npc.lastInteraction == 255 || args.npc.lastInteraction < 0 || !TShock.Players[args.npc.lastInteraction].IsLoggedIn)
            {
                return;
            }
            if(args.npc.SpawnedFromStatue && config.NoCurForStatue)
            {
                return;
            }
            TSPlayer plr = TShock.Players[args.npc.lastInteraction];
            DB.PlayerInfo info = db.QueryPlayer(plr.Name);
            if(config.NoCurJobBeforeHardMode.Exists(job => job == info.Job))
            {
                return;
            }
            if(config.NoCurForKilling.Exists(npc => npc == args.npc.type))
            {
                return;
            }
            Random randCur = new Random();
            Random randExp = new Random();
            double rateCur = randCur.NextDouble() * (config.CurGainMaxRate - config.CurGainMinRate) + config.CurGainMaxRate;
            double rateExp = randCur.NextDouble() * (config.ExpGainMaxRate - config.ExpGainMinRate) + config.ExpGainMaxRate;
            db.GainCur(plr.Name, (long)(rateCur * args.npc.lifeMax), true);
            db.GainExp(plr.Name, (long)(rateExp * args.npc.lifeMax), true);

            

        }


        public void OnPlayerDie(object o ,GetDataHandlers.KillMeEventArgs args)
        {
            if (!args.Player.IsLoggedIn)
            {
                return;
            }
            if(config.CurLossMaxRate < 1 || config.ExpLossMaxRate < 1)
            {
                if (config.DeathPenalty)
                {
                    long cur = db.Query(args.Player.Name, QueryTypes.Currency);
                    long exp = db.Query(args.Player.Name, QueryTypes.Exp);
                    
                    if (cur > 0)
                    {
                        Random random = new Random();
                        double rate = random.NextDouble() * (config.CurLossMaxRate - config.CurLossMinRate) + config.CurLossMinRate;
                        db.LoseCur(args.Player.Name,(long)(cur * rate),true);
                        args.Player.SendWarningMessage($"你由于死亡被扣除了 [c/00FFFF:{(long)(cur * rate)}] {config.Currency}");
                    }
                    if (exp > 0)
                    {
                        Random random = new Random();
                        double rate = random.NextDouble() * (config.ExpLossMaxRate - config.ExpLossMinRate) + config.ExpLossMinRate;
                        db.LoseExp(args.Player.Name, (long)(exp * rate), true);
                        args.Player.SendWarningMessage($"你由于死亡被扣除了 [c/00FFFF:{(long)(exp * rate)}] Exp");

                    }
                }
            }

        }

       
        public static void SetStatus(TSPlayer plr)
        {
            
            string MaxCur;
            long Cur = db.Query(plr.Name, DB.QueryTypes.Currency);
            if (Main.hardMode && config.CurLimit)
            {
                MaxCur = config.HardModeCurLimit.ToString();
                if (Cur > Convert.ToInt64(MaxCur))
                {
                    db.UpdatePlayer(plr.Name, "Currency", MaxCur);
                }
                if (config.ShowSideBar)
                {
                    DB.PlayerInfo info = db.QueryPlayer(plr.Name);
                    TaskDB.PlayerTaskInfo taskInfo = Task.taskDb.QueryPlayer(plr.Name);
                    if (info.ShowJob == 1)
                    {
                        if (taskInfo.MainIndex <= Task.mainTasks.主线.Count - 1)//
                        {
                            if (Task.mainTasks.主线[taskInfo.MainIndex].进度限制 == null || Task.mainTasks.主线[taskInfo.MainIndex].进度限制 == "")
                            {
                                plr.SendData(PacketTypes.Status, $"<====「[c/E85827:荒原]•[c/5FFFFF:启示录]」====>                                                                        \n[i/s1:4463]职业: [c/FFFF00:{info.Job}]                                                                        \n[i/s1:1]等级: [c/FFFF00:{info.Level}]                                                                        \n[i/s1:3278]等级名称: [c/FFFF00:{info.LevelName}]                                                                        \n[i/s1:87]{config.Currency}: [c/FFFF00:{info.Currency}] / [c/00FFFF:{MaxCur}]                                                                        \n[i/s1:522]经验: [c/FFFF00:{info.Exp}]                                                                        \n[i/s1:149]任务: [c/FFFF00:{Task.mainTasks.主线[taskInfo.MainIndex].名称}] \n    已完成([c/00FFFF:{taskInfo.MainTargetCmpltNum}]/{Task.mainTasks.主线[taskInfo.MainIndex].数量}) \n    进度限制: [[c/00FFFF:无限制]]                                                                       \n\n\n\n\n\n\n\n\n\n\n\n\n\n\n\n\n\n\n\n\n\n\n\n\n\n\n\n\n\n\n\n\n\n\n\n\n\n\n\n");
                            }
                            else
                            {

                                plr.SendData(PacketTypes.Status, $"<====「[c/E85827:荒原]•[c/5FFFFF:启示录]」====>                                                                        \n[i/s1:4463]职业: [c/FFFF00:{info.Job}]                                                                        \n[i/s1:1]等级: [c/FFFF00:{info.Level}]                                                                        \n[i/s1:3278]等级名称: [c/FFFF00:{info.LevelName}]                                                                        \n[i/s1:87]{config.Currency}: [c/FFFF00:{info.Currency}] / [c/00FFFF:{MaxCur}]                                                                        \n[i/s1:522]经验: [c/FFFF00:{info.Exp}]                                                                        \n[i/s1:149]任务: [c/FFFF00:{Task.mainTasks.主线[taskInfo.MainIndex].名称}] \n    已完成([c/00FFFF:{taskInfo.MainTargetCmpltNum}]/{Task.mainTasks.主线[taskInfo.MainIndex].数量}) \n    进度限制: [[c/00FFFF:{Task.mainTasks.主线[taskInfo.MainIndex].进度限制}后]]                                                                       \n\n\n\n\n\n\n\n\n\n\n\n\n\n\n\n\n\n\n\n\n\n\n\n\n\n\n\n\n\n\n\n\n\n\n\n\n\n\n\n");

                            }
                        }
                        else
                        {

                            plr.SendData(PacketTypes.Status, $"<====「[c/E85827:荒原]•[c/5FFFFF:启示录]」====>                                                                        \n[i/s1:4463]职业: [c/FFFF00:{info.Job}]                                                                        \n[i/s1:1]等级: [c/FFFF00:{info.Level}]                                                                        \n[i/s1:3278]等级名称: [c/FFFF00:{info.LevelName}]                                                                        \n[i/s1:87]{config.Currency}: [c/FFFF00:{info.Currency}] / [c/00FFFF:{MaxCur}]                                                                        \n[i/s1:522]经验: [c/FFFF00:{info.Exp}]                                                                        \n[i/s1:149]任务: [c/00FFFF:已全部完成]                                                                       \n\n\n\n\n\n\n\n\n\n\n\n\n\n\n\n\n\n\n\n\n\n\n\n\n\n\n\n\n\n\n\n\n\n\n\n\n\n\n\n");


                        }
                    }
                }
            }
            else if(!Main.hardMode && config.CurLimit)
            {
                TaskDB.PlayerTaskInfo taskInfo = Task.taskDb.QueryPlayer(plr.Name);
                MaxCur = config.NormalModeCurLimit.ToString();
                if (Cur > Convert.ToInt64(MaxCur))
                {
                    db.UpdatePlayer(plr.Name, "Currency", MaxCur);
                }
                if (config.ShowSideBar)
                {
                    DB.PlayerInfo info = db.QueryPlayer(plr.Name);
                    if (info.ShowJob == 1)
                    {
                        if (taskInfo.MainIndex <= Task.mainTasks.主线.Count - 1)//
                        {
                            if (Task.mainTasks.主线[taskInfo.MainIndex].进度限制 == null || Task.mainTasks.主线[taskInfo.MainIndex].进度限制 == "")
                            {
                                plr.SendData(PacketTypes.Status, $"<====「[c/E85827:荒原]•[c/5FFFFF:启示录]」====>                                                                        \n[i/s1:4463]职业: [c/FFFF00:{info.Job}]                                                                        \n[i/s1:1]等级: [c/FFFF00:{info.Level}]                                                                        \n[i/s1:3278]等级名称: [c/FFFF00:{info.LevelName}]                                                                        \n[i/s1:87]{config.Currency}: [c/FFFF00:{info.Currency}] / [c/00FFFF:{MaxCur}]                                                                        \n[i/s1:522]经验: [c/FFFF00:{info.Exp}]                                                                        \n[i/s1:149]任务: [c/FFFF00:{Task.mainTasks.主线[taskInfo.MainIndex].名称}] \n    已完成([c/00FFFF:{taskInfo.MainTargetCmpltNum}]/{Task.mainTasks.主线[taskInfo.MainIndex].数量}) \n    进度限制: [[c/00FFFF:无限制]]                                                                       \n\n\n\n\n\n\n\n\n\n\n\n\n\n\n\n\n\n\n\n\n\n\n\n\n\n\n\n\n\n\n\n\n\n\n\n\n\n\n\n");
                            }
                            else
                            {

                                plr.SendData(PacketTypes.Status, $"<====「[c/E85827:荒原]•[c/5FFFFF:启示录]」====>                                                                        \n[i/s1:4463]职业: [c/FFFF00:{info.Job}]                                                                        \n[i/s1:1]等级: [c/FFFF00:{info.Level}]                                                                        \n[i/s1:3278]等级名称: [c/FFFF00:{info.LevelName}]                                                                        \n[i/s1:87]{config.Currency}: [c/FFFF00:{info.Currency}] / [c/00FFFF:{MaxCur}]                                                                        \n[i/s1:522]经验: [c/FFFF00:{info.Exp}]                                                                        \n[i/s1:149]任务: [c/FFFF00:{Task.mainTasks.主线[taskInfo.MainIndex].名称}] \n    已完成([c/00FFFF:{taskInfo.MainTargetCmpltNum}]/{Task.mainTasks.主线[taskInfo.MainIndex].数量}) \n    进度限制: [[c/00FFFF:{Task.mainTasks.主线[taskInfo.MainIndex].进度限制}后]]                                                                       \n\n\n\n\n\n\n\n\n\n\n\n\n\n\n\n\n\n\n\n\n\n\n\n\n\n\n\n\n\n\n\n\n\n\n\n\n\n\n\n");

                            }
                        }
                        else
                        {

                            plr.SendData(PacketTypes.Status, $"<====「[c/E85827:荒原]•[c/5FFFFF:启示录]」====>                                                                        \n[i/s1:4463]职业: [c/FFFF00:{info.Job}]                                                                        \n[i/s1:1]等级: [c/FFFF00:{info.Level}]                                                                        \n[i/s1:3278]等级名称: [c/FFFF00:{info.LevelName}]                                                                        \n[i/s1:87]{config.Currency}: [c/FFFF00:{info.Currency}] / [c/00FFFF:{MaxCur}]                                                                        \n[i/s1:522]经验: [c/FFFF00:{info.Exp}]                                                                        \n[i/s1:149]任务: [c/00FFFF:已全部完成]                                                                       \n\n\n\n\n\n\n\n\n\n\n\n\n\n\n\n\n\n\n\n\n\n\n\n\n\n\n\n\n\n\n\n\n\n\n\n\n\n\n\n");


                        }
                    }
                }
            }
            else if (!config.CurLimit)
            {
                TaskDB.PlayerTaskInfo taskInfo = Task.taskDb.QueryPlayer(plr.Name);
                MaxCur = "无上限";
                if (config.ShowSideBar)
                {
                    DB.PlayerInfo info = db.QueryPlayer(plr.Name);
                    if (info.ShowJob == 1)
                    {

                        if (taskInfo.MainIndex <= Task.mainTasks.主线.Count - 1)//
                        {
                            if (Task.mainTasks.主线[taskInfo.MainIndex].进度限制 == null || Task.mainTasks.主线[taskInfo.MainIndex].进度限制 == "")
                            {
                                plr.SendData(PacketTypes.Status, $"<====「[c/E85827:荒原]•[c/5FFFFF:启示录]」====>                                                                        \n[i/s1:4463]职业: [c/FFFF00:{info.Job}]                                                                        \n[i/s1:1]等级: [c/FFFF00:{info.Level}]                                                                        \n[i/s1:3278]等级名称: [c/FFFF00:{info.LevelName}]                                                                        \n[i/s1:87]{config.Currency}: [c/FFFF00:{info.Currency}] / [c/00FFFF:{MaxCur}]                                                                        \n[i/s1:522]经验: [c/FFFF00:{info.Exp}]                                                                        \n[i/s1:149]任务: [c/FFFF00:{Task.mainTasks.主线[taskInfo.MainIndex].名称}] \n    已完成([c/00FFFF:{taskInfo.MainTargetCmpltNum}]/{Task.mainTasks.主线[taskInfo.MainIndex].数量}) \n    进度限制: [[c/00FFFF:无限制]]                                                                       \n\n\n\n\n\n\n\n\n\n\n\n\n\n\n\n\n\n\n\n\n\n\n\n\n\n\n\n\n\n\n\n\n\n\n\n\n\n\n\n");
                            }
                            else
                            {

                                plr.SendData(PacketTypes.Status, $"<====「[c/E85827:荒原]•[c/5FFFFF:启示录]」====>                                                                        \n[i/s1:4463]职业: [c/FFFF00:{info.Job}]                                                                        \n[i/s1:1]等级: [c/FFFF00:{info.Level}]                                                                        \n[i/s1:3278]等级名称: [c/FFFF00:{info.LevelName}]                                                                        \n[i/s1:87]{config.Currency}: [c/FFFF00:{info.Currency}] / [c/00FFFF:{MaxCur}]                                                                        \n[i/s1:522]经验: [c/FFFF00:{info.Exp}]                                                                        \n[i/s1:149]任务: [c/FFFF00:{Task.mainTasks.主线[taskInfo.MainIndex].名称}] \n    已完成([c/00FFFF:{taskInfo.MainTargetCmpltNum}]/{Task.mainTasks.主线[taskInfo.MainIndex].数量}) \n    进度限制: [[c/00FFFF:{Task.mainTasks.主线[taskInfo.MainIndex].进度限制}后]]                                                                       \n\n\n\n\n\n\n\n\n\n\n\n\n\n\n\n\n\n\n\n\n\n\n\n\n\n\n\n\n\n\n\n\n\n\n\n\n\n\n\n");

                            }
                        }
                        else
                        {

                            plr.SendData(PacketTypes.Status, $"<====「[c/E85827:荒原]•[c/5FFFFF:启示录]」====>                                                                        \n[i/s1:4463]职业: [c/FFFF00:{info.Job}]                                                                        \n[i/s1:1]等级: [c/FFFF00:{info.Level}]                                                                        \n[i/s1:3278]等级名称: [c/FFFF00:{info.LevelName}]                                                                        \n[i/s1:87]{config.Currency}: [c/FFFF00:{info.Currency}] / [c/00FFFF:{MaxCur}]                                                                        \n[i/s1:522]经验: [c/FFFF00:{info.Exp}]                                                                        \n[i/s1:149]任务: [c/00FFFF:已全部完成]                                                                       \n\n\n\n\n\n\n\n\n\n\n\n\n\n\n\n\n\n\n\n\n\n\n\n\n\n\n\n\n\n\n\n\n\n\n\n\n\n\n\n");


                        }
                    }
                }
            }

            


            

        }

        public void OnGreetPlayer(GreetPlayerEventArgs args)
        {
            DB.PlayerInfo info = db.QueryPlayer(TShock.Players[args.Who].Name);

            if (info == null)
            {
                db.AddPlayer(TShock.Players[args.Who].Name);
            }

            SetStatus(TShock.Players[args.Who]);

           

        }

        public void OnReload(ReloadEventArgs args)
        {
            try
            {
                config = Config.Read(Config.path);
                jobConfig = JobConfig.Read(JobConfig.path);
                Economic.goods = Goods.Read(Goods.path);
                

                args.Player.SendSuccessMessage("[荒原启示录] 配置&职业列表&数据库热重载完成");
                
            }
            catch(Exception ex)
            {
                args.Player.SendErrorMessage("[荒原启示录] 配置&职业列表&数据库热重载失败" + ex.ToString);

            }

            try
            {
                Economic.goods = Goods.Read(Goods.path);
                args.Player.SendSuccessMessage("[荒原启示录] 经济系统商店货物热重载完成");
            }
            catch(Exception ex)
            {

                args.Player.SendSuccessMessage("[荒原启示录] 经济系统商店货物热重载失败" + ex.ToString);
            }

            try
            {
                Economic.recycleGoods = RecycleGoods.Read(RecycleGoods.path);
                args.Player.SendSuccessMessage("[荒原启示录] 经济系统回收商店货物热重载完成");
            }
            catch (Exception ex)
            {

                args.Player.SendSuccessMessage("[荒原启示录] 经济系统回收商店货物热重载失败" + ex.ToString);
            }
            try
            {
                Economic.tradeGoods = TradeGoods.Read(TradeGoods.path);
                args.Player.SendSuccessMessage("[荒原启示录] 经济系统交易市场货物热重载完成");
            }
            catch (Exception ex)
            {

                args.Player.SendSuccessMessage("[荒原启示录] 经济系统交易市场货物热重载失败" + ex.ToString);
            }
            try
            {
                Task.mainTasks = MainTasks.Read(MainTasks.path);
                args.Player.SendSuccessMessage("[荒原启示录] 任务热重载完成");
            }
            catch (Exception ex)
            {

                args.Player.SendSuccessMessage("[荒原启示录] 任务热重载失败" + ex.ToString);
            }
            try
            {
               // Task.mainTasks = Fishing.Read(MainTasks.path);
                args.Player.SendSuccessMessage("[荒原启示录] 任务热重载完成");
            }
            catch (Exception ex)
            {

                args.Player.SendSuccessMessage("[荒原启示录] 任务热重载失败" + ex.ToString);
            }



        }

        public void SetSideBar(CommandArgs args)
        {
            DB.PlayerInfo info;
            info = db.QueryPlayer(args.Player.Name);
            if (info.ShowJob == 1)
            {
                connection.Query("UPDATE Player SET ShowJob = @0 WHERE Name = @1", 0, args.Player.Name);
                SetStatus(args.Player);
                args.Player.SendSuccessMessage("成功关闭侧边栏");
            }
            else if (info.ShowJob == 0)
            {
                connection.Query("UPDATE Player SET ShowJob = @0 WHERE Name = @1", 1, args.Player.Name);
                SetStatus(args.Player);
                args.Player.SendSuccessMessage("成功开启侧边栏");

            }

        }

        public void Rank(CommandArgs args)
        {
            DB.PlayerInfo info = db.QueryPlayer(args.Player.Name);
            if (!args.Player.IsLoggedIn)
            {
                args.Player.SendErrorMessage("你还未登录,无法升级!");
                return;
            }
            foreach(var job in jobConfig.职业列表)
            {
                if(info.Job == job.职业)
                {
                    if(info.Level == job.等级上限)
                    {
                        args.Player.SendWarningMessage("当前职业你已满级! 请考虑进阶");
                        return; 
                    }
                    if(info.Level < job.等级上限) //job.等级[info.Level] 的索引指的是当前等级的下一级 因为索引从0开始
                    {
                        if (job.等级[info.Level].升级价格 > info.Currency)
                        {
                            args.Player.SendErrorMessage($"你的{config.Currency}不足以支付升级费用");
                            args.Player.SendErrorMessage($"你还差{job.等级[info.Level].升级价格 - info.Currency}{config.Currency}才足够支付费用");
                            return;
                        }
                        else if (job.等级[info.Level].升级经验 > info.Exp)
                        {
                            args.Player.SendErrorMessage("你的经验不足无法升级");
                            args.Player.SendErrorMessage($"你差{job.等级[info.Level].升级经验 - info.Exp}点经验来升级");
                            return;

                        }
                        else if(job.等级[info.Level].升级价格 <= info.Currency && job.等级[info.Level].升级经验 <= info.Exp) {
                            List<string> currentProg = Progress();
                            foreach(var boss in job.等级[info.Level].进度限制)
                            {
                                if(currentProg.Exists(member => member == boss)) 
                                { 
                                }
                                else
                                {
                                    args.Player.SendErrorMessage($"你还未击杀 {boss} 无法升级!");
                                    return;
                                }
                            }
                            db.LoseCur(args.Player.Name, job.等级[info.Level].升级价格, true);
                            db.LoseExp(args.Player.Name, job.等级[info.Level].升级经验, true);
                            

                            foreach(var item in job.等级[info.Level].奖励物品)
                            {
                                args.Player.GiveItem(item.ID,item.堆叠,item.前缀);
                            }
                            foreach(var buff in job.等级[info.Level].奖励BUFF)
                            {
                                Commands.HandleCommand(args.Player,$"/gpermabuff {args.Player.Name} {buff}");
                            }

                            if (job.等级[info.Level].触发指令.Count > 0 || job.等级[info.Level].触发指令 != null)
                            {
                                try
                                {
                                    foreach (var cmd in job.等级[info.Level].触发指令)
                                    {
                                        if (cmd == null) { continue; }
                                        Utils.HandleCmd(cmd, args);
                                    }
                                }
                                catch { }
                             }
                            
                            
                            args.Player.SendSuccessMessage($"恭喜你成功升级为{job.等级[info.Level].等级名称}");
                            db.UpdatePlayer(args.Player.Name, "LevelName", job.等级[info.Level].等级名称);
                            db.UpdatePlayer(args.Player.Name, "Level", info.Level + 1);
                            if (config.LvlUpBroadCast)
                            {
                                TShock.Utils.Broadcast($"[c/FF8000:[{info.Job}]][c/FF8000:{args.Player.Name}]  [c/33FF33:成功升级到了{job.等级[info.Level].等级名称}]", 255, 128, 0);
                            }
                        }
                    }
                }
            }
        }

        public void Advance(CommandArgs args)
        {
                DB.PlayerInfo info = db.QueryPlayer(args.Player.Name);
            if (!args.Player.IsLoggedIn)
            {
                args.Player.SendErrorMessage("你还未登录,无法进阶!");
                return;
            }
            Job currentJob = jobConfig.职业列表.Find(member => member.职业 == info.Job);
            if (currentJob != null) {
                if (args.Parameters.Count == 0)
                {

                    args.Player.SendErrorMessage("未知职业,无法进阶！");
                    args.Player.SendWarningMessage("当前职业可进阶为");
                    foreach (var targetJob in currentJob.子职业)
                    {
                        if (jobConfig.职业列表.Exists(member => member.职业 == targetJob) && jobConfig.职业列表.Find(member => member.职业 == targetJob).是否可见)
                        {
                            args.Player.SendMessage($"==========", Microsoft.Xna.Framework.Color.AliceBlue);
                            args.Player.SendMessage($"职业:{targetJob}", Microsoft.Xna.Framework.Color.Orange);
                            foreach (var boss in jobConfig.职业列表.Find(member => member.职业 == targetJob).等级[0].进度限制)
                            {
                                args.Player.SendMessage($"需要击杀:{boss}", Microsoft.Xna.Framework.Color.Orange);
                                
                            }
                            string itemIcons = "所需材料: ";
                            foreach (var item in jobConfig.职业列表.Find(member => member.职业 == targetJob).进阶材料)
                            {
                                itemIcons += $"[i/s{item.堆叠}:{item.ID}] ";
                            }
                            args.Player.SendMessage(itemIcons, Color.Orange);
                            args.Player.SendMessage($"进阶价格:{jobConfig.职业列表.Find(member => member.职业 == targetJob).等级[0].升级价格}", Microsoft.Xna.Framework.Color.Orange);
                            args.Player.SendMessage($"进阶经验:{jobConfig.职业列表.Find(member => member.职业 == targetJob).等级[0].升级经验}", Microsoft.Xna.Framework.Color.Orange);
                           
                        }
                    }
                    return;
                }
                else if(currentJob.子职业.Exists(member => member == args.Parameters[0]) && args.Parameters.Count >= 1)
                {
                    foreach(var targetJob in jobConfig.职业列表)
                    {
                        if (args.Parameters.Count >= 1 && args.Parameters[0] == targetJob.职业)
                        {
                            
                            if(info.Currency < targetJob.等级[0].升级价格)
                            {
                                args.Player.SendErrorMessage($"您的{config.Currency}不足以支付进阶{targetJob.职业}的费用");
                                return;
                            }
                            else if(info.Exp < targetJob.等级[0].升级经验)
                            {
                                args.Player.SendErrorMessage($"您的经验不足 无法进阶{targetJob.职业}");
                                return;
                            }
                            else if(info.Currency >= targetJob.等级[0].升级价格 && info.Exp >= targetJob.等级[0].升级经验)
                            {
                                List<string> currentProg = Progress();
                                foreach (var boss in targetJob.等级[0].进度限制)
                                {
                                    if (currentProg.Exists(member => member == boss))
                                    {
                                    }
                                    else
                                    {
                                        args.Player.SendErrorMessage($"你还未击杀 {boss} 无法进阶为{targetJob.职业}!");
                                        return;
                                    }
                                }
                                int i = 0;
                                bool skip =false;
                                foreach (var item in jobConfig.职业列表.Find(member => member.职业 == targetJob.职业).进阶材料)
                                {
                                    foreach(var invItem in args.Player.Inventory)
                                    {
                                        
                                        if(item.ID == invItem.netID)
                                        {
                                            if ( invItem.stack >= item.堆叠)
                                            {
                                                Utils.SetPlayerItem(args.Player.Index, item.ID, i, invItem.stack - item.堆叠);
                                                i = 0;
                                                skip = true;
                                                break;
                                            }
                                            else
                                            {
                                                i++;
                                                continue;
                                            }
                                        }
                                        i++;

                                    }
                                    if (!skip)
                                    {
                                        
                                        string itemIcons = "";
                                        foreach (var matItem in jobConfig.职业列表.Find(member => member.职业 == targetJob.职业).进阶材料)
                                        {
                                            itemIcons += $"[i/s{matItem.堆叠}:{matItem.ID}] ";
                                        }
                                        args.Player.SendErrorMessage($"你没有足够的进阶材料 {itemIcons}");
                                        return;
                                    }
                                    else
                                    {
                                        break;
                                    }

                                }
                                db.LoseCur(args.Player.Name, targetJob.等级[0].升级价格, true);
                                db.LoseExp(args.Player.Name, targetJob.等级[0].升级经验, true);
                                foreach (var item in targetJob.等级[0].奖励物品)
                                {
                                    args.Player.GiveItem(item.ID, item.堆叠, item.前缀);
                                }
                                foreach (var buff in targetJob.等级[0].奖励BUFF)
                                {
                                    Commands.HandleCommand(args.Player, $"/gpermabuff {args.Player.Name} {buff}");
                                }
                                foreach (var cmd in targetJob.等级[0].触发指令)
                                {
                                    if (cmd == null) { continue; }
                                    Utils.HandleCmd(cmd, args);
                                }
                                args.Player.SendSuccessMessage($"恭喜你成功进阶为{targetJob.职业}");
                                args.Player.SendSuccessMessage($"目前等级为{targetJob.等级[0].等级名称}");
                                db.UpdatePlayer(args.Player.Name, "Job", targetJob.职业);
                                db.UpdatePlayer(args.Player.Name, "LevelName", targetJob.等级[0].等级名称);
                                db.UpdatePlayer(args.Player.Name, "Level", 1);
                                SetStatus(args.Player);
                                return;

                            }
                           

                        }
                        
                    }
                    
                }
               
                else if ( !currentJob.子职业.Exists(member => member == args.Parameters[0]))
                {
                    if (currentJob.子职业.Count > 0)
                    {
                        args.Player.SendErrorMessage("未知职业,无法进阶！");
                        args.Player.SendWarningMessage("当前职业可进阶为");
                        foreach (var targetJob in currentJob.子职业)
                        {
                            if (jobConfig.职业列表.Exists(member => member.职业 == targetJob) && jobConfig.职业列表.Find(member => member.职业 == targetJob).是否可见)
                            {
                                args.Player.SendMessage($"==========", Microsoft.Xna.Framework.Color.Green);
                                args.Player.SendMessage($"职业:{targetJob}", Microsoft.Xna.Framework.Color.Orange);
                                foreach (var boss in jobConfig.职业列表.Find(member => member.职业 == targetJob).等级[0].进度限制)
                                {
                                    args.Player.SendMessage($"需要击杀:{boss}", Microsoft.Xna.Framework.Color.Orange);

                                }
                                args.Player.SendMessage($"进阶价格:{jobConfig.职业列表.Find(member => member.职业 == targetJob).等级[0].升级价格}", Microsoft.Xna.Framework.Color.Orange);
                                args.Player.SendMessage($"进阶经验:{jobConfig.职业列表.Find(member => member.职业 == targetJob).等级[0].升级经验}", Microsoft.Xna.Framework.Color.Orange);
                                args.Player.SendMessage($"==========", Microsoft.Xna.Framework.Color.Green);
                            }
                        }
                        return;
                    }
                    else if(currentJob.子职业.Count == 0)
                    {
                        args.Player.SendErrorMessage("您当前职业无法再进行进阶");
                    }
                }
                
                    }
            
            

        }

        public void ResetJob(CommandArgs args)
        {
            if(args.Parameters.Count == 0)
            {
                args.Player.SendWarningMessage("你确认重置职业吗? 此操作不会获得任何补偿");
                args.Player.SendWarningMessage("如果确定请发送 [c/FFFF00:/重置职业 确认重置]");
                return;

            }
            else if (args.Parameters[0] == "确认重置" || args.Parameters[0] == "确定重置" || args.Parameters[0] == "确定" || args.Parameters[0] == "确认" || args.Parameters[0] == "yes" || args.Parameters[0] == "ok")
            {
                args.Player.SendSuccessMessage("成功重置你的职业 重新开始吧!");
                db.UpdatePlayer(args.Player.Name, "Job", config.DefaultJob);
                db.UpdatePlayer(args.Player.Name, "LevelName", config.DefaultLevelName);
                db.UpdatePlayer(args.Player.Name, "Level", 1);
                SetStatus(args.Player);
                return;
            }
            else
            {
                args.Player.SendWarningMessage("你确认重置职业吗? 此操作不会获得任何补偿");
                args.Player.SendWarningMessage("如果确定请发送 [c/FFFF00:/重置职业 确认重置]");
                return;

            }

        }

        public void ShowInfo(CommandArgs args)
        {
            if (!args.Player.IsLoggedIn)
            {
                args.Player.SendErrorMessage("你还未登录,无法查询信息");
                return;
            }
           

            if (args.Parameters.Count == 0)
            {
                DB.PlayerInfo info = db.QueryPlayer(args.Player.Name);
                args.Player.SendMessage($"===你的信息===",Microsoft.Xna.Framework.Color.Orange);
                args.Player.SendMessage($"职业:{info.Job}",Microsoft.Xna.Framework.Color.Yellow);
                args.Player.SendMessage($"等级:{info.Level}",Microsoft.Xna.Framework.Color.Yellow);
                args.Player.SendMessage($"等级名称:{info.LevelName}",Microsoft.Xna.Framework.Color.Yellow);
                args.Player.SendMessage($"拥有{config.Currency}:{info.Currency}",Microsoft.Xna.Framework.Color.Yellow);
                args.Player.SendMessage($"拥有经验:{info.Exp}",Microsoft.Xna.Framework.Color.Yellow);
                args.Player.SendMessage($"============", Microsoft.Xna.Framework.Color.Orange);
                return;
            }
            
            if (db.QueryPlayer(args.Parameters[0]) != null)
            { 
                DB.PlayerInfo info = db.QueryPlayer(args.Parameters[0]);
                args.Player.SendMessage($"===={args.Parameters[0]}的信息====", Microsoft.Xna.Framework.Color.Orange);
                args.Player.SendMessage($"职业:{info.Job}", Microsoft.Xna.Framework.Color.Yellow);
                args.Player.SendMessage($"等级:{info.Level}", Microsoft.Xna.Framework.Color.Yellow);
                args.Player.SendMessage($"等级名称:{info.LevelName}", Microsoft.Xna.Framework.Color.Yellow);
                args.Player.SendMessage($"拥有{config.Currency}:{info.Currency}", Microsoft.Xna.Framework.Color.Yellow);
                args.Player.SendMessage($"拥有经验:{info.Exp}", Microsoft.Xna.Framework.Color.Yellow);
                args.Player.SendMessage($"============", Microsoft.Xna.Framework.Color.Orange);
                return;
            }

        }

        public void JobPreview(CommandArgs args)
        {
            if (!args.Player.IsLoggedIn)
            {
                args.Player.SendErrorMessage("你还未登录,无法预览职业");
                return;
            }
            
            if(args.Parameters.Count == 0)
            {
                args.Player.SendErrorMessage("参数不足！请发送[c/FFFF00:/预览 职业名称 等级]");
                args.Player.SendErrorMessage("若等级为空则预览此职业的全部等级");
                return;
            }
            if (args.Parameters.Count == 1)
            {
                args.Player.SendErrorMessage("参数不足！请发送[c/FFFF00:/预览 职业名称 等级]");
                args.Player.SendErrorMessage("若等级为空则预览此职业的全部等级");
                return;
            }

            if (args.Parameters.Count >= 2)
            {
                int level;
                if(jobConfig.职业列表.Exists(member => member.职业 == args.Parameters[0]))
                {
                    Job targetJob = jobConfig.职业列表.Find(member => member.职业 == args.Parameters[0]);
                    if (int.TryParse(args.Parameters[1], out level))
                    {
                        if (level <= targetJob.等级上限)
                        {

                            if (targetJob.是否可见)
                            {
                                args.Player.SendMessage($"==={targetJob.职业}===", Color.Orange);
                                args.Player.SendMessage($"此职业等级上限:[c/FFFF00:{targetJob.等级上限}]", Color.Orange);
                                args.Player.SendMessage($"此等级: [c/FFFF00:{args.Parameters[1]}]", Color.Orange);
                                string subJobs = "";
                                foreach(var subJob in targetJob.子职业)
                                {
                                    subJobs += $"[{subJob}] ";
                                }
                                args.Player.SendMessage($"可进阶为: " + subJobs, Color.Orange);
                                string itemIcons = "奖励物品: ";
                                foreach (var item in targetJob.等级[int.Parse(args.Parameters[1]) - 1].奖励物品)
                                {
                                    itemIcons += $"[i/s{item.堆叠}:{item.ID}] ";
                                }
                                args.Player.SendMessage(itemIcons, Color.Orange);

                                string buffNames = "";
                                foreach (var buff in targetJob.等级[int.Parse(args.Parameters[1]) - 1].奖励BUFF)
                                {
                                    buffNames += $"[{Lang.GetBuffName(buff)}] ";
                                }
                                args.Player.SendMessage($"奖励BUFF: "+buffNames, Color.Orange);
                                string bosses = "";
                                foreach(var boss in targetJob.等级[int.Parse(args.Parameters[1]) - 1].进度限制)
                                {
                                    bosses += $"[{boss}] ";
                                }
                                args.Player.SendMessage("需要击杀: "+ bosses, Color.Orange);
                                args.Player.SendMessage($"升级价格: [c/FFFF00:{targetJob.等级[int.Parse(args.Parameters[1]) - 1].升级价格}]", Color.Orange);
                                args.Player.SendMessage($"升级经验: [c/FFFF00:{targetJob.等级[int.Parse(args.Parameters[1]) - 1].升级经验}]", Color.Orange);
                                args.Player.SendMessage($"==========", Color.Orange);

                            }
                        }
                        else
                        {
                            args.Player.SendErrorMessage("参数等级超出此职业等级上限!");
                            return;

                        }
                    }
                    else
                    {
                        args.Player.SendErrorMessage("等级参数错误!");
                        return;
                    }

                }
                else
                {
                    args.Player.SendErrorMessage("此职业不存在!");
                    return;
                }
            }


        }

        public void OnChat(PlayerChatEventArgs args)
        {
            DB.PlayerInfo info = db.QueryPlayer(args.Player.Name);
            if(info != null)
            {
               
                if (args.Player.IsLoggedIn)
                {

                
                            Level level = jobConfig.职业列表.Find(member => member.职业 == info.Job).等级[info.Level - 1];
                            TShock.Utils.Broadcast(string.Format(config.ChatFormat,args.Player.Group.Prefix ,level.前缀, args.Player.Name, level.后缀, args.RawText), 255, 255, 255);
                       args.Handled = true;
                  
                    /*$"{level.前缀} [{args.Player.Name}] {level.后缀} :{args.RawText}",Color.White*/
                   
                }
            }

        }
        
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