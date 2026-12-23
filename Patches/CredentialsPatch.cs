using System.Globalization;
using System.Text;
using HarmonyLib;
using TMPro;
using UnityEngine;

using TownOfPancake.Modules;
using TownOfPancake.Roles.Core;
using TownOfPancake.Templates;
using static TownOfPancake.Translator;

namespace TownOfPancake
{
    [HarmonyPatch]
    public static class CredentialsPatch
    {
        public const int MenuForegroundRenderQueue = 4000;

        public static SpriteRenderer TohLogo { get; private set; }
        public static SpriteRenderer TopBackground { get; private set; }

        public static SpriteRenderer TopInfoBackground { get; private set; }

        private static TextMeshPro pingTrackerCredential = null;
        private static AspectPosition pingTrackerCredentialAspectPos = null;

        [HarmonyPatch(typeof(PingTracker), nameof(PingTracker.Update))]
        class PingTrackerUpdatePatch
        {
            static StringBuilder sb = new();

            static void Postfix(PingTracker __instance)
            {
                if (pingTrackerCredential == null)
                {
                    var uselessPingTracker = Object.Instantiate(
                        __instance,
                        __instance.transform.parent
                    );

                    pingTrackerCredential = uselessPingTracker.GetComponent<TextMeshPro>();
                    Object.Destroy(uselessPingTracker);

                    pingTrackerCredential.alignment = TextAlignmentOptions.TopRight;
                    pingTrackerCredential.color = new(1f, 1f, 1f, 0.7f);
                    pingTrackerCredential.rectTransform.pivot = new(1f, 1f);

                    pingTrackerCredentialAspectPos =
                        pingTrackerCredential.GetComponent<AspectPosition>();

                    pingTrackerCredentialAspectPos.Alignment =
                        AspectPosition.EdgeAlignments.RightTop;
                }

                if (pingTrackerCredentialAspectPos)
                {
                    pingTrackerCredentialAspectPos.DistanceFromEdge =
                        DestroyableSingleton<HudManager>.InstanceExists &&
                        DestroyableSingleton<HudManager>.Instance.Chat.chatButton.gameObject.active
                            ? new(2.5f, 0f, -800f)
                            : new(1.8f, 0f, -800f);
                }

                sb.Clear();
                sb.Append(Main.credentialsText);

                if (Options.NoGameEnd.GetBool())
                    sb.Append("\r\n").Append(Utils.ColorString(Color.red, GetString("NoGameEnd")));

                if (Options.IsStandardHAS)
                    sb.Append("\r\n").Append(Utils.ColorString(Color.yellow, GetString("StandardHAS")));

                if (Options.CurrentGameMode == CustomGameMode.HideAndSeek)
                    sb.Append("\r\n").Append(Utils.ColorString(Color.red, GetString("HideAndSeek")));

                if (!GameStates.IsModHost)
                    sb.Append("\r\n").Append(Utils.ColorString(Color.red, GetString("Warning.NoModHost")));

                if (DebugModeManager.IsDebugMode)
                    sb.Append("\r\n").Append(Utils.ColorString(Color.green, "デバッグモード"));

                if (GameStates.IsLobby)
                {
                    if (Options.IsStandardHAS &&
                        !CustomRoles.Sheriff.IsEnable() &&
                        !CustomRoles.SerialKiller.IsEnable() &&
                        CustomRoles.Egoist.IsEnable())
                    {
                        sb.Append("\r\n").Append(
                            Utils.ColorString(Color.red, GetString("Warning.EgoistCannotWin"))
                        );
                    }
                }

                pingTrackerCredential.text = sb.ToString();
            }
        }

        [HarmonyPatch(typeof(VersionShower), nameof(VersionShower.Start))]
        class VersionShowerStartPatch
        {
            static TextMeshPro SpecialEventText;

            static void Postfix(VersionShower __instance)
            {
                TMPTemplate.SetBase(__instance.text);

                Main.credentialsText =
                    $"<color={Main.ModColor}>{Main.ModName}</color> v{Main.PluginVersion}";

                if (Main.IsPrerelease)
                {
                    Main.credentialsText +=
                        $"\r\n<#F39C12><size=120%>{GetString("Prerelease")}</size></color>";
                }

#if DEBUG
                Main.credentialsText +=
                    $"\r\n<color={Main.ModColor}>{ThisAssembly.Git.Branch}({ThisAssembly.Git.Commit})</color>";
#endif

                var credentials = TMPTemplate.Create(
                    "TOPCredentialsText",
                    Main.credentialsText,
                    fontSize: 2f,
                    alignment: TextAlignmentOptions.Right,
                    setActive: true
                );

                credentials.transform.position = new Vector3(1f, 2.65f, -2f);

                ErrorText.Create(__instance.text);

                if (Main.hasArgumentException && ErrorText.Instance != null)
                {
                    ErrorText.Instance.AddError(ErrorCode.Main_DictionaryError);
                }

                VersionChecker.Check();

#if DEBUG
                if (OptionItem.IdDuplicated)
                {
                    ErrorText.Instance.AddError(ErrorCode.OptionIDDuplicate);
                }
#endif

                if (SpecialEventText == null && TohLogo != null)
                {
                    SpecialEventText = TMPTemplate.Create(
                        "SpecialEventText",
                        "",
                        Color.white,
                        alignment: TextAlignmentOptions.Center,
                        parent: TohLogo.transform
                    );

                    SpecialEventText.name = "SpecialEventText";
                    SpecialEventText.fontSizeMin = 3f;
                    SpecialEventText.transform.localPosition =
                        new Vector3(0f, 0.8f, 0f);
                }

                if (SpecialEventText != null)
                {
                    SpecialEventText.enabled = TitleLogoPatch.amongUsLogo != null;
                    SpecialEventText.gameObject.SetActive(true);
                }

                if (Main.IsInitialRelease && SpecialEventText != null)
                {
                    SpecialEventText.text = $"Happy Birthday to {Main.ModName}!";

                    if (ColorUtility.TryParseHtmlString(Main.ModColor, out var col))
                    {
                        SpecialEventText.color = col;
                    }
                }

                if (Main.IsChristmas &&
                    CultureInfo.CurrentCulture.Name == "ja-JP" &&
                    SpecialEventText != null)
                {
                    SpecialEventText.text =
                        "何とは言いませんが、特別な日ですね。\n<size=15%>\n\n末永く爆発しろ</size>";

                    SpecialEventText.color = Utils.GetRoleColor(CustomRoles.Lovers);
                }
            }
        }

        [HarmonyPatch(typeof(MainMenuManager), nameof(MainMenuManager.Start))]
        class TitleLogoPatch
        {
            public static GameObject amongUsLogo;

            [HarmonyPriority(Priority.VeryHigh)]
            static void Postfix(MainMenuManager __instance)
            {
                amongUsLogo = GameObject.Find("LOGO-AU");

                // Use the same parent as Town of Host.
                var rightPanel = __instance.gameModeButtons.transform.parent;

                // Town of Pancake logo
                var logoObject = new GameObject("titleLogo_TOP");
                var logoTransform = logoObject.transform;

                TohLogo = logoObject.AddComponent<SpriteRenderer>();

                logoTransform.parent = rightPanel;
                logoTransform.localPosition = new Vector3(0.049f, 0.43f, 1f);
                logoTransform.localScale *= 1.2f;

                TohLogo.sprite = Utils.LoadSprite(
                    "TownOfPancake.Resources.TownOfPanCaKeLogo.png",
                    300f
                );

                TohLogo.sortingOrder = 2;

                var logoMaterial = new Material(TohLogo.sharedMaterial);
                logoMaterial.renderQueue = MenuForegroundRenderQueue;
                TohLogo.material = logoMaterial;

                // Top background
                var backgroundObject = new GameObject("TopBackground");
                var backgroundTransform = backgroundObject.transform;

                TopBackground = backgroundObject.AddComponent<SpriteRenderer>();

                backgroundTransform.parent = rightPanel;
                backgroundTransform.localPosition = new Vector3(-0.23f, 0.06f, 1f);
                backgroundTransform.localScale *= 1.9f;

                var menuCamera = Camera.main;

                if (menuCamera != null)
                {
                    var backgroundCameraSpacePosition =
                        menuCamera.transform.InverseTransformPoint(backgroundTransform.position);

                    backgroundCameraSpacePosition.z = menuCamera.nearClipPlane + 0.5f;

                    backgroundTransform.position =
                        menuCamera.transform.TransformPoint(backgroundCameraSpacePosition);
                }
                else
                {
                    Logger.Error("Main menu camera not found.", "UI");
                }

                // Keep background independent from the logo.
                backgroundTransform.SetParent(__instance.transform, true);

                TopBackground.sprite = Utils.LoadSprite(
                    "TownOfPancake.Resources.TopBackground.png",
                    300f
                );

                TopBackground.sortingOrder = 0;

                // Hide account buttons
                var accountButtons = rightPanel.Find("AccountButtons");

                if (accountButtons != null)
                {
                    accountButtons.gameObject.SetActive(false);
                    Logger.Info("AccountButtons hidden", "UI");
                }
                else
                {
                    Logger.Info("AccountButtons not found", "UI");
                }

                // Hide RightPanel frame without hiding its children
                var rightPanelRenderer = rightPanel.GetComponent<SpriteRenderer>();

                if (rightPanelRenderer != null)
                {
                    rightPanelRenderer.enabled = false;
                    Logger.Info("RightPanel frame hidden", "UI");
                }

                // Hide vanilla background
                var backgroundTexture = GameObject.Find("BackgroundTexture");

                if (backgroundTexture != null)
                {
                    backgroundTexture.SetActive(false);
                    Logger.Info("Vanilla BackgroundTexture hidden", "UI");
                }

                // Hide MaskedBlackScreen background without hiding its children
                var maskedRenderer = rightPanel.GetComponent<SpriteRenderer>();

                if (maskedRenderer != null)
                {
                    maskedRenderer.enabled = false;
                    Logger.Info("MaskedBlackScreen background hidden", "UI");
                }

                if (menuCamera != null)
                {
                    var menuButtons = __instance.GetComponentsInChildren<PassiveButton>(true);
                    var backgroundCameraDepth = menuCamera.nearClipPlane + 0.5f;
                    var lowestSortingLayerValue = int.MaxValue;
                    var backgroundSortingLayerId = TopBackground.sortingLayerID;

                    foreach (var menuButton in menuButtons)
                    {
                        if (!menuButton.gameObject.activeInHierarchy)
                            continue;

                        foreach (var renderer in menuButton.GetComponentsInChildren<Renderer>(true))
                        {
                            if (!renderer.enabled || !renderer.gameObject.activeInHierarchy)
                                continue;

                            var cameraSpacePosition =
                                menuCamera.transform.InverseTransformPoint(renderer.transform.position);

                            backgroundCameraDepth = Mathf.Max(
                                backgroundCameraDepth,
                                cameraSpacePosition.z
                            );

                            var sortingLayerValue =
                                SortingLayer.GetLayerValueFromID(renderer.sortingLayerID);

                            if (sortingLayerValue < lowestSortingLayerValue)
                            {
                                lowestSortingLayerValue = sortingLayerValue;
                                backgroundSortingLayerId = renderer.sortingLayerID;
                            }
                        }
                    }

                    var backgroundCameraSpacePosition =
                        menuCamera.transform.InverseTransformPoint(backgroundTransform.position);

                    backgroundCameraSpacePosition.z = backgroundCameraDepth + 7f;

                    backgroundTransform.position =
                        menuCamera.transform.TransformPoint(backgroundCameraSpacePosition);

                    TopBackground.sortingLayerID = backgroundSortingLayerId;
                    TopBackground.sortingOrder = 0;
                }

                // Top Info background
                var topInfoBackgroundObject = new GameObject("TopInfoBackground");
                var topInfoBackgroundTransform = topInfoBackgroundObject.transform;

                topInfoBackgroundTransform.SetParent(__instance.transform, false);
                topInfoBackgroundTransform.localPosition = backgroundTransform.localPosition;
                topInfoBackgroundTransform.localRotation = backgroundTransform.localRotation;
                topInfoBackgroundTransform.localScale = new Vector3(1f, 2f, 1f);
                TopInfoBackground = topInfoBackgroundObject.AddComponent<SpriteRenderer>();

                TopInfoBackground.sprite = Sprite.Create(
                    Texture2D.whiteTexture,
                    new Rect(0, 0, 1, 1),
                    new Vector2(0.1505f, 0.505f),
                    1f
                );

                TopInfoBackground.color = new Color(0f, 0f, 0f, 0.5f);
                TopInfoBackground.drawMode = SpriteDrawMode.Sliced;
                TopInfoBackground.size = new Vector2(10f, 6f);

                TopInfoBackground.sortingLayerID = TopBackground.sortingLayerID;
                TopInfoBackground.sortingOrder = TopBackground.sortingOrder + 1;

                TopInfoBackground.gameObject.SetActive(false);
            }
        }

    }

}