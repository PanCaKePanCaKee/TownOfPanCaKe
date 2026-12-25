using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using Assets.CoreScripts;
using UnityEngine;
using HarmonyLib;
using Hazel;
using TownOfPancake.Roles.Core;
using static TownOfPancake.Translator;

namespace TownOfPancake
{
    [HarmonyPatch(typeof(ChatController), nameof(ChatController.SendChat))]
    class ChatCommands
    {
        public static List<string> ChatHistory = new();

        public static bool All { get; private set; }

        private class RainbowState
        {
            public bool Enabled;
            public float Timer;
            public int Index;
            public byte Type;
            public byte OriginalColor;
        }

        private static readonly Dictionary<byte, RainbowState> RainbowStates = new();

        private static readonly byte[] RainbowColors =
        {
            0,  // Red
            4,  // Orange
            5,  // Yellow
            11, // Lime
            10, // Cyan
            1,  // Blue
            8,  // Purple
            3   // Pink
        };

        private static readonly byte[] MonoRainbowColors =
        {
            6,  // Black
            6,  // Black
            15, // Gray
            15, // Gray
            7,  // White
            7,  // White
            15, // Gray
            15  // Gray
        };

        private static readonly byte[] AllRainbowColors =
        {
            8,  // Red
            7,  // Orange
            12, // Banana
            13, // Yellow
            14, // Lime
            5,  // Green
            15, // Cyan
            1,  // Blue
            2,  // Purple
            3,  // Maroon
            10, // Pink
            11, // Rose
            6,  // Tan
            4   // Brown
        };

        private static readonly byte[] PinkRainbowColors =
        {
            8,  // Purple
            8,  // Purple
            3, // Pink
            3, // Pink
            13, // Rose
            13, // Rose
            3, // Pink
            3  // Pink
        };

        private static readonly byte[] YellowRainbowColors =
        {
            14, // Yellow
            14, // Yellow
            5,
            5,
            4,
            4,
            5,
            5
        };

        private static readonly byte[] RedRainbowColors =
        {
            13,
            13,
            17,
            17,
            0,
            0,
            12,
            12,
            0,
            0,
            17,
            17
        };

        private static byte[] GetRainbowColors(byte type) => type switch
        {
            1 => MonoRainbowColors,
            2 => AllRainbowColors,
            3 => PinkRainbowColors,
            4 => YellowRainbowColors,
            5 => RedRainbowColors,
            _ => RainbowColors
        };

        private static void SendRainbowMessage(string messageKey, byte responseTarget)
        {
            Utils.SendMessage(
                GetString(messageKey),
                responseTarget,
                GetString("Command.rainbow_title"),
                false
            );
        }

        private static bool TryStartRainbow(PlayerControl player, byte type)
        {
            if (player == null)
                return false;

            if (GameStates.IsInGame)
            {
                SendRainbowMessage("Command.rainbow_lobby_only", player.PlayerId);
                return false;
            }

            byte originalColor = RainbowStates.TryGetValue(player.PlayerId, out var existingState)
                ? existingState.OriginalColor
                : (byte)player.Data.DefaultOutfit.ColorId;

            RainbowStates[player.PlayerId] = new RainbowState
            {
                Enabled = true,
                Timer = 0f,
                Index = 0,
                Type = type,
                OriginalColor = originalColor
            };

            player.RpcSetColor(GetRainbowColors(type)[0]);
            return true;
        }

        public static void StartRainbow(PlayerControl player, byte type)
        {
            TryStartRainbow(player, type);
        }

        public static void StopRainbow(PlayerControl player)
        {
            if (player == null)
                return;

            if (!RainbowStates.TryGetValue(player.PlayerId, out var state))
                return;

            RainbowStates.Remove(player.PlayerId);
            player.RpcSetColor(state.OriginalColor);
        }

        public static void SyncRainbow()
        {
            foreach (var player in PlayerControl.AllPlayerControls)
            {
                if (!RainbowStates.TryGetValue(player.PlayerId, out var state))
                    continue;

                if (!state.Enabled)
                    continue;

                state.Timer = 0f;
                state.Index = 0;
                player.RpcSetColor(GetRainbowColors(state.Type)[0]);
            }
        }

        public static void UpdateRainbow(float deltaTime)
        {
            if (!AmongUsClient.Instance.AmHost)
                return;

            if (GameStates.IsInGame)
            {
                foreach (var player in PlayerControl.AllPlayerControls)
                {
                    if (RainbowStates.TryGetValue(player.PlayerId, out var state))
                        player.RpcSetColor(state.OriginalColor);
                }

                RainbowStates.Clear();
                return;
            }

            foreach (var player in PlayerControl.AllPlayerControls)
            {
                if (!RainbowStates.TryGetValue(player.PlayerId, out var state))
                    continue;

                if (!state.Enabled)
                    continue;

                byte[] colors = GetRainbowColors(state.Type);

                if (colors.Length == 0)
                    continue;

                state.Timer += deltaTime;

                if (state.Timer < 0.33f)
                    continue;

                state.Timer = 0f;
                state.Index = (state.Index + 1) % colors.Length;
                player.RpcSetColor(colors[state.Index]);
            }
        }

        private static void HandleRainbowCommand(string[] args, PlayerControl player, byte responseTarget)
        {
            if (args.Length < 2)
            {
                SendRainbowMessage("Command.rainbow_usage_host", responseTarget);
                return;
            }

            switch (args[1].ToLowerInvariant())
            {
                case "on":
                case "default":
                    if (TryStartRainbow(player, 0))
                        SendRainbowMessage("Command.rainbow_enabled", responseTarget);
                    break;

                case "off":
                    StopRainbow(player);
                    SendRainbowMessage("Command.rainbow_disabled", responseTarget);
                    break;

                case "sync":
                case "s":
                    SyncRainbow();
                    SendRainbowMessage("Command.rainbow_synced", responseTarget);
                    break;

                case "mono":
                case "m":
                    if (TryStartRainbow(player, 1))
                        SendRainbowMessage("Command.rainbow_mono_enabled", responseTarget);
                    break;

                case "all":
                case "a":
                    if (TryStartRainbow(player, 2))
                        SendRainbowMessage("Command.rainbow_all_enabled", responseTarget);
                    break;

                case "pink":
                case "p":
                    if (TryStartRainbow(player, 3))
                        SendRainbowMessage("Command.rainbow_pink_enabled", responseTarget);
                    break;

                case "yellow":
                case "y":
                    if (TryStartRainbow(player, 4))
                        SendRainbowMessage("Command.rainbow_yellow_enabled", responseTarget);
                    break;

                case "red":
                case "r":
                    if (TryStartRainbow(player, 5))
                        SendRainbowMessage("Command.rainbow_red_enabled", responseTarget);
                    break;

                default:
                    SendRainbowMessage("Command.rainbow_usage_host", responseTarget);
                    break;
            }
        }

        public static bool Prefix(ChatController __instance)
        {
            // Quick chat is handled by the vanilla method.
            if (__instance.quickChatField.Visible)
                return true;

            // Block empty messages.
            if (__instance.freeChatField.textArea.text == "")
                return false;

            __instance.timeSinceLastMessage = 3f;

            var text = __instance.freeChatField.textArea.text;

            if (ChatHistory.Count == 0 || ChatHistory[^1] != text)
                ChatHistory.Add(text);

            ChatControllerUpdatePatch.CurrentHistorySelection = ChatHistory.Count;

            string[] args = text.Split(' ');
            var senderId = PlayerControl.LocalPlayer.PlayerId;
            var isPrivate = true;

            byte ResponseTarget() => isPrivate ? senderId : byte.MaxValue;

            string subArgs = "";
            var canceled = false;
            var cancelVal = "";

            Main.isChatCommand = true;
            Logger.Info(text, "SendChat");

            switch (args[0])
            {
                case "/dump":
                    canceled = true;
                    isPrivate = true;
                    Utils.DumpLog();
                    break;

                case "/v":
                case "/version":
                    canceled = true;
                    isPrivate = true;

                    string version_text = "";

                    foreach (var kvp in Main.playerVersion.OrderBy(pair => pair.Key))
                    {
                        version_text += $"{kvp.Key}:{Utils.GetPlayerById(kvp.Key)?.Data?.PlayerName}:{kvp.Value.forkId}/{kvp.Value.version}({kvp.Value.tag})\n";
                    }

                    if (version_text != "")
                        HudManager.Instance.Chat.AddChat(PlayerControl.LocalPlayer, version_text);

                    break;

                default:
                    Main.isChatCommand = false;
                    break;
            }

            if (AmongUsClient.Instance.AmHost)
            {
                Main.isChatCommand = true;

                switch (args[0])
                {
                    case "/r":
                    case "/roles":
                        canceled = true;
                        isPrivate = true;
                        subArgs = args.Length < 2 ? "" : args[1];
                        GetRolesInfo(subArgs, ResponseTarget());
                        break;

                    case "/win":
                    case "/winner":
                        canceled = true;
                        isPrivate = true;
                        Utils.SendMessage("Winner: " + string.Join(",", Main.winnerList.Select(b => Main.AllPlayerNames[b])), ResponseTarget());
                        break;

                    case "/l":
                    case "/lastresult":
                        canceled = true;
                        isPrivate = true;
                        Utils.ShowLastResult(ResponseTarget());
                        break;

                    case "/kl":
                    case "/killlog":
                        canceled = true;
                        isPrivate = true;
                        Utils.ShowKillLog(ResponseTarget());
                        break;

                    case "/rn":
                    case "/rename":
                        canceled = true;
                        isPrivate = true;
                        Main.nickName = args.Length > 1 ? args[1] : "";
                        break;

                    case "/hn":
                    case "/hidename":
                        canceled = true;
                        isPrivate = true;
                        Main.HideName.Value = args.Length > 1
                            ? args.Skip(1).Join(delimiter: " ")
                            : Main.HideName.DefaultValue.ToString();

                        GameStartManagerPatch.HideName.text = Main.HideName.Value;
                        break;

                    case "/dis":
                        canceled = true;
                        isPrivate = true;
                        subArgs = args.Length < 2 ? "" : args[1];

                        switch (subArgs)
                        {
                            case "crewmate":
                                GameManager.Instance.enabled = false;
                                GameManager.Instance.RpcEndGame(GameOverReason.CrewmateDisconnect, false);
                                break;

                            case "impostor":
                                GameManager.Instance.enabled = false;
                                GameManager.Instance.RpcEndGame(GameOverReason.ImpostorDisconnect, false);
                                break;

                            default:
                                __instance.AddChat(PlayerControl.LocalPlayer, "crewmate | impostor");
                                cancelVal = "/dis";
                                break;
                        }

                        break;

                    case "/vip":
                        canceled = true;
                        isPrivate = true;
                        HandleVipCommand(args, ResponseTarget());
                        PlayerRankTags.UpdateAllPlayerNames();
                        break;

                    case "/admin":
                        canceled = true;
                        isPrivate = true;
                        HandleAdminCommand(args, ResponseTarget());
                        PlayerRankTags.UpdateAllPlayerNames();
                        break;

                    case "/mod":
                    case "/moderator":
                        canceled = true;
                        isPrivate = true;
                        HandleModeratorCommand(args, ResponseTarget());
                        PlayerRankTags.UpdateAllPlayerNames();
                        break;

                    case "/h":
                    case "/help":
                        canceled = true;
                        isPrivate = true;
                        subArgs = args.Length < 2 ? "" : args[1];

                        switch (subArgs)
                        {
                            case "r":
                            case "roles":
                                subArgs = args.Length < 3 ? "" : args[2];
                                GetRolesInfo(subArgs, ResponseTarget());
                                break;

                            case "a":
                            case "addons":
                                subArgs = args.Length < 3 ? "" : args[2];

                                switch (subArgs)
                                {
                                    case "lastimpostor":
                                    case "limp":
                                        Utils.SendMessage(
                                            Utils.GetRoleName(CustomRoles.LastImpostor) + GetString("LastImpostorInfoLong"),
                                            ResponseTarget()
                                        );
                                        break;

                                    default:
                                        Utils.SendMessage(
                                            $"{GetString("Command.h_args")}:\n lastimpostor(limp)",
                                            ResponseTarget()
                                        );
                                        break;
                                }

                                break;

                            default:
                                Utils.ShowHelp(ResponseTarget());
                                break;
                        }

                        break;

                    case "/m":
                    case "/myrole":
                        canceled = true;
                        isPrivate = true;

                        if (GameStates.IsInGame)
                        {
                            var role = PlayerControl.LocalPlayer.GetCustomRole();

                            HudManager.Instance.Chat.AddChat(
                                PlayerControl.LocalPlayer,
                                role.GetRoleInfo()?.Description?.FullFormatHelpWithoutBasis ??
                                GetString(role.ToString()) + PlayerControl.LocalPlayer.GetRoleInfo(true)
                            );
                        }

                        break;

                    case "/t":
                    case "/template":
                        canceled = true;
                        isPrivate = true;

                        if (args.Length > 1)
                            TemplateManager.SendTemplate(args[1], ResponseTarget());
                        else
                            HudManager.Instance.Chat.AddChat(
                                PlayerControl.LocalPlayer,
                                $"{GetString("ForExample")}:\n{args[0]} test"
                            );

                        break;

                    case "/mw":
                    case "/messagewait":
                        canceled = true;
                        isPrivate = true;

                        if (args.Length > 1 && int.TryParse(args[1], out int sec))
                        {
                            Main.MessageWait.Value = sec;
                            Utils.SendMessage(string.Format(GetString("Message.SetToSeconds"), sec), ResponseTarget());
                        }
                        else
                        {
                            Utils.SendMessage(
                                $"{GetString("Message.MessageWaitHelp")}\n{GetString("ForExample")}:\n{args[0]} 3",
                                ResponseTarget()
                            );
                        }

                        break;

                    case "/s":
                        canceled = true;
                        isPrivate = true;

                        if (args.Length > 1)
                            Utils.SendMessage(
                                args.Skip(1).Join(delimiter: " "),
                                ResponseTarget(),
                                title: $"<color=#f00>{GetString("MessageFromTheHost")}</color>"
                            );

                        break;

                    case "/exile":
                        canceled = true;
                        isPrivate = true;

                        if (args.Length < 2 || !int.TryParse(args[1], out int id))
                            break;

                        Utils.GetPlayerById(id)?.RpcExile();
                        break;

                    case "/kill":
                        canceled = true;
                        isPrivate = true;

                        if (args.Length < 2 || !int.TryParse(args[1], out int id2))
                            break;

                        Utils.GetPlayerById(id2)?.RpcMurderPlayer(Utils.GetPlayerById(id2));
                        break;

                    case "/id":
                        canceled = true;
                        isPrivate = true;

                        var playerid = new StringBuilder();

                        foreach (var client in AmongUsClient.Instance.allClients)
                        {
                            if (client.Character == null)
                                continue;

                            playerid.AppendLine($"{client.Character.Data.PlayerName}: {client.Character.PlayerId}");
                        }

                        Utils.SendMessage(playerid.ToString(), ResponseTarget(), "<#fa9a5a> Player IDs", false);
                        break;

                    case "/rainbow":
                    case "/rb":
                        canceled = true;
                        isPrivate = true;
                        HandleRainbowCommand(args, PlayerControl.LocalPlayer, ResponseTarget());
                        break;




                    case "/colour":
                    case "/color":
                    case "/col":
                        isPrivate = true;
                        canceled = true;

                        if (args.Length > 1 && Utils.GetColorId(args[1]) is byte colorId)
                        {
                            PlayerControl.LocalPlayer.RpcSetColor(colorId);
                        }
                        else
                        {
                            Utils.SendMessage(
                                $"{GetString("command.color_usage")}:\n{args[0]} <color ID/name>",
                                ResponseTarget()
                            );
                        }
                        break;


                    default:
                        Main.isChatCommand = false;
                        break;
                }
            }

            if (canceled)
            {
                Logger.Info("Command Canceled", "ChatCommand");
                __instance.freeChatField.textArea.Clear();
                __instance.freeChatField.textArea.SetText(cancelVal);
            }

            return !canceled;
        }

        private static void HandleVipCommand(string[] args, byte responseTarget)
        {
            if (args.Length < 3 || string.IsNullOrWhiteSpace(args[1]) || string.IsNullOrWhiteSpace(args[2]))
            {
                Utils.SendMessage(GetString("Command.vip_args"), responseTarget, "<#fa9a5a> VIP Manager", false);
                return;
            }

            var action = args[1].ToLowerInvariant();
            var playerName = string.Join(" ", args.Skip(2));
            var isPlayerId = byte.TryParse(playerName, out var playerId);

            var target = AmongUsClient.Instance.allClients.ToArray().FirstOrDefault(client =>
                client.Character != null &&
                (isPlayerId
                    ? client.Character.PlayerId == playerId
                    : client.Character.Data.PlayerName.Equals(playerName, StringComparison.OrdinalIgnoreCase)));

            if (target == null)
            {
                Utils.SendMessage(GetString("Command.vip_invalid_name"), responseTarget, "<#fa9a5a> VIP Manager", false);
                return;
            }

            switch (action)
            {
                case "add":
                case "a":
                    VipManager.AddVipPlayer(target, responseTarget);
                    break;

                case "delete":
                case "remove":
                case "del":
                case "d":
                    VipManager.RemoveVipPlayer(target, responseTarget);
                    break;

                default:
                    Utils.SendMessage(GetString("Command.vip_args"), responseTarget, "<#fa9a5a> VIP Manager", false);
                    break;
            }
        }

        private static void HandleAdminCommand(string[] args, byte responseTarget)
        {
            if (args.Length < 3 || string.IsNullOrWhiteSpace(args[1]) || string.IsNullOrWhiteSpace(args[2]))
            {
                Utils.SendMessage(GetString("Command.admin_args"), responseTarget, "<#fa9a5a> Admin Manager", false);
                return;
            }

            var action = args[1].ToLowerInvariant();
            var playerName = string.Join(" ", args.Skip(2));
            var isPlayerId = byte.TryParse(playerName, out var playerId);

            var target = AmongUsClient.Instance.allClients.ToArray().FirstOrDefault(client =>
                client.Character != null &&
                (isPlayerId
                    ? client.Character.PlayerId == playerId
                    : client.Character.Data.PlayerName.Equals(playerName, StringComparison.OrdinalIgnoreCase)));

            if (target == null)
            {
                Utils.SendMessage(GetString("Command.admin_invalid_name"), responseTarget, "<#fa9a5a> Admin Manager", false);
                return;
            }

            switch (action)
            {
                case "add":
                case "a":
                    AdminManager.AddAdminPlayer(target, responseTarget);
                    break;

                case "delete":
                case "remove":
                case "del":
                case "d":
                    AdminManager.RemoveAdminPlayer(target, responseTarget);
                    break;

                default:
                    Utils.SendMessage(GetString("Command.admin_args"), responseTarget, "<#fa9a5a> Admin Manager", false);
                    break;
            }
        }

        private static void HandleModeratorCommand(string[] args, byte responseTarget)
        {
            if (args.Length < 3 || string.IsNullOrWhiteSpace(args[1]) || string.IsNullOrWhiteSpace(args[2]))
            {
                Utils.SendMessage(GetString("Command.admin_args"), responseTarget, "<#fa9a5a> Admin Manager", false);
                return;
            }

            var action = args[1].ToLowerInvariant();
            var playerName = string.Join(" ", args.Skip(2));
            var isPlayerId = byte.TryParse(playerName, out var playerId);

            var target = AmongUsClient.Instance.allClients.ToArray().FirstOrDefault(client =>
                client.Character != null &&
                (isPlayerId
                    ? client.Character.PlayerId == playerId
                    : client.Character.Data.PlayerName.Equals(playerName, StringComparison.OrdinalIgnoreCase)));

            if (target == null)
            {
                Utils.SendMessage(GetString("Command.mod_invalid_name"), responseTarget, "<#fa9a5a> Moderator Manager", false);
                return;
            }

            switch (action)
            {
                case "add":
                case "a":
                    ModeratorManager.AddModeratorPlayer(target, responseTarget);
                    break;

                case "delete":
                case "remove":
                case "del":
                case "d":
                    ModeratorManager.RemoveModeratorPlayer(target, responseTarget);
                    break;

                default:
                    Utils.SendMessage(GetString("Command.mod_args"), responseTarget, "<#fa9a5a> Moderator Manager", false);
                    break;
            }
        }

        public static void GetRolesInfo(string role, byte sendTo = byte.MaxValue)
        {
            var roleGroups = new List<(string Key, string Name, string Color, List<CustomRoles> Roles, bool All)>();

            if (Options.CurrentGameMode == CustomGameMode.Standard)
            {
                roleGroups.Add(("impostor", GetString("Impostor"), "#c23", GetRolesByType(CustomRoleTypes.Impostor), false));
                roleGroups.Add(("madmate", GetString("Madmate"), "#c73", GetRolesByType(CustomRoleTypes.Madmate), false));
                roleGroups.Add(("crewmate", GetString("Crewmate"), "#58a", GetRolesByType(CustomRoleTypes.Crewmate), false));
                roleGroups.Add(("neutral", GetString("Neutral"), "#999", GetRolesByType(CustomRoleTypes.Neutral), false));

                roleGroups.Add(("addons", GetString("Addons"), "#4a6", new()
                {
                    CustomRoles.Lovers,
                    CustomRoles.Watcher,
                    CustomRoles.Workhorse
                }, false));
            }
            else
            {
                roleGroups.Add(("hns", GetString("Hide & Seek"), "#4a6", new()
                {
                    CustomRoles.HASFox,
                    CustomRoles.HASTroll
                }, false));
            }

            if (!string.IsNullOrWhiteSpace(role))
            {
                var requestedCategory = role.Trim().ToLowerInvariant() switch
                {
                    "crew" or "crewmate" or "crewmates" => "crewmate",
                    "imp" or "impostor" or "imposter" => "impostor",
                    "neu" or "neutral" => "neutral",
                    "add" or "addon" or "addons" => "addons",
                    "hns" or "hideandseek" or "hide & seek" or "hide and seek" => "hns",
                    "all" or "a" => "all",
                    _ => null
                };

                if (requestedCategory != null)
                {
                    if (requestedCategory == "all")
                    {
                        foreach (var group in roleGroups)
                            SendRoleGroup((group.Key, group.Name, group.Color, group.Roles, true), sendTo);

                        return;
                    }

                    var selectedGroup = roleGroups.FirstOrDefault(group => group.Key == requestedCategory);

                    if (selectedGroup.Roles == null)
                    {
                        Utils.SendMessage($"Unknown role category: {role}", sendTo);
                    }
                    else
                    {
                        SendRoleGroup(selectedGroup, sendTo);
                    }

                    return;
                }

                if (Enum.TryParse<CustomRoles>(role, true, out var selectedRole)
                    && roleGroups.Any(group => group.Roles.Contains(selectedRole)))
                {
                    var roleInfo = selectedRole.GetRoleInfo();

                    if (roleInfo?.Description != null)
                    {
                        Utils.SendMessage(roleInfo.Description.FullFormatHelpWithoutBasis, sendTo, removeTags: false);
                    }
                    else
                    {
                        Utils.SendMessage(
                            Utils.GetRoleName(selectedRole) + GetString($"{selectedRole}InfoLong"),
                            sendTo
                        );
                    }
                }
                else
                {
                    Utils.SendMessage($"Unknown role: {role}", sendTo);
                }

                return;
            }

            foreach (var group in roleGroups)
                SendRoleGroup(group, sendTo);
        }

        private static void SendRoleGroup(
            (string Key, string Name, string Color, List<CustomRoles> Roles, bool All) group,
            byte sendTo)
        {
            var roles = group.All
                ? group.Roles
                : group.Roles.Where(role => role.IsEnable()).ToList();

            var roleNames = roles.Select(Utils.GetRoleName).ToList();

            if (roleNames.Count == 0)
                return;

            Utils.SendMessage(
                $"<size=80%>{string.Join(", ", roleNames)}</size>",
                sendTo,
                $"<color={group.Color}><b>{group.Name}</b></color>",
                removeTags: false
            );
        }

        private static List<CustomRoles> GetRolesByType(CustomRoleTypes roleType)
        {
            return CustomRoleManager.AllRolesInfo.Values
                .Where(role => role.CustomRoleType == roleType)
                .Select(role => role.RoleName)
                .ToList();
        }

        public static void OnReceiveChat(PlayerControl player, string text)
        {
            if (!AmongUsClient.Instance.AmHost)
                return;

            string[] args = text.TrimStart().Split(' ');
            var senderId = player.PlayerId;
            var isPrivate = true;

            byte ResponseTarget() => isPrivate ? senderId : byte.MaxValue;

            string subArgs = "";

            switch (args[0])
            {
                case "/l":
                case "/lastresult":
                    isPrivate = true;
                    Utils.ShowLastResult(ResponseTarget());
                    break;

                case "/kl":
                case "/killlog":
                    isPrivate = true;
                    Utils.ShowKillLog(ResponseTarget());
                    break;

                case "/h":
                case "/help":
                    isPrivate = true;
                    subArgs = args.Length < 2 ? "" : args[1];

                    switch (subArgs)
                    {
                        case "n":
                        case "now":
                            Utils.ShowActiveSettingsHelp(ResponseTarget());
                            break;

                        default:
                            Utils.ShowHelp(ResponseTarget());
                            break;
                    }

                    break;

                case "/r":
                case "/roles":
                    isPrivate = true;
                    subArgs = args.Length < 2 ? "" : args[1];
                    GetRolesInfo(subArgs, ResponseTarget());
                    break;

                case "/m":
                case "/myrole":
                    isPrivate = true;

                    if (GameStates.IsInGame)
                    {
                        var role = player.GetCustomRole();

                        if (role.GetRoleInfo()?.Description is { } description)
                        {
                            Utils.SendMessage(
                                description.FullFormatHelpWithoutBasis,
                                ResponseTarget(),
                                removeTags: false
                            );
                        }
                        else
                        {
                            Utils.SendMessage(
                                GetString(role.ToString()) + player.GetRoleInfo(true),
                                ResponseTarget()
                            );
                        }
                    }

                    break;

                case "/t":
                case "/template":
                    isPrivate = true;

                    if (args.Length > 1)
                        TemplateManager.SendTemplate(args[1], ResponseTarget());
                    else
                        Utils.SendMessage($"{GetString("ForExample")}:\n{args[0]} test", ResponseTarget());

                    break;

                case "/rainbow":
                case "/rb":
                    isPrivate = true;
                    HandleRainbowCommand(args, player, ResponseTarget());
                    break;


                case "/colour":
                case "/color":
                case "/col":
                    isPrivate = true;


                    if (args.Length > 1 && Utils.GetColorId(args[1]) is byte colorId)
                    {
                        player.RpcSetColor(colorId);
                    }
                    else
                    {
                        Utils.SendMessage(
                            $"{GetString("command.color_usage")}:\n{args[0]} <color ID/name>",
                            ResponseTarget()
                        );
                    }
                    break;

                default:
                    break;


            }
        }
    }

    [HarmonyPatch(typeof(ChatController), nameof(ChatController.Update))]
    class ChatUpdatePatch
    {
        public static bool DoBlockChat = false;

        public static void Postfix(ChatController __instance)
        {
            if (!AmongUsClient.Instance.AmHost
                || Main.MessagesToSend.Count < 1
                || (Main.MessagesToSend[0].Item2 == byte.MaxValue && Main.MessageWait.Value > __instance.timeSinceLastMessage))
                return;

            if (DoBlockChat)
                return;

            var player = Main.AllAlivePlayerControls.OrderBy(x => x.PlayerId).FirstOrDefault();

            if (player == null)
                return;

            (string msg, byte sendTo, string title) = Main.MessagesToSend[0];
            Main.MessagesToSend.RemoveAt(0);

            int clientId = sendTo == byte.MaxValue
                ? -1
                : Utils.GetPlayerById(sendTo).GetClientId();

            bool isLocalMessage = sendTo == PlayerControl.LocalPlayer.PlayerId;
            var name = player.Data.PlayerName;

            if (clientId == -1 || isLocalMessage)
            {
                player.SetName(title);
                DestroyableSingleton<HudManager>.Instance.Chat.AddChat(player, msg);
                player.SetName(name);
            }

            if (isLocalMessage)
            {
                __instance.timeSinceLastMessage = 0f;
                return;
            }

            var writer = CustomRpcSender.Create("MessagesToSend", SendOption.Reliable);
            writer.StartMessage(clientId);

            writer.StartRpc(player.NetId, (byte)RpcCalls.SetName)
                .Write(player.Data.NetId)
                .Write(title)
                .Write(false)
                .EndRpc();

            writer.StartRpc(player.NetId, (byte)RpcCalls.SendChat)
                .Write(msg)
                .EndRpc();

            writer.StartRpc(player.NetId, (byte)RpcCalls.SetName)
                .Write(player.Data.NetId)
                .Write(name)
                .Write(false)
                .EndRpc();

            writer.EndMessage();
            writer.SendMessage();
            __instance.timeSinceLastMessage = 0f;
        }
    }

    [HarmonyPatch(typeof(ChatController), nameof(ChatController.AddChat))]
    class AddChatPatch
    {
        public static void Postfix(PlayerControl sourcePlayer, string chatText)
        {
            if (!AmongUsClient.Instance.AmHost
                || sourcePlayer == null
                || sourcePlayer == PlayerControl.LocalPlayer
                || !chatText.TrimStart().StartsWith("/", StringComparison.Ordinal))
                return;

            ChatCommands.OnReceiveChat(sourcePlayer, chatText);
        }
    }

    [HarmonyPatch(typeof(ChatController), nameof(ChatController.Update))]
    class RainbowUpdatePatch
    {
        public static void Postfix()
        {
            ChatCommands.UpdateRainbow(Time.deltaTime);
        }
    }

    [HarmonyPatch(typeof(PlayerControl), nameof(PlayerControl.RpcSendChat))]
    class RpcSendChatPatch
    {
        public static bool Prefix(PlayerControl __instance, string chatText, ref bool __result)
        {
            if (string.IsNullOrWhiteSpace(chatText))
            {
                __result = false;
                return false;
            }

            int return_count = PlayerControl.LocalPlayer.name.Count(x => x == '\n');

            chatText = new StringBuilder(chatText)
                .Insert(0, "\n", return_count)
                .ToString();

            if (AmongUsClient.Instance.AmClient && DestroyableSingleton<HudManager>.Instance)
                DestroyableSingleton<HudManager>.Instance.Chat.AddChat(__instance, chatText);

            if (chatText.Contains("who", StringComparison.OrdinalIgnoreCase))
                DestroyableSingleton<UnityTelemetry>.Instance.SendWho();

            MessageWriter messageWriter = AmongUsClient.Instance.StartRpcImmediately(
                __instance.NetId,
                (byte)RpcCalls.SendChat,
                SendOption.Reliable
            );

            messageWriter.Write(chatText);
            AmongUsClient.Instance.FinishRpcImmediately(messageWriter);

            __result = true;
            return false;
        }
    }
}
