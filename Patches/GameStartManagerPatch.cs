using System;
using System.Collections.Generic;
using System.Linq;
using AmongUs.Data;
using AmongUs.GameOptions;
using HarmonyLib;
using InnerNet;
using TMPro;
using UnityEngine;
using Object = UnityEngine.Object;
using TownOfPancake.Modules;
using static TownOfPancake.Translator;
using TownOfPancake.Roles;

namespace TownOfPancake
{
    public class GameStartManagerPatch
    {
        private static float timer = 600f;
        private static TextMeshPro warningText;
        public static TextMeshPro HideName;
        private static TextMeshPro timerText;
        private static PassiveButton cancelButton;

        [HarmonyPatch(typeof(GameStartManager), nameof(GameStartManager.Start))]
        public class GameStartManagerStartPatch
        {
            public static void Postfix(GameStartManager __instance)
            {
                if (__instance == null)
                    return;

                if (AmongUsClient.Instance == null)
                    return;

                // Verify required UI components exist before initializing.
                if (__instance.GameRoomNameCode == null ||
                    __instance.GameStartText == null ||
                    __instance.PlayerCounter == null ||
                    __instance.StartButton == null)
                {
                    Logger.Info("GameStartManager UI components missing. Skipping initialization.", "GameStartManagerPatch");
                    return;
                }

                __instance.MinPlayers = 1;

                __instance.GameRoomNameCode.text =
                    GameCode.IntToGameName(AmongUsClient.Instance.GameId);

                timer = 600f;

                HideName = Object.Instantiate(
                    __instance.GameRoomNameCode,
                    __instance.GameRoomNameCode.transform
                );

                HideName.gameObject.SetActive(true);
                HideName.name = "HideName";

                HideName.color =
                    ColorUtility.TryParseHtmlString(Main.HideColor.Value, out var color) ? color :
                    ColorUtility.TryParseHtmlString(Main.ModColor, out var modColor) ? modColor :
                    HideName.color;

                HideName.text = Main.HideName.Value;

                warningText = Object.Instantiate(
                    __instance.GameStartText,
                    __instance.transform
                );

                warningText.name = "WarningText";
                warningText.transform.localPosition =
                    new Vector3(0f, 0f - __instance.transform.localPosition.y, -1f);

                warningText.gameObject.SetActive(false);

                timerText = Object.Instantiate(
                    __instance.PlayerCounter,
                    __instance.PlayerCounter.transform.parent
                );

                timerText.autoSizeTextContainer = true;
                timerText.fontSize = 3.2f;
                timerText.name = "Timer";
                timerText.DestroyChildren();

                timerText.transform.localPosition +=
                    new Vector3(0.3f, -3.4f, 0f);

                timerText.gameObject.SetActive(
                    AmongUsClient.Instance.NetworkMode == NetworkModes.OnlineGame &&
                    AmongUsClient.Instance.AmHost
                );

                cancelButton = Object.Instantiate(
                    __instance.StartButton,
                    __instance.transform
                );

                cancelButton.name = "CancelButton";

                var cancelLabel = cancelButton.buttonText;

                if (cancelLabel != null)
                {
                    cancelLabel.DestroyTranslator();
                    cancelLabel.text = GetString("Cancel");
                }

                cancelButton.transform.localScale =
                    new Vector3(0.5f, 0.5f, 1f);

                if (cancelButton.inactiveSprites != null)
                {
                    var inactiveRenderer =
                        cancelButton.inactiveSprites.GetComponent<SpriteRenderer>();

                    if (inactiveRenderer != null)
                        inactiveRenderer.color = new Color(0.8f, 0f, 0f, 1f);

                    var inactiveShine =
                        cancelButton.inactiveSprites.transform.Find("Shine");

                    if (inactiveShine != null)
                        inactiveShine.gameObject.SetActive(false);
                }

                if (cancelButton.activeSprites != null)
                {
                    var activeRenderer =
                        cancelButton.activeSprites.GetComponent<SpriteRenderer>();

                    if (activeRenderer != null)
                        activeRenderer.color = Color.red;
                }

                cancelButton.activeTextColor =
                    cancelButton.inactiveTextColor = Color.white;

                cancelButton.transform.localPosition =
                    new Vector3(2f, 0.13f, 0f);

                cancelButton.OnClick = new();
                cancelButton.OnClick.AddListener(
                    (Action)(() => __instance.ResetStartState())
                );

                cancelButton.gameObject.SetActive(false);

                if (!AmongUsClient.Instance.AmHost)
                    return;

                if (Main.NormalOptions.KillCooldown == 0f)
                    Main.NormalOptions.KillCooldown = Main.LastKillCooldown.Value;

                AURoleOptions.SetOpt(Main.NormalOptions.Cast<IGameOptions>());

                if (AURoleOptions.ShapeshifterCooldown == 0f)
                    AURoleOptions.ShapeshifterCooldown =
                        Main.LastShapeshifterCooldown.Value;
            }
        }

        [HarmonyPatch(typeof(GameStartManager), nameof(GameStartManager.Update))]
        public class GameStartManagerUpdatePatch
        {
            private static float exitTimer = 0f;
            private static float versionCheckRetryTimer = 0f;

            public static void Prefix(GameStartManager __instance)
            {
                if (__instance == null || HideName == null)
                    return;

                if (DataManager.Settings == null ||
                    DataManager.Settings.Gameplay == null)
                    return;

                if (__instance.GameRoomNameCode == null)
                    return;

                bool streamerMode =
                    DataManager.Settings.Gameplay.StreamerMode;

                __instance.GameRoomNameCode.color = streamerMode
                    ? new Color(255, 255, 255, 0)
                    : new Color(255, 255, 255, 255);

                HideName.enabled = streamerMode;
            }

            public static void Postfix(GameStartManager __instance)
            {
                if (__instance == null)
                    return;

                if (AmongUsClient.Instance == null)
                    return;

                string warningMessage = "";

                if (AmongUsClient.Instance.AmHost)
                {
                    bool canStartGame = true;
                    List<string> mismatchedPlayerNameList = new();

                    if (AmongUsClient.Instance.allClients != null)
                    {
                        foreach (var client in AmongUsClient.Instance.allClients.ToArray())
                        {
                            if (client == null || client.Character == null)
                                continue;

                            if (client.Character.Data == null)
                                continue;

                            var dummyComponent =
                                client.Character.GetComponent<DummyBehaviour>();

                            if (dummyComponent != null && dummyComponent.enabled)
                                continue;

                            if (!MatchVersions(client.Character.PlayerId, true))
                            {
                                int colorId = client.ColorId;

                                if (colorId >= 0 &&
                                    colorId < Palette.PlayerColors.Length)
                                {
                                    mismatchedPlayerNameList.Add(
                                        Utils.ColorString(
                                            Palette.PlayerColors[colorId],
                                            client.Character.Data.PlayerName
                                        )
                                    );
                                }
                                else
                                {
                                    mismatchedPlayerNameList.Add(
                                        client.Character.Data.PlayerName
                                    );
                                }

                                canStartGame = false;
                            }
                        }
                    }

                    if (!canStartGame)
                    {
                        if (__instance.StartButton != null)
                            __instance.StartButton.gameObject.SetActive(false);

                        warningMessage = Utils.ColorString(
                            Color.red,
                            string.Format(
                                GetString("Warning.MismatchedVersion"),
                                String.Join(" ", mismatchedPlayerNameList),
                                $"<color={Main.ModColor}>{Main.ModName}</color>"
                            )
                        );
                    }

                    if (cancelButton != null)
                    {
                        cancelButton.gameObject.SetActive(
                            __instance.startState ==
                            GameStartManager.StartingStates.Countdown
                        );
                    }
                }
                else
                {
                    if (MatchVersions(0))
                    {
                        exitTimer = 0;
                        versionCheckRetryTimer = 0f;
                    }
                    else
                    {
                        exitTimer += Time.deltaTime;
                        if (!Main.playerVersion.ContainsKey(0))
                        {
                            versionCheckRetryTimer -= Time.deltaTime;
                            if (versionCheckRetryTimer <= 0f)
                            {
                                RPC.RequestHostVersionCheck();
                                versionCheckRetryTimer = 2f;
                            }
                        }

                        if (exitTimer > 10)
                        {
                            exitTimer = 0;

                            AmongUsClient.Instance.ExitGame(
                                DisconnectReasons.ExitGame
                            );

                            SceneChanger.ChangeScene("MainMenu");
                            return;
                        }

                        warningMessage = Utils.ColorString(
                            Color.red,
                            string.Format(
                                GetString("Warning.AutoExitAtMismatchedVersion"),
                                $"<color={Main.ModColor}>{Main.ModName}</color>",
                                Math.Round(10 - exitTimer).ToString()
                            )
                        );
                    }
                }

                if (warningText != null)
                {
                    if (warningMessage == "")
                    {
                        warningText.gameObject.SetActive(false);
                    }
                    else
                    {
                        warningText.text = warningMessage;
                        warningText.gameObject.SetActive(true);
                    }
                }

                // Lobby timer
                if (!AmongUsClient.Instance.AmHost ||
                    GameData.Instance == null ||
                    AmongUsClient.Instance.NetworkMode != NetworkModes.OnlineGame)
                {
                    return;
                }

                if (timerText == null)
                    return;

                timer = Mathf.Max(0f, timer - Time.deltaTime);

                int minutes = (int)timer / 60;
                int seconds = (int)timer % 60;

                string countDown = $"{minutes:00}:{seconds:00}";

                if (timer <= 60)
                    countDown = Utils.ColorString(Color.red, countDown);

                timerText.text = countDown;
            }

            private static bool MatchVersions(
                byte playerId,
                bool acceptVanilla = false)
            {
                if (!Main.playerVersion.TryGetValue(playerId, out var version))
                    return acceptVanilla;

                return Main.ForkId == version.forkId
                    && Main.version.CompareTo(version.version) == 0
                    && version.tag == $"{ThisAssembly.Git.Commit}({ThisAssembly.Git.Branch})";
            }
        }

        [HarmonyPatch(typeof(GameStartManager), nameof(GameStartManager.BeginGame))]
        public static class GameStartManagerBeginGamePatch
        {
            public static bool Prefix(GameStartManager __instance)
            {
                SelectRandomMap();

                var invalidColor = Main.AllPlayerControls.Where(
                    p => p.Data.DefaultOutfit.ColorId < 0 ||
                         Palette.PlayerColors.Length <= p.Data.DefaultOutfit.ColorId
                );

                if (invalidColor.Any())
                {
                    var msg = GetString("Error.InvalidColor");

                    Logger.SendInGame(msg);

                    msg += "\n" + string.Join(
                        ",",
                        invalidColor.Select(
                            p => $"{p.name}({p.Data.DefaultOutfit.ColorId})"
                        )
                    );

                    Utils.SendMessage(msg);
                    return false;
                }

                RoleAssignManager.CheckRoleCount();

                Options.DefaultKillCooldown = Main.NormalOptions.KillCooldown;
                Main.LastKillCooldown.Value = Main.NormalOptions.KillCooldown;
                Main.NormalOptions.KillCooldown = 0f;

                var opt = Main.NormalOptions.Cast<IGameOptions>();
                // AURoleOptions.SetOpt(opt);

                AURoleOptions.SetOpt(opt);

                /*      Main.LastShapeshifterCooldown.Value =
                          AURoleOptions.ShapeshifterCooldown;

                      AURoleOptions.ShapeshifterCooldown = 0f; */

                PlayerControl.LocalPlayer.RpcSyncSettings(
                    GameOptionsManager.Instance.gameOptionsFactory.ToBytes(
                        opt,
                        AprilFoolsMode.IsAprilFoolsModeToggledOn
                    )
                );

                __instance.ReallyBegin(false);

                return false;
            }

            private static void SelectRandomMap()
            {
                if (Options.RandomMapsMode.GetBool())
                {
                    var rand = IRandom.Instance;
                    List<byte> randomMaps = new();

                    /* TheSkeld = 0
                       MIRAHQ = 1
                       Polus = 2
                       Dleks = 3
                       TheAirShip = 4
                       TheFungle = 5 */

                    if (Options.AddedTheSkeld.GetBool())
                        randomMaps.Add(0);

                    if (Options.AddedMiraHQ.GetBool())
                        randomMaps.Add(1);

                    if (Options.AddedPolus.GetBool())
                        randomMaps.Add(2);

                    if (Options.AddedTheAirShip.GetBool())
                        randomMaps.Add(4);

                    if (Options.AddedTheFungle.GetBool())
                        randomMaps.Add(5);

                    if (randomMaps.Count <= 0)
                        return;

                    var mapsId = randomMaps[rand.Next(randomMaps.Count)];
                    Main.NormalOptions.MapId = mapsId;
                }
            }
        }

        [HarmonyPatch(typeof(GameStartManager), nameof(GameStartManager.ResetStartState))]
        class ResetStartStatePatch
        {
            public static void Prefix()
            {
                if (GameStates.IsCountDown)
                {
                    Main.NormalOptions.KillCooldown = Options.DefaultKillCooldown;

                    PlayerControl.LocalPlayer.RpcSyncSettings(
                        GameOptionsManager.Instance.gameOptionsFactory.ToBytes(
                            GameOptionsManager.Instance.CurrentGameOptions,
                            AprilFoolsMode.IsAprilFoolsModeToggledOn
                        )
                    );
                }
            }
        }
    }

    [HarmonyPatch(typeof(TextBoxTMP), nameof(TextBoxTMP.SetText))]
    public static class HiddenTextPatch
    {
        private static void Postfix(TextBoxTMP __instance)
        {
            if (__instance == null)
                return;

            if (__instance.name == "GameIdText" &&
                __instance.outputText != null)
            {
                __instance.outputText.text =
                    new string('*', __instance.text.Length);
            }
        }
    }

    [HarmonyPatch(
        typeof(IGameOptionsExtensions),
        nameof(IGameOptionsExtensions.GetAdjustedNumImpostors)
    )]
    class UnrestrictedNumImpostorsPatch
    {
        public static bool Prefix(ref int __result)
        {
            __result = Main.NormalOptions.NumImpostors;
            return false;
        }
    }
}