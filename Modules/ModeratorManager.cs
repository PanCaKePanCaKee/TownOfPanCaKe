using System;
using System.IO;
using System.Linq;
using System.Text.RegularExpressions;
using HarmonyLib;
using TownOfPancake.Attributes;
using static TownOfPancake.Translator;
namespace TownOfPancake
{
    public static class ModeratorManager
    {
        private static readonly string MOD_LIST_PATH = @"./TOP_DATA/Moderators.txt";

        [PluginModuleInitializer]
        public static void Init()
        {
            Directory.CreateDirectory("TOP_DATA");
            if (!File.Exists(MOD_LIST_PATH)) File.Create(MOD_LIST_PATH).Close();
        }
        public static void AddModeratorPlayer(InnerNet.ClientData player)
        {

            if (!CheckModeratorList(player) && player.FriendCode != "")
            {
                File.AppendAllText(MOD_LIST_PATH, $"{player.FriendCode},{player.PlayerName}\n");
                Logger.SendInGame(string.Format(GetString("Message.AddedPlayerToModeratorList"), player.PlayerName));
            }
        }
        public static void RemoveModeratorPlayer(string playerName)
        {
            if (!File.Exists(MOD_LIST_PATH))
                return;

            var lines = File.ReadAllLines(MOD_LIST_PATH);

            var updatedLines = lines
                .Where(line =>
                {
                    var parts = line.Split(',');
                    return parts.Length < 2 ||
                           !parts[1].Equals(playerName, StringComparison.OrdinalIgnoreCase);
                })
                .ToArray();

            File.WriteAllLines(MOD_LIST_PATH, updatedLines);
        }

        public static bool CheckModeratorList(InnerNet.ClientData player)
        {
            if (player == null || player?.FriendCode == "") return false;
            try
            {
                Directory.CreateDirectory("TOP_DATA");
                if (!File.Exists(MOD_LIST_PATH)) File.Create(MOD_LIST_PATH).Close();
                using StreamReader sr = new(MOD_LIST_PATH);
                string line;
                while ((line = sr.ReadLine()) != null)
                {
                    if (line == "") continue;
                    if (player.FriendCode == line.Split(",")[0]) return true;
                }
            }
            catch (Exception ex)
            {
                Logger.Exception(ex, "CheckModeratorList");
            }
            return false;
        }
    }

}