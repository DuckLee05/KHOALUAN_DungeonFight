// ============================================================================
// CHỨC NĂNG: NHẬN BÀI VÀ RƯƠNG
// ============================================================================

using System.Collections;
using System.Linq;
using UnityEngine;
using UnityEngine.UI;
using PaperFight.Realtime;

namespace PaperFight.Unity
{
    public sealed partial class ActionGame
    {

        // ---------------- KHAI BÁO VÀ DỮ LIỆU CẦN DÙNG ----------------
        bool cardAcquiring;

        float cardRevealTime;

        int cardRevealVersion;


        RectTransform cardRevealLayer, revealCard;

        Image revealGlow;

        Text revealTitle;


        // ---------------- ĐIỀU KIỆN VÀ XỬ LÝ CHÍNH ----------------
        // Tổng quan: Áp dụng ngay tác dụng của một lá hỗ trợ.
        // Luồng xử lý: Game phát tiếng nếu có âm thanh, áp dụng lá id cho người nhận rồi cập nhật máu và giáp của lượt chơi; nếu trận đang có, game cập nhật cả trong trận.
        // Gọi HeroWeapon trong GameAudio.cs.
        // Gọi Apply trong SupportPickup.cs.
        // Gọi CurrentShopBuyer trong ActionGame.Shop.cs.
        // Gọi Get trong SkillCatalog.cs.
        void ApplySupportPickup(string id)
        {
            if (gameAudio)
                gameAudio.HeroWeapon(id);
            var receiver = CurrentShopBuyer();
            SupportPickup.Apply(Skills.Get(id), receiver);
            hp = receiver.Hp;
            runShield = receiver.Shield;
            if (battle != null)
            {
                battle.Hp = hp;
                battle.Shield = runShield;
            }
        }

        V2 StarterCardPosition => roomGeometry.Center + new V2(1.35f, .9f);

        // Tổng quan: Cho dùng phím tương tác khi player đứng gần lá úp chưa nhận.
        bool NearStarterCard() => currentNode?.HasStarterCards == true && battle != null &&
            roomGeometry != null && !inCorridor && V2.Distance(battle.Player, StarterCardPosition) < 1.65f;

        // Tổng quan: Rút đúng một lá thường ngẫu nhiên khi bấm lá úp hoặc dùng phím tương tác.
        // Luồng xử lý: Chọn đều trong nhóm kỹ năng tier 1 có thể trang bị, tạo một bản riêng, điền ô trống nếu có rồi lưu.
        // Gọi ForPlayer và NewCopy trong SkillCatalog.cs, IsUnlocked trong SkillEquipment.cs,
        // SyncEquippedSkills trong ActionGame.SkillDeck.cs, SaveRunCheckpoint trong ActionGame.Save.cs.
        void ClaimStarterCard()
        {
            if (currentNode?.HasStarterCards != true || battle == null || inCorridor ||
                paused || transitioning || cinematicActive || battle.HasUltimateMotion)
                return;

            var options = Skills.ForPlayer().Where(skill => skill.Tier == 1 && !SupportPickup.IsPickup(skill)).ToArray();
            string id = Skills.NewCopy(options[rewardRng.Next(options.Length)].Id);
            currentNode.MarkStarterCardClaimed();
            pool.Add(id);
            for (int slot = 0; slot < loadout.Length; slot++)
            {
                if (loadout[slot] != null || !SkillEquipment.IsUnlocked(slot, unlockedSlots))
                    continue;
                loadout[slot] = id;
                slotBounce[1 + slot / SkillEquipment.SlotsPerGroup] = .42f;
                break;
            }
            SyncEquippedSkills();
            DrawStation();
            SaveRunCheckpoint();
            ShowCardAcquisition(id);
        }

        // Tổng quan: Bắt đầu màn hình nhận một lá kỹ năng.
        // Luồng xử lý: Nếu id không hợp lệ, game không làm gì. Nếu hợp lệ, game dọn bảng cũ, tạm dừng và bắt đầu chuẩn bị hình hiện thẻ.
        // Gọi Clear trong UiFactory.cs.
        // Gọi Exists trong SkillCatalog.cs.
        void ShowCardAcquisition(string id)
        {
            if (!Skills.Exists(id))
                return;
            UiFactory.Clear(overlay);
            cardAcquiring = true;
            paused = true;
            cardRevealTime = Time.unscaledTime;
            int version = ++cardRevealVersion;
            StartCoroutine(PrepareCardReveal(id, version));
        }

        // Tổng quan: Đóng màn hình nhận thẻ và tiếp tục chơi.
        // Gọi ResumeScreen trong ActionGame.ScreenHelpers.cs.
        void DismissCardAcquisition()
        {
            if (!cardAcquiring || Time.unscaledTime - cardRevealTime < .4f)
                return;
            cardAcquiring = false;
            cardRevealVersion++;
            ResumeScreen();
        }


        // ---------------- GIAO DIỆN, ÂM THANH VÀ HIỆU ỨNG ----------------
        // Tổng quan: Vẽ duy nhất một mặt sau thẻ ở phòng đầu và cho bấm trực tiếp.
        // Gọi ById trong RealtimeAssets.cs, ShowSprite trong ActionGame.Assets.cs.
        void DrawStarterCard(RectTransform parent)
        {
            if (currentNode?.HasStarterCards != true)
                return;

            var point = ScreenPoint(StarterCardPosition);
            var card = ShowSprite("Face-down starting card", parent, RealtimeAssets.ById("ui.card-back"),
                point.x - FloorCardWidth * .5f, point.y - FloorCardHeight * .5f, FloorCardWidth, FloorCardHeight);
            card.raycastTarget = true;
            var button = card.gameObject.AddComponent<Button>();
            button.targetGraphic = card;
            button.onClick.AddListener(ClaimStarterCard);
        }

        // Tổng quan: Chuẩn bị và giữ sẵn bảng hiện thẻ mới, ánh sáng và lời nhắc đóng.
        void EnsureCardRevealView()
        {
            if (cardRevealLayer)
                return;
            cardRevealLayer = UiFactory.Rect("Reusable card reveal", root, 0, 0, 1920, 1080);
            UiFactory.Fill(cardRevealLayer);
            var c = cardRevealLayer.gameObject.AddComponent<Canvas>();
            c.overrideSorting = true;
            c.sortingOrder = 450;
            cardRevealLayer.gameObject.AddComponent<GraphicRaycaster>();
            var shade = UiFactory.Panel("Card reveal darkness", cardRevealLayer, 0, 0, 1920, 1080, new Color(0, 0, 0, .88f));
            var dismiss = shade.gameObject.AddComponent<Button>();
            dismiss.targetGraphic = shade;
            dismiss.transition = Selectable.Transition.None;
            dismiss.onClick.AddListener(DismissCardAcquisition);
            revealGlow = ShowSprite("Card reward light", cardRevealLayer, RealtimeAssets.Sprite("Realtime/UI/card-reward-burst"), 560, 140, 800, 800);
            revealGlow.color = new Color(1, 1, 1, .95f);
            revealGlow.rectTransform.pivot = new Vector2(.5f, .5f);
            revealGlow.rectTransform.anchoredPosition = new Vector2(960, -540);
            revealTitle = UiFactory.Label("New skill title", cardRevealLayer, "NEW SKILL", 610, 144, 700, 70, 45, Color.white, TextAnchor.MiddleCenter);
            UiFactory.Label("Dismiss card reveal", cardRevealLayer, "CLICK ANYWHERE TO CONTINUE", 610, 830, 700, 48, 24, Color.white, TextAnchor.MiddleCenter);
            foreach (var graphic in cardRevealLayer.GetComponentsInChildren<Graphic>())
                graphic.raycastTarget = graphic == shade;
            cardRevealLayer.gameObject.SetActive(false);
        }

        // Tổng quan: Ẩn màn hình hiện thẻ mới.
        // Luồng xử lý: Nếu cardRevealLayer đã có, game ẩn lớp đó.
        void HideCardRevealView()
        {
            if (cardRevealLayer)
                cardRevealLayer.gameObject.SetActive(false);
        }

        // Tổng quan: Chuẩn bị nội dung và hình ảnh cho thẻ vừa nhận.
        // Luồng xử lý: Game chờ tải ảnh của id và dừng nếu cảnh nhận thẻ đã bị hủy. Khi còn hợp lệ, game điền tên, mô tả, độ hiếm, hình và nhãn của lá, chọn tiêu đề phù hợp rồi hiện màn hình và bắt đầu chuyển động thẻ.
        // Gọi SkillCard trong ActionGame.SkillCard.cs để dùng đúng hình và cấp của bản sao.
        // Gọi BaseId và Get trong SkillCatalog.cs.
        IEnumerator PrepareCardReveal(string id, int version)
        {
            var request = Resources.LoadAsync<Texture2D>(RealtimeAssets.SkillIconPath(id));
            if (!request.isDone)
                yield return request;
            if (!cardAcquiring || version != cardRevealVersion)
                yield break;
            EnsureCardRevealView();
            var skill = Skills.Get(id);
            if (revealCard)
            {
                revealCard.gameObject.SetActive(false);
                Destroy(revealCard.gameObject);
            }
            revealCard = SkillCard(cardRevealLayer, skill, 810, 335, 300, 410);
            revealCard.pivot = new Vector2(.5f, .5f);
            revealCard.anchoredPosition = new Vector2(960, -540);
            foreach (var graphic in revealCard.GetComponentsInChildren<Graphic>(true))
                graphic.raycastTarget = false;

            revealTitle.text = skill.Shape == SkillShape.Buff ? "SUPPORT ACTIVATED" : "NEW SKILL";
            revealCard.localScale = Vector3.one * 2.4f;
            revealGlow.rectTransform.localRotation = Quaternion.identity;
            cardRevealTime = Time.unscaledTime;
            cardRevealLayer.gameObject.SetActive(true);
            cardRevealLayer.SetAsLastSibling();
            yield return CardRevealAnimation(revealCard, revealGlow, version);
        }

        // Tổng quan: Tạo chuyển động cho thẻ và ánh sáng khi nhận lá.
        // Luồng xử lý: Game cho thẻ thu về kích thước bình thường, đồng thời xoay và làm ánh sáng phập phồng. Chuyển động tiếp tục khi màn nhận thẻ còn hoạt động và chưa bị thay thế.
        IEnumerator CardRevealAnimation(RectTransform card, Image glow, int version)
        {
            yield return null;
            float start = Time.realtimeSinceStartup;
            while (card && cardAcquiring && version == cardRevealVersion)
            {
                float t = Time.realtimeSinceStartup - start;
                float scale = t < .22f ? Mathf.Lerp(2.4f, 1.12f, t / .22f) : t < .40f ? Mathf.Lerp(1.12f, 1, (t - .22f) / .18f) : 1;
                card.localScale = Vector3.one * scale;
                glow.rectTransform.localRotation = Quaternion.Euler(0, 0, t * 8);
                glow.rectTransform.localScale = Vector3.one * (1 + .08f * Mathf.Sin(t * 3));
                yield return null;
            }
        }
    }
}
