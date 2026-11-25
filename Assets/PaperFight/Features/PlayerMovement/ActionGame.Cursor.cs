// ============================================================================
// CHỨC NĂNG: DI CHUYỂN, NGẮM VÀ LƯỚT
// ============================================================================

using System;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem.UI;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using PaperFight.Realtime;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

namespace PaperFight.Unity
{
    public sealed partial class ActionGame
    {

        // ---------------- KHAI BÁO VÀ DỮ LIỆU CẦN DÙNG ----------------
        AimReticleGraphic aimReticle;


        // ---------------- ĐIỀU KIỆN VÀ XỬ LÝ CHÍNH ----------------
        // Tổng quan: Đổi vị trí chuột trên màn hình sang vị trí dùng trong giao diện game.
        // Luồng xử lý: Game tính vị trí screen trong khung root, có xét cách giao diện được hiển thị, rồi lấy vị trí tính từ mép của khung.
        Vector2 PointerReferencePoint(Vector2 screen)
        {
            var camera = canvas.renderMode == RenderMode.ScreenSpaceOverlay ? null : canvas.worldCamera;
            RectTransformUtility.ScreenPointToLocalPointInRectangle(root, screen, camera, out var local);
            return new Vector2(local.x - root.rect.xMin, root.rect.yMax - local.y);
        }

        // Tổng quan: Đổi điểm trong trận sang điểm trên màn hình, kể cả khi đang zoom chiêu boss.
        // Gọi ScreenPoint trong ActionGame.WorldViewTools.cs.
        Vector2 ArenaPointerPoint(V2 point) =>
            ScreenPoint(point) * board.localScale.x + new Vector2(board.anchoredPosition.x, -board.anchoredPosition.y);

        // Tổng quan: Cập nhật hướng ngắm của người chơi theo chuột.
        // Luồng xử lý: Nếu không có chuột hoặc trận, game dừng. Nếu có, game so vị trí chuột với vị trí thân người chơi và lưu hướng vào battle.ManualAim khi hai vị trí đủ cách nhau; bước tìm mục tiêu riêng hiện không chọn mục tiêu nào.
        // Gọi ScreenPoint trong ActionGame.WorldViewTools.cs.
        // Gọi V2 trong ArenaTypes.cs.
        void UpdateMouseAim()
        {
            var mouse = Mouse.current;
            if (mouse == null || battle == null)
                return;
            var screen = mouse.position.ReadValue();
            var origin = ArenaPointerPoint(battle.PlayerHurtCenter);
            var cursor = PointerReferencePoint(screen);
            var target = MouseAimTarget(cursor);
            if (target != null)
                cursor = ArenaPointerPoint(target.HurtCenter);
            var direction = new V2(cursor.x - origin.x, cursor.y - origin.y);
            if (direction.LengthSquared > .001f)
                battle.ManualAim = direction.Normalized;
        }

        // Tổng quan: Tìm mục tiêu để điều chỉnh điểm ngắm của chuột.
        // Luồng xử lý: Hiện hàm luôn trả về không có mục tiêu, nên bước này chưa chuyển điểm ngắm sang quái.
        Foe MouseAimTarget(Vector2 cursor)
        {
            return null;
        }

        // Tổng quan: Khôi phục con trỏ thông thường khi phần điều khiển này ngừng hoạt động.
        // Luồng xử lý: Game cho con trỏ hệ thống hiện lại.
        void OnDisable()
        {
            Cursor.visible = true;
        }

        // Tổng quan: Đọc hướng di chuyển, hướng ngắm và yêu cầu lướt.
        // Luồng xử lý: Game lấy bốn hướng từ phím đã gán và ngắm theo chuột. Nếu game chấp nhận cú lướt, phát tiếng lướt.
        // Gọi Effect trong GameAudio.cs.
        // Gọi Dash trong ArenaBattle.Movement.cs.
        // Gọi Held, Pressed trong RealtimeBindings.cs.
        // Gọi V2 trong ArenaTypes.cs.
        void ReadMovementInput()
        {
            battle.MoveInput = new V2((bindings.Held(ActionRole.Right) ? 1 : 0) - (bindings.Held(ActionRole.Left) ? 1 : 0), (bindings.Held(ActionRole.Down) ? 1 : 0) - (bindings.Held(ActionRole.Up) ? 1 : 0));
            UpdateMouseAim();
            if (bindings.Pressed(ActionRole.Dash) && battle.Dash())
            {
                if (gameAudio)
                    gameAudio.Effect("player_dash", gain: .45f);
            }
        }


        // ---------------- GIAO DIỆN, ÂM THANH VÀ HIỆU ỨNG ----------------
        // Tổng quan: Chuẩn bị dấu ngắm theo chuột trong giao diện.
        // Luồng xử lý: Game tạo hình dấu ngắm nhỏ, đặt chúng không cản thao tác chuột và ẩn đi cho đến khi cần.
        // Gọi Panel, Rect, Fill trong UiFactory.cs.
        void BuildAimCursor()
        {
            aimCursor = UiFactory.Panel("Aqua aim cursor", root, 0, 0, 60, 60, Color.white);
            aimCursor.enabled = false;
            aimCursor.preserveAspect = true;
            aimCursor.raycastTarget = false;
            aimCursor.gameObject.AddComponent<Canvas>();
            var shape = UiFactory.Rect("Bright mouse reticle", aimCursor.transform, 0, 0, 60, 60);
            UiFactory.Fill(shape);
            aimReticle = shape.gameObject.AddComponent<AimReticleGraphic>();
            aimReticle.raycastTarget = false;
            aimCursor.rectTransform.pivot = new Vector2(.5f, .5f);
            aimCursor.gameObject.SetActive(false);
        }

        // Tổng quan: Hiện dấu ngắm tại chuột và báo khi trỏ vào quái.
        // Luồng xử lý: Game chỉ hiện dấu ngắm riêng khi đang ở trận, không tạm dừng, không có cảnh chuyển và có chuột; lúc đó con trỏ thông thường được ẩn. Game đưa dấu theo chuột, kiểm tra quái còn sống không ẩn ở dưới dấu và đường đánh không bị chắn, rồi tăng độ sáng của dấu nếu trỏ trúng quái.
        // Gọi ClearLine trong ArenaBattle.Collision.cs.
        // Gọi SetTarget trong AimReticleGraphic.cs.
        // Gọi ScreenPoint trong ActionGame.WorldViewTools.cs.
        void RenderAimCursor()
        {
            if (!aimCursor)
                return;
            bool visible = page == Page.Battle && !paused && !cinematicActive && Mouse.current != null;
            aimCursor.gameObject.SetActive(visible);
            Cursor.visible = !visible;
            if (!visible)
                return;
            var position = Mouse.current.position.ReadValue();
            var cursor = PointerReferencePoint(position);
            aimCursor.rectTransform.anchoredPosition = new Vector2(cursor.x, -cursor.y);
            bool target = false;
            if (battle != null)
                foreach (var foe in battle.Foes)
                    if (foe.Hp > 0 && !foe.BossHidden && Vector2.Distance(cursor, ArenaPointerPoint(foe.HurtCenter)) <= foe.HurtRadius * Unit * board.localScale.x && battle.ClearLine(battle.PlayerFootprint.Center, foe.Footprint.Center))
                    {
                        target = true;
                        break;
                    }

            aimReticle.SetTarget(target);
            if (aimCursor.rectTransform.GetSiblingIndex() != root.childCount - 1)
                aimCursor.rectTransform.SetAsLastSibling();
        }
    }
}
