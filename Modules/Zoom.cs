using System.Collections.Generic;
using HarmonyLib;
using UnityEngine;

namespace TownOfPancake;

[HarmonyPatch(typeof(HudManager), nameof(HudManager.Update))]
public static class Zoom
{
    private const float DefaultZoom = 3.0f;
    private const float MinZoom = 3.0f;
    private const float MaxZoom = 18.0f;

    private const float ZoomStep = 1.5f;
    private const float ZoomSpeed = 10.0f;

    private static float TargetZoom = DefaultZoom;

    private static readonly Dictionary<Transform, Vector3> OriginalScales = new();

    public static void Postfix()
    {
        if (Camera.main == null)
        {
            ResetLobbyScale();
            return;
        }

        if (PlayerControl.LocalPlayer == null)
        {
            ResetZoom();
            return;
        }

        bool canZoom =
            PlayerControl.LocalPlayer.CanMove &&
            (
                (GameStates.IsInGame &&
                 !GameStates.IsMeeting &&
                 PlayerControl.LocalPlayer.Data.IsDead)
                || GameStates.IsLobby
            );

        if (!canZoom)
        {
            ResetZoom();
            return;
        }

        if (Input.mouseScrollDelta.y > 0)
            TargetZoom = Mathf.Max(MinZoom, TargetZoom / ZoomStep);

        if (Input.mouseScrollDelta.y < 0 &&
            (PlayerControl.LocalPlayer.Data.IsDead || GameStates.IsLobby))
        {
            TargetZoom = Mathf.Min(MaxZoom, TargetZoom * ZoomStep);
        }

        float zoomFactor = 1f - Mathf.Exp(-ZoomSpeed * Time.deltaTime);

        float newZoom = Mathf.Lerp(
            Camera.main.orthographicSize,
            TargetZoom,
            zoomFactor
        );

        ApplyZoom(newZoom);

        if (GameStates.IsLobby)
            UpdateLobbyScale();
    }

    private static void ApplyZoom(float size)
    {
        if (Camera.main != null)
            Camera.main.orthographicSize = size;

        if (HudManager.Instance?.UICamera != null)
            HudManager.Instance.UICamera.orthographicSize = size;

        ReanchorHud();
        UpdateShadowQuad();
    }

    private static void ReanchorHud()
    {
        if (HudManager.Instance == null)
            return;

        var aspects = HudManager.Instance.GetComponentsInChildren<AspectPosition>(true);

        foreach (var aspect in aspects)
        {
            if (aspect != null)
                aspect.AdjustPosition();
        }
    }

    private static void SaveScale(Transform target)
    {
        if (target != null && !OriginalScales.ContainsKey(target))
            OriginalScales[target] = target.localScale;
    }

    private static void UpdateLobbyScale()
    {
        if (GameStartManager.Instance == null || Camera.main == null)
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


    private static Vector3? OriginalShadowScale;

    private static void UpdateShadowQuad()
    {
        var shadowQuad = DestroyableSingleton<HudManager>.Instance?.ShadowQuad;

        if (shadowQuad == null || Camera.main == null)
            return;

        OriginalShadowScale ??= shadowQuad.transform.localScale;

        float zoomScale = Camera.main.orthographicSize / DefaultZoom;
        shadowQuad.transform.localScale = OriginalShadowScale.Value * zoomScale;


    }

    private static void ResetZoom()
    {
        TargetZoom = DefaultZoom;

        ApplyZoom(DefaultZoom);
        ResetLobbyScale();
    }

    public static void OnFixedUpdate()
    {
        UpdateShadowQuad();
    }
}