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
    public sealed partial class ActionGame
    {

        // ---------------- TRÌNH TỰ ĐIỀU HÀNH ----------------
        // Tổng quan: Cập nhật các phần hiển thị và phản hồi ở cuối mỗi khung hình.
        // Luồng xử lý: Nếu đang chuyển cảnh, nhận thẻ hoặc phát cảnh chết, game chỉ cập nhật dấu ngắm. Các lúc khác, game cập nhật phản hồi chiến đấu, dấu ngắm, phần hỗ trợ hiển thị, trạm, kỹ năng và lời nhắc tương tác.
        // Gọi UpdateCombatFeedback trong ActionGame.CombatFeedback.cs.
        // Gọi RenderCombatHelpers trong ActionGame.CombatHelpers.cs.
        // Gọi AnimateSkillHud trong ActionGame.Hud.cs.
        // Gọi RenderAimCursor trong ActionGame.Cursor.cs.
        // Gọi AnimatePlayerFeedback trong ActionGame.PlayerFeedback.cs.
        // Gọi UpdateInteractionPrompt trong ActionGame.RoomInteractions.cs.
        // Gọi RenderStationPresentation trong ActionGame.Stations.cs.
        void LateUpdate()
        {
            if (testingOverlay)
                return;
            if (cinematicActive || cardAcquiring || deathActive)
            {
                RenderAimCursor();
                return;
            }

            UpdateCombatFeedback(worldDelta);
            RenderAimCursor();
            RenderCombatHelpers();
            RenderStationPresentation();
            AnimateSkillHud(Time.unscaledDeltaTime);
            AnimatePlayerFeedback(Time.unscaledDeltaTime);
            UpdateInteractionPrompt();
        }

        // Tổng quan: Nhận thao tác người chơi và cập nhật trận theo từng khung hình.
        // Luồng xử lý: Game cập nhật các hiệu ứng giao diện trước, rồi tạm dừng phần điều khiển khi đang phát cảnh hoặc nhận thẻ. Khi đổi phím, game nhận phím hoặc chuột mới; ngoài ra game xử lý Escape, mở bản đồ hoặc bộ bài và tương tác với cửa hàng, trạm hay cổng. Trong trận đang chơi, game đọc hướng đi, ngắm, lướt và dùng các đòn theo nút đã gán, đồng thời tránh dùng nút chuột khi đang trỏ lên giao diện theo từng thao tác. Sau đó game cập nhật trận, sự kiện, vàng rơi và hình ảnh; nếu thua, thắng phòng hoặc đi qua cửa thì chuyển sang bước tương ứng.
        // Gọi RenderArena trong ActionGame.ActorRendering.cs.
        // Gọi WorldPitch trong GameAudio.cs.
        // Gọi PortalIsClosest, InteractWithPortal trong ActionGame.BossPortal.cs.
        // Gọi ProcessEvents trong ActionGame.CombatEvents.cs.
        // Gọi OnRoomCleared trong ActionGame.Run.cs.
        // Gọi TryTraversalExit, LeaveRoom trong ActionGame.Traversal.cs.
        // Gọi ShowUpgradeRoom trong ActionGame.Forge.cs.
        // Gọi Tick trong ArenaBattle.cs.
        // Gọi AnimateMoney trong ActionGame.GoldHud.cs.
        // Gọi UpdateGroundLoot trong ActionGame.Loot.cs.
        // Gọi AnimateHealth, RenderHud trong ActionGame.Hud.cs.
        // Gọi ShowRunMap trong ActionGame.Map.cs.
        // Gọi TogglePause trong ActionGame.Pause.cs.
        // Gọi BeginPlayerDeath trong ActionGame.PlayerDeath.cs.
        // Gọi AdvanceDamageShake trong ActionGame.DamageShake.cs.
        // Gọi AdvanceLowHealthEdge trong ActionGame.LowHealth.cs.
        // Gọi ReadMovementInput, RenderAimCursor trong ActionGame.Cursor.cs.
        // Gọi AnimateDashTrail trong ActionGame.DashTrail.cs.
        // Gọi ReadBindingChange, ShowSettings, CloseSettings trong ActionGame.Settings.cs.
        // Gọi Pressed trong RealtimeBindings.cs.
        // Gọi ResumeScreen trong ActionGame.ScreenHelpers.cs.
        // Gọi CommitShopItem trong ActionGame.Shop.cs.
        // Gọi ShowPool, ReadAttackInput trong ActionGame.SkillDeck.cs.
        // Gọi NearStation, TryInteract trong ActionGame.RoomInteractions.cs.
        void Update()
        {
            PresentationClock.WorldScale = page == Page.Battle || page == Page.Defeat || page == Page.Victory ? 0 : 1;
            worldDelta = playerDelta = 0;
            if (ReadTestingShortcut())
                return;
            AnimateHealth(Time.unscaledDeltaTime);
            AnimateMoney(Time.unscaledDeltaTime);
            AnimateDashTrail(Time.unscaledDeltaTime);
            AdvanceDamageShake(Time.unscaledDeltaTime);
            AdvanceLowHealthEdge();
            if (deathActive)
                return;
            if (cinematicActive)
                return;
            if (cardAcquiring)
                return;
            if (rebindRole >= 0)
            {
                ReadBindingChange();
                return;
            }

            if (Keyboard.current != null && Keyboard.current.escapeKey.wasPressedThisFrame)
            {
                if (deckOpen)
                {
                    ResumeScreen();
                    return;
                }
                else if (forgeTalking)
                {
                    ResumeScreen();
                    return;
                }
                else if (skillLibraryOpen)
                {
                    ShowSettings();
                    return;
                }
                else if (settingsOpen)
                {
                    CloseSettings();
                    return;
                }
                else if (shopOpen)
                {
                    shopOpen = false;
                    ResumeScreen();
                }
                else if (page == Page.Reward)
                    return;
                else
                    TogglePause();
            }

            if (page == Page.Battle && Time.frameCount > interactionOpenedFrame && bindings.Pressed(ActionRole.Interact))
            {
                if (shopOpen && StationDialogActive)
                {
                    CommitShopItem();
                    return;
                }

                if (forgeTalking && StationDialogActive)
                {
                    forgeTalking = false;
                    ShowUpgradeRoom();
                    return;
                }
            }

            if (page == Page.Battle && battle != null && !settingsOpen && !skillLibraryOpen && !shopOpen && !forgeTalking)
            {
                if (Keyboard.current != null && Keyboard.current.mKey.wasPressedThisFrame)
                {
                    if (mapOpen)
                        ResumeScreen();
                    else if (!paused)
                        ShowRunMap();
                    return;
                }

                if (Keyboard.current != null && Keyboard.current.tabKey.wasPressedThisFrame)
                {
                    if (deckOpen)
                        ResumeScreen();
                    else if (!paused)
                        ShowPool();
                    return;
                }
            }

            if (page != Page.Battle || paused || battle == null)
                return;
            if (!battle.HasUltimateMotion && bindings.Pressed(ActionRole.Interact) && !inCorridor)
            {
                if (PortalIsClosest())
                {
                    InteractWithPortal();
                    return;
                }

                if (stationRoot && NearStation())
                {
                    TryInteract();
                    if (paused || page != Page.Battle)
                        return;
                }
            }

            ReadMovementInput();

            ReadAttackInput();

            playerDelta = Mathf.Min(Time.unscaledDeltaTime, .1f);
            worldDelta = playerDelta * battle.UltimateWorldScale;
            PresentationClock.WorldScale = playerDelta > 0 ? worldDelta / playerDelta : 1;
            if (gameAudio)
                gameAudio.WorldPitch(playerDelta > 0 ? worldDelta / playerDelta : 1);
            battle.Tick(playerDelta);

            ProcessEvents();
            UpdateGroundLoot(worldDelta);
            RenderArena();
            RenderHud();
            RenderAimCursor();
            if (battle.Lost && !transitioning)
            {
                BeginPlayerDeath();
                return;
            }

            if (battle.Won && !roomCleared && !battle.HasUltimateMotion)
                OnRoomCleared();
            if (!battle.HasUltimateMotion && TryTraversalExit(out var exitSide) && !transitioning)
            {
                LeaveRoom(exitSide);
                return;
            }
        }
    }
}
