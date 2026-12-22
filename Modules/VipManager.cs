using System;
using System.IO;
using System.Linq;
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

            if (!File.Exists(VIP_LIST_PATH))
                File.Create(VIP_LIST_PATH).Close();
        }

        public static void AddVipPlayer(InnerNet.ClientData player, byte responseTarget)
        {
            if (player == null || string.IsNullOrEmpty(player.FriendCode))
                return;

            if (!CheckVipList(player))
            {
                File.AppendAllText(
                    VIP_LIST_PATH,
                    $"{player.FriendCode},{player.PlayerName}{Environment.NewLine}"
                );

                Utils.SendMessage(
                    string.Format(GetString("Command.vip_added"), player.PlayerName),
                    responseTarget,
                    "<#fa9a5a> Vip Manager",
                    false
                );
            }
        }

        public static void RemoveVipPlayer(InnerNet.ClientData player, byte responseTarget)
        {
            if (player == null || string.IsNullOrEmpty(player.FriendCode))
                return;

            if (!File.Exists(VIP_LIST_PATH))
                return;

            var updatedLines = File.ReadAllLines(VIP_LIST_PATH)
                .Where(line =>
                {
                    if (string.IsNullOrWhiteSpace(line))
                        return false;

                    string[] parts = line.Split(',');

                    return parts.Length < 1 ||
                           !parts[0].Equals(player.FriendCode, StringComparison.OrdinalIgnoreCase);
                })
                .ToArray();

            File.WriteAllLines(VIP_LIST_PATH, updatedLines);

            Utils.SendMessage(
                string.Format(GetString("Command.vip_removed"), player.PlayerName),
                responseTarget,
                "<#fa9a5a> Vip Manager",
                false
            );
        }

        public static bool CheckVipList(InnerNet.ClientData player)
        {
            if (player == null || string.IsNullOrEmpty(player.FriendCode))
                return false;

            try
            {
                if (!File.Exists(VIP_LIST_PATH))
                    return false;

                foreach (string line in File.ReadAllLines(VIP_LIST_PATH))
                {
                    if (string.IsNullOrWhiteSpace(line))
                        continue;

                    string[] parts = line.Split(',');

                    if (parts.Length > 0 &&
                        player.FriendCode.Equals(parts[0], StringComparison.OrdinalIgnoreCase))
                        return true;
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