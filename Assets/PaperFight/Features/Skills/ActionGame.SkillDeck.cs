// ============================================================================
// CHỨC NĂNG: BÀI VÀ DÃY KỸ NĂNG
// ============================================================================

using System.Collections;
using UnityEngine.InputSystem.UI;
using UnityEngine.InputSystem;
using System;
using System.Collections.Generic;
using System.Linq;
using PaperFight.Realtime;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.EventSystems;

namespace PaperFight.Unity
{

    // === ActionGame ===
    public sealed partial class ActionGame
    {

        // ---------------- KHAI BÁO VÀ DỮ LIỆU CẦN DÙNG ----------------
        readonly List<string> pool = new List<string>();

        bool deckOpen;
        Image deckPortrait, deckPortraitRing;

        string deckSelectedSkill;

        // Tổng quan: Cho biết người chơi có thể đổi trang bị kỹ năng lúc này không.
        // Luồng xử lý: Game yêu cầu có trận và người chơi đang ở hành lang, phòng đã dọn, chưa có phòng hiện tại hoặc phòng không phải phòng chiến đấu.
        // Gọi IsCombat trong RoomContent.cs.
        bool CanEditDeck => battle != null && (inCorridor || roomCleared || currentNode == null || !RoomCombat.IsCombat(currentNode.type));


        // ---------------- ĐIỀU KIỆN VÀ XỬ LÝ CHÍNH ----------------
        // Tổng quan: Chọn màu dùng cho người chơi trên giao diện.
        // Luồng xử lý: Game dùng màu trắng trung tính.
        static Color PlayerColor() => Color.white;

        // Tổng quan: Chọn màu theo bậc của kỹ năng.
        // Luồng xử lý: Game dùng đỏ cho ulti, vàng cho bài thường bậc 3 trở lên, tím cho bậc 2 và xanh cho các bậc còn lại.
        static Color TierColor(Skill skill) => skill.Ultimate ? new Color32(150, 39, 51, 255) : skill.Tier >= 3 ? new Color32(177, 124, 33, 255) : skill.Tier == 2 ? new Color32(100, 56, 137, 255) : new Color32(34, 77, 117, 255);

        // Tổng quan: Trang bị hoặc đổi chỗ một lá kỹ năng.
        // Luồng xử lý: Nếu chưa được sửa bộ bài hoặc việc đặt lá không hợp lệ, game dừng. Nếu đặt được, game cập nhật kỹ năng trong trận, lưu và vẽ lại màn hình.
        // Gọi Equip trong SkillEquipment.cs.
        void EquipDeckCopy(string id, int slot, int source)
        {
            if (!CanEditDeck || !(SkillEquipment.Equip(loadout, id, slot, unlockedSlots, pool, source)))
                return;
            SyncEquippedSkills();
            DrawDeck();
        }

        // Tổng quan: Đặt một thẻ ulti từ kho vào duy nhất ô chiêu cuối.
        // Luồng xử lý: Lá cũ vẫn trong kho; giữ lượng nạp đang có trong giới hạn 100.
        // Gọi EquipUltimate trong ArenaBattle.PulsedUltimates.cs, SaveRunCheckpoint trong ActionGame.Save.cs.
        void EquipUltimateCard(string id)
        {
            if (!CanEditDeck || id == ultimate || !Skills.IsUltimate(id) || !pool.Contains(id))
                return;
            float charge = battle.UltimateCharge;
            ultimate = id;
            battle.EquipUltimate(id);
            battle.UltimateCharge = Mathf.Clamp(charge, 0, ArenaBattle.BaseUltimateCharge);
            SaveRunCheckpoint();
            RenderHud();
            DrawDeck();
        }

        // Tổng quan: Gỡ một lá khỏi ô trang bị.
        // Luồng xử lý: Nếu chưa được sửa bộ bài hoặc source không phải ô hợp lệ, game dừng. Nếu hợp lệ, game để trống ô đó, cập nhật trận và vẽ lại màn hình.
        void UnequipDeckCopy(int source)
        {
            if (!CanEditDeck || source < 0 || source >= loadout.Length)
                return;
            loadout[source] = null;
            SyncEquippedSkills();
            DrawDeck();
        }

        // Tổng quan: Đồng bộ trang bị vừa thay đổi với trận và lưu lượt chơi.
        // Luồng xử lý: Nếu có trận, game cập nhật từng ô khác trước, đưa thời gian hồi của ô đó về 0 và đặt lại dãy tương ứng. Sau đó game cập nhật giao diện trận và lưu.
        // Gọi RenderHud trong ActionGame.Hud.cs.
        // Gọi SaveRunCheckpoint trong ActionGame.Save.cs.
        // Gọi ResetCombo trong ArenaBattle.Combos.cs.
        void SyncEquippedSkills()
        {
            if (battle != null)
                for (int i = 0; i < SkillEquipment.SlotCount; i++)
                    if (battle.Loadout[i] != loadout[i])
                    {
                        battle.Loadout[i] = loadout[i];
                        battle.Cooldowns[i] = 0;
                        battle.ResetCombo(i / SkillEquipment.SlotsPerGroup);
                    }

            RenderHud();
            SaveRunCheckpoint();
        }

        // Tổng quan: Mở màn hình người chơi và bộ kỹ năng.
        // Luồng xử lý: Nếu đang chuyển cảnh, rolling đang bật hoặc ở menu, game không mở. Nếu không, game bỏ lựa chọn cũ, tạm dừng và vẽ màn hình bộ kỹ năng.
        void ShowPool()
        {
            if (cinematicActive || rolling || page == Page.Menu)
                return;
            deckSelectedSkill = null;
            playerReserveScroll = null;
            deckOpen = true;
            paused = true;
            DrawDeck();
        }

        // Tổng quan: Nhận thao tác đánh thường, dùng dãy bài và chiêu cuối trong trận.
        // Luồng xử lý: Game kiểm tra con trỏ có ở trên giao diện hay không, đọc các nút đã gán, làm sáng ô được bấm rồi giao yêu cầu đánh cho trận đấu.
        // Gọi Pressed, UsesMouse, Held trong RealtimeBindings.cs.
        // Gọi PressSkillButton trong ActionGame.PlayerFeedback.cs.
        // Gọi UseUltimate, UseBasic trong ArenaBattle.Casting.cs.
        // Gọi UseCombo trong ArenaBattle.Combos.cs.
        void ReadAttackInput()
        {
            if (battle.HasUltimateMotion)
                return;
            {
                bool overUi = EventSystem.current != null && EventSystem.current.IsPointerOverGameObject();
                if (bindings.Pressed(ActionRole.Ultimate) && !(overUi && bindings.UsesMouse(ActionRole.Ultimate)) && battle.UseUltimate())
                {
                    PressSkillButton(3);
                    return;
                }

                if (!overUi && bindings.Pressed(ActionRole.Basic))
                    PressSkillButton(0);
                for (int i = 0; i < 2; i++)
                {
                    var role = (ActionRole)((int)ActionRole.Skill1 + i);
                    if (bindings.Pressed(role) && !(overUi && bindings.UsesMouse(role)))
                    {
                        if (battle.UseCombo(i))
                        {
                            PressSkillButton(i + 1);
                            return;
                        }
                    }
                }

                if (!overUi && (bindings.Pressed(ActionRole.Basic) || bindings.Held(ActionRole.Basic) && battle.ActiveId == null && battle.QueuedId == null))
                    battle.UseBasic();
            }
        }


        // ---------------- GIAO DIỆN, ÂM THANH VÀ HIỆU ỨNG ----------------
        // Tổng quan: Tạo nút mở màn hình người chơi và bộ kỹ năng.
        // Luồng xử lý: Game đặt ảnh đầu Player trong vòng tròn, ghi PLAYER bên trong và TAB ở dưới nút. Bấm nút sẽ mở bộ kỹ năng.
        // Gọi ShowSprite trong ActionGame.Assets.cs.
        // Gọi Portrait trong NinjaSprites.cs và ById trong RealtimeAssets.cs.
        // Gọi Panel, InkPanelSkin, Label trong UiFactory.cs.
        void BuildDeckButton(Transform parent)
        {
            const float playerButtonX = 1394;
            var target = UiFactory.Panel("Player button", parent, playerButtonX, 22, 115, 118, Color.white);
            target.sprite = UiFactory.InkPanelSkin();
            target.type = Image.Type.Sliced;
            target.pixelsPerUnitMultiplier = 2.5f;
            var portraitLayer = UiFactory.Rect("Player portrait and rim", target.transform, 24.5f, 9, 66, 66);
            var portraitMask = UiFactory.Panel("Player portrait mask", portraitLayer, 0, 0, 66, 66, Color.white);
            portraitMask.sprite = circle;
            portraitMask.raycastTarget = false;
            portraitMask.gameObject.AddComponent<Mask>().showMaskGraphic = false;
            deckPortrait = ShowSprite("Player head", portraitMask.transform, NinjaSprites.Portrait(), 0, 0, 66, 66);
            deckPortraitRing = ShowSprite("Player portrait ring", portraitLayer, RealtimeAssets.ById("ui.skill"), 0, 0, 66, 66);
            UiFactory.Label("Player label", target.transform, "PLAYER", 12, 79, 91, 23, 16, Ink, TextAnchor.MiddleCenter);
            var key = UiFactory.Label("Player key", parent, "TAB", playerButtonX, 142, 115, 30, 21, Ink, TextAnchor.MiddleCenter);
            key.fontStyle = FontStyle.Bold;
            var button = target.gameObject.AddComponent<Button>();
            button.targetGraphic = target;
            button.onClick.AddListener(ShowPool);
        }

        // Tổng quan: Vẽ lại màn hình bộ kỹ năng của người chơi.
        // Luồng xử lý: Game chuyển sang bước dựng màn hình người chơi.
        // Gọi DrawPlayerScreen trong ActionGame.PlayerScreen.cs.
        void DrawDeck() => DrawPlayerScreen();

        // Tổng quan: Tạo một lá kỹ năng có thể xem chi tiết và tùy chọn kéo thả.
        // Luồng xử lý: Game tạo thẻ của id và cho phép bấm để xem chi tiết. Nếu draggable được chọn, game chuẩn bị bản hình mờ đi theo chuột khi kéo và ghi nhớ ô nguồn sourceSlot.
        // Gọi SkillCard trong ActionGame.SkillCard.cs.
        // Gọi OpenPlayerSkillDetails trong ActionGame.PlayerScreen.cs.
        // Gọi Get trong SkillCatalog.cs.
        RectTransform DeckCard(Transform parent, string id, float x, float y, float width, float height, bool draggable, int sourceSlot = -1)
        {
            var card = SkillCard(parent, Skills.Get(id), x, y, width, height);
            var hit = card.gameObject.AddComponent<Image>();
            hit.color = Color.clear;
            var button = card.gameObject.AddComponent<Button>();
            button.targetGraphic = hit;
            button.onClick.AddListener(() => OpenPlayerSkillDetails(id, sourceSlot));
            if (draggable)
            {
                var drag = card.gameObject.AddComponent<SkillDeckDrag>();
                drag.SkillId = id;
                drag.SourceSlot = sourceSlot;
                drag.CreateGhost = () =>
                {
                    var ghost = SkillCard(root, Skills.Get(id), 0, 0, 145, 197);
                    ghost.name = "Dragged skill card";
                    ghost.pivot = new Vector2(.5f, .5f);
                    var group = ghost.gameObject.AddComponent<CanvasGroup>();
                    group.blocksRaycasts = false;
                    group.alpha = .85f;
                    return ghost;
                };
            }

            return card;
        }
    }


    // === SkillDeckDrag ===
    public sealed class SkillDeckDrag : MonoBehaviour, IBeginDragHandler, IDragHandler, IEndDragHandler
    {

        // ---------------- KHAI BÁO VÀ DỮ LIỆU CẦN DÙNG ----------------
        public string SkillId;

        public int SourceSlot = -1;

        public Func<RectTransform> CreateGhost;

        RectTransform ghost;


        // ---------------- ĐIỀU KIỆN VÀ XỬ LÝ CHÍNH ----------------
        // Tổng quan: Bắt đầu kéo một lá kỹ năng.
        // Luồng xử lý: Game tạo hình thẻ đi theo chuột nếu có cách tạo, rồi đặt hình đó tại vị trí bắt đầu kéo.
        public void OnBeginDrag(PointerEventData e)
        {
            ghost = CreateGhost?.Invoke();
            if (ghost)
                ghost.position = e.position;
        }

        // Tổng quan: Di chuyển hình thẻ trong lúc kéo.
        // Luồng xử lý: Nếu hình kéo đang có, game đưa nó theo vị trí chuột trong e.
        public void OnDrag(PointerEventData e)
        {
            if (ghost)
                ghost.position = e.position;
        }

        // Tổng quan: Dọn hình thẻ khi người chơi thả chuột.
        // Luồng xử lý: Game xóa hình kéo nếu có rồi bỏ thông tin hình đó.
        public void OnEndDrag(PointerEventData e)
        {
            if (ghost)
                Destroy(ghost.gameObject);
            ghost = null;
        }

        // Tổng quan: Dọn hình thẻ nếu phần kéo bị ẩn hoặc ngừng hoạt động.
        // Luồng xử lý: Game xóa hình kéo nếu có rồi bỏ thông tin hình đó.
        void OnDisable()
        {
            if (ghost)
                Destroy(ghost.gameObject);
            ghost = null;
        }
    }


    // === SkillDeckDrop ===
    public sealed class SkillDeckDrop : MonoBehaviour, IDropHandler
    {

        // ---------------- KHAI BÁO VÀ DỮ LIỆU CẦN DÙNG ----------------
        public Action<string> Drop;

        public Action<string, int> DropCopy;


        // ---------------- ĐIỀU KIỆN VÀ XỬ LÝ CHÍNH ----------------
        // Tổng quan: Xử lý một lá kỹ năng được thả vào vùng nhận.
        // Luồng xử lý: Game tìm thẻ đang được kéo; nếu có, game chuyển mã lá và ô nguồn cho các bước nhận lá đã được gắn vào vùng đó.
        public void OnDrop(PointerEventData e)
        {
            var card = e.pointerDrag ? e.pointerDrag.GetComponent<SkillDeckDrag>() : null;
            if (card != null)
            {
                Drop?.Invoke(card.SkillId);
                DropCopy?.Invoke(card.SkillId, card.SourceSlot);
            }
        }

    }
}
