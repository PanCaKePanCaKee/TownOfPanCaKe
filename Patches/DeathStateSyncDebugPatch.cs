using System.Collections.Generic;
using HarmonyLib;

namespace TownOfPancake
{
    [HarmonyPatch(typeof(PlayerControl), nameof(PlayerControl.FixedUpdate))]
    class DeathStateSyncDebugPatch
    {
        private static readonly Dictionary<byte, (bool Dead, bool Disconnected)> LastStates = new();

        public static void Postfix(PlayerControl __instance)
        {
            if (__instance != PlayerControl.LocalPlayer) return;

            foreach (var player in Main.AllPlayerControls)
            {
                if (player == null || player.Data == null) continue;

                bool dead = player.Data.IsDead;
                bool disconnected = player.Data.Disconnected;

                if (!LastStates.TryGetValue(player.PlayerId, out var previous) ||
                    previous.Dead != dead ||
                    previous.Disconnected != disconnected)
                {
                    LastStates[player.PlayerId] = (dead, disconnected);

                    Logger.Info(
                        $"local={PlayerControl.LocalPlayer.PlayerId} host={AmongUsClient.Instance.AmHost} target={player.PlayerId} IsDead={dead} Disconnected={disconnected}",
                        "DeathStateSync"
                    );
                }
            }
        }
    }
}