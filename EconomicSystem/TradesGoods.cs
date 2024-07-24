using Newtonsoft.Json;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using TShockAPI;

namespace WastelandRevelation { 
    public class TradeGoods
    {
        
    
        
    
        public static readonly string path = Path.Combine(TShock.SavePath, @"WastelandRevelation/EconomicSystem/TradeGoods.json");

        public List<TradeGood> 交易物品;




        public static TradeGoods Read(string path)
        {
            TradeGoods result;
            bool flag = File.Exists(path);
            if (!flag)
            {
                result = new TradeGoods()
                {
                    交易物品 = new List<TradeGood>() {

                        new TradeGood()
                        {
                            发布者 = "懒懒",
                            名称 = "铁镐",
                            ID = 1,
                            堆叠 = 1,
                            前缀 = 0,
                            货币 = 100,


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

        public static TradeGoods Read(Stream stream)
        {
            using (StreamReader sr = new StreamReader(stream))
            {
                TradeGoods tradeGoods = JsonConvert.DeserializeObject<TradeGoods>(sr.ReadToEnd());

                return tradeGoods;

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

                    TradeGoods tradeGoods = TradeGoods.Read(path);
                    tradeGoods.Write(path);
                    TShock.Log.ConsoleError("未找到荒原启示录交易市场货物文件，已创建");

                }
                catch (Exception ex)
                {
                    TShock.Log.ConsoleError("荒原启示录交易市场货物文件读取错误" + ex.ToString);

                }

            }

        }
    }
    public class TradeGood
    {
        public string 发布者;
        public string 名称;
        public int ID;
        public int 堆叠;
        public int 前缀;
        public int 货币;

    }
}
    

