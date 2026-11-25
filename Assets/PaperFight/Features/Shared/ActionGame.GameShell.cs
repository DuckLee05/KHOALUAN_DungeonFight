// ============================================================================
// CHỨC NĂNG: KHUNG HIỂN THỊ DÙNG CHUNG
// ============================================================================

using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using PaperFight.Realtime;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.UI;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace PaperFight.Unity
{
    public sealed partial class ActionGame
    {
        // ---------------- GIAO DIỆN DÙNG CHUNG ----------------
        // Tổng quan: Chuẩn bị nơi dựng màn hình của game.
        // Luồng xử lý: Tìm khung giao diện và bộ nhận thao tác. Nếu thiếu thì tạo mới, sau đó căn theo kích thước thiết kế và dựng nền giấy.
        // Gọi Panel, Fill, Rect trong UiFactory.cs.
        void BuildGameCanvas()
        {
            canvas = FindAnyObjectByType<Canvas>();
            if (!canvas)
            {
                var go = new GameObject("Action Canvas", typeof(RectTransform), typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
                canvas = go.GetComponent<Canvas>();
                canvas.renderMode = RenderMode.ScreenSpaceOverlay;
                var scaler = go.GetComponent<CanvasScaler>();
                scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
                scaler.referenceResolution = new Vector2(1920, 1080);
                scaler.matchWidthOrHeight = .5f;
            }

            if (!FindAnyObjectByType<EventSystem>())
                new GameObject("EventSystem", typeof(EventSystem), typeof(InputSystemUIInputModule));
            var canvasScaler = canvas.GetComponent<CanvasScaler>();
            if (canvasScaler)
            {
                canvasScaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
                canvasScaler.referenceResolution = new Vector2(1920, 1080);
                canvasScaler.screenMatchMode = CanvasScaler.ScreenMatchMode.Expand;
            }

            var backdrop = UiFactory.Panel("Viewport paper", canvas.transform, 0, 0, 1920, 1080, Paper);
            UiFactory.Fill(backdrop.rectTransform);
            backdrop.raycastTarget = false;
            root = UiFactory.Rect("Free movement game", canvas.transform, 0, 0, 1920, 1080);
            root.anchorMin = root.anchorMax = root.pivot = new Vector2(.5f, .5f);
            root.anchoredPosition = Vector2.zero;
            UiFactory.Panel("Paper", root, 0, 0, 1920, 1080, Paper).raycastTarget = false;
        }

        // Tổng quan: Chuẩn bị các lớp chữ, menu và bảng phủ.
        // Luồng xử lý: Game tạo lớp chữ sát thương phía trên trận, lớp menu chính và lớp dùng cho các bảng như Pause và Settings.
        // Gọi Rect, Fill trong UiFactory.cs.
        void BuildGameScreenLayers()
        {
            combatFx = UiFactory.Rect("Damage labels", root, 0, 0, 1920, 1080);
            UiFactory.Fill(combatFx);
            combatFx.gameObject.AddComponent<Canvas>();
            menuRoot = UiFactory.Rect("Main menu page", root, 0, 0, 1920, 1080);
            UiFactory.Fill(menuRoot);
            overlay = UiFactory.Rect("Screens", root, 0, 0, 1920, 1080);
            UiFactory.Fill(overlay);
        }
    }
}
