using System;
using System.Collections.Generic;
using System.Reflection;
using Terraria;
using TerrariaApi.Server;
using TShockAPI;

namespace WastelandRevelation
{
    [ApiVersion(2, 1)]
    public class Fishing : TerrariaPlugin
    {
        //定义插件的作者名称
        public override string Author => "Laziness";

        //插件的一句话描述
        public override string Description => "荒原启示录钓鱼系统";

        //插件的名称
        public override string Name => "FishingSystem";

        //插件的版本
        public override Version Version => Assembly.GetExecutingAssembly().GetName().Version;

        //插件的构造器
        public Fishing(Main game) : base(game)
        {
        }

        //插件加载时执行的代码
        public override void Initialize()
        {
            bool flag = !Directory.Exists(Path.Combine(TShock.SavePath, @"WastelandRevelation/FishingSystem"));
            if (flag)
            {
                Directory.CreateDirectory(Path.Combine(TShock.SavePath, @"WastelandRevelation/FishingSystem"));
                TShock.Log.ConsoleError("为找到荒原启示录钓鱼系统文件夹,已创建");
            }

            Commands.ChatCommands.Add(new Command("rpg",Recycle,"回收","recycle"));
        }


        public void Recycle(CommandArgs args)
        {

        }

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

    }
}