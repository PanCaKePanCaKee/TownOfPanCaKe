using System;
using System.Collections.Generic;
using HarmonyLib;
using UnityEngine;

namespace TownOfPancake;

[HarmonyPatch(typeof(HudManager), nameof(HudManager.Update))]
public static class Zoom
{
    private static bool ResetButtons;

    private const float DefaultZoom = 3.0f;
    private const float MinZoom = 3.0f;
    private const float MaxZoom = 18.0f;

    private const float ZoomStep = 1.5f;
    private const float ZoomSpeed = 10.0f;

    private static float TargetZoom = DefaultZoom;

    private static readonly Dictionary<Transform, Vector3> OriginalScales = new();

    public static void Postfix()
    {
        if (Camera.main == null || PlayerControl.LocalPlayer == null)
            return;

        bool canZoom =
            (GameStates.IsInGame && !GameStates.IsMeeting &&
             PlayerControl.LocalPlayer.Data.IsDead)
            || GameStates.IsLobby;

        if (!canZoom)
        {
            TargetZoom = DefaultZoom;
            SetZoomSize(reset: true);
            return;
        }

        if (Camera.main.orthographicSize > DefaultZoom)
            ResetButtons = true;

        if (Input.mouseScrollDelta.y > 0)
            TargetZoom = Mathf.Max(MinZoom, TargetZoom / ZoomStep);

        if (Input.mouseScrollDelta.y < 0 &&
            (PlayerControl.LocalPlayer.Data.IsDead || GameStates.IsLobby))
        {
            TargetZoom = Mathf.Min(MaxZoom, TargetZoom * ZoomStep);
        }

        float zoomFactor = 1f - Mathf.Exp(-ZoomSpeed * Time.deltaTime);

        Camera.main.orthographicSize = Mathf.Lerp(
            Camera.main.orthographicSize,
            TargetZoom,
            zoomFactor
        );

        if (HudManager.Instance?.UICamera != null)
        {
            HudManager.Instance.UICamera.orthographicSize =
                Camera.main.orthographicSize;
        }

        if (GameStates.IsLobby)
            UpdateLobbyScale();

        UpdateShadowQuad();
    }

    private static void SaveScale(Transform target)
    {
        if (target != null && !OriginalScales.ContainsKey(target))
            OriginalScales[target] = target.localScale;
    }

    private static void UpdateLobbyScale()
    {
        if (GameStartManager.Instance == null)
            return;

        var manager = GameStartManager.Instance;

        SaveScale(manager.StartButton?.transform);
        SaveScale(manager.EditButton?.transform);

        float scale = DefaultZoom / Camera.main.orthographicSize;

        foreach (var entry in OriginalScales)
        {
            if (entry.Key != null)
                entry.Key.localScale = entry.Value * scale;
        }
    }

    private static void ResetLobbyScale()
    {
        foreach (var entry in OriginalScales)
        {
            if (entry.Key != null)
                entry.Key.localScale = entry.Value;
        }

        OriginalScales.Clear();
    }

    private static void UpdateShadowQuad()
    {
        DestroyableSingleton<HudManager>.Instance?.ShadowQuad?.gameObject
            ?.SetActive(
                Mathf.Approximately(Camera.main.orthographicSize, DefaultZoom)
                && PlayerControl.LocalPlayer.IsAlive()
            );
    }

    private static void SetZoomSize(bool reset = false)
    {
        if (reset)
        {
            TargetZoom = DefaultZoom;

            Camera.main.orthographicSize = DefaultZoom;

            if (HudManager.Instance?.UICamera != null)
                HudManager.Instance.UICamera.orthographicSize = DefaultZoom;

            if (HudManager.Instance?.Chat != null)
                HudManager.Instance.Chat.transform.localScale = Vector3.one;

            if (GameStates.IsMeeting && MeetingHud.Instance != null)
                MeetingHud.Instance.transform.localScale = Vector3.one;

            ResetLobbyScale();
        }

        UpdateShadowQuad();

        if (ResetButtons)
        {
            ResolutionManager.ResolutionChanged.Invoke(
                (float)Screen.width / Screen.height,
                Screen.width,
                Screen.height,
                Screen.fullScreen
            );

            ResetButtons = false;
        }
    }

    public static void OnFixedUpdate()
    {
        if (Camera.main == null || PlayerControl.LocalPlayer == null)
            return;

        UpdateShadowQuad();
    }
}