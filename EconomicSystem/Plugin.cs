using CustomSkills;
using Google.Protobuf.WellKnownTypes;
using Microsoft.Data.Sqlite;
using NuGet.Protocol.Plugins;
using System;
using System.Collections.Generic;
using System.Data;
using System.Reflection;
using System.Security.Cryptography.Pkcs;
using Terraria;
using TerrariaApi.Server;
using TShockAPI;
using TShockAPI.DB;

namespace WastelandRevelation
{
    [ApiVersion(2, 1)]
    public class Economic : TerrariaPlugin
    {
        //定义插件的作者名称
        public override string Author => "Laziness";

        //插件的一句话描述
        public override string Description => "荒原启示录经济系统";

        //插件的名称
        public override string Name => "EconomicSystem";

        //插件的版本
        public override Version Version => Assembly.GetExecutingAssembly().GetName().Version;

        

        public static IDbConnection connection { get; private set; }
        //插件的构造器

        public static Goods goods = new Goods();
        public static RecycleGoods recycleGoods = new RecycleGoods();
        public static TradeGoods tradeGoods = new TradeGoods(); 
        public Economic(Main game) : base(game)
        {
        }
        //插件加载时执行的代码
        public override void Initialize()
        {
            bool flag = !Directory.Exists(Path.Combine(TShock.SavePath, @"WastelandRevelation/EconomicSystem"));
            if (flag)
            {
                Directory.CreateDirectory(Path.Combine(TShock.SavePath, @"WastelandRevelation/EconomicSystem"));
                TShock.Log.ConsoleError("为找到荒原启示录经济系统文件夹,已创建");
            }

            Commands.ChatCommands.Add(new Command(new List<string>(){"rpg"},Bank,"bank","economic","eco"));
            Commands.ChatCommands.Add(new Command(new List<string>(){"rpg"},Shop,"shop","buy","购买","商店"));
            Commands.ChatCommands.Add(new Command(new List<string>(){"rpg"},Recycle,"recycle","回收","回收商店"));
            Commands.ChatCommands.Add(new Command(new List<string>(){"rpg"},Trade,"trade","交易"));

            Goods.LoadConfig();
            RecycleGoods.LoadConfig();
            TradeGoods.LoadConfig();
            goods = Goods.Read(Goods.path);
            recycleGoods = RecycleGoods.Read(RecycleGoods.path);
            tradeGoods = TradeGoods.Read(TradeGoods.path);
        }
        public const string permission = "rpg.admin";
        //插件卸载时执行的代码

        protected override void Dispose(bool disposing)
        {
            if (disposing)
            {
                //移除所有由本插件添加的所有指令

            }
            base.Dispose(disposing);
        }

        //执行指令时对指令进行处理的方法
       
        public void Bank(CommandArgs args)
        {
            if (!args.Player.IsLoggedIn)
            {
                args.Player.SendErrorMessage("你还未登录,无法使用此指令");
                return;
            }
            if(args.Parameters.Count == 0)
            {
                args.Player.SendInfoMessage("===「荒原经济系统」===");
                args.Player.SendInfoMessage("查询余额: /bank [info/信息/余额]");
                args.Player.SendInfoMessage("转账(支持离线): /bank [转账/transfer] 收款玩家 金额 ");
                if (args.Player.HasPermission(permission))
                {
                    args.Player.SendInfoMessage("设置玩家经验/货币: /bank [set/设置] 玩家 [exp/cur] 值 ");
                    args.Player.SendInfoMessage("增减玩家经验/货币: /bank [give(给)/deduct(扣)] 玩家 [exp/cur] 值 ");
                }
                return;

            }
            else if(args.Parameters.Count > 0)
            {
                switch (args.Parameters[0])
                {
                    case "信息":
                    case "info":
                    case "个人信息":
                    case "查询":
                    case "query":
                    case "余额":
                        {
                            long currency =  CorePlugin.db.Query(args.Player.Name, DB.QueryTypes.Currency);
                            long exp =  CorePlugin.db.Query(args.Player.Name, DB.QueryTypes.Exp);
                            args.Player.SendInfoMessage($"你当前拥有:");
                            args.Player.SendInfoMessage($"{CorePlugin.config.Currency}: {currency} ");
                            args.Player.SendInfoMessage($"Exp: {exp} ");
                        }
                        break;
                    case "转账":
                    case "transfer":
                    case "pay":
                        {
                            
                            if(args.Parameters.Count != 3)
                            {
                                args.Player.SendInfoMessage("用法: /bank [转账/transfer] 收款玩家 金额");
                                return;
                            }
                            else if (args.Parameters.Count == 3) {
                                UserAccount uam = TShock.UserAccounts.GetUserAccountByName(args.Parameters[1]);
                                
                                int value;
                                    if (uam != null )
                                    {
                                        if (int.TryParse(args.Parameters[2], out value)) {
                                        
                                        DB.PlayerInfo transferor = CorePlugin.db.QueryPlayer(args.Player.Name);
                                        DB.PlayerInfo recipient = CorePlugin.db.QueryPlayer(args.Parameters[1]);


                                        if (transferor.Currency >= value)
                                            {
                                                CorePlugin.db.LoseCur(transferor.Name, value, true);
                                                CorePlugin.db.GainCur(recipient.Name, value, true);

                                            try
                                            {
                                                TShock.Players.FirstOrDefault(member => member.Name == args.Parameters[1]).SendSuccessMessage($"你收到了来自 [[c/00FFFF:{transferor.Name}]] 的转账 [[c/00FFFF:{value}]] {CorePlugin.config.Currency}");
                                            }
                                            catch
                                            {

                                            }
                                            
                                           
                                                args.Player.SendSuccessMessage($"你成功向 [[c/00FFFF:{recipient.Name}]] 转账 [[c/00FFFF:{value}]] {CorePlugin.config.Currency}");
                                            
                                           
                                                return;
                                            }
                                            else
                                            {
                                                args.Player.SendErrorMessage("你的余额不足!");
                                                return;
                                            }
                                        }
                                        else
                                        {
                                            args.Player.SendErrorMessage("金额错误!");
                                            return;
                                        }
                                    }
                                    else
                                    {
                                        args.Player.SendErrorMessage("此玩家不存在!");
                                        return;
                                    }
                                
                            }
                            else
                            {
                                args.Player.SendErrorMessage("参数错误!");
                                return;
                            }
                        }

                    case "设置":
                    case "set":
                        {
                            if (args.Player.HasPermission(permission))
                            {
                                if (args.Parameters.Count == 4)
                                {
                                    UserAccount uam = TShock.UserAccounts.GetUserAccountByName(args.Parameters[1]);
                                    int value;
                                    if(uam != null)
                                    {
                                        switch (args.Parameters[2]) {

                                            case "货币":
                                            case "荒元":
                                            case "Currency":
                                            case "currency":
                                            case "cur":
                                                if (int.TryParse(args.Parameters[3], out value))
                                                {
                                                    CorePlugin.db.UpdatePlayer(args.Parameters[1], "Currency", value);
                                                    CorePlugin.SetStatus(args.Player);
                                                    args.Player.SendSuccessMessage($"成功将{args.Parameters[1]} 的 {args.Parameters[2]} 设置为 {args.Parameters[3]}");
                                                    return;
                                                }
                                                else
                                                {
                                                    args.Player.SendErrorMessage("参数错误");
                                                    return;
                                                }
                                            case "经验":
                                            case "Exp":
                                            case "exp":
                                                if (int.TryParse(args.Parameters[3], out value))
                                                {
                                                    CorePlugin.db.UpdatePlayer(args.Parameters[1], "Exp", value);
                                                    CorePlugin.SetStatus(args.Player);
                                                    args.Player.SendSuccessMessage($"成功将{args.Parameters[1]} 的Exp设置为 {args.Parameters[3]}");
                                                    return;
                                                }
                                                else
                                                {
                                                    args.Player.SendErrorMessage("参数错误");
                                                    return;
                                                }


                                        }
                                        return;

                                       
                                    }
                                    else
                                    {
                                        args.Player.SendErrorMessage("此玩家不存在");
                                        return;
                                    }
                                }
                                else
                                {
                                    args.Player.SendErrorMessage("参数错误");
                                    return;
                                }

                            }
                            else
                            {
                                args.Player.SendErrorMessage("你没有执行此命令的权限!");
                                return;
                            }
                        }

                    case "增加":
                    case "add":
                    case "gain":
                    case "give":
                    case "给予":
                    case "给":
                        {
                            {
                                if (args.Player.HasPermission(permission))
                                {
                                    if (args.Parameters.Count == 4)
                                    {
                                        UserAccount uam = TShock.UserAccounts.GetUserAccountByName(args.Parameters[1]);
                                        int value;
                                        if (uam != null)
                                        {
                                            switch (args.Parameters[2])
                                            {

                                                case "货币":
                                                case "荒元":
                                                case "Currency":
                                                case "currency":
                                                case "cur":
                                                    if (int.TryParse(args.Parameters[3], out value))
                                                    {
                                                        CorePlugin.db.GainCur(args.Parameters[1], value,true);
                                                        CorePlugin.SetStatus(args.Player);
                                                        args.Player.SendSuccessMessage($"成功给予{args.Parameters[1]} {args.Parameters[3]}{CorePlugin.config.Currency} ");

                                                        return;
                                                    }
                                                    else
                                                    {
                                                        args.Player.SendErrorMessage("参数错误");
                                                        return;
                                                    }
                                                case "经验":
                                                case "Exp":
                                                case "exp":
                                                    if (int.TryParse(args.Parameters[3], out value))
                                                    {
                                                        CorePlugin.db.GainExp(args.Parameters[1], value, true);
                                                        CorePlugin.SetStatus(args.Player);
                                                        args.Player.SendSuccessMessage($"成功给予{args.Parameters[1]} {args.Parameters[3]}Exp");
                                                        return;
                                                    }
                                                    else
                                                    {
                                                        args.Player.SendErrorMessage("参数错误");
                                                        return;
                                                    }


                                            }
                                            return;


                                        }
                                        else
                                        {
                                            args.Player.SendErrorMessage("此玩家不存在");
                                            return;
                                        }
                                    }
                                    else
                                    {
                                        args.Player.SendErrorMessage("参数错误");
                                        return;
                                    }

                                }
                                else
                                {
                                    args.Player.SendErrorMessage("你没有执行此命令的权限!");
                                    return;
                                }
                            }

                        }

                    case "减少":
                    case "sub":
                    case "lose":
                    case "deduct":
                    case "remove":
                    case "扣除":
                    case "扣":
                        {
                            {
                                if (args.Player.HasPermission(permission))
                                {
                                    if (args.Parameters.Count == 4)
                                    {
                                        UserAccount uam = TShock.UserAccounts.GetUserAccountByName(args.Parameters[1]);
                                        int value;
                                        if (uam != null)
                                        {
                                            switch (args.Parameters[2])
                                            {

                                                case "货币":
                                                case "荒元":
                                                case "Currency":
                                                    if (int.TryParse(args.Parameters[3], out value))
                                                    {
                                                        CorePlugin.db.LoseCur(args.Parameters[1], value, true);
                                                        CorePlugin.SetStatus(args.Player);
                                                        args.Player.SendSuccessMessage($"成功扣除{args.Parameters[1]} {args.Parameters[3]}{args.Parameters[2]} ");
                                                        return;
                                                    }
                                                    else
                                                    {
                                                        args.Player.SendErrorMessage("参数错误");
                                                        return;
                                                    }
                                                case "经验":
                                                case "Exp":
                                                case "exp":
                                                    if (int.TryParse(args.Parameters[3], out value))
                                                    {
                                                        CorePlugin.db.LoseExp(args.Parameters[1], value, true);
                                                        CorePlugin.SetStatus(args.Player);
                                                        args.Player.SendSuccessMessage($"成功扣除{args.Parameters[1]} {args.Parameters[3]}Exp");
                                                        return;
                                                    }
                                                    else
                                                    {
                                                        args.Player.SendErrorMessage("参数错误");
                                                        return;
                                                    }


                                            }
                                            return;


                                        }
                                        else
                                        {
                                            args.Player.SendErrorMessage("此玩家不存在");
                                            return;
                                        }
                                    }
                                    else
                                    {
                                        args.Player.SendErrorMessage("参数错误");
                                        return;
                                    }

                                }
                                else
                                {
                                    args.Player.SendErrorMessage("你没有执行此命令的权限!");
                                    return;
                                }
                            }

                        }
                }
            }
        }

        public void Shop(CommandArgs args)
        {
            if (!args.Player.IsLoggedIn)
            {
                args.Player.SendErrorMessage("你还未登陆,无法使用此命令");
                return;
            }

            if (args.Parameters.Count == 0)
            {
                args.Player.SendInfoMessage("===「荒原商店系统」===");
                args.Player.SendInfoMessage("查看[物品/附魔书/buff]商品列表 /shop list [item/enchant/buff] 页码");
                args.Player.SendInfoMessage("购买物品: /shop [item/物品] 列表ID 数量");
                args.Player.SendInfoMessage("购买附魔书: /shop [enchant/附魔书] 列表ID");
                args.Player.SendInfoMessage("购买永久BUFF: /shop [buff/增益] 列表ID");
                if (args.Player.HasPermission(permission))
                {
                    args.Player.SendInfoMessage("===「荒原商店管理系统」===");
                    args.Player.SendInfoMessage($"上架物品货物 /shop item add 名称 ID 堆叠 {CorePlugin.config.Currency}");
                    args.Player.SendInfoMessage($"上架附魔书 /shop enchant add 名称 {CorePlugin.config.Currency} Exp");
                    args.Player.SendInfoMessage($"上架永久BUFF /shop buff add 名称 ID {CorePlugin.config.Currency} Exp");

                    args.Player.SendInfoMessage($"下架物品货物 /shop item del 列表ID");
                    args.Player.SendInfoMessage($"下架附魔书 /shop enchant del 列表ID");
                    args.Player.SendInfoMessage($"下架永久BUFF /shop buff del 列表ID");
                }
                return;

            }
            else if(args.Parameters.Count >= 2)
            {
                switch (args.Parameters[0])
                {
                    
                    case "物品":   
                    case "物品货物":   
                    case "物品商品":   
                    case "item":
                        {
                            int id;
                            int num;
                            if (int.TryParse(args.Parameters[1], out id) && int.TryParse(args.Parameters[2], out num))
                            {

                                if (id <= goods.物品商品.Count && id > 0)
                                {
                                    DB.PlayerInfo playerInfo = CorePlugin.db.QueryPlayer(args.Player.Name);
                                    List<string> currentProg = CorePlugin.Progress();
                                  /*  List<string> canBuyJobs  = GetSubJobs(goods.物品商品[id - 1].职业限制);*/
                                    if (goods.物品商品[id - 1].进度限制.Count != 0)
                                    {
                                        
                                        foreach (var boss in goods.物品商品[id - 1].进度限制)
                                        {
                                            args.Player.SendSuccessMessage("22222");
                                            if (currentProg.Exists(member => member == boss))
                                            {
                                            }
                                            else
                                            {
                                                args.Player.SendErrorMessage($"你还未击杀 {boss} 无法购买!");
                                                return;
                                            }
                                        }
                                    }
/*
                                   foreach(var canBuyJob in canBuyJobs)
                                    {
                                        
                                        if (canBuyJob == playerInfo.Job)
                                        {*/

                                           
                                            if (num > 0)
                                            {
                                                long cur = CorePlugin.db.Query(args.Player.Name, DB.QueryTypes.Currency);
                                                long exp = CorePlugin.db.Query(args.Player.Name, DB.QueryTypes.Exp);

                                                if (cur >= goods.物品商品[id - 1].货币 * num)
                                                {
                                                    for (int i = 1; i <= num; i++)
                                                    {
                                                        args.Player.GiveItem(goods.物品商品[id - 1].ID, goods.物品商品[id - 1].堆叠, goods.物品商品[id - 1].前缀);
                                                    }

                                                    foreach (var cmd in goods.物品商品[id - 1].触发指令)
                                                    {
                                                        Commands.HandleCommand(args.Player, cmd.Replace("name", args.Player.Name));
                                                    }
                                                    CorePlugin.db.LoseCur(args.Player.Name, goods.物品商品[id - 1].货币 * num, true);
                                                    args.Player.SendSuccessMessage($"成功购买 {num}个 [i/s{goods.物品商品[id - 1].堆叠}:{goods.物品商品[id - 1].ID}]");
                                                    return;

                                                }
                                                else
                                                {
                                                    args.Player.SendErrorMessage("你的货币或者经验不足!");
                                                    args.Player.SendErrorMessage($"需要: ");
                                                    args.Player.SendErrorMessage($"{CorePlugin.config.Currency}: {goods.物品商品[id - 1].货币 * num}");
                                                    return;
                                                }

                                            }
                                            else
                                            {
                                                args.Player.SendErrorMessage("数量错误!");
                                                return;
                                            }
                           /*             }
                                        else
                                        {

                                        }
                                    }
                                    args.Player.SendErrorMessage("你当前的职业无法购买");
                                    return;*/
                                    

                                }
                                else
                                {
                                    args.Player.SendErrorMessage("无此商品");

                                    return;
                                }
                            }
                            else if (args.Parameters[1] == "add" || args.Parameters[1] == "上架" || args.Parameters[1] == "添加")
                            {
                                if (args.Player.HasPermission(permission))
                                {
                                    if (args.Parameters.Count >= 6)
                                    {
                                        goods.物品商品.Add(new ItemGood()
                                        {
                                            名称 = args.Parameters[2],
                                            ID = int.Parse(args.Parameters[3]),
                                            堆叠 = int.Parse(args.Parameters[4]),
                                            货币 = int.Parse(args.Parameters[5]),

                                        });
                                        args.Player.SendSuccessMessage($"成功上架 [i/s{args.Parameters[4]}:{args.Parameters[3]}] 价格: <[c/00FFFF:{args.Parameters[5]}] {CorePlugin.config.Currency}>");
                                        goods.Write(Goods.path);
                                        return;
                                    }
                                    else
                                    {
                                        args.Player.SendErrorMessage("参数错误");
                                        return;
                                    }
                                }
                                return;
                            }
                            else if (args.Parameters[1] == "del" || args.Parameters[1] == "下架" || args.Parameters[1] == "删除")
                            {
                                if (args.Player.HasPermission(permission))
                                {
                                    if (args.Parameters.Count >= 3)
                                    {
                                        goods.物品商品.Remove(goods.物品商品[int.Parse(args.Parameters[2]) - 1]);
                                        args.Player.SendSuccessMessage($"下架 货号为[[c/00FFFF:{args.Parameters[2]}]]的商品");
                                        goods.Write(Goods.path);
                                        return;
                                    }
                                    else
                                    {
                                        args.Player.SendErrorMessage("参数错误");
                                        return;
                                    }
                                }
                                else
                                {
                                    args.Player.SendErrorMessage("你没有使用此命令的权限");
                                    return;
                                }

                            }
                            else
                            {
                                args.Player.SendErrorMessage("参数错误");
                                args.Player.SendInfoMessage("===「荒原商店系统」===");
                                args.Player.SendInfoMessage("查看[物品/附魔书/buff]商品列表 /shop list [item/enchant/buff] 页码");
                                args.Player.SendInfoMessage("购买物品: /shop [item/物品] 列表ID 数量");
                                args.Player.SendInfoMessage("购买附魔书: /shop [enchant/附魔书] 列表ID");
                                args.Player.SendInfoMessage("购买永久BUFF: /shop [buff/增益] 列表ID");
                                return;
                            }

                        }

                    case "附魔":
                    case "附魔书":
                    case "enchant":
                    case "enchantbook":
                                {
                                    int id;
                                    if (int.TryParse(args.Parameters[1], out id))
                                    {
                               

                                        if (id <= goods.附魔书.Count && id > 0)
                                        {
                                    DB.PlayerInfo playerInfo = CorePlugin.db.QueryPlayer(args.Player.Name);
                                    List<string> currentProg = CorePlugin.Progress();
                                 /*   List<string> canBuyJobs = GetSubJobs(goods.附魔书[id - 1].职业限制);*/
                                    if (goods.附魔书[id - 1].进度限制.Count != 0)
                                    {

                                        foreach (var boss in goods.附魔书[id - 1].进度限制)
                                        {
                                            
                                            if (currentProg.Exists(member => member == boss))
                                            {
                                            }
                                            else
                                            {
                                                args.Player.SendErrorMessage($"你还未击杀 {boss} 无法购买!");
                                                return;
                                            }
                                        }
                                    }
/*
                                    foreach (var canBuyJob in canBuyJobs)
                                    {

                                        if (canBuyJob == playerInfo.Job)
                                        {
*/

                                            long cur = CorePlugin.db.Query(args.Player.Name, DB.QueryTypes.Currency);
                                            long exp = CorePlugin.db.Query(args.Player.Name, DB.QueryTypes.Exp);

                                            if (cur >= goods.附魔书[id - 1].货币 && exp >= goods.附魔书[id - 1].Exp)
                                            {
                                                Commands.HandleCommand(args.Player, $"/enchantset give {args.Player.Name} {goods.附魔书[id - 1].名称}");
                                                CorePlugin.db.LoseCur(args.Player.Name, goods.附魔书[id - 1].货币, true);
                                                CorePlugin.db.LoseExp(args.Player.Name, goods.附魔书[id - 1].Exp, true);
                                                args.Player.SendSuccessMessage($"成功购买附魔书 [{goods.附魔书[id - 1].名称}]");
                                                return;

                                            }
                                            else
                                            {
                                                args.Player.SendErrorMessage("你的货币或者经验不足!");
                                                args.Player.SendErrorMessage($"需要: ");
                                                args.Player.SendErrorMessage($"{CorePlugin.config.Currency}: {goods.附魔书[id - 1].货币}");
                                                args.Player.SendErrorMessage($"Exp: {goods.附魔书[id - 1].Exp}");
                                                return;
                                            }
                          /*              }
                                        else
                                        {

                                        }
                                    }
                                    args.Player.SendErrorMessage("你当前的职业无法购买");
                                    return;*/

                                }
                                        else
                                        {
                                            args.Player.SendErrorMessage("无此商品");
                                            return;
                                        }
                       
                            }
                            else if (args.Parameters[1] == "add" || args.Parameters[1] == "上架" || args.Parameters[1] == "添加")
                            {
                                if (args.Player.HasPermission(permission))
                                {
                                    if (args.Parameters.Count >= 5)
                                    {
                                        goods.附魔书.Add(new EnchantBook()
                                        {
                                            名称 = args.Parameters[2],
                                            货币 = int.Parse(args.Parameters[3]),
                                            Exp = int.Parse(args.Parameters[4]),

                                        });
                                        args.Player.SendSuccessMessage($"成功上架附魔书:[[c/00FFFF:{args.Parameters[2]}]]");
                                        goods.Write(Goods.path);
                                        return;
                                    }
                                    else
                                    {
                                        args.Player.SendErrorMessage("参数错误");
                                        return;
                                    }
                                }
                                return;
                            }
                            else if (args.Parameters[1] == "del" || args.Parameters[1] == "下架" || args.Parameters[1] == "删除")
                            {
                                if (args.Player.HasPermission(permission))
                                {
                                    if (args.Parameters.Count >= 3)
                                    {
                                        goods.附魔书.Remove(goods.附魔书[int.Parse(args.Parameters[2]) - 1]);
                                        args.Player.SendSuccessMessage($"成功下架货号为[[c/00FFFF:{args.Parameters[2]}]]的附魔书");
                                        goods.Write(Goods.path);
                                        return;
                                    }
                                    else
                                    {
                                        args.Player.SendErrorMessage("参数错误");
                                        return;
                                    }
                                }
                                else
                                {
                                    args.Player.SendErrorMessage("你没有使用此命令的权限");
                                    return;
                                }

                            }
                            else
                                    {
                                        args.Player.SendErrorMessage("参数错误");
                                        return;
                                    }
                                }
                    case "buff":
                    case "永久buff":
                    case "增益":
                                {
                                    int id;
                                    if (int.TryParse(args.Parameters[1], out id))
                                    {
                                        if (id <= goods.永久BUFF.Count && id > 0)
                                        {
                                    DB.PlayerInfo playerInfo = CorePlugin.db.QueryPlayer(args.Player.Name);
                                    List<string> currentProg = CorePlugin.Progress();
                                 /*   List<string> canBuyJobs = GetSubJobs(goods.永久BUFF[id - 1].职业限制);*/
                                    if (goods.永久BUFF[id - 1].进度限制.Count != 0)
                                    {

                                        foreach (var boss in goods.永久BUFF[id - 1].进度限制)
                                        {
                                            
                                            if (currentProg.Exists(member => member == boss))
                                            {
                                            }
                                            else
                                            {
                                                args.Player.SendErrorMessage($"你还未击杀 {boss} 无法购买!");
                                                return;
                                            }
                                        }
                                    }


                               /*     foreach (var canBuyJob in canBuyJobs)
                                    {

                                        if (canBuyJob == playerInfo.Job)
                                        {*/
                                            long cur = CorePlugin.db.Query(args.Player.Name, DB.QueryTypes.Currency);
                                            long exp = CorePlugin.db.Query(args.Player.Name, DB.QueryTypes.Exp);

                                            if (cur >= goods.永久BUFF[id - 1].货币 && exp >= goods.永久BUFF[id - 1].Exp)
                                            {
                                                Commands.HandleCommand(args.Player, $"/gpermabuff {goods.永久BUFF[id - 1].ID} {args.Player.Name}");
                                                CorePlugin.db.LoseCur(args.Player.Name, goods.永久BUFF[id - 1].货币, true);
                                                CorePlugin.db.LoseExp(args.Player.Name, goods.永久BUFF[id - 1].Exp, true);
                                                args.Player.SendSuccessMessage($"成功购买永久BUFF [{Lang.GetBuffName(goods.永久BUFF[id - 1].ID)}]");
                                                return;

                                            }
                                            else
                                            {
                                                args.Player.SendErrorMessage("你的货币或者经验不足!");
                                                args.Player.SendErrorMessage($"需要: ");
                                                args.Player.SendErrorMessage($"{CorePlugin.config.Currency}: {goods.永久BUFF[id - 1].货币}");
                                                args.Player.SendErrorMessage($"Exp: {goods.永久BUFF[id - 1].Exp}");
                                                return;
                                            }
                      /*                  }
                                        else
                                        {

                                        }
                                    }
                                    args.Player.SendErrorMessage("你当前的职业无法购买");
                                    return;*/

                                }
                                        else
                                        {
                                            args.Player.SendErrorMessage("无此商品");
                                            return;
                                        }
                                    }
                            else if (args.Parameters[1] == "add" || args.Parameters[1] == "上架" || args.Parameters[1] == "添加")
                            {
                                if (args.Player.HasPermission(permission))
                                {
                                    if (args.Parameters.Count >= 6)
                                    {
                                        goods.永久BUFF.Add(new BuffGood()
                                        {
                                            名称 = args.Parameters[2],
                                            ID = int.Parse(args.Parameters[3]),
                                            货币 = int.Parse(args.Parameters[4]),
                                            Exp = int.Parse(args.Parameters[5]),

                                        });;
                                        args.Player.SendSuccessMessage($"成功上架BUFF:[[c/00FFFF:{Lang.GetBuffName(int.Parse(args.Parameters[3]))}]]");
                                        goods.Write(Goods.path);
                                        return;
                                    }
                                    else
                                    {
                                        args.Player.SendErrorMessage("参数错误");
                                        return;
                                    }
                                }
                                return;
                            }
                            else if (args.Parameters[1] == "del" || args.Parameters[1] == "下架" || args.Parameters[1] == "删除")
                            {
                                if (args.Player.HasPermission(permission))
                                {
                                    if (args.Parameters.Count >= 3)
                                    {
                                        goods.永久BUFF.Remove(goods.永久BUFF[int.Parse(args.Parameters[2]) - 1]);
                                        args.Player.SendSuccessMessage($"成功下架货号为[[c/00FFFF:{args.Parameters[2]}]]的BUFF");
                                        goods.Write(Goods.path);
                                        return;
                                    }
                                    else
                                    {
                                        args.Player.SendErrorMessage("参数错误");
                                        return;
                                    }
                                }
                                else
                                {
                                    args.Player.SendErrorMessage("你没有使用此命令的权限");
                                    return;
                                }

                            }
                            else
                                    {
                                        args.Player.SendErrorMessage("参数错误");
                                        return;
                                    }
                                }
                    case "list":
                    case "列表":
                    case "清单":
                                {
                                    switch (args.Parameters[1])
                                    {
                                        case "item":
                                        case "物品":
                                            {
                                                int page;
                                                int maxPage = (int)Math.Ceiling(((double)goods.物品商品.Count / 20.0));
                                                //  args.Player.SendSuccessMessage($"total:{goods.物品商品.Count} \n un:{goods.物品商品.Count / 20} \n double:{(double)(goods.物品商品.Count / 20)} \n ceil:{Math.Ceiling((double)(goods.物品商品.Count / 20))} \n maxpage:{maxPage}");
                                                if (int.TryParse(args.Parameters[2], out page)) {

                                                    if (page < maxPage)
                                                    {
                                                        args.Player.SendInfoMessage("===「物品货物列表」===");
                                                        for (int i = 0 + 20 * (page - 1); i < 20 + 20 * (page - 1); i++)
                                                        {
                                                    if (goods.物品商品[i].进度限制 != null && goods.物品商品[i].进度限制.Count != 0)
                                                    {
                                                        args.Player.SendMessage($"[[c/00FFFF:{i + 1}]] [i/s{goods.物品商品[i].堆叠}:{goods.物品商品[i].ID}] [[c/00FFFF:{Lang.GetItemName(goods.物品商品[i].ID)}]] 价格: <[c/00FFFF:{goods.物品商品[i].货币}] {CorePlugin.config.Currency}> 进度: <[c/00FFFF:{goods.物品商品[i].进度限制[0]}后]>", Microsoft.Xna.Framework.Color.Yellow);
                                                    }
                                                    else
                                                    {
                                                        args.Player.SendMessage($"[[c/00FFFF:{i + 1}]] [i/s{goods.物品商品[i].堆叠}:{goods.物品商品[i].ID}] [[c/00FFFF:{Lang.GetItemName(goods.物品商品[i].ID)}]] 价格: <[c/00FFFF:{goods.物品商品[i].货币}] {CorePlugin.config.Currency}> 进度: <[c/00FFFF:无限制]>", Microsoft.Xna.Framework.Color.Yellow);

                                                    }
                                                }
                                                        args.Player.SendMessage($"===第<[c/00FFFF:{page}]/{maxPage}>页===", Microsoft.Xna.Framework.Color.Yellow);
                                                        return;
                                                    }
                                                    else if (page == maxPage)
                                                    {

                                                        args.Player.SendInfoMessage("===「物品货物列表」===");
                                                        for (int i = 0 + 20 * (page - 1); i < 20 + (20 * (page - 2)) + (goods.物品商品.Count % 20); i++)
                                                {
                                                    if (goods.物品商品[i].进度限制 != null && goods.物品商品[i].进度限制.Count != 0)
                                                    {
                                                        args.Player.SendMessage($"[[c/00FFFF:{i + 1}]] [i/s{goods.物品商品[i].堆叠}:{goods.物品商品[i].ID}] [[c/00FFFF:{Lang.GetItemName(goods.物品商品[i].ID)}]] 价格: <[c/00FFFF:{goods.物品商品[i].货币}] {CorePlugin.config.Currency}> 进度: <[c/00FFFF:{goods.物品商品[i].进度限制[0]}后]>", Microsoft.Xna.Framework.Color.Yellow);
                                                    }
                                                    else
                                                    {
                                                        args.Player.SendMessage($"[[c/00FFFF:{i + 1}]] [i/s{goods.物品商品[i].堆叠}:{goods.物品商品[i].ID}] [[c/00FFFF:{Lang.GetItemName(goods.物品商品[i].ID)}]] 价格: <[c/00FFFF:{goods.物品商品[i].货币}] {CorePlugin.config.Currency}> 进度: <[c/00FFFF:无限制]>", Microsoft.Xna.Framework.Color.Yellow);

                                                    }
                                                }
                                                        args.Player.SendMessage($"===第<[c/00FFFF:{page}]/{maxPage}>页===", Microsoft.Xna.Framework.Color.Yellow);
                                                        return;
                                                    }
                                                    else {
                                                        args.Player.SendErrorMessage("页码无效");
                                                        return;
                                                    }
                                                }
                                                else
                                                {
                                                    args.Player.SendErrorMessage("页码无效");
                                                    return;
                                                }

                                            }

                                        case "buff":
                                        case "增益":
                                        case "BUFF":
                                            {
                                                int page;
                                                int maxPage = (int)Math.Ceiling(((double)goods.永久BUFF.Count / 20.0));              //  args.Player.SendSuccessMessage($"total:{goods.物品商品.Count} \n un:{goods.物品商品.Count / 20} \n double:{(double)(goods.物品商品.Count / 20)} \n ceil:{Math.Ceiling((double)(goods.物品商品.Count / 20))} \n maxpage:{maxPage}");
                                                if (int.TryParse(args.Parameters[2], out page))
                                                {

                                                    if (page < maxPage)
                                                    {
                                                        args.Player.SendInfoMessage("===「BUFF商品列表」===");
                                                        for (int i = 0 + 20 * (page - 1); i < 20 + 20 * (page - 1); i++)
                                                        {
                                                    if (goods.永久BUFF[i].进度限制.Count != null && goods.永久BUFF[i].进度限制.Count != 0)
                                                    {
                                                        args.Player.SendMessage($"[[c/00FFFF:{i + 1}]] [[c/00FFFF:{Lang.GetBuffName(goods.永久BUFF[i].ID)}]] 价格: <[c/00FFFF:{goods.永久BUFF[i].货币}] {CorePlugin.config.Currency}> <[c/00FFFF:{goods.永久BUFF[i].Exp}] Exp> 进度: <[c/00FFFF:{goods.永久BUFF[i].进度限制[0]}后]>", Microsoft.Xna.Framework.Color.Yellow);
                                                    }
                                                    else
                                                    {

                                                        args.Player.SendMessage($"[[c/00FFFF:{i + 1}]] [[c/00FFFF:{Lang.GetBuffName(goods.永久BUFF[i].ID)}]] 价格: <[c/00FFFF:{goods.永久BUFF[i].货币}] {CorePlugin.config.Currency}> <[c/00FFFF:{goods.永久BUFF[i].Exp}] Exp> 进度: <[c/00FFFF:无限制]>", Microsoft.Xna.Framework.Color.Yellow);


                                                    }
                                                }
                                                        args.Player.SendMessage($"===第<[c/00FFFF:{page}]/{maxPage}>页===", Microsoft.Xna.Framework.Color.Yellow);
                                                        return;
                                                    }
                                                    else if (page == maxPage)
                                                    {

                                                        args.Player.SendInfoMessage("===「BUFF商品列表」===");
                                                        for (int i = 0 + 20 * (page - 1); i < 20 + (20 * (page - 2)) + (goods.永久BUFF.Count % 20); i++)
                                                {
                                                    if (goods.永久BUFF[i].进度限制.Count != null && goods.永久BUFF[i].进度限制.Count != 0)
                                                    {
                                                        args.Player.SendMessage($"[[c/00FFFF:{i + 1}]] [[c/00FFFF:{Lang.GetBuffName(goods.永久BUFF[i].ID)}]] 价格: <[c/00FFFF:{goods.永久BUFF[i].货币}] {CorePlugin.config.Currency}> <[c/00FFFF:{goods.永久BUFF[i].Exp}] Exp> 进度: <[c/00FFFF:{goods.永久BUFF[i].进度限制[0]}后]>", Microsoft.Xna.Framework.Color.Yellow);
                                                    }
                                                    else
                                                    {

                                                        args.Player.SendMessage($"[[c/00FFFF:{i + 1}]] [[c/00FFFF:{Lang.GetBuffName(goods.永久BUFF[i].ID)}]] 价格: <[c/00FFFF:{goods.永久BUFF[i].货币}] {CorePlugin.config.Currency}> <[c/00FFFF:{goods.永久BUFF[i].Exp}] Exp> 进度: <[c/00FFFF:无限制]>", Microsoft.Xna.Framework.Color.Yellow);


                                                    }

                                                }
                                                        args.Player.SendMessage($"===第<[c/00FFFF:{page}]/{maxPage}>页===", Microsoft.Xna.Framework.Color.Yellow);
                                                        return;
                                                    }
                                                    else
                                                    {
                                                        args.Player.SendErrorMessage("页码无效");
                                                        return;
                                                    }
                                                }
                                                else
                                                {
                                                    args.Player.SendErrorMessage("页码无效");
                                                    return;
                                                }

                                            }
                                        case "enchant":
                                        case "附魔书":
                                        case "附魔":
                                            {
                                                int page;
                                                int maxPage = (int)Math.Ceiling(((double)goods.附魔书.Count / 20.0));
                                                if (int.TryParse(args.Parameters[2], out page))
                                                {

                                                    if (page < maxPage)
                                                    {
                                                        args.Player.SendInfoMessage("===「附魔书商品列表」===");
                                                        for (int i = 0 + 20 * (page - 1); i < 20 + 20 * (page - 1); i++)
                                                        {
                                                    if (goods.附魔书[i].进度限制.Count != null && goods.附魔书[i].进度限制.Count != 0)
                                                    {
                                                        args.Player.SendMessage($"[[c/00FFFF:{i + 1}]] [[c/00FFFF:{goods.附魔书[i].名称}]] 价格: <[c/00FFFF:{goods.附魔书[i].货币}] {CorePlugin.config.Currency}> <[c/00FFFF:{goods.附魔书[i].Exp}] Exp> 进度: <[c/00FFFF:{goods.附魔书[i].进度限制[0]}后]>", Microsoft.Xna.Framework.Color.Yellow);
                                                    }
                                                    else
                                                    {

                                                        args.Player.SendMessage($"[[c/00FFFF:{i + 1}]] [[c/00FFFF:{goods.附魔书[i].名称}]] 价格: <[c/00FFFF:{goods.附魔书[i].货币}] {CorePlugin.config.Currency}> <[c/00FFFF:{goods.附魔书[i].Exp}] Exp> 进度: <[c/00FFFF:无限制]>", Microsoft.Xna.Framework.Color.Yellow);

                                                    }
                                                }
                                                        args.Player.SendMessage($"===第<[c/00FFFF:{page}]/{maxPage}>页===", Microsoft.Xna.Framework.Color.Yellow);
                                                        return;
                                                    }
                                                    else if (page == maxPage)
                                                    {

                                                        args.Player.SendInfoMessage("===「附魔书商品列表」===");
                                                        for (int i = 0 + 20 * (page - 1); i < 20 + (20 * (page - 2)) + (goods.附魔书.Count % 20); i++)
                                                {
                                                    if (goods.附魔书[i].进度限制.Count != null && goods.附魔书[i].进度限制.Count != 0)
                                                    {
                                                        args.Player.SendMessage($"[[c/00FFFF:{i + 1}]] [[c/00FFFF:{goods.附魔书[i].名称}]] 价格: <[c/00FFFF:{goods.附魔书[i].货币}] {CorePlugin.config.Currency}> <[c/00FFFF:{goods.附魔书[i].Exp}] Exp> 进度: <[c/00FFFF:{goods.附魔书[i].进度限制[0]}后]>", Microsoft.Xna.Framework.Color.Yellow);
                                                    }
                                                    else
                                                    {

                                                        args.Player.SendMessage($"[[c/00FFFF:{i + 1}]] [[c/00FFFF:{goods.附魔书[i].名称}]] 价格: <[c/00FFFF:{goods.附魔书[i].货币}] {CorePlugin.config.Currency}> <[c/00FFFF:{goods.附魔书[i].Exp}] Exp> 进度: <[c/00FFFF:无限制]>", Microsoft.Xna.Framework.Color.Yellow);

                                                    }

                                                }
                                                        args.Player.SendMessage($"===第<[c/00FFFF:{page}]/{maxPage}>页===", Microsoft.Xna.Framework.Color.Yellow);
                                                        return;
                                                    }
                                                    else
                                                    {
                                                        args.Player.SendErrorMessage("页码无效");
                                                        return;
                                                    }
                                                }
                                                else
                                                {
                                                    args.Player.SendErrorMessage("页码无效");
                                                    return;
                                                }

                                            }

                                    }
                                    return;

                                }

                            


                }


            }
        }

        public void Recycle(CommandArgs args)
        {
            if (!args.Player.IsLoggedIn)
            {

                args.Player.SendErrorMessage("你还未登录,无法使用此指令");
                return;

            }
            if (args.Parameters.Count == 0)
            {
                args.Player.SendInfoMessage("===「荒原回收商店系统」===");
                args.Player.SendInfoMessage("回收物品要把物品拿在手上(快捷栏选中)");
                args.Player.SendInfoMessage("发送 /[recycle/回收] 数量");
                args.Player.SendInfoMessage("查看回收商品列表 /recycle list 页码");
                if (args.Player.HasPermission(permission))
                {
                    args.Player.SendInfoMessage($"上架回收物品 /recycle add 名称 ID {CorePlugin.config.Currency} Exp");
                    args.Player.SendInfoMessage($"下架回收物品 /recycle del 名称 列表ID");

                }

            }
            else if (args.Parameters.Count >= 1)
            {
               
                int num;
                TSPlayer plr = args.Player;

                if (int.TryParse(args.Parameters[0], out num))
                {
                    if (recycleGoods.回收商品.Exists(member => member.ID == plr.SelectedItem.netID))
                    {
                        RecycleGood target = recycleGoods.回收商品.Find(member => member.ID == plr.SelectedItem.netID);
                        if (num <= plr.SelectedItem.stack)
                        {
                            Utils.SetPlayerItem(plr.Index, plr.SelectedItem.netID, args.TPlayer.selectedItem, plr.SelectedItem.stack - num);
                            CorePlugin.db.GainCur(plr.Name, target.货币 * num, true);

                            CorePlugin.db.GainExp(plr.Name, target.Exp * num, true);
                            plr.SendSuccessMessage($"成功回收 [c/00FFFF:{num}] *[i/s1:{target.ID}] 你赚取了<[c/00FFFF:{target.货币 * num}] {CorePlugin.config.Currency}> <[c/00FFFF:{target.Exp * num}] Exp>");
                            return;
                        }
                        else
                        {
                            args.Player.SendErrorMessage("回收数量大于你拥有数量");
                            return;
                        }
                    }
                    else
                    {
                        args.Player.SendErrorMessage($"此物品 [i/s1:{plr.SelectedItem.netID}] 无法回收");
                        return;
                    }

                }
                else if (args.Parameters[0] == "list" || args.Parameters[0] == "列表")
                {


                    int page;
                    int maxPage = (int)Math.Ceiling(((double)recycleGoods.回收商品.Count / 20.0));
                    if (int.TryParse(args.Parameters[1], out page))
                    {

                        if (page < maxPage)
                        {
                            args.Player.SendInfoMessage("===「回收商品列表」===");
                            for (int i = 0 + 20 * (page - 1); i < 20 + 20 * (page - 1); i++)
                            {
                                args.Player.SendMessage($"[[c/00FFFF:{i + 1}]] [i/s1:{recycleGoods.回收商品[i].ID}] [[c/00FFFF:{Lang.GetItemName(recycleGoods.回收商品[i].ID)}]] 单价: <[c/00FFFF:{recycleGoods.回收商品[i].货币}] {CorePlugin.config.Currency}> <[c/00FFFF:{recycleGoods.回收商品[i].Exp}] Exp>", Microsoft.Xna.Framework.Color.Yellow);

                            }
                            args.Player.SendMessage($"===第<[c/00FFFF:{page}]/{maxPage}>页===", Microsoft.Xna.Framework.Color.Yellow);
                            return;
                        }
                        else if (page == maxPage)
                        {

                            args.Player.SendInfoMessage("===「回收商品列表」===");
                            for (int i = 0 + 20 * (page - 1); i < 20 + (20 * (page - 2)) + (recycleGoods.回收商品.Count % 20); i++)
                            {
                                args.Player.SendMessage($"[[c/00FFFF:{i + 1}]] [i/s1:{recycleGoods.回收商品[i].ID}] [[c/00FFFF:{Lang.GetItemName(recycleGoods.回收商品[i].ID)}]] 单价: <[c/00FFFF:{recycleGoods.回收商品[i].货币}] {CorePlugin.config.Currency}> <[c/00FFFF:{recycleGoods.回收商品[i].Exp}] Exp>", Microsoft.Xna.Framework.Color.Yellow);

                            }
                            args.Player.SendMessage($"===第<[c/00FFFF:{page}]/{maxPage}>页===", Microsoft.Xna.Framework.Color.Yellow);
                            return;
                        }
                        else
                        {
                            args.Player.SendErrorMessage("页码无效");
                            return;
                        }
                    }
                }
                else if (args.Parameters[0] == "add" || args.Parameters[1] == "上架" || args.Parameters[1] == "添加")
                {
                    if (args.Player.HasPermission(permission))
                    {
                        if (args.Parameters.Count >= 5)
                        {
                            recycleGoods.回收商品.Add(new RecycleGood()
                            {
                                名称 = args.Parameters[1],
                                ID = int.Parse(args.Parameters[2]),
                                货币 = int.Parse(args.Parameters[3]),
                                Exp = int.Parse(args.Parameters[4]),

                            });

                            recycleGoods.Write(RecycleGoods.path);
                            return;
                        }
                        else
                        {
                            args.Player.SendErrorMessage("参数错误");
                            return;
                        }
                    }
                    return;
                }
                else if (args.Parameters[0] == "del" || args.Parameters[1] == "下架" || args.Parameters[1] == "删除")
                {
                    if (args.Player.HasPermission(permission))
                    {
                        if (args.Parameters.Count >= 2)
                        {
                            recycleGoods.回收商品.Remove(recycleGoods.回收商品[int.Parse(args.Parameters[1]) - 1]);

                            recycleGoods.Write(RecycleGoods.path);
                            return;
                        }
                        else
                        {
                            args.Player.SendErrorMessage("参数错误");
                            return;
                        }
                    }
                    else
                    {
                        args.Player.SendErrorMessage("你没有使用此命令的权限");
                        return;
                    }

                }
                else
                {
                    args.Player.SendErrorMessage("页码无效");
                    return;
                }

                    
                
                
            }
            
            else
            {
                args.Player.SendInfoMessage("===「荒原回收商店系统」===");
                args.Player.SendInfoMessage("回收物品要把物品拿在手上(快捷栏选中)");
                args.Player.SendInfoMessage("发送 /[recycle/回收] 数量");
                args.Player.SendInfoMessage("查看回收商品列表 /recycle list 页码");
                if (args.Player.HasPermission(permission))
                {
                    args.Player.SendInfoMessage($"上架回收物品 /recycle add 名称 ID {CorePlugin.config.Currency} Exp");
                    args.Player.SendInfoMessage($"下架回收物品 /recycle del 名称 列表ID");

                }
            }
        }

        public void Trade(CommandArgs args)
        {
            TSPlayer plr = args.Player;
            if (!args.Player.IsLoggedIn)
            {
                args.Player.SendErrorMessage("你还未登录,无法使用此指令");
                return;
            }

            if(args.Parameters.Count == 0)
            {
                plr.SendInfoMessage("===「荒原交易系统」===");
                plr.SendInfoMessage($"购买物品 /trade buy 列表ID");
                plr.SendInfoMessage($"上架手中物品 /trade add 数量 {CorePlugin.config.Currency}价格");
                plr.SendInfoMessage("下架物品 /trade del 列表ID");
                plr.SendInfoMessage("查看列表 /trade list 页码");
                plr.SendInfoMessage("查看某个玩家售卖的商品 /trade list 玩家名 页码");
                if (plr.HasPermission(permission))
                {
                    plr.SendInfoMessage("移除物品 /trade remove 列表ID");
                }
                return;
            }
            else if(args.Parameters.Count >= 2)
            {
                switch (args.Parameters[0])
                {
                    case "add":
                    case "上架":
                    case "添加":
                        {
                            int num;
                            int price;
                            if (args.Parameters.Count == 3)
                            {
                                if (int.TryParse(args.Parameters[1], out num))
                                {
                                    if (num <= plr.SelectedItem.stack)
                                    {
                                        if (int.TryParse(args.Parameters[2], out price))
                                        {
                                            tradeGoods.交易物品.Add(new TradeGood()
                                            {
                                                发布者 = plr.Name,
                                                名称 = Lang.GetItemName(plr.SelectedItem.netID).ToString(),
                                                ID = plr.SelectedItem.netID,
                                                堆叠 = num,
                                                前缀 = plr.SelectedItem.prefix,
                                                货币 = price,
                                            });

                                            tradeGoods.Write(TradeGoods.path);
                                            plr.SendSuccessMessage($"成功上架 [i/s{num}:{plr.SelectedItem.netID}] 价格: <[c/00FFFF:{price}] {CorePlugin.config.Currency}>");
                                            Utils.SetPlayerItem(args.Player.Index, plr.SelectedItem.netID, plr.TPlayer.selectedItem, plr.SelectedItem.stack - num);
                                           
                                            return;
                                        }
                                        else
                                        {
                                            plr.SendErrorMessage("价格错误!");

                                            return;
                                        }
                                    }
                                    else
                                    {
                                        plr.SendErrorMessage("数量不足!");
                                        return;
                                    }
                                }
                                else
                                {
                                    plr.SendErrorMessage("数量错误!");
                                    return;
                                }
                            }
                            else
                            {
                                plr.SendInfoMessage("===「荒原交易系统」===");
                                plr.SendInfoMessage($"购买物品 /trade buy 列表ID");
                                plr.SendInfoMessage($"上架手中物品 /trade add 数量 {CorePlugin.config.Currency}价格");
                                plr.SendInfoMessage("下架物品 /trade del 列表ID");
                                plr.SendInfoMessage("查看列表 /trade list 页码");
                                plr.SendInfoMessage("查看某个玩家售卖的商品 /trade list 玩家名 页码");
                                if (plr.HasPermission(permission))
                                {
                                    plr.SendInfoMessage("移除物品 /trade remove 列表ID");
                                }
                                return;
                            }
                        }

                    case "del":
                    case "take":
                    case "下架":
                        {
                            int listID;
                            if(args.Parameters.Count == 2)
                            {
                                if (int.TryParse(args.Parameters[1],out listID))
                                {
                                    if(listID <= tradeGoods.交易物品.Count)
                                    {
                                        if (tradeGoods.交易物品[listID - 1].发布者 == plr.Name)
                                        {
                                            plr.GiveItem(tradeGoods.交易物品[listID - 1].ID, tradeGoods.交易物品[listID - 1].堆叠, tradeGoods.交易物品[listID - 1].前缀);
                                            plr.SendSuccessMessage($"下架 [i/s{tradeGoods.交易物品[listID - 1].堆叠}:{tradeGoods.交易物品[listID - 1].ID}] 成功!");
                                            tradeGoods.交易物品.Remove(tradeGoods.交易物品[listID - 1]);
                                            tradeGoods.Write(TradeGoods.path);
                                            return;
                                        }
                                        else
                                        {
                                            plr.SendErrorMessage("此物品并不属于你!");
                                            return;
                                        }
                                    }
                                    else
                                    {
                                        plr.SendErrorMessage("无此物品");
                                        return;
                                    }
                                }
                                else
                                {
                                    plr.SendErrorMessage("参数错误");
                                    return;
                                }
                            }
                            else
                            {

                                plr.SendInfoMessage("===「荒原交易系统」===");
                                plr.SendInfoMessage($"上架手中物品 /trade add 数量 {CorePlugin.config.Currency}价格");
                                plr.SendInfoMessage("下架物品 /trade del 列表ID");
                                plr.SendInfoMessage("查看列表 /trade list [玩家名/不填] 填玩家名则单独查看此玩家否则查看全部");
                                if (plr.HasPermission(permission))
                                {
                                    plr.SendInfoMessage("移除物品 /trade remove 列表ID");
                                }
                                return;
                            }
                        }

                    case "list":
                    case "列表":
                        {
                            int page;
                            int maxPage = (int)Math.Ceiling(((double)tradeGoods.交易物品.Count / 20.0)); ;
                            if(args.Parameters.Count == 1)
                            {
                                plr.SendInfoMessage("===「荒原交易系统」===");
                                plr.SendInfoMessage($"购买物品 /trade buy 列表ID");
                                plr.SendInfoMessage($"上架手中物品 /trade add 数量 {CorePlugin.config.Currency}价格");
                                plr.SendInfoMessage("下架物品 /trade del 列表ID");
                                plr.SendInfoMessage("查看列表 /trade list 页码");
                                plr.SendInfoMessage("查看某个玩家售卖的商品 /trade list 玩家名 页码");
                                if (plr.HasPermission(permission))
                                {
                                    plr.SendInfoMessage("移除物品 /trade remove 列表ID");
                                }
                                return;
                            }
                            if (int.TryParse(args.Parameters[1], out page))
                            {

                                if (page < maxPage)
                                {
                                    args.Player.SendInfoMessage("===「交易商品列表」===");
                                    for (int i = 0 + 20 * (page - 1); i < 20 + 20 * (page - 1); i++)
                                    {
                                        args.Player.SendMessage($"[[c/00FFFF:{i + 1}]] [i/s{tradeGoods.交易物品[i].堆叠}:{tradeGoods.交易物品[i].ID}] [[c/00FFFF:{Lang.GetItemName(tradeGoods.交易物品[i].ID)}]] 价格: <[c/00FFFF:{tradeGoods.交易物品[i].货币}] {CorePlugin.config.Currency}> 发布者 [[c/00FFFF:{tradeGoods.交易物品[i].发布者}]]" , Microsoft.Xna.Framework.Color.Yellow);

                                    }
                                    args.Player.SendMessage($"===第<[c/00FFFF:{page}]/{maxPage}>页===", Microsoft.Xna.Framework.Color.Yellow);
                                    return;
                                }
                                else if (page == maxPage)
                                {

                                    args.Player.SendInfoMessage("===「交易商品列表」===");
                                    for (int i = 0 + 20 * (page - 1); i < 20 + (20 * (page - 2)) + (tradeGoods.交易物品.Count % 20); i++)
                                    {
                                        args.Player.SendMessage($"[[c/00FFFF:{i + 1}]] [i/s{tradeGoods.交易物品[i].堆叠}:{tradeGoods.交易物品[i].ID}] [[c/00FFFF:{Lang.GetItemName(tradeGoods.交易物品[i].ID)}]] 价格: <[c/00FFFF:{tradeGoods.交易物品[i].货币}] {CorePlugin.config.Currency}> 发布者 [[c/00FFFF:{tradeGoods.交易物品[i].发布者}]]", Microsoft.Xna.Framework.Color.Yellow);

                                    }
                                    args.Player.SendMessage($"===第<[c/00FFFF:{page}]/{maxPage}>页===", Microsoft.Xna.Framework.Color.Yellow);
                                    return;
                                }
                                else
                                {
                                    args.Player.SendErrorMessage("页码无效");
                                    return;
                                }
                            }
                            else
                            {
                                List<TradeGood> plrGoods = new List<TradeGood>();
                                UserAccount uam = TShock.UserAccounts.GetUserAccountByName(args.Parameters[1]);
                                if (uam != null)
                                {

                                    if (int.TryParse(args.Parameters[2], out page))
                                    {
                                        foreach (var plrGood in tradeGoods.交易物品)
                                        {
                                            if (plrGood.发布者 == args.Parameters[1])
                                            {
                                                plrGoods.Add(plrGood);
                                            }
                                        }
                                        if (plrGoods != null)
                                        {
                                            if (page < maxPage)
                                            {

                                                args.Player.SendInfoMessage($"===「[c/00FFFF:{args.Parameters[1]}]的商品列表」===");
                                                for (int i = 0 + 20 * (page - 1); i < 20 + 20 * (page - 1); i++)
                                                {
                                                    args.Player.SendMessage($"[[c/00FFFF:{i + 1}]] [i/s{plrGoods[i].堆叠}:{plrGoods[i].ID}] [[c/00FFFF:{Lang.GetItemName(plrGoods[i].ID)}]] 价格: <[c/00FFFF:{plrGoods[i].货币}] {CorePlugin.config.Currency}>", Microsoft.Xna.Framework.Color.Yellow);

                                                }
                                                args.Player.SendMessage($"===第<[c/00FFFF:{page}]/{maxPage}>页===", Microsoft.Xna.Framework.Color.Yellow);
                                                return;
                                            }
                                            else if (page == maxPage)
                                            {

                                                args.Player.SendInfoMessage($"===「[c/00FFFF:{args.Parameters[1]}]的商品列表」===");
                                                for (int i = 0 + 20 * (page - 1); i < 20 + (20 * (page - 2)) + (plrGoods.Count % 20); i++)
                                                {
                                                    args.Player.SendMessage($"[[c/00FFFF:{i + 1}]] [i/s{plrGoods[i].堆叠}:{plrGoods[i].ID}] [[c/00FFFF:{Lang.GetItemName(plrGoods[i].ID)}]] 价格: <[c/00FFFF:{plrGoods[i].货币}] {CorePlugin.config.Currency}>", Microsoft.Xna.Framework.Color.Yellow);

                                                }
                                                args.Player.SendMessage($"===第<[c/00FFFF:{page}]/{maxPage}>页===", Microsoft.Xna.Framework.Color.Yellow);
                                                return;
                                            }
                                            else
                                            {
                                                args.Player.SendErrorMessage("页码无效");
                                                return;
                                            }
                                        }
                                        else
                                        {
                                            args.Player.SendErrorMessage("此玩家未出售任何商品");
                                            return;
                                        }
                                    }
                                    else
                                    {
                                        args.Player.SendErrorMessage("页码无效");
                                        return;
                                    }
                                }
                                else
                                {
                                    plr.SendErrorMessage("不存在此玩家!");
                                    return;
                                }

                            }
                        }

                    case "buy":
                    case "购买":
                    case "买":
                        {
                            if(args.Parameters.Count == 1)
                            {
                                plr.SendInfoMessage("===「荒原交易系统」===");
                                plr.SendInfoMessage($"购买物品 /trade buy 列表ID");
                                plr.SendInfoMessage($"上架手中物品 /trade add 数量 {CorePlugin.config.Currency}价格");
                                plr.SendInfoMessage("下架物品 /trade del 列表ID");
                                plr.SendInfoMessage("查看列表 /trade list 页码");
                                plr.SendInfoMessage("查看某个玩家售卖的商品 /trade list 玩家名 页码");
                                if (plr.HasPermission(permission))
                                {
                                    plr.SendInfoMessage("移除物品 /trade remove 列表ID");
                                }
                                return;
                            }
                            int listID;
                            if (int.TryParse(args.Parameters[1],out listID))
                            {
                                if(listID <= tradeGoods.交易物品.Count)
                                {
                                    long cur = CorePlugin.db.Query(plr.Name, DB.QueryTypes.Currency);
                                    if(cur >= tradeGoods.交易物品[listID - 1].货币)
                                    {
                                        CorePlugin.db.LoseCur(plr.Name, tradeGoods.交易物品[listID - 1].货币, true);
                                        plr.GiveItem(tradeGoods.交易物品[listID - 1].ID, tradeGoods.交易物品[listID - 1].堆叠, tradeGoods.交易物品[listID - 1].前缀);
                                        plr.SendSuccessMessage($"成功购买 [[c/00FFFF:{tradeGoods.交易物品[listID - 1].发布者}]] 发布的 [i/s{tradeGoods.交易物品[listID - 1].堆叠}:{tradeGoods.交易物品[listID - 1].ID}] 花费 <[c/00FFFF:{tradeGoods.交易物品[listID - 1].货币} {CorePlugin.config.Currency}]>");


                                        /*long sellerCur =  CorePlugin.db.Query(tradeGoods.交易物品[listID - 1].发布者,DB.QueryTypes.Currency);
                                         CorePlugin.db.UpdatePlayer(tradeGoods.交易物品[listID - 1].发布者,"Currency",sellerCur + tradeGoods.交易物品[listID - 1].货币);*/
                                       
                                            CorePlugin.db.GainCur(tradeGoods.交易物品[listID - 1].发布者, tradeGoods.交易物品[listID - 1].货币, true);

                                        try
                                        {
                                            TShock.Players.FirstOrDefault(member => member.Name == tradeGoods.交易物品[listID - 1].发布者).SendSuccessMessage($"你的商品 [i/s{tradeGoods.交易物品[listID - 1].堆叠}:{tradeGoods.交易物品[listID - 1].ID}] 被 [[c/00FFFF:{args.Player.Name}]] 买走了!");
                                        }
                                        catch
                                        {

                                        }
                                    
                                      

                                        tradeGoods.交易物品.Remove(tradeGoods.交易物品[listID - 1]);
                                        tradeGoods.Write(TradeGoods.path);
                                        return;
                                    }
                                    else
                                    {
                                        plr.SendErrorMessage("你的余额不足,无法购买");
                                        return;
                                    }


                                }
                                else
                                {
                                    plr.SendErrorMessage("此商品不存在");
                                    return;
                                }
                            }
                            else
                            {
                                plr.SendErrorMessage("此商品不存在");
                                return;
                            }
                        }

                    case "remove":
                    case "移除":
                        {
                            if (plr.HasPermission(permission))
                            {
                                if(args.Parameters.Count == 1)
                                {
                                    plr.SendInfoMessage("===「荒原交易系统」===");
                                    plr.SendInfoMessage($"购买物品 /trade buy 列表ID");
                                    plr.SendInfoMessage($"上架手中物品 /trade add 数量 {CorePlugin.config.Currency}价格");
                                    plr.SendInfoMessage("下架物品 /trade del 列表ID");
                                    plr.SendInfoMessage("查看列表 /trade list 页码");
                                    plr.SendInfoMessage("查看某个玩家售卖的商品 /trade list 玩家名 页码");
                                    if (plr.HasPermission(permission))
                                    {
                                        plr.SendInfoMessage("移除物品 /trade remove 列表ID");
                                    }
                                    return;
                                }
                             
                               else if(args.Parameters.Count >= 2)
                                {
                                    int listID;
                                    if (int.TryParse(args.Parameters[1],out listID))
                                    {
                                        if(listID <= tradeGoods.交易物品.Count)
                                        {
                                            plr.SendSuccessMessage($"成功移除 [[c/00FFFF:{tradeGoods.交易物品[listID - 1].发布者}]] 发布的 [i/s{tradeGoods.交易物品[listID - 1].堆叠}:{tradeGoods.交易物品[listID - 1].ID}]");
                                            tradeGoods.交易物品.Remove(tradeGoods.交易物品[listID - 1]);
                                            tradeGoods.Write(TradeGoods.path);
                                            return;
                                        }
                                        else
                                        {
                                            plr.SendErrorMessage("此商品不存在");
                                            return;
                                        }
                                    }
                                    else
                                    {
                                        plr.SendErrorMessage("此商品不存在");
                                        return;
                                    }
                                }
                                else
                                {
                                    plr.SendErrorMessage("参数错误!");
                                    return;
                                }
                            }
                            else
                            {
                                plr.SendErrorMessage("你没有权限执行此命令");
                                return;
                            }

                        }
                   

                    

                }
            }


        }

        public List<string> GetSubJobs(string job)
        {
            List<string> canBuyJobs = new List<string>();
          if(CorePlugin.jobConfig.职业列表.Exists(member => member.职业 == job))
            {
                Job canBuyJobFather = CorePlugin.jobConfig.职业列表.Find(member => member.职业 == job);
                canBuyJobs.Add(canBuyJobFather.职业);
                if(canBuyJobFather.子职业.Count != 0) {
                
                    foreach(var canBuySubJob in canBuyJobFather.子职业)
                    {
                        canBuyJobs.AddRange(GetSubJobs(canBuySubJob));
                    }
                }
                
            }
          return canBuyJobs;


        }
    }
}