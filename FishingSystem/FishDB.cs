using System;
using System.Collections.Generic;
using System.Data;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using TShockAPI;

namespace WastelandRevelation.FishingSystem
{
    public class CatchesDB
    {

        private IDbConnection dbconnection;

        public readonly static string dbPath = Path.Combine(TShock.SavePath, @"WastelandRevelation/FishingSystem/Catches.sqlite");


    }
}
 