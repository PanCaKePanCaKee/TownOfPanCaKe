using AmongUs.Data;
using HarmonyLib;

using TownOfPancake.Roles.Core;
using TownOfPancake.Roles.Neutral;

namespace TownOfPancake
{
    class ExileControllerWrapUpPatch
    {
        public static NetworkedPlayerInfo AntiBlackout_LastExiled;

        [HarmonyPatch(typeof(ExileController), nameof(ExileController.WrapUp))]
        class BaseExileControllerPatch
        {
            public static void Postfix(ExileController __instance)
            {
                try
                {
                    WrapUpPostfix(__instance.initData.networkedPlayer);
                }
                finally
                {
                    WrapUpFinalizer();
                }
            }
        }

        [HarmonyPatch(typeof(AirshipExileController), nameof(AirshipExileController.Animate))]
        class AirshipStatusPatch
        {
            public static void Postfix(
                AirshipExileController __instance,
                ref Il2CppSystem.Collections.IEnumerator __result)
            {
                var patcher = new CoroutinPatcher(__result);

                patcher.AddPrefix(
                    typeof(AirshipExileController._WrapUpAndSpawn_d__11),
                    () => AirshipExileControllerPatch.Postfix(__instance)
                );

                __result = patcher.EnumerateWithPatch();
            }
        }

        class AirshipExileControllerPatch
        {
            public static void Postfix(AirshipExileController __instance)
            {
                try
                {
                    WrapUpPostfix(__instance.initData.networkedPlayer);
                }
                finally
                {
                    WrapUpFinalizer();
                }
            }
        }

        static void WrapUpPostfix(NetworkedPlayerInfo exiled)
        {
            if (AntiBlackout.OverrideExiledPlayer)
            {
                exiled = AntiBlackout_LastExiled;
            }

            var mapId = Main.NormalOptions.MapId;

            if ((MapNames)mapId != MapNames.Airship)
            {
                foreach (var state in PlayerState.AllPlayerStates.Values)
                {
                    state.HasSpawned = true;
                }
            }

            bool DecidedWinner = false;

            if (!AmongUsClient.Instance.AmHost) return;

            if (AntiBlackout.OverrideExiledPlayer)
                 AntiBlackout.RestoreIsDead(doSend: false);

            if (exiled != null)
            {
                var role = exiled.GetCustomRole();
                var info = role.GetRoleInfo();

                if (!AntiBlackout.OverrideExiledPlayer && info?.IsDesyncImpostor == true)
                    exiled.Object?.ResetPlayerCam(1f);

                exiled.IsDead = true;

                PlayerState.GetByPlayerId(exiled.PlayerId).DeathReason =
                    CustomDeathReason.Vote;

                foreach (var roleClass in CustomRoleManager.AllActiveRoles.Values)
                {
                    roleClass.OnExileWrapUp(exiled, ref DecidedWinner);
                }

                if (CustomWinnerHolder.WinnerTeam != CustomWinner.Terrorist)
                {
                    PlayerState.GetByPlayerId(exiled.PlayerId).SetDead();
                }
            }

            foreach (var pc in Main.AllPlayerControls)
            {
                pc.ResetKillCooldown();
            }

            if (RandomSpawn.IsRandomSpawn())
            {
                RandomSpawn.SpawnMap map;

                switch (mapId)
                {
                    case 0:
                        map = new RandomSpawn.SkeldSpawnMap();
                        Main.AllPlayerControls.Do(map.RandomTeleport);
                        break;

                    case 1:
                        map = new RandomSpawn.MiraHQSpawnMap();
                        Main.AllPlayerControls.Do(map.RandomTeleport);
                        break;

                    case 2:
                        map = new RandomSpawn.PolusSpawnMap();
                        Main.AllPlayerControls.Do(map.RandomTeleport);
                        break;

                    case 5:
                        map = new RandomSpawn.FungleSpawnMap();
                        Main.AllPlayerControls.Do(map.RandomTeleport);
                        break;
                }
            }

            FallFromLadder.Reset();
            Utils.CountAlivePlayers(true);
            Utils.AfterMeetingTasks();

            if (mapId != 4)
            {
                foreach (var pc in Main.AllPlayerControls)
                {
                    pc.GetRoleClass()?.OnSpawn();
                    pc.SyncSettings();
                    pc.RpcResetAbilityCooldown();
                }
            }

            Utils.NotifyRoles();
        }

        static void WrapUpFinalizer()
        {
            if (AmongUsClient.Instance.AmHost)
            {
               var lastExiled = AntiBlackout_LastExiled;
                var overrideExiled = AntiBlackout.OverrideExiledPlayer;

                if (overrideExiled)
               {
                 _ = new LateTask(() =>
{
    AntiBlackout.SendGameData();

    foreach (var pc in Main.AllPlayerControls)
    {
        if (pc == null || pc.Data == null || pc.Data.Disconnected || pc.IsAlive())
            continue;

        pc.RpcExile();

    }

    AntiBlackout_LastExiled = null;
}, 0.5f, "Restore IsDead Task");
}

                _ = new LateTask(() =>
                {
                    Main.AfterMeetingDeathPlayers.Do(x =>
                    {
                        var player = Utils.GetPlayerById(x.Key);
                        var roleClass = CustomRoleManager.GetByPlayerId(x.Key);
                        var requireResetCam =
                            player?.GetCustomRole().GetRoleInfo()?.IsDesyncImpostor == true;

                        var state = PlayerState.GetByPlayerId(x.Key);

                        Logger.Info(
                            $"{player.GetNameWithRole()}を{x.Value}で死亡させました",
                            "AfterMeetingDeath"
                        );

                        state.DeathReason = x.Value;
                        state.SetDead();

                        player?.RpcExile();

                        if (x.Value == CustomDeathReason.Suicide)
                            player?.SetRealKiller(player, true);

                        if (requireResetCam)
                            player?.ResetPlayerCam(1f);

                        if (roleClass is Executioner executioner &&
                            executioner.TargetId == x.Key)
                        {
                            Executioner.ChangeRoleByTarget(x.Key);
                        }
                    });

                    Main.AfterMeetingDeathPlayers.Clear();

                }, 0.5f, "AfterMeetingDeathPlayers Task");
            }

            GameStates.AlreadyDied |= !Utils.IsAllAlive;
            RemoveDisableDevicesPatch.UpdateDisableDevices();

            SoundManager.Instance.ChangeAmbienceVolume(
                DataManager.Settings.Audio.AmbienceVolume
            );

            GameStates.InTask = true;
            Logger.Info("タスクフェイズ開始", "Phase");
        }
    }

    [HarmonyPatch(typeof(PbExileController), nameof(PbExileController.PlayerSpin))]
    class PolusExileHatFixPatch
    {
        public static void Prefix(PbExileController __instance)
        {
            __instance.Player.cosmetics.hat.transform.localPosition =
                new(-0.2f, 0.6f, 1.1f);
        }
    }
}