using Newtonsoft.Json;
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using TShockAPI;

namespace WastelandRevelation
{
    public class Goods
    {
        public static readonly string path = Path.Combine(TShock.SavePath, @"WastelandRevelation/EconomicSystem/Goods.json");

        public List<ItemGood> 物品商品;
        public List<EnchantBook> 附魔书;
        public List<BuffGood> 永久BUFF;





        public static Goods Read(string path)
        {
            Goods result;
            bool flag = File.Exists(path);
            if (!flag)
            {
                result = new Goods() {
                    物品商品 = new List<ItemGood> {
                        new ItemGood()
                        {
                            名称 = "铁镐",
                            ID = 1,
                            堆叠 = 1,
                            前缀 = 0,
                            进度限制 = new List<string>(),
                            /*职业限制 = "",*/
                             触发指令 = new List<string>
                            {
                                "/bc 11"
                            },
                            货币 = 1,
                           
                        },


                    },

                      附魔书 = new List<EnchantBook>()
                      {
                          new EnchantBook()
                          {
                              名称 = "Test",
                              进度限制 = new List<string>(),
                          /*  职业限制 = "",*/
                              货币 = 1,
                              Exp = 1,
                          }

                      },
                   
                    永久BUFF = new List<BuffGood>()
                      {
                          new BuffGood()
                          {
                              名称 = "酒足饭饱",
                              ID = 207,
                              进度限制 = new List<string>(),
                           /* 职业限制 = "",*/
                              货币 = 1,
                              Exp = 0,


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

        public static Goods Read(Stream stream)
        {
            using (StreamReader sr = new StreamReader(stream))
            {
                Goods goods = JsonConvert.DeserializeObject<Goods>(sr.ReadToEnd());

                return goods;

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

                    Goods goods = Goods.Read(path);
                    goods.Write(path);
                    TShock.Log.ConsoleError("未找到荒原启示录商店货物文件，已创建");

                }
                catch (Exception ex)
                {
                    TShock.Log.ConsoleError("荒原启示录商店货物文件读取错误" + ex.ToString);

                }

            }
        }
    }
    public class  ItemGood
    {
        public string 名称;
        public int ID;
        public int 堆叠;
        public int 前缀;
        public List<string> 进度限制;
      /*  public string 职业限制;*/
        public List<string> 触发指令;
        public int 货币;
       
    }

    public class EnchantBook
    {
        public string 名称;
        public List<string> 进度限制;
      /*  public string 职业限制;*/
        public int 货币;
        public int Exp;

    }
   

    public class BuffGood
    {
        public string 名称;
        public int ID;
        public List<string> 进度限制;
       /* public string 职业限制;*/
        public int 货币;
        public int Exp;
    }
}
