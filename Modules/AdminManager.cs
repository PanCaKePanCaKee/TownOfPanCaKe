using System;
using System.IO;
using System.Linq;
using System.Text.RegularExpressions;
using HarmonyLib;
using TownOfPancake.Attributes;
using static TownOfPancake.Translator;
namespace TownOfPancake
{
    public static class AdminManager
    {
        private static readonly string ADMIN_LIST_PATH = @"./TOP_DATA/Admins.txt";

        [PluginModuleInitializer]
        public static void Init()
        {
            Directory.CreateDirectory("TOP_DATA");
            if (!File.Exists(ADMIN_LIST_PATH)) File.Create(ADMIN_LIST_PATH).Close();
        }
        public static void AddAdminPlayer(InnerNet.ClientData player, byte responseTarget)
        {

            if (!CheckAdminList(player) && player.FriendCode != "")
            {
                File.AppendAllText(ADMIN_LIST_PATH, $"{player.FriendCode},{player.PlayerName}\n");
                Utils.SendMessage(string.Format(GetString("Command.admin_added"), player.PlayerName), responseTarget, "<#fa9a5a> Admin Manager", false);
            }
        }
        public static void RemoveAdminPlayer(string playerName, byte responseTarget)
        {
            if (!File.Exists(ADMIN_LIST_PATH))
                return;

            var lines = File.ReadAllLines(ADMIN_LIST_PATH);

            var updatedLines = lines
                .Where(line =>
                {
                    var parts = line.Split(',');
                    return parts.Length < 2 ||
                           !parts[1].Equals(playerName, StringComparison.OrdinalIgnoreCase);
                })
                .ToArray();

            File.WriteAllLines(ADMIN_LIST_PATH, updatedLines);
            Utils.SendMessage(string.Format(GetString("Command.admin_removed"), playerName), responseTarget, "<#fa9a5a> Admin Manager", false);

        }

        public static bool CheckAdminList(InnerNet.ClientData player)
        {
            if (player == null || player?.FriendCode == "") return false;
            try
            {
                Directory.CreateDirectory("TOP_DATA");
                if (!File.Exists(ADMIN_LIST_PATH)) File.Create(ADMIN_LIST_PATH).Close();
                using StreamReader sr = new(ADMIN_LIST_PATH);
                string line;
                while ((line = sr.ReadLine()) != null)
                {
                    if (line == "") continue;
                    if (player.FriendCode == line.Split(",")[0]) return true;
                }
            }
            catch (Exception ex)
            {
                Logger.Exception(ex, "CheckAdminList");
            }
            return false;
        }
    }

}