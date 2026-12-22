using InnerNet;

namespace TownOfPancake
{
    public static class PlayerRankTags
    {
        private const string RankColor = "#FA9A5A";

        public static string GetRankTag(PlayerControl player)
        {
            if (player == null || player.Data == null)
                return string.Empty;

            ClientData client = null;

            foreach (ClientData c in AmongUsClient.Instance.allClients)
            {
                if (c.Character == player)
                {
                    client = c;
                    break;
                }
            }

            if (client == null || string.IsNullOrEmpty(client.FriendCode))
                return string.Empty;

            string symbol;

            if (AdminManager.CheckAdminList(client))
                symbol = "⁂";
            else if (ModeratorManager.CheckModeratorList(client))
                symbol = "⁑";
            else if (VipManager.CheckVipList(client))
                symbol = "✽";
            else
                return string.Empty;

            return $"<color={RankColor}>{symbol}</color> ";
        }
    }
}