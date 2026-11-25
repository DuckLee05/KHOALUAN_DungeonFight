// ============================================================================
// CHỨC NĂNG: ĐIỀU HÀNH GAME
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
    public sealed partial class ActionGame : MonoBehaviour
    {

        // ---------------- KHAI BÁO VÀ DỮ LIỆU CẦN DÙNG ----------------
        bool transitioning;

        bool rolling;

        enum Page
        {
            Menu = 0,
            Battle = 5,
            Reward = 6,
            Victory = 7,
            Defeat = 8
        }

        static readonly Color Paper = new Color32(243, 234, 213, 255), Ink = new Color32(39, 48, 44, 255), Red = new Color32(183, 69, 59, 255), Blue = new Color32(77, 124, 159, 255), Gold = new Color32(217, 164, 70, 255), Moss = new Color32(51, 90, 70, 255), Violet = new Color32(118, 81, 150, 255);

        const float BoardX = 0, BoardY = 0, Unit = 96;

        Canvas canvas;

        RectTransform root, board, actors, arenaFx, combatFx, overlay, skillBar, menuRoot;

        ArenaBattle battle;

        ArenaRng rollRng, rewardRng, shopRng, roomRng;

        RoomGeometry roomGeometry;

        RealtimeBindings bindings;

        string[] loadout, rewardOffer, shopOffer;

        string ultimate;

        Page page;

        int room, hp = 100, gold;

        int flowVersion;

        float worldDelta, playerDelta;


        // ---------------- TRÌNH TỰ ĐIỀU HÀNH ----------------
        // Tổng quan: Chuẩn bị điều khiển, âm thanh và giao diện khi game bắt đầu.
        // Luồng xử lý: Game tải cài đặt và phím, chuẩn bị âm thanh, tạo khu vực giao diện và bộ nhận thao tác nếu chưa có. Sau đó game dựng bàn đấu, thanh thông tin, các lớp hiệu ứng và màn hình, chuẩn bị cảnh chết cùng dấu ngắm, tải trước hình cần thiết rồi hiện menu và đặt tên game.
        // Gọi BuildArena trong ActionGame.Presentation.cs.
        // Gọi Initialize trong GameAudio.cs.
        // Gọi BuildCombatHelpers trong ActionGame.CombatHelpers.cs.
        // Gọi Attach trong DungeonBranding.cs.
        // Gọi BuildHud, BuildSkillBar trong ActionGame.Hud.cs.
        // Gọi ShowMenu trong ActionGame.Menus.cs.
        // Gọi PreparePlayerDeath trong ActionGame.PlayerDeath.cs.
        // Gọi PrepareLowHealthEdge trong ActionGame.LowHealth.cs.
        // Gọi BuildAimCursor trong ActionGame.Cursor.cs.
        // Gọi Load, ApplyGraphics trong GamePreferences.cs.
        // Gọi Load trong RealtimeBindings.cs.
        // Gọi WarmPresentationAssets trong ActionGame.PresentationWarmup.cs.
        // Gọi BuildGameCanvas, BuildGameScreenLayers trong ActionGame.GameShell.cs.
        void Awake()
        {
            InputSystem.settings.updateMode = InputSettings.UpdateMode.ProcessEventsInDynamicUpdate;
            preferences = GamePreferences.Load();
            preferences.ApplyGraphics();
            gameAudio = gameObject.AddComponent<GameAudio>();
            gameAudio.Initialize(preferences);
            bindings = RealtimeBindings.Load();
            BuildGameCanvas();
            BuildArena();
            BuildHud();
            BuildSkillBar();
            BuildGameScreenLayers();
            PreparePlayerDeath();
            PrepareLowHealthEdge();
            BuildAimCursor();
            BuildCombatHelpers();
            StartCoroutine(WarmPresentationAssets());
            ShowMenu();
            DungeonBranding.Attach(this);
        }
    }
}
