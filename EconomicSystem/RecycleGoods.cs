using Newtonsoft.Json;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using TShockAPI;

namespace WastelandRevelation
{
    public class RecycleGoods
    {
        
    
        public static readonly string path = Path.Combine(TShock.SavePath, @"WastelandRevelation/EconomicSystem/RecycleGoods.json");

        public List<RecycleGood> 回收商品;




        public static RecycleGoods Read(string path)
        {
            RecycleGoods result;
            bool flag = File.Exists(path);
            if (!flag)
            {
                result = new RecycleGoods()
                {
                    回收商品 = new List<RecycleGood>()
                    {
                        new RecycleGood()
                        {
                            名称 = "铁镐",
                            ID = 1,
                            货币 = 1,
                            Exp = 1,
                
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

        public static RecycleGoods Read(Stream stream)
        {
            using (StreamReader sr = new StreamReader(stream))
            {
                RecycleGoods recycleGoods = JsonConvert.DeserializeObject<RecycleGoods>(sr.ReadToEnd());

                return recycleGoods;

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

                    RecycleGoods recycleGoods = RecycleGoods.Read(path);
                    recycleGoods.Write(path);
                    TShock.Log.ConsoleError("未找到荒原启示录回收商店货物文件，已创建");

                }
                catch (Exception ex)
                {
                    TShock.Log.ConsoleError("荒原启示录回收商店货物文件读取错误" + ex.ToString);

                }

            }
        
    }
}

    public class RecycleGood
    {
        public string 名称;
        public int ID;
        public int 货币;
        public int Exp;
    }
}
