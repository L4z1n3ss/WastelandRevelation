using Newtonsoft.Json;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using TShockAPI;

namespace WastelandRevelation
{
    public class MainTasks
    {
        public static readonly string path = Path.Combine(TShock.SavePath, @"WastelandRevelation/TaskSystem/MainTask.json");

        public bool 允许放弃任务;
        public List<MainTask> 主线;


        public static MainTasks Read(string path)
        {
            MainTasks result;
            bool flag = File.Exists(path);
            if (!flag)
            {
                result = new MainTasks()
                {
                    允许放弃任务 = false,
                    主线 = new List<MainTask>()
                    {
                        new MainTask()
                        {
                            ID = 9,
                            名称 = "测试",
                            类型 = 0,
                            描述 = "获得一个木材",
                            数量 = 1,
                            奖励物品 = new List<Item>
                            {
                                new Item()
                                {
                                    ID = 1,
                                    堆叠 = 1,
                                    前缀 = 0
                                }
                            },
                            奖励BUFF = new List<int>
                            {
                                1,
                                2,
                            },
                            进度限制 = "史莱姆王"
                            

                        }
                    }
                };
            }
            else
            {
                using (FileStream fs = new FileStream(path, FileMode.Open, FileAccess.Read))
                {
                    result = Read(fs);
                }

            }

            return result;
        }

        public static MainTasks Read(Stream stream)
        {
            using (StreamReader sr = new StreamReader(stream))
            {
                MainTasks jobConfig = JsonConvert.DeserializeObject<MainTasks>(sr.ReadToEnd());

                return jobConfig;

            }


        }

        public void Write(string configPath)
        {
            using (FileStream fileStream = new FileStream(configPath, FileMode.Create, FileAccess.Write, FileShare.Write))
            {
                Write(fileStream);
            }

        }

        public void Write(Stream stream)
        {
            string value = JsonConvert.SerializeObject(this, Formatting.Indented);
            using (StreamWriter streamWriter = new StreamWriter(stream))
            {
                streamWriter.Write(value);
            }


        }
        public static void LoadConfig()
        {

            bool flag = File.Exists(path);
            if (!flag)
            {
                try
                {

                    TShock.Log.ConsoleError("未找到任务文件，已创建");
                    MainTasks jobConfig = MainTasks.Read(path);
                    jobConfig.Write(path);

                }
                catch (Exception ex)
                {
                    TShock.Log.ConsoleError("职业配置文件读取错误" + ex.ToString);

                }

            }
        }


    }

    public class MainTask
    {
        public int ID;
        public string 名称;
        public int 类型; //0指定物品 1击杀NPC 2指定物品拥有扣除 3消耗物品  
        public int 数量;

        public string 进度限制;
        public List<Item> 奖励物品;
        public List<int> 奖励BUFF;
        public List<string> 触发指令;
        
        public string 描述;

    }

    
}
