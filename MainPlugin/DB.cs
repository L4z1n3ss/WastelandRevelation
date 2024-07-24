using MySql.Data.MySqlClient;
using Microsoft.Xna.Framework;
using System;
using System.Collections.Generic;
using System.Data;
using System.Data.Common;
using System.Linq;
using System.Security.Cryptography.X509Certificates;
using System.Text;
using System.Threading.Tasks;
using Terraria;
using TShockAPI;
using TShockAPI.DB;
using Terraria.Localization;

namespace WastelandRevelation
{
    public class DB
    {
        private IDbConnection dbconnection;

        public readonly static string dbPath = Path.Combine(TShock.SavePath, @"WastelandRevelation/Data.sqlite");

        public class PlayerInfo
        {
            public string Name;
            public int Level;
            public long Exp;
            public long Currency;
            public string Job;
            public string LevelName;
            public int ShowJob;
        }
        public DB(IDbConnection connection)
        {
            dbconnection = connection;
            SqlTable table = new SqlTable("Player",new SqlColumn[]
            {
                new SqlColumn("Name",MySqlDbType.String),
                new SqlColumn("Level",MySqlDbType.Int32),
                new SqlColumn("Exp",MySqlDbType.Int64),
                new SqlColumn("Currency",MySqlDbType.Int64),
                new SqlColumn("Job",MySqlDbType.String),
                new SqlColumn("LevelName",MySqlDbType.String),
                new SqlColumn("ShowJob",MySqlDbType.Int64)

            });

            //创建数据库 MySql或Sqlite
            
            IQueryBuilder provider;
            if (dbconnection.GetSqlType() != SqlType.Sqlite)
            {
                IQueryBuilder queryBuilder = new MysqlQueryCreator();
                provider = queryBuilder;
            }
            else
            {
                IQueryBuilder queryBuilder = new SqliteQueryCreator();
                provider = queryBuilder;
            }
            SqlTableCreator sqlTableCreator = new SqlTableCreator(dbconnection, provider);
            sqlTableCreator.EnsureTableStructure(table);

            


        }
        public enum QueryTypes
        {
            Exp = 0,
            Currency = 1
        }
        
        public long Query(string name , QueryTypes type)
        {
            long currency = 0;
            long exp = 0;
            using (QueryResult result = dbconnection.QueryReader("SELECT * FROM Player WHERE Name = @0", name))
            {
                if (result.Read())
                {
                    switch (type)
                    {
                        case QueryTypes.Exp:
                            exp = result.Get<long>("Exp");
                            return exp;
                        case QueryTypes.Currency:
                            currency = result.Get<long>("Exp");
                            return currency;

                    }
                    
                    
                }
                return 0;
                
            }

        }

        public PlayerInfo QueryPlayer(string name)
        {
            using (QueryResult result = dbconnection.QueryReader("SELECT * FROM Player WHERE Name = @0", name))
            {
                PlayerInfo info = null;
                if (result.Read())
                {
                    info = new PlayerInfo();

                    info.Name = result.Get<string>("Name");
                    info.Level = result.Get<int>("Level");
                    info.Exp = result.Get<long>("Exp");
                    info.Currency = result.Get<long>("Currency");
                    info.Job = result.Get<string>("Job");
                    info.LevelName = result.Get<string>("LevelName");
                    info.ShowJob = result.Get<int>("ShowJob");
                    return info;
                }
                return info;
            }
            

        }

       
        public void UpdatePlayer<T>(string name,string type,T value)
        {
            switch(type)
            {
                case "exp":
                case "Exp":
                    {
                        dbconnection.Query("UPDATE Player SET Exp = @0 WHERE Name = @1", value, name);

                    }
                    break;
                case "Currency":
                case "Cur":
                case "cur":
                    {
                        dbconnection.Query("UPDATE Player SET Currency = @0 WHERE Name = @1", value, name);
                    }
                    break;
                case "Level":
                case "lv":
                    {
                        dbconnection.Query("UPDATE Player SET Level = @0 WHERE Name = @1", value, name);
                    }
                    break;
                case "Job":
                case "job":
                    {
                        dbconnection.Query("UPDATE Player SET Job = @0 WHERE Name = @1", value, name);
                    }
                    break;
                case "LevelName":
                case "Levelname":
                    {
                        dbconnection.Query("UPDATE Player SET LevelName = @0 WHERE Name = @1", value, name);
                    }
                    break;
                case "ShowJob":
                case "Showjob":
                    {
                        dbconnection.Query("UPDATE Player SET ShowJob = @0 WHERE Name = @1", value, name);
                    }
                    break;


            }

        }

        public void AddPlayer(string name)
        {
            dbconnection.Query("INSERT INTO Player (Name,Level,Exp,Currency,Job,LevelName,ShowJob) VALUES (@0,@1,@2,@3,@4,@5,@6)", name, 1,0, 0, CorePlugin.config.DefaultJob , CorePlugin.config.DefaultLevelName, 1);
        }

        public void GainCur(string name, long value, bool showAbove)
        {
            dbconnection.Query("UPDATE Player SET Currency = Currency + @0 WHERE Name = @1", value, name);
            var plr = TSPlayer.FindByNameOrID(name);
            if (CorePlugin.config.ShowCurAbove && showAbove && plr.Count != 0 && plr.Count < 2 ) {
                Utils.SendCombatMsg(string.Format(CorePlugin.config.CurGainFormat, value), Microsoft.Xna.Framework.Color.Yellow, plr[0].TPlayer.position);
                CorePlugin.SetStatus(plr[0]);
            }
            
            TShock.Log.Info($"{name} 获得{value}{CorePlugin.config.Currency}");
        }
        public void LoseCur(string name, long value, bool showAbove)
        {
            dbconnection.Query("UPDATE Player SET Currency = Currency - @0 WHERE Name = @1", value, name);
            var plr = TSPlayer.FindByNameOrID(name);
            if (CorePlugin.config.ShowCurAbove && showAbove && plr.Count != 0 && plr.Count < 2)
            {
                Utils.SendCombatMsg(string.Format(CorePlugin.config.CurLossFormat, value), Microsoft.Xna.Framework.Color.Yellow, plr[0].TPlayer.position);
                CorePlugin.SetStatus(plr[0]);
            }
           
            TShock.Log.Info($"{name} 失去{value}{CorePlugin.config.Currency}");
        }
        public void GainExp(string name, long value, bool showAbove)
        {
            dbconnection.Query("UPDATE Player SET Exp = Exp + @0 WHERE Name = @1", value, name);
            var plr = TSPlayer.FindByNameOrID(name);
            if (CorePlugin.config.ShowExpAbove && showAbove && plr.Count != 0 && plr.Count < 2)
            {
               // Utils.SendCombatMsg(string.Format(Plugin.config.ExpGainFormat, value), Microsoft.Xna.Framework.Color.Yellow, plr[0].TPlayer.position);
                Terraria.NetMessage.SendData(119, -1, -1, NetworkText.FromLiteral(string.Format(CorePlugin.config.ExpGainFormat, value)), (int)Microsoft.Xna.Framework.Color.Yellow.PackedValue, plr[0].TPlayer.position.X, plr[0].TPlayer.position.Y - 30f, 0f, 0, 0, 0);
                CorePlugin.SetStatus(plr[0]);
            }
            CorePlugin.SetStatus(plr[0]);
            TShock.Log.Info($"{name} 获得{value}点经验");
        }
        public void LoseExp(string name, long value, bool showAbove)
        {
            dbconnection.Query("UPDATE Player SET Exp = Exp - @0 WHERE Name = @1", value, name);
            var plr = TSPlayer.FindByNameOrID(name);
            if (CorePlugin.config.ShowExpAbove && showAbove && plr.Count != 0 && plr.Count < 2)
            {
                //  Utils.SendCombatMsg(string.Format(Plugin.config.ExpLossFormat, value), Microsoft.Xna.Framework.Color.Yellow, plr[0].TPlayer.position);

                Terraria.NetMessage.SendData(119, -1, -1, NetworkText.FromLiteral(string.Format(CorePlugin.config.ExpLossFormat, value)), (int)Microsoft.Xna.Framework.Color.Yellow.PackedValue, plr[0].TPlayer.position.X, plr[0].TPlayer.position.Y - 30f, 0f, 0, 0, 0);
                CorePlugin.SetStatus(plr[0]);
            }
            
            TShock.Log.Info($"{name} 失去{value}点经验");
        }

    }
}
