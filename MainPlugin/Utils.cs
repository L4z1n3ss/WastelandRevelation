using Microsoft.Xna.Framework;
using System;
using System.Collections.Generic;
using System.Drawing;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using Terraria.Localization;
using TShockAPI;
using TerrariaApi;
using Terraria;

namespace WastelandRevelation
{
    public class Utils
    {
        public static void SendCombatMsg(string msg , Microsoft.Xna.Framework.Color color , Vector2 position)
        {
            Terraria.NetMessage.SendData(119, -1, -1, NetworkText.FromLiteral(msg), (int)color.PackedValue, position.X, position.Y, 0f, 0, 0, 0);

        }

        public static void HandleCmd(string text, CommandArgs args)
        {
            Commands.HandleCommand(args.Player, text.Replace("name", args.Player.Name));
        }
        public static void SetPlayerItem(int plrIndex, int itemID, int itemSlot, int itemStack)
        {
            TSPlayer plr = new TSPlayer(plrIndex);
            Terraria.Item itemByID = TShock.Utils.GetItemById(itemID);

            itemByID.stack = itemStack;

            plr.TPlayer.inventory[itemSlot] = itemByID;
            NetMessage.SendData(5, -1, -1, NetworkText.FromLiteral(plr.TPlayer.inventory[itemSlot].Name), plr.Index, (float)itemSlot, (float)plr.TPlayer.inventory[itemSlot].prefix, 0f, 0, 0, 0);
            NetMessage.SendData(5, plr.Index, -1, NetworkText.FromLiteral(plr.TPlayer.inventory[itemSlot].Name), plr.Index, (float)itemSlot, (float)plr.TPlayer.inventory[itemSlot].prefix, 0f, 0, 0, 0);

        }

    }
}
