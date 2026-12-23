using System;
using HarmonyLib;
using TownOfPancake.Templates;
using UnityEngine;
using UnityEngine.UI;

namespace TownOfPancake
{
    [HarmonyPatch(typeof(MainMenuManager))]
    public class MainMenuManagerPatch
    {
        private static SimpleButton discordButton;
        public static SimpleButton UpdateButton { get; private set; }
        private static SimpleButton gitHubButton;
        private static SimpleButton topInfoButton;

        [HarmonyPatch(nameof(MainMenuManager.Start))]
        [HarmonyPostfix]
        [HarmonyPriority(Priority.Normal)]
        public static void StartPostfix(MainMenuManager __instance)
        {
            Transform creditsButton = null;

            foreach (var transform in __instance.transform.root.GetComponentsInChildren<Transform>(true))
            {
                if (transform.name == "CreditsButton")
                {
                    creditsButton = transform;
                    break;
                }
            }

            RemoveVanillaElements(creditsButton);

            SimpleButton.SetBase(__instance.quitButton);

            // Replace vanilla Credits button.
            if (SimpleButton.IsNullOrDestroyed(topInfoButton) && creditsButton != null)
            {
                var parent = creditsButton.parent;
                var position = creditsButton.localPosition;
                var scale = new Vector2(2.2f, 0.5f);

                topInfoButton = CreateButton(
                    "TOPInfoButton",
                    position,
                    new(255, 173, 117, byte.MaxValue),
                    new(255, 200, 160, byte.MaxValue),
                    () =>
                    {
                        // TODO: Add TOP Info action.
                    },
                    "TOP Info",
                    scale,
                    parent: parent
                );
            }

            if (SimpleButton.IsNullOrDestroyed(discordButton))
            {
                discordButton = CreateButton(
                    "DiscordButton",
                    new(0f, -2.5f, 1f),
                    new(88, 101, 242, byte.MaxValue),
                    new(148, 161, byte.MaxValue, byte.MaxValue),
                    () => Application.OpenURL(Main.DiscordInviteUrl),
                    "Discord",
                    isActive: Main.ShowDiscordButton
                );
            }

            if (SimpleButton.IsNullOrDestroyed(gitHubButton))
            {
                gitHubButton = CreateButton(
                    "GitHubButton",
                    new(2f, -2.5f, 1f),
                    new(153, 153, 153, byte.MaxValue),
                    new(209, 209, 209, byte.MaxValue),
                    () => Application.OpenURL(
                        "https://github.com/PanCaKePanCaKee/TownOfPanCaKe"
                    ),
                    "GitHub"
                );
            }

            if (SimpleButton.IsNullOrDestroyed(UpdateButton))
            {
                UpdateButton = CreateButton(
                    "UpdateButton",
                    new(-2f, -2.5f, 0.1f),
                    new(0, 202, 255, byte.MaxValue),
                    new(60, 255, 255, byte.MaxValue),
                    () =>
                    {
                        UpdateButton.Button.gameObject.SetActive(false);
                        ModUpdater.StartUpdate(ModUpdater.downloadUrl);
                    },
                    $"{Translator.GetString("updateButton")}\n{ModUpdater.latestTitle}",
                    new(2.5f, 1f),
                    isActive: false
                );
            }

#if RELEASE
            var howToPlayButton = __instance.howToPlayButton;
            var freeplayButton = howToPlayButton.transform.parent.Find("FreePlayButton");

            if (freeplayButton != null)
            {
                freeplayButton.gameObject.SetActive(false);
            }

            howToPlayButton.transform.SetLocalX(0);
#endif
        }

        private static void RemoveVanillaElements(Transform creditsButton)
        {
            // Hide the vanilla RightPanel frame.
            var rightPanel = GameObject.Find("RightPanel");

            if (rightPanel != null)
            {
                var renderer = rightPanel.GetComponent<SpriteRenderer>();

                if (renderer != null)
                    renderer.enabled = false;
            }

            // Hide ScreenCover visuals.
            var screenCover = rightPanel != null
                ? rightPanel.transform.Find("ScreenCover")
                : null;

            if (screenCover != null)
            {
                foreach (var renderer in screenCover.GetComponentsInChildren<Renderer>(true))
                    renderer.enabled = false;
            }

            // Hide the vanilla MainUI tint.
            var mainUI = GameObject.Find("MainUI");

            var tint = mainUI != null
                ? mainUI.transform.Find("Tint")
                : null;

            if (tint != null)
                tint.gameObject.SetActive(false);

            // Hide the confirmed vanilla submenu elements.
            var maskedBlackScreen = mainUI != null
                ? mainUI.transform.Find("AspectScaler/RightPanel/MaskedBlackScreen")
                : null;

            if (maskedBlackScreen != null)
            {
                string[] paths =
                {
                    "GameModeButtons/Divider",
                    "GameModeButtons/Header",
                    "AccountButtons/Header",
                    "AccountButtons/Divider"
                };

                foreach (string path in paths)
                {
                    var target = maskedBlackScreen.Find(path);

                    if (target == null)
                        continue;

                    foreach (var renderer in target.GetComponentsInChildren<Renderer>(true))
                        renderer.enabled = false;

                    foreach (var graphic in target.GetComponentsInChildren<Graphic>(true))
                        graphic.enabled = false;
                }
            }

            // Hide the vanilla Credits button.
            if (creditsButton != null)
                creditsButton.gameObject.SetActive(false);
        }

        private static SimpleButton CreateButton(
            string name,
            Vector3 localPosition,
            Color32 normalColor,
            Color32 hoverColor,
            Action action,
            string label,
            Vector2? scale = null,
            bool isActive = true,
            Transform parent = null)
        {
            var button = new SimpleButton(
                parent != null ? parent : CredentialsPatch.TohLogo.transform,
                name,
                localPosition,
                normalColor,
                hoverColor,
                action,
                label,
                isActive
            );

            if (scale.HasValue)
                button.Scale = scale.Value;

            var spriteRenderers =
                button.Button.GetComponentsInChildren<SpriteRenderer>(true);

            foreach (var renderer in spriteRenderers)
            {
                renderer.sortingLayerID = CredentialsPatch.TohLogo.sortingLayerID;
                renderer.sortingOrder = CredentialsPatch.TohLogo.sortingOrder + 1;
            }

            button.Label.sortingLayerID = CredentialsPatch.TohLogo.sortingLayerID;
            button.Label.sortingOrder = CredentialsPatch.TohLogo.sortingOrder + 1;

            return button;
        }

        // Hide the logo and its child buttons when opening a submenu.
        [HarmonyPatch(nameof(MainMenuManager.OpenGameModeMenu))]
        [HarmonyPatch(nameof(MainMenuManager.OpenOnlineMenu))]
        [HarmonyPatch(nameof(MainMenuManager.OpenEnterCodeMenu))]
        [HarmonyPatch(nameof(MainMenuManager.ClickBackOnline))]
        [HarmonyPatch(nameof(MainMenuManager.OpenAccountMenu))]
        [HarmonyPatch(nameof(MainMenuManager.OpenCredits))]
        [HarmonyPostfix]
        public static void OpenMenuPostfix()
        {
            if (CredentialsPatch.TohLogo != null)
                CredentialsPatch.TohLogo.gameObject.SetActive(false);
        }

        // Restore the logo when the menu resets.
        [HarmonyPatch(nameof(MainMenuManager.ResetScreen))]
        [HarmonyPostfix]
        public static void ResetScreenPostfix()
        {
            if (CredentialsPatch.TohLogo != null)
                CredentialsPatch.TohLogo.gameObject.SetActive(true);
        }
    }
}