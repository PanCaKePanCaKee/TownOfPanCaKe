using System;
using HarmonyLib;
using TownOfPancake.Templates;
using UnityEngine;

namespace TownOfPancake
{
    [HarmonyPatch(typeof(MainMenuManager))]
    public class MainMenuManagerPatch
    {
        private static SimpleButton discordButton;
        public static SimpleButton UpdateButton { get; private set; }
        private static SimpleButton gitHubButton;

        [HarmonyPatch(nameof(MainMenuManager.Start))]
        [HarmonyPostfix]
        [HarmonyPriority(Priority.Normal)]
        public static void StartPostfix(MainMenuManager __instance)
        {
            SimpleButton.SetBase(__instance.quitButton);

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

        private static SimpleButton CreateButton(
            string name,
            Vector3 localPosition,
            Color32 normalColor,
            Color32 hoverColor,
            Action action,
            string label,
            Vector2? scale = null,
            bool isActive = true)
        {
            var button = new SimpleButton(
                CredentialsPatch.TohLogo.transform,
                name,
                localPosition,
                normalColor,
                hoverColor,
                action,
                label,
                isActive
            );

            if (scale.HasValue)
            {
                button.Scale = scale.Value;
            }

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
            {
                CredentialsPatch.TohLogo.gameObject.SetActive(false);
            }
        }

        // Restore the logo when the menu resets.
        [HarmonyPatch(nameof(MainMenuManager.ResetScreen))]
        [HarmonyPostfix]
        public static void ResetScreenPostfix()
        {
            if (CredentialsPatch.TohLogo != null)
            {
                CredentialsPatch.TohLogo.gameObject.SetActive(true);
            }
        }
    }
}