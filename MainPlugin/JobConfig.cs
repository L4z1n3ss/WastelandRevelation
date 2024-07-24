using Newtonsoft.Json;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using TShockAPI;

namespace WastelandRevelation
{
    public class JobConfig
    {
        public List<Job> 职业列表 = new List<Job>() ;

        JobConfig jobConfig;
        public static readonly string path = Path.Combine(TShock.SavePath, @"WastelandRevelation/JobConfig.json");

        

        public static JobConfig Read(string path)
        {
            JobConfig result;
            bool flag = File.Exists(path);
            if (!flag) {
                result = new JobConfig()
                {
                    职业列表 = new List<Job>() {
                        new Job()
                        {
                          职业 = "勇者",
                          等级上限 = 1,
                          子职业 = new List<string>(),
                          进阶材料 = new List<Item>
                          {
                              new Item
                              {

                                          ID = 1,
                                          堆叠 = 1,
                                          前缀 = 0,
                              }
                          },
                          是否可见 = true,
                          等级 = new List<Level>(){
                              new Level()
                              {
                                  等级名称 = "勇者",
                                  进度限制 = new List<string>(),
                                  触发指令 = new List<string>(),
                                  奖励物品 = new List<Item>()
                                  {
                                      new Item
                                      {
                                          ID = 1,
                                          堆叠 = 1,
                                          前缀 = 0,

                                      }
                                  },
                                  奖励BUFF = new List<int>(),
                                  前缀 = "[勇者]",
                                
                                  后缀 = "",
                                 
                                  称号 = "",
                                  升级经验 = 0,
                                  升级价格 = 0,

    }
                          
                          
                          }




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

        public static JobConfig Read(Stream stream)
        {
            using (StreamReader sr = new StreamReader(stream))
            {
                JobConfig jobConfig = JsonConvert.DeserializeObject<JobConfig>(sr.ReadToEnd());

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
                    
                    TShock.Log.ConsoleError("未找到职业配置文件，已创建");
                    JobConfig jobConfig = JobConfig.Read(path);
                    jobConfig.Write(path);

                }
                catch (Exception ex)
                {
                    TShock.Log.ConsoleError("职业配置文件读取错误" + ex.ToString);

                }

            }
        }
    }

    public class Job
    {
        public string 职业 = "";
        public int 等级上限 = 1;
        public List<string> 子职业 = new List<string>();
        public bool 是否可见 = true;
        public List<Item> 进阶材料 = new List<Item>();
        public List<Level> 等级 = new List<Level>();

    }

    public class Level
    {
        public string 等级名称 = "";
        public List<string> 进度限制 = new List<string>();
        public List<string> 触发指令 = new List<string>();
        public List<Item> 奖励物品 = new List<Item>();
        public List<int> 奖励BUFF = new List<int>();
        
        public string 前缀 = "";
        public string 后缀 = "";
       
        public string 称号 = "";
        public long 升级经验 = 0;
        public long 升级价格 = 0;
    }
    public class Item
    {
        public int ID;
        public int 堆叠;
        public int 前缀;

    }
    
}
