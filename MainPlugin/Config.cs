using Newtonsoft.Json;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using TShockAPI;

namespace WastelandRevelation
{
    
    public class Config
    {
        public static readonly string path = Path.Combine(TShock.SavePath, @"WastelandRevelation/Config.json");

        public static Config Read(string path)
        {
            Config result;
            bool flag = File.Exists(path);
            if (!flag)
            {
                result = new Config()
                {
                    Currency = "荒元",
                    DeathPenalty = false,
                    ChatFormat = "[{0}] <{1}> [{2}] :{3}",
                   
                   ExpGainMaxRate = 1.1,
                   ExpGainMinRate = 0.9,
                  
                  CurGainMaxRate = 0.003,
                  CurGainMinRate = 0.0021,
                    ExpLossMaxRate = 1.3,
                    ExpLossMinRate = 0.8,
                    CurLossMaxRate = 0.0019,
                  CurLossMinRate = 0.0009,
                 ShowExpAbove = true,
                  ExpGainFormat = "+ {0} Exp",
                  ExpLossFormat = "- {0} Exp",
                    ShowCurAbove = true,
                   CurGainFormat = "+ {0} Coin" ,
                   CurLossFormat = "- {0} Coin" ,
                   LvlUpBroadCast = true,
                   ShowSideBar = true,
                   NoCurForKilling = new List<int>()
                   {
                       488
                   },
                   NoCurForStatue = true,
                   AllowResetJob = false,
                   DefaultJob = "勇者",
                   DefaultLevelName = "勇者Lv1",
                  CurLimit = false,
                  NormalModeCurLimit = 1000000,
                   HardModeCurLimit = 10000000000,
                   NoCurJobBeforeHardMode = new List<string>()
                   {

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

        public static Config Read(Stream stream)
        {
            using (StreamReader sr = new StreamReader(stream))
            {
                Config config = JsonConvert.DeserializeObject<Config>(sr.ReadToEnd());

                return config;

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
                    
                    Config config = Config.Read(path);
                    config.Write(path);
                    TShock.Log.ConsoleError("未找到荒原启示录配置文件，已创建");

                }
                catch (Exception ex)
                {
                    TShock.Log.ConsoleError("荒原启示录配置文件读取错误" + ex.ToString);

                }

            }
        }









        public string Currency = "荒元";
        public bool DeathPenalty = false;
        public string ChatFormat;
        public double ExpGainMaxRate = 1.0;
        public double ExpGainMinRate = 1.0;
        public double CurGainMaxRate = 1.0;
        public double CurGainMinRate = 1.0;
        public double ExpLossMaxRate = 1.0;
        public double ExpLossMinRate = 1.0;
        public double CurLossMaxRate = 1.0;
        public double CurLossMinRate = 1.0;
        public bool ShowExpAbove = true;
        public string ExpGainFormat = "+ {0} Exp";
        public string ExpLossFormat = "- {0} Exp";
        public bool ShowCurAbove = true;
        public string CurGainFormat = "+ {0} Coin";
        public string CurLossFormat = "- {0} Coin";
        public bool LvlUpBroadCast = true;
        public bool ShowSideBar = true;
        public List<int> NoCurForKilling = new List<int>(488);
        public bool NoCurForStatue = true;
        public bool AllowResetJob = false;
        public string DefaultJob = "勇者";
        public string DefaultLevelName = "勇者";
        public bool CurLimit = false;
        public long NormalModeCurLimit = 1000000;
        public long HardModeCurLimit = 10000000000;
        public List<string> NoCurJobBeforeHardMode = new List<string>();







      


    }
}
