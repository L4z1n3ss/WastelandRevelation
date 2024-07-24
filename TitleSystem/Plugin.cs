using System;
using System.Collections.Generic;
using System.Reflection;
using Terraria;
using TerrariaApi.Server;
using TShockAPI;

namespace WastelandRevelation
{
    [ApiVersion(2, 1)]
    public class Title : TerrariaPlugin
    {
        //定义插件的作者名称
        public override string Author => "Laziness";

        //插件的一句话描述
        public override string Description => "荒原启示录称号系统";

        //插件的名称
        public override string Name => "TitleSystem";

        //插件的版本
        public override Version Version => Assembly.GetExecutingAssembly().GetName().Version;

        //插件的构造器
        public Title(Main game) : base(game)
        {
        }

        //插件加载时执行的代码
        public override void Initialize()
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