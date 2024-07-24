using Google.Protobuf.WellKnownTypes;
using MySql.Data.MySqlClient;
using System;
using System.Collections.Generic;
using System.Data;
using System.Drawing;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using TShockAPI;
using TShockAPI.DB;

namespace WastelandRevelation
{
    public class TaskDB
    {
        private IDbConnection dbconnection;

        public readonly static string dbPath = Path.Combine(TShock.SavePath, @"WastelandRevelation/TaskSystem/TaskData.sqlite");

        public TaskDB(IDbConnection dbconnection)
        {
            this.dbconnection = dbconnection;

            SqlTable table = new SqlTable("TaskPlayer", new SqlColumn[]
            {
                new SqlColumn("Name",MySqlDbType.String),
                new SqlColumn("MainCmpltNum",MySqlDbType.Int32),
                new SqlColumn("MainIndex",MySqlDbType.Int32),
                new SqlColumn("MainTargetCmpltNum",MySqlDbType.Int32),

            });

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
        public PlayerTaskInfo QueryPlayer(string name)
        {
            using (QueryResult result = dbconnection.QueryReader("SELECT * FROM TaskPlayer WHERE Name = @0", name))
            {
                PlayerTaskInfo info = null;
                if (result.Read())
                {
                    info = new PlayerTaskInfo()
                    {
                        Name = result.Get<string>("Name"),
                        MainCmpltNum = result.Get<int>("MainCmpltNum"),
                        MainIndex = result.Get<int>("MainIndex"),
                        MainTargetCmpltNum = result.Get<int>("MainTargetCmpltNum"),
                    };

                    return info;

                }

                return info;
            }
        }

        public void AddPlayer(string name)
        {
            dbconnection.Query("INSERT INTO TaskPlayer (Name,MainCmpltNum,MainIndex,MainTargetCmpltNum) VALUES (@0,@1,@2,@3)", name, 0,0,0);
        }
/*
        public void UpdateMainNum(string name, int num)
        {
            dbconnection.Query("UPDATE TaskPlayer SET MainCmpltNum = @0 WHERE Name = @1", num, name);
        }

        public void UpdateMainID(string name , int ID)
        {
            dbconnection.Query("UPDATE TaskPlayer SET MainID = @0 WHERE Name = @1", ID, name);
        }

        public void UpdateMainTargetNum(string name , int num)
        {
            dbconnection.Query("UPDATE TaskPlayer SET MainTargetCmpltNum = @0 WHERE Name = @1", num, name);
        }*/

        public void UpdatePlayer(string name , string type ,int value)
        {
            if(QueryPlayer(name) != null)
            {
                switch (type)
                {
                    case "MainCmpltNum":
                        {
                            dbconnection.Query("UPDATE TaskPlayer SET MainCmpltNum = @0 WHERE Name = @1", value, name);
                        }
                        break;
                    case "MainIndex":
                        {
                            dbconnection.Query("UPDATE TaskPlayer SET MainIndex = @0 WHERE Name = @1", value, name);
                        }
                        break;
                  
                    case "MainTargetCmpltNum":
                        {
                            dbconnection.Query("UPDATE TaskPlayer SET MainTargetCmpltNum = @0 WHERE Name = @1", value, name);
                        }
                        break;
                }
            }

        }

        public class PlayerTaskInfo
        {
            public string Name;
            public int MainCmpltNum;
            public int MainIndex;
            public int MainTargetCmpltNum;
        }


    }
}
