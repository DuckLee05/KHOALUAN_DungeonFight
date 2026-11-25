// ============================================================================
// CHỨC NĂNG: BÀI VÀ DÃY KỸ NĂNG
// ============================================================================

using System;
using System.Linq;
using PaperFight.Realtime;
using UnityEngine;
using UnityEngine.UI;

namespace PaperFight.Unity
{
    public sealed partial class ActionGame
    {

        // ---------------- KHAI BÁO VÀ DỮ LIỆU CẦN DÙNG ----------------
        RectTransform playerScreenPanel, playerDetailPopup;

        ScrollRect playerReserveScroll;

        const float PlayerScreenWidth = 1820, PlayerScreenHeight = 1000, PlayerScreenSplit = 1295;


        // ---------------- GIAO DIỆN, ÂM THANH VÀ HIỆU ỨNG ----------------
        // Tổng quan: Tạo một khung trang trí trên màn hình người chơi.
        // Luồng xử lý: Game đặt khung theo name, vị trí và kích thước đã cho, rồi dùng hình viền mực.
        // Gọi Panel, InkPanelSkin trong UiFactory.cs.
        Image PlayerFrame(string name, Transform parent, float x, float y, float width, float height)
        {
            var frame = UiFactory.Panel(name, parent, x, y, width, height, Color.white);
            frame.sprite = UiFactory.InkPanelSkin();
            frame.type = Image.Type.Sliced;
            frame.pixelsPerUnitMultiplier = 3;
            return frame;
        }

        // Tổng quan: Dựng màn hình người chơi và trang bị kỹ năng.
        // Luồng xử lý: Game giữ vị trí cuộn của bộ dự trữ rồi dựng lại thông tin máu, đòn cơ bản, hai dãy kỹ năng, chiêu cuối và các lá còn dự trữ. Những ô đã mở nhận thao tác thả lá; game cho cuộn các lá dự trữ và hiện nút đóng.
        // Gọi ForgedName trong ActionGame.Forge.cs.
        // Gọi Label trong RealtimeBindings.cs.
        // Gọi ShowSprite, DrawAssetPreview trong ActionGame.Assets.cs.
        // Gọi Modal, ResumeScreen trong ActionGame.ScreenHelpers.cs.
        // Gọi Sprite trong RealtimeAssets.cs.
        // Gọi Clear, Rect, Label, Line, Panel, Button trong UiFactory.cs.
        // Gọi EquipDeckCopy, UnequipDeckCopy, DeckCard trong ActionGame.SkillDeck.cs.
        // Gọi DamageAmount trong ArenaBattle.SkillProgress.cs.
        // Gọi BasicFor trong SkillCatalog.cs.
        // Gọi IsUnlocked, Reserve trong SkillEquipment.cs.
        void DrawPlayerScreen()
        {
            float reservePosition = playerReserveScroll ? playerReserveScroll.verticalNormalizedPosition : 1;
            UiFactory.Clear(overlay);
            playerDetailPopup = null;
            var panel = Modal("PLAYER", "", PlayerScreenWidth, PlayerScreenHeight);
            playerScreenPanel = panel;
            var heading = panel.GetComponentsInChildren<Text>().First(t => t.name == "Title");
            heading.fontSize = 34;
            heading.rectTransform.anchoredPosition = new Vector2(30, -35);
            heading.rectTransform.sizeDelta = new Vector2(PlayerScreenWidth - 60, 45);
            PlayerFrame("Player equipment chamber", panel, 48, 115, PlayerScreenSplit - 66, 787).raycastTarget = false;
            PlayerFrame("Player reserve chamber", panel, PlayerScreenSplit + 18, 115, PlayerScreenWidth - PlayerScreenSplit - 66, 787).raycastTarget = false;
            var badge = UiFactory.Rect("Player unlockedSlots badge", panel, 91, 227, 220, 45);
            UiFactory.Label("Player unlockedSlots", badge, "SLOTS " + unlockedSlots + " / 8", 0, 0, 220, 37, 27, Ink, TextAnchor.MiddleCenter);
            UiFactory.Line(badge, new Vector2(30, 43), new Vector2(190, 43), Ink, 2);
            ShowSprite("Player character", panel, NinjaSprites.Get(NinjaSprites.Idle), 80, 310, 230, 275);
            UiFactory.Label("Player name", panel, "Player".ToString().ToUpperInvariant(), 50, 599, 300, 42, 29, Ink, TextAnchor.MiddleCenter);
            UiFactory.Label("Player health", panel, "HP " + (battle?.Hp ?? hp) + " / " + maxHp, 72, 646, 255, 34, 23, Ink, TextAnchor.MiddleCenter);
            var basic = Skills.BasicFor();
            var basicHost = UiFactory.Rect("Player basic attack", panel, 113, 688, 170, 195);
            var basicBack = UiFactory.Panel("Basic attack orb", basicHost, 26, 0, 118, 118, Color.white);
            basicBack.sprite = circle;
            var basicArt = UiFactory.Rect("Basic attack art", basicHost, 48, 22, 74, 74);
            DrawAssetPreview(basicArt, "skill:" + basic.Id, 74, 74);
            var basicRing = UiFactory.Panel("Basic attack ink ring", basicHost, 26, 0, 118, 118, Color.white);
            basicRing.sprite = RealtimeAssets.Sprite("Realtime/UI/skill-ring");
            basicRing.raycastTarget = false;
            int basicDamage = battle?.DamageAmount(basic) ?? basic.Damage;
            UiFactory.Label("Basic attack current damage", basicHost, "BASIC [" + bindings.Label(ActionRole.Basic) + "]\n" + basicDamage + (basic.Hits > 1 ? " × " + basic.Hits : "") + " DMG", -22, 131, 214, 60, 21, Ink, TextAnchor.MiddleCenter);
            PlayerArrow(panel, new Vector2(324, 537), new Vector2(394, 306));
            PlayerArrow(panel, new Vector2(324, 537), new Vector2(373, 560));
            PlayerArrow(panel, new Vector2(324, 537), new Vector2(382, 814));
            for (int group = 0; group < 2; group++)
            {
                float y = 242 + group * 244;
                UiFactory.Label("Chain heading " + group, panel, "SKILL " + (group + 1) + " [" + bindings.Label(group == 0 ? ActionRole.Skill1 : ActionRole.Skill2) + "]", 373, y - 45, 815, 32, 22, Ink);
                for (int order = 0; order < SkillEquipment.SlotsPerGroup; order++)
                {
                    int slot = group * SkillEquipment.SlotsPerGroup + order;
                    float x = 345 + order * 224;
                    var host = PlayerSkillCircle(panel, "Equipment slot " + slot, loadout[slot], x, y, 138, SkillEquipment.IsUnlocked(slot, unlockedSlots), slot);
                    if (SkillEquipment.IsUnlocked(slot, unlockedSlots))
                    {
                        var drop = host.gameObject.AddComponent<SkillDeckDrop>();
                        drop.DropCopy = (id, source) => EquipDeckCopy(id, slot, source);
                    }

                    if (order < SkillEquipment.SlotsPerGroup - 1)
                        PlayerArrow(panel, new Vector2(x + 178, y + 69), new Vector2(x + 246, y + 69));
                }
            }

            var ultimateSlot = PlayerSkillCircle(panel, "Player ultimate", ultimate, 345, 745, 138, true, -1);
            ultimateSlot.gameObject.AddComponent<SkillDeckDrop>().DropCopy = (id, source) => EquipUltimateCard(id);
            UiFactory.Label("Ultimate heading", panel, "ULTIMATE [" + bindings.Label(ActionRole.Ultimate) + "]", 590, 762, 605, 36, 24, Ink);
            UiFactory.Label("Equipped ultimate", panel, ultimate == null ? "—" : ForgedName(ultimate), 590, 810, 605, 60, 21, Ink);
            UiFactory.Label("Reserve title", panel, "INVENTORY", PlayerScreenSplit + 42, 146, 414, 40, 23, Ink, TextAnchor.MiddleCenter);
            var viewport = UiFactory.Panel("Player reserve viewport", panel, PlayerScreenSplit + 42, 201, PlayerScreenWidth - PlayerScreenSplit - 116, 664, Color.clear);
            viewport.gameObject.AddComponent<RectMask2D>();
            var reserve = SkillEquipment.Reserve(pool, loadout);
            reserve.AddRange(pool.Where(id => id != ultimate && Skills.IsUltimate(id)));
            int rows = Math.Max(1, (reserve.Count + 1) / 2);
            float rowHeight = 256;
            var content = UiFactory.Rect("Reserve cards", viewport.transform, 0, 0, viewport.rectTransform.rect.width, Mathf.Max(664, rows * rowHeight));
            var scroll = viewport.gameObject.AddComponent<ScrollRect>();
            playerReserveScroll = scroll;
            scroll.viewport = viewport.rectTransform;
            scroll.content = content;
            scroll.horizontal = false;
            scroll.vertical = true;
            scroll.scrollSensitivity = 100;
            scroll.movementType = ScrollRect.MovementType.Clamped;
            content.anchoredPosition = new Vector2(0, (content.rect.height - 664) * (1 - reservePosition));
            var remove = viewport.gameObject.AddComponent<SkillDeckDrop>();
            remove.DropCopy = (id, source) => UnequipDeckCopy(source);
            for (int i = 0; i < reserve.Count; i++)
            {
                string id = reserve[i];
                float x = 11 + (i % 2) * 199, y = (i / 2) * rowHeight;
                DeckCard(content, id, x, y, 176, 240, CanEditDeck);
            }

            UiFactory.Button(panel, "CLOSE", PlayerScreenWidth * .5f - 160, 924, 320, 44, ResumeScreen, true, true);
        }

        // Tổng quan: Vẽ mũi tên nối các phần trên màn hình người chơi.
        // Luồng xử lý: Game vẽ đường từ from đến to rồi thêm hai nét ở đầu để tạo mũi tên.
        // Gọi Line trong UiFactory.cs.
        static void PlayerArrow(Transform parent, Vector2 from, Vector2 to)
        {
            UiFactory.Line(parent, from, to, Ink, 2);
            var d = (to - from).normalized;
            var side = new Vector2(-d.y, d.x);
            UiFactory.Line(parent, to, to - d * 12 + side * 6, Ink, 2);
            UiFactory.Line(parent, to, to - d * 12 - side * 6, Ink, 2);
        }

        // Tổng quan: Tạo một ô kỹ năng tròn trên màn hình người chơi.
        // Luồng xử lý: Game chọn màu và nội dung theo lá id cùng trạng thái unlocked, hiện thứ tự nếu là ô trong dãy và cho bấm xem chi tiết. Nếu ô có lá và được phép sửa bộ bài, game cho kéo lá sang nơi khác.
        // Gọi ForgedName trong ActionGame.Forge.cs.
        // Gọi DrawAssetPreview trong ActionGame.Assets.cs.
        // Gọi SkillCard trong ActionGame.SkillCard.cs.
        // Gọi Sprite trong RealtimeAssets.cs.
        // Gọi Rect, Panel, Label trong UiFactory.cs.
        // Gọi TierColor trong ActionGame.SkillDeck.cs.
        // Gọi Get trong SkillCatalog.cs.
        RectTransform PlayerSkillCircle(Transform parent, string name, string id, float x, float y, float size, bool unlocked, int source)
        {
            const float hostWidth = 180;
            var host = UiFactory.Rect(name, parent, x, y, hostWidth, size + 60);
            float left = (hostWidth - size) * .5f;
            var back = UiFactory.Panel("Skill orb", host, left, 0, size, size, !unlocked ? new Color(.72f, .72f, .70f) : id != null ? TierColor(Skills.Get(id)) : Color.white);
            back.sprite = circle;
            var art = UiFactory.Rect("Full skill illustration", host, left + size * .17f, size * .17f, size * .66f, size * .66f);
            if (id != null)
                DrawAssetPreview(art, "skill:" + id, art.rect.width, art.rect.height);
            else
            {
                string state = !unlocked ? "LOCKED" : source < 0 ? "ULTIMATE" : "EMPTY";
                var label = UiFactory.Label("Slot state", host, state, left + size * .06f, 0,
                    size * .88f, size, size < 150 ? 19 : 23, Ink, TextAnchor.MiddleCenter);
                label.horizontalOverflow = HorizontalWrapMode.Overflow;
                label.raycastTarget = false;
            }
            var ring = UiFactory.Panel("Player ink skill ring", host, left, 0, size, size, Color.white);
            ring.sprite = RealtimeAssets.Sprite("Realtime/UI/skill-ring");
            ring.raycastTarget = false;
            if (source >= 0)
            {
                var label = UiFactory.Label("Chain order", host, (source % SkillEquipment.SlotsPerGroup + 1) + " · " + (id != null ? ForgedName(id) : unlocked  ? "EMPTY" : "LOCKED"), 0, size + 9, hostWidth, 48, 20, Ink, TextAnchor.MiddleCenter);
                label.resizeTextForBestFit = true;
                label.resizeTextMinSize = 16;
                label.resizeTextMaxSize = 20;
            }

            var hit = host.gameObject.AddComponent<Image>();
            hit.color = Color.clear;
            var button = host.gameObject.AddComponent<Button>();
            button.targetGraphic = back;
            button.onClick.AddListener(() => OpenPlayerSkillDetails(id ?? (source < 0 ? ultimate : null), source < 0 ? -2 : source));
            if (source >= 0 && id != null && CanEditDeck)
            {
                var drag = host.gameObject.AddComponent<SkillDeckDrag>();
                drag.SkillId = id;
                drag.SourceSlot = source;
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

            return host;
        }

        // Tổng quan: Đóng bảng xem chi tiết kỹ năng.
        // Luồng xử lý: Nếu bảng đang có, game ẩn và xóa bảng rồi bỏ thông tin kỹ năng đang chọn.
        void ClosePlayerSkillDetails()
        {
            if (playerDetailPopup)
            {
                playerDetailPopup.gameObject.SetActive(false);
                Destroy(playerDetailPopup.gameObject);
            }

            playerDetailPopup = null;
            deckSelectedSkill = null;
        }

        // Tổng quan: Mở bảng chi tiết của một kỹ năng đang chọn.
        // Luồng xử lý: Nếu màn bộ bài chưa mở, chưa có bảng người chơi hoặc id không hợp lệ, game dừng. Nếu hợp lệ, game đóng bảng cũ rồi hiện thẻ, độ hiếm và thông tin nâng cấp; chiêu cuối và kỹ năng thường có nội dung chi tiết riêng.
        // Gọi IsPulsedUltimate, Description trong UltimateSkills.cs.
        // Gọi ForgedName, ForgeLevel trong ActionGame.Forge.cs.
        // Gọi SkillCard trong ActionGame.SkillCard.cs.
        // Gọi Rect, Panel, Label, Line, Button trong UiFactory.cs.
        // Gọi Exists, Get, UpgradeAmount, UpgradeCooldown, UpgradedHint trong SkillCatalog.cs.
        // Gọi TierName trong SkillEquipment.cs.
        void OpenPlayerSkillDetails(string id, int sourceSlot = -1)
        {
            if (!deckOpen || !playerScreenPanel || !Skills.Exists(id))
                return;
            ClosePlayerSkillDetails();
            deckSelectedSkill = id;
            var popupRoot = UiFactory.Rect("Player skill popup", playerScreenPanel, 0, 0, PlayerScreenWidth, PlayerScreenHeight);
            playerDetailPopup = popupRoot;
            var shade = UiFactory.Panel("Skill popup shade", popupRoot, 0, 0, PlayerScreenWidth, PlayerScreenHeight, new Color(0, 0, 0, .58f));
            var dismiss = shade.gameObject.AddComponent<Button>();
            dismiss.targetGraphic = shade;
            dismiss.transition = Selectable.Transition.None;
            dismiss.onClick.AddListener(ClosePlayerSkillDetails);
            var skill = Skills.Get(id);
            bool boss = skill.Ultimate;
            float width = boss ? 1120 : 1000, height = boss ? 854 : 744;
            var frame = PlayerFrame("Skill popup frame", popupRoot, (PlayerScreenWidth - width) * .5f, (PlayerScreenHeight - height) * .5f, width, height);
            UiFactory.Label("Inspected skill name", frame.transform, ForgedName(id).ToUpperInvariant(), 40, 31, width - 80, 53, 34, Ink, TextAnchor.MiddleCenter);
            UiFactory.Label("Inspected tier", frame.transform, SkillEquipment.TierName(skill.Tier) + (boss ? " · ULTIMATE" : " · " + "Player".ToString().ToUpperInvariant()), 40, 87, width - 80, 30, 19, Moss, TextAnchor.MiddleCenter);
            SkillCard(frame.transform, skill, 49, 145, 310, 422);
            float rx = 405, rw = width - rx - 49;
            UiFactory.Label("Popup details heading", frame.transform, boss ? "ULTIMATE" : "CARD DETAILS", rx, 149, rw, 37, 25, Ink);
            UiFactory.Line(frame.transform, new Vector2(rx, 199), new Vector2(width - 50, 199), Ink, 2);
            string text = boss ? (skill.Id == PlayerSkills.PlayerUltimateId ? "Twenty phantom dashes in 1.5 seconds. Each dash hits every enemy in the area." : UltimateSkills.Description(id)) + "\n" + Skill.UpgradeAmount(skill.Damage, ForgeLevel(id)) + (skill.Id == PlayerSkills.PlayerUltimateId ? " DMG EACH · " : " DMG · ") + Skill.UpgradeCooldown(ArenaBattle.BaseUltimateCharge, ForgeLevel(id)).ToString("0") + " CHARGE" : skill.Shape == SkillShape.Buff ? skill.UpgradedHint(ForgeLevel(id)) : skill.UpgradedHint(ForgeLevel(id)) + "\n\nCOOLDOWN  " + Skill.UpgradeCooldown(skill.Cooldown, ForgeLevel(id)).ToString("0.00") + "s\nRANGE  " + skill.Reach.ToString("0.0") + "\n" + ("OWNED COPIES  " + pool.Count(card => Skills.BaseId(card) == skill.Id)) ;
            var description = UiFactory.Label("Skill extra details", frame.transform, text, rx, 223, rw, boss ? 153 : 260, boss ? 20 : 23, Ink);
            description.resizeTextForBestFit = true;
            description.resizeTextMinSize = 19;
            description.resizeTextMaxSize = boss ? 20 : 23;
            if (boss && CanEditDeck && id != ultimate && pool.Contains(id))
                UiFactory.Button(frame.transform, "EQUIP ULTIMATE", rx, 435, rw, 55, () => EquipUltimateCard(id), true, true);
            UiFactory.Button(frame.transform, "BACK TO PLAYER", width * .5f - 180, height - 88, 360, 50, ClosePlayerSkillDetails, true, true);
        }
    }
}
