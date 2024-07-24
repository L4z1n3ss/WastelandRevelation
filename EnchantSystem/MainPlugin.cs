using System;
using System.Collections.Generic;
using System.Linq;
using Terraria;
using Terraria.ID;
using TerrariaApi.Server;
using TShockAPI;

using Microsoft.Xna.Framework;

namespace CustomSkills
{
    [ApiVersion(2, 1)]
    public class MainPlugin : TerrariaPlugin
    {
        private const string configPath = "tshock/WastelandRevelation/EnchantSystem/EnchantConfig.json";

        private Queue<DelayOperation> delayOperations;
        private Queue<ProjShiftOperation> psOperations;
        private Queue<ProjTask> pTasks;

        public static MainPlugin Instance
        {
            get;
            private set;
        }

        public override string Name => "荒原启示录附魔系统";
        public override string Author => "Laziness";

        public PlayerInfo[] Players { get; }
        public SkillManager Skills { get; }
        public PlayerDataManager PlayerDatas { get; }
        public Config Config
        {
            get;
            private set;
        }

        public MainPlugin(Main game) : base(game)
        {
            Players = new PlayerInfo[byte.MaxValue];
            Skills = new SkillManager();
            PlayerDatas = new PlayerDataManager();
        }

        public override void Initialize()


        {
            base.Order = 2;

            bool flag = !Directory.Exists(Path.Combine(TShock.SavePath, @"WastelandRevelation/EnchantSystem"));
            if (flag)
            {
                Directory.CreateDirectory(Path.Combine(TShock.SavePath, @"WastelandRevelation/EnchantSystem"));
                TShock.Log.ConsoleError("为找到荒原启示录附魔系统文件夹,已创建");
            }

            Instance = this;

            delayOperations = new Queue<DelayOperation>();
            psOperations = new Queue<ProjShiftOperation>();
            pTasks = new Queue<ProjTask>();

            Config = Config.ReadConfig(configPath);

            Skills.LoadSkills(Config.SkillsDirectory);



            Commands.ChatCommands.Add(new Command("rpg.admin", ReloadSkills, "reload"));
            Commands.ChatCommands.Add(new Command("rpg.admin", SkillaCommand, "enchantset"));
            Commands.ChatCommands.Add(new Command("rpg", SkillCommand, "enchant","附魔","enc"));



            ServerApi.Hooks.GameUpdate.Register(this, OnUpdate);
            ServerApi.Hooks.ServerLeave.Register(this, OnLeave);
            ServerApi.Hooks.NetGetData.Register(this, OnGetData);/*
            ServerApi.Hooks.NpcStrike.Register(this, OnNpcStrike);*/

            TShockAPI.Hooks.PlayerHooks.PlayerPostLogin += OnPostLogin;

            GetDataHandlers.NewProjectile += OnNewProjectile;
        }
        protected override void Dispose(bool disposing)
        {
            if (disposing)
            {
                ServerApi.Hooks.GameUpdate.Deregister(this, OnUpdate);
                ServerApi.Hooks.ServerLeave.Deregister(this, OnLeave);
                ServerApi.Hooks.NetGetData.Deregister(this, OnGetData);/*
                ServerApi.Hooks.NpcStrike.Deregister(this, OnNpcStrike);*/
                TShockAPI.Hooks.PlayerHooks.PlayerPostLogin -= OnPostLogin;

                GetDataHandlers.NewProjectile -= OnNewProjectile;
            }
            base.Dispose(disposing);
        }

        private void ReloadSkills(object obj)
        {
            Skills.LoadSkills(Config.SkillsDirectory);
            foreach (var player in Players)
            {
                if (player == null)
                {
                    continue;
                }
                player.Data.ResetIDs();
            }
        }

        #region Updates
        private void UpdateDOs()
        {
            int count = delayOperations.Count;
            while (count-- != 0)
            {
                var operation = delayOperations.Dequeue();
                operation.Update();
                if (!operation.Ended)
                {
                    delayOperations.Enqueue(operation);
                }
            }
        }
        private void UpdatePSs()
        {
            int count = psOperations.Count;
            while (count-- != 0)
            {
                var operation = psOperations.Dequeue();
                operation.Update();
                if (!operation.Ended)
                {
                    psOperations.Enqueue(operation);
                }
            }
        }
        private void UpdatePTs()
        {
            int count = pTasks.Count;
            while (count-- != 0)
            {
                var operation = pTasks.Dequeue();
                operation.Update();
                if (!operation.Ended)
                {
                    pTasks.Enqueue(operation);
                }
            }
        }
        #endregion
        #region Adds
        public void Add(DelayOperation item)
        {
            delayOperations.Enqueue(item);
        }
        public void Add(ProjShiftOperation item)
        {
            psOperations.Enqueue(item);
        }
        public void Add(ProjTask item)
        {
            pTasks.Enqueue(item);
        }
        #endregion
        #region Events
        private void OnUpdate(object args)
        {
            UpdateDOs();
            UpdatePSs();
            UpdatePTs();
            foreach (var player in Players)
            {
                player?.Update();
            }
        }
        #region NewProj
        private void OnNewProjectile(object sender, GetDataHandlers.NewProjectileEventArgs args)
        {
            var player = Players[args.Player.Index];
            player.OnNewProj(args);
        }
        #endregion

        private void OnStrikeNpc(NpcStrikeEventArgs args)
        {

        }
        #region PostLogin
        private void OnPostLogin(TShockAPI.Hooks.PlayerPostLoginEventArgs args)
        {
            Players[args.Player.Index] = new PlayerInfo(args.Player.Index);
        }
        #endregion
        private void OnGetData(GetDataEventArgs args)
        {
            var player = Players[args.Msg.whoAmI];
            if (player != null && player.TSPlayer.IsLoggedIn)
            {
                player.OnGetData(args);
            }
        }
        private void OnLeave(LeaveEventArgs args)
        {
            Players[args.Who]?.OnLeave();
            Players[args.Who] = null;
        }
        #endregion
        #region Commands
        private void SkillaCommand(CommandArgs args)
        {
            var option = string.Empty;
            if (args.Parameters.Count > 0)
            {
                option = args.Parameters[0].ToLower();
            }
            #region FindSkill
            Skill FindSkill(string nameOrID)
            {
                Skill skill = null;
                if (int.TryParse(nameOrID, out int skillID))
                {
                    if (!skillID.InRange(0, Skills.Count - 1))
                    {
                        args.Player.SendErrorMessage($"无效的附魔ID: {skillID}");
                        return null;
                    }
                    skill = Skills[skillID];
                }
                else
                {
                    skill = Skills.FirstOrDefault(skill => skill.Name.StartsWith(nameOrID, StringComparison.OrdinalIgnoreCase));
                    if (skill == null)
                    {
                        args.Player.SendErrorMessage($"找不到附魔: {nameOrID}");
                        args.Player.SendErrorMessage("使用/enchantset list(列表) <页码>,以查看附魔列表");
                        return null;
                    }
                }
                return skill;
            }
            #endregion
            switch (option)
            {
                case "give":
                case "给予":
                    #region CheckParamsCount
                    if (args.Parameters.Count < 3)
                    {
                        goto default;
                    }
                    #endregion
                    string player = args.Parameters[1];
                    string skillname = args.Parameters[2];
                    #region IsRegister
                    if (TSPlayer.FindByNameOrID(player).Count == 0)
                    {
                        args.Player.SendErrorMessage("不存在此玩家!");
                    }
                    #endregion
                    #region FindSkill
                    var skill = FindSkill(skillname);
                    if (skill == null)
                    {
                        args.Player.SendErrorMessage("不存在此附魔.");
                        break;
                    }
                    #endregion
                    var plrs = TSPlayer.FindByNameOrID(player);
                    if (plrs.Count < 1)
                    {
                        args.Player.SendErrorMessage("不存在此玩家.");
                        return;
                    }
                    #region IsSelf
                    var p = TSPlayer.FindByNameOrID(player)[0];
                    var pinfo = Players[p.Index];
                    if (pinfo.PlayerSkills.Count > 0)
                    {
                        if (pinfo.PlayerSkills.Contains(skill.Name))
                        {
                            args.Player.SendInfoMessage("此玩家已经拥有此附魔!");
                            return;
                        }
                    }
                    #endregion
                    var plr = plrs[0];
                    if (plrs.Count > 1)
                    {
                        plr = plrs.Find(n => n.Name == player);
                    }
                    if (plr != null && plr.Active)
                    {
                        plr.SendInfoMessage($"你被给予附魔[{skill.Name}],使用/enchant self,进行查看");
                    }
                    pinfo.AddSkill(skill.Name);
                    args.Player.SendSuccessMessage("给予成功!");
                    break;
                case "take":
                case "移除":
                    #region CheckParamsCount
                    if (args.Parameters.Count < 3)
                    {
                        goto default;
                    }
                    #endregion
                    string player2 = args.Parameters[1];
                    string skillname2 = args.Parameters[2];
                    #region IsRegister
                    if (TSPlayer.FindByNameOrID(player2).Count == 0)
                    {
                        args.Player.SendErrorMessage("不存在此玩家!");
                    }
                    #endregion
                    #region FindSkill
                    var skill2 = FindSkill(skillname2);
                    if (skill2 == null)
                    {
                        args.Player.SendErrorMessage("不存在此附魔.");
                        break;
                    }
                    #endregion
                    var plrs2 = TSPlayer.FindByNameOrID(player2);
                    if (plrs2.Count < 1)
                    {
                        args.Player.SendErrorMessage("不存在此玩家.");
                        return;
                    }
                    #region IsSelf
                    var p2 = TSPlayer.FindByNameOrID(player2)[0];
                    var pinfo2 = Players[p2.Index];
                    if (pinfo2.PlayerSkills.Count > 0)
                    {
                        if (!pinfo2.PlayerSkills.Contains(skill2.Name))
                        {
                            args.Player.SendInfoMessage("此玩家未拥有此附魔!");
                            return;
                        }
                    }
                    else
                    {
                        args.Player.SendInfoMessage("此玩家未拥有附魔!");
                        return;
                    }
                    #endregion
                    pinfo2.RemoveSkill(skill2.Name);
                    args.Player.SendSuccessMessage("移除成功!");
                    break;
                case "list":
                case "列表":
                    #region ListSkill
                    if (args.Parameters.Count < 2)
                    {
                        args.Player.SendSuccessMessage("当前页: {0}/{1}", 1, Skills.SkillLists.Length);
                        args.Player.SendInfoMessage(Skills.SkillLists[0]);
                        break;
                    }
                    if (!int.TryParse(args.Parameters[1], out int page))
                    {
                        args.Player.SendInfoMessage("用法:/enchantset list(列表) <页码>");
                        break;
                    }
                    page = Math.Max(1, page);
                    page = Math.Min(page, Skills.SkillLists.Length);
                    args.Player.SendSuccessMessage("当前页: {0}/{1}", page, Skills.SkillLists.Length);
                    args.Player.SendInfoMessage(Skills.SkillLists[page - 1]);
                    break;
                #endregion
                case "帮助":
                case "help":
                    #region Help
                    {
                        if (args.Parameters.Count < 2)
                        {
                            goto default;
                        }
                        var skill3 = FindSkill(args.Parameters[1]);
                        if (skill3 == null)
                        {
                            goto default;
                        }
                        args.Player.SendMessage(skill3.Introduction, Color.Aqua);
                    }
                    break;
                #endregion
                default:
                    args.Player.SendInfoMessage("===「荒原附魔管理系统」===");
                    args.Player.SendInfoMessage("/enchantset give(给予) <玩家> <附魔名称> ,给予玩家附魔");
                    args.Player.SendInfoMessage("/enchantset take(移除) <玩家> <附魔名称> ,移除玩家附魔");
                    args.Player.SendInfoMessage("/enchantset list(列表) <页码> ,查看附魔列表");
                    args.Player.SendInfoMessage("/enchantset help(帮助) <附魔id> ,查看附魔介绍");
                    break;
            }
        }
        private void SkillCommand(CommandArgs args)
        {
            var option = string.Empty;
            if (args.Parameters.Count > 0)
            {
                option = args.Parameters[0].ToLower();
            }
            #region FindSkill
            Skill FindSkill(string nameOrID)
            {
                Skill skill = null;
                if (int.TryParse(nameOrID, out int skillID))
                {
                    if (!skillID.InRange(0, Skills.Count - 1))
                    {
                        args.Player.SendErrorMessage($"无效的附魔ID: {skillID}");
                        return null;
                    }
                    skill = Skills[skillID];
                }
                else
                {
                    skill = Skills.FirstOrDefault(skill => skill.Name.StartsWith(nameOrID, StringComparison.OrdinalIgnoreCase));
                    if (skill == null)
                    {
                        args.Player.SendErrorMessage($"找不到附魔: {nameOrID}");
                        args.Player.SendErrorMessage("使用/enchant list <页码>,以查看附魔列表");
                        return null;
                    }
                }
                return skill;
            }
            #endregion
            switch (option)
            {
                case "槽位":
                case "slot":
                    var p2 = Players[args.Player.Index];
                    args.Player.SendInfoMessage("玩家个人附魔槽位:");
                    for(int i = 0;i < 5; i++)
                    {
                        if (p2.Skills[0].SkillName == null == false)
                        {
                            args.Player.SendInfoMessage($"槽位:[{i}]|附魔:[{p2.Skills[0].SkillName}]");
                        }
                    }
                    args.Player.SendInfoMessage("使用 /enchant unbind(解绑) <槽位(1/2/3/4/5)> ,进行附魔解绑");
                    break;
                case "self":
                case "个人":
                    var p = Players[args.Player.Index];
                    //var ps = p.PlayerSkills;
                    if (p.PlayerSkills.Count > 0)
                    {
                        args.Player.SendInfoMessage("玩家个人附魔背包:");
                        foreach (var skill in p.PlayerSkills)
                        {
                            var info = FindSkill(skill);
                            args.Player.SendInfoMessage($"序号:{info.ID}|附魔名称:[{skill}]");
                        }
                        args.Player.SendInfoMessage("使用/enchant bind(绑定) <槽位1/2/3/4/5> <名称/ID> ,启用附魔");
                        return;
                    }
                    else
                    {
                        args.Player.SendInfoMessage("你还未拥有任何附魔!");
                    }
                    break;
                case "解绑":
                case "unbind":
                    {
                        #region CheckParamsCount
                        if (args.Parameters.Count < 2)
                        {
                            goto default;
                        }
                        #endregion
                        #region CheckSlotValid
                        if (!int.TryParse(args.Parameters[1], out int slot) || !slot.InRange(1, Skill.MaxSlot))
                        {
                            args.Player.SendErrorMessage($"无效的附魔槽位: {args.Parameters[1]}");
                            args.Player.SendErrorMessage("应为1/2/3/4/5");
                            break;
                        }
                        slot--;
                        #endregion
                        var player = Players[args.Player.Index];
                        player.UnBind(slot);
                        args.Player.SendSuccessMessage("解绑成功!");
                    }
                    break;
                case "绑定":
                case "bind":
                    {
                        #region CheckParamsCount
                        if (args.Parameters.Count < 3)
                        {
                            goto default;
                        }
                        #endregion
                        #region CheckSlotValid
                        if (!int.TryParse(args.Parameters[1], out int slot) || !slot.InRange(1, Skill.MaxSlot))
                        {
                            args.Player.SendErrorMessage($"无效的附魔槽位: {args.Parameters[1]}");
                            args.Player.SendErrorMessage("应为1/2/3/4/5");
                            break;
                        }
                        slot--;
                        #endregion
                        #region FindSkill
                        var skill = FindSkill(args.Parameters[2]);
                        if (skill == null)
                        {
                            //args.Player.SendErrorMessage("不存在此附魔.");
                            break;
                        }
                        #endregion
                        #region IsSelf
                        var pinfo = Players[args.Player.Index];
                        if (pinfo.PlayerSkills.Count > 0)
                        {
                            if (!pinfo.PlayerSkills.Contains(skill.Name))
                            {
                                args.Player.SendInfoMessage("你未拥有此附魔!");
                                return;
                            }
                        }
                        else
                        {
                            args.Player.SendInfoMessage("你未拥有附魔!");
                            return;
                        }
                        #endregion
                        #region CheckSkill
                        var player = Players[args.Player.Index];
                        if (skill.ID != player.Skills[slot].ID && player.Skills.Count(skl => skl.ID == skill.ID) != 0)
                        {
                            player.TSPlayer.SendErrorMessage("你已经绑定了该附魔");
                            return;
                        }
                        #endregion
                        #region CheckBinding
                        switch (player.HeldItem.useStyle)
                        {
                            // 长矛
                            case ItemUseStyleID.Shoot when player.HeldItem.noUseGraphic:
                                player.BindSkill(slot, skill, true, player.HeldItem.shoot);
                                args.Player.SendSuccessMessage("绑定成功!");
                                break;
                            // 射出类
                            case ItemUseStyleID.Shoot:
                                player.BindSkill(slot, skill, false, player.HeldItem.type);
                                args.Player.SendSuccessMessage("绑定成功!");
                                break;
                            // 短剑
                            case ItemUseStyleID.Rapier:
                                player.BindSkill(slot, skill, false, player.HeldItem.type);
                                args.Player.SendSuccessMessage("绑定成功!");
                                break;
                            // 剑气啊火花魔杖啊什么的
                            case ItemUseStyleID.Swing when player.HeldItem.shoot != 0:
                                player.BindSkill(slot, skill, true, player.HeldItem.shoot);
                                args.Player.SendSuccessMessage("绑定成功!");
                                break;
                            default:
                                args.Player.SendErrorMessage("该武器无法绑定附魔");
                                return;
                        }
                        args.Player.SendMessage(skill.Introduction, Color.Aqua);
                        #endregion
                    }
                    break;
                case "list":
                case "列表":
                    if (args.Parameters.Count < 2)
                    {
                        args.Player.SendSuccessMessage("当前页: {0}/{1}", 1, Skills.SkillLists.Length);
                        args.Player.SendInfoMessage(Skills.SkillLists[0]);
                        break;
                    }
                    if (!int.TryParse(args.Parameters[1], out int page))
                    {
                        args.Player.SendInfoMessage("用法:/enchant list(列表) <页码>");
                        break;
                    }
                    page = Math.Max(1, page);
                    page = Math.Min(page, Skills.SkillLists.Length);
                    args.Player.SendSuccessMessage("当前页: {0}/{1}", page, Skills.SkillLists.Length);
                    args.Player.SendInfoMessage(Skills.SkillLists[page - 1]);
                    break;
                #region Sounds
                //case "sounds":
                //	Task.Run(() =>
                //	{
                //		try
                //		{
                //			for (int i = 0; i < SoundID.TrackableLegacySoundCount; i++)
                //			{
                //				var sound = new NetMessage.NetSoundInfo(args.TPlayer.Center, (ushort)i);
                //			NetMessage.PlayNetSound(sound);
                //				args.Player.SendInfoMessage($"soundid: {i}");
                //				Thread.Sleep(5000);
                //			}
                //		}
                //		catch (Exception)
                //		{

                //		}
                //	});
                //	break;
                #endregion
                case "帮助":
                case "help":
                    #region Help
                    {
                        if (args.Parameters.Count < 2)
                        {
                            goto default;
                        }
                        var skill = FindSkill(args.Parameters[1]);
                        if (skill == null)
                        {
                            break;
                            //goto default;
                        }
                        args.Player.SendMessage(skill.Introduction, Color.Aqua);
                    }
                    break;
                #endregion
                default:
                    args.Player.SendInfoMessage("===「荒原附魔系统」===");
                    args.Player.SendInfoMessage("/enchant self(个人) ,查看个人附魔");
                    args.Player.SendInfoMessage("/enchant slot(槽位) ,查看个人附魔安装槽位");
                    args.Player.SendInfoMessage("/enchant bind(绑定) <槽位(1/2/3/4/5)> <附魔id/名称> ,将制定附魔绑定到手中的武器上");
                    args.Player.SendInfoMessage("/enchant unbind(解绑) <槽位(1/2/3/4/5)> ,附魔解绑");
                    args.Player.SendInfoMessage("/enchant help(帮助) <附魔id> ,查看附魔介绍");
                    break;
            }
        }
        #endregion
    }
}
