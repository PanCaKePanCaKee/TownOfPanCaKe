using System;
using System.IO;
using System.Linq;
using System.Text.RegularExpressions;
using HarmonyLib;
using TownOfPancake.Attributes;
using static TownOfPancake.Translator;
namespace TownOfPancake
{
    public static class VipManager
    {
        private static readonly string VIP_LIST_PATH = @"./TOP_DATA/Vips.txt";

        [PluginModuleInitializer]
        public static void Init()
        {
            Directory.CreateDirectory("TOP_DATA");
            if (!File.Exists(VIP_LIST_PATH)) File.Create(VIP_LIST_PATH).Close();
        }
        public static void AddVipPlayer(InnerNet.ClientData player, byte responseTarget)
        {

            if (!CheckVipList(player) && player.FriendCode != "")
            {
                File.AppendAllText(VIP_LIST_PATH, $"{player.FriendCode},{player.PlayerName}\n");
                Utils.SendMessage(string.Format(GetString("Command.vip_added"), player.PlayerName), responseTarget, "<#fa9a5a> Vip Manager", false);
            }
        }
        public static void RemoveVipPlayer(string playerName, byte responseTarget)
        {
            if (!File.Exists(VIP_LIST_PATH))
                return;

            var lines = File.ReadAllLines(VIP_LIST_PATH);

            var updatedLines = lines
                .Where(line =>
                {
                    var parts = line.Split(',');
                    return parts.Length < 2 ||
                           !parts[1].Equals(playerName, StringComparison.OrdinalIgnoreCase);
                })
                .ToArray();

            File.WriteAllLines(VIP_LIST_PATH, updatedLines);
            Utils.SendMessage(string.Format(GetString("Command.vip_removed"), playerName), responseTarget, "<#fa9a5a> Vip Manager", false);

        }

        public static bool CheckVipList(InnerNet.ClientData player)
        {
            if (player == null || player?.FriendCode == "") return false;
            try
            {
                Directory.CreateDirectory("TOP_DATA");
                if (!File.Exists(VIP_LIST_PATH)) File.Create(VIP_LIST_PATH).Close();
                using StreamReader sr = new(VIP_LIST_PATH);
                string line;
                while ((line = sr.ReadLine()) != null)
                {
                    if (line == "") continue;
                    if (player.FriendCode == line.Split(",")[0]) return true;
                }
            }
            catch (Exception ex)
            {
                Logger.Exception(ex, "CheckVipList");
            }
            return false;
        }
    }

}