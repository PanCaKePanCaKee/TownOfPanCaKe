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

        private static bool topInfoMenuOpen;

        [HarmonyPatch(nameof(MainMenuManager.Start))]
        [HarmonyPostfix]
        [HarmonyPriority(Priority.Normal)]
        public static void StartPostfix(MainMenuManager __instance)
        {
            Transform root = __instance.transform.root;
            Transform creditsButton = FindTransform(root, "CreditsButton");

            RemoveVanillaElements(__instance, creditsButton);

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
                    OpenTopInfoMenu,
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

            // Initial TOP Info menu state.
            CloseTopInfoMenu();

#if RELEASE
            var howToPlayButton = __instance.howToPlayButton;
            var freeplayButton = howToPlayButton.transform.parent.Find("FreePlayButton");

            if (freeplayButton != null)
                freeplayButton.gameObject.SetActive(false);

            howToPlayButton.transform.SetLocalX(0);
#endif
        }

        private static Transform FindTransform(Transform root, string name)
        {
            if (root == null)
                return null;

            foreach (var transform in root.GetComponentsInChildren<Transform>(true))
            {
                if (transform.name == name)
                    return transform;
            }

            return null;
        }

        private static void RemoveVanillaElements(
            MainMenuManager instance,
            Transform creditsButton = null)
        {
            if (instance == null)
                return;

            Transform root = instance.transform.root;

            // Find MainUI inside this MainMenuManager hierarchy.
            Transform mainUI = FindTransform(root, "MainUI");

            if (mainUI == null)
            {
                Debug.LogWarning("[TownOfPancake] Could not find MainUI.");
            }

            // Find the RightPanel belonging to this MainUI.
            Transform rightPanel = mainUI != null
                ? mainUI.Find("AspectScaler/RightPanel")
                : null;

            if (rightPanel == null)
            {
                Debug.LogWarning("[TownOfPancake] Could not find MainUI/AspectScaler/RightPanel.");
            }

            // Hide the vanilla RightPanel frame.
            if (rightPanel != null)
            {
                var renderer = rightPanel.GetComponent<SpriteRenderer>();

                if (renderer != null)
                    renderer.enabled = false;
            }

            // Hide ScreenCover visuals without disabling its GameObject.
            Transform screenCover = rightPanel != null
                ? rightPanel.Find("ScreenCover")
                : null;

            if (screenCover != null)
            {
                DisableVisualComponents(screenCover);
            }

            // Hide the vanilla MainUI tint.
            Transform tint = mainUI != null
                ? mainUI.Find("Tint")
                : null;

            if (tint != null)
            {
                tint.gameObject.SetActive(false);
            }

            // Find the vanilla submenu elements.
            Transform maskedBlackScreen = rightPanel != null
                ? rightPanel.Find("MaskedBlackScreen")
                : null;

            if (maskedBlackScreen == null)
            {
                Debug.LogWarning(
                    "[TownOfPancake] Could not find MainUI/AspectScaler/RightPanel/MaskedBlackScreen."
                );
            }
            else
            {
                // Only hide these specific elements.
                // Their GameObjects and parent groups remain active.
                string[] paths =
                {
                    "GameModeButtons/Divider",
                    "GameModeButtons/Header",
                    "AccountButtons/Header",
                    "AccountButtons/Divider"
                };

                foreach (string path in paths)
                {
                    Transform target = maskedBlackScreen.Find(path);

                    if (target == null)
                    {
                        Debug.LogWarning(
                            $"[TownOfPancake] Could not find vanilla UI element: {path}"
                        );

                        continue;
                    }

                    DisableVisualComponents(target);
                }
            }

            // Hide the vanilla Credits button.
            if (creditsButton == null)
                creditsButton = FindTransform(root, "CreditsButton");

            if (creditsButton != null)
                creditsButton.gameObject.SetActive(false);
        }

        private static void DisableVisualComponents(Transform target)
        {
            if (target == null)
                return;

            foreach (var renderer in target.GetComponentsInChildren<Renderer>(true))
                renderer.enabled = false;

            foreach (var graphic in target.GetComponentsInChildren<Graphic>(true))
                graphic.enabled = false;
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
        public static void OpenMenuPostfix(MainMenuManager __instance)
        {
            CloseTopInfoMenu();

            if (CredentialsPatch.TohLogo != null)
                CredentialsPatch.TohLogo.gameObject.SetActive(false);

            RemoveVanillaElements(__instance);
        }

        // Reapply hidden vanilla elements when the menu resets.
        [HarmonyPatch(nameof(MainMenuManager.ResetScreen))]
        [HarmonyPostfix]
        public static void ResetScreenPostfix(MainMenuManager __instance)
        {
            CloseTopInfoMenu();

            if (CredentialsPatch.TohLogo != null)
                CredentialsPatch.TohLogo.gameObject.SetActive(false);

            if (CredentialsPatch.TopBackground != null)
                CredentialsPatch.TopBackground.gameObject.SetActive(true);

            RemoveVanillaElements(__instance);
        }

        public static void OpenTopInfoMenu()
        {
            if (topInfoMenuOpen)
            {
                CloseTopInfoMenu();
                return;
            }

            topInfoMenuOpen = true;

            if (CredentialsPatch.TohLogo != null)
                CredentialsPatch.TohLogo.gameObject.SetActive(true);

            if (CredentialsPatch.TopInfoBackground != null)
                CredentialsPatch.TopInfoBackground.gameObject.SetActive(true);

            if (!SimpleButton.IsNullOrDestroyed(discordButton))
                discordButton.Button.gameObject.SetActive(true);

            if (!SimpleButton.IsNullOrDestroyed(gitHubButton))
                gitHubButton.Button.gameObject.SetActive(true);
        }

        public static void CloseTopInfoMenu()
        {
            topInfoMenuOpen = false;

            if (CredentialsPatch.TohLogo != null)
                CredentialsPatch.TohLogo.gameObject.SetActive(false);

            if (CredentialsPatch.TopInfoBackground != null)
                CredentialsPatch.TopInfoBackground.gameObject.SetActive(false);

            if (!SimpleButton.IsNullOrDestroyed(discordButton))
                discordButton.Button.gameObject.SetActive(false);

            if (!SimpleButton.IsNullOrDestroyed(gitHubButton))
                gitHubButton.Button.gameObject.SetActive(false);
        }
    }
}