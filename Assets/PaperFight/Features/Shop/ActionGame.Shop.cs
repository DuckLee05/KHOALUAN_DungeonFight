// ============================================================================
// CHỨC NĂNG: CỬA HÀNG
// ============================================================================

using PaperFight.Realtime;
using System.Collections.Generic;
using UnityEngine.UI;
using UnityEngine;

namespace PaperFight.Unity
{
    public sealed partial class ActionGame
    {

        // ---------------- KHAI BÁO VÀ DỮ LIỆU CẦN DÙNG ----------------
        bool shopOpen;

        readonly Dictionary<int, List<GroundShopView>> shopFloorViews = new Dictionary<int, List<GroundShopView>>();

        int shopSelection = -1, interactionOpenedFrame;

        const float ShopInteractionRange = 1.5f;

        sealed class GroundShopView
        {

            // ---------------- KHAI BÁO VÀ DỮ LIỆU CẦN DÙNG ----------------
            public RectTransform Root;

            public Image Highlight;

            public int Slot;
        }


        // ---------------- ĐIỀU KIỆN VÀ XỬ LÝ CHÍNH ----------------
        // Tổng quan: Chuẩn bị hàng bán cho cửa hàng hiện tại.
        // Luồng xử lý: Nếu không có phòng cửa hàng, game dừng. Nếu có, game kiểm tra và tạo hàng khi cần, cập nhật danh sách hàng; nếu trước đó cửa hàng trống, game lưu lượt chơi.
        // Gọi SaveRunCheckpoint trong ActionGame.Save.cs.
        // Gọi EnsureStock trong RoomShop.cs.
        // Gọi RewardFor trong SkillCatalog.cs.
        void EnsureShopStock()
        {
            if (currentNode == null || currentNode.type != RoomType.Shop)
                return;
            bool empty = currentNode.shopOffer == null || currentNode.shopOffer.Length == 0;
            RoomShop.EnsureStock(currentNode, () => Skills.RewardFor(pool, shopRng));
            shopOffer = currentNode.shopOffer;
            if (empty)
                SaveRunCheckpoint();
        }

        // Tổng quan: Tìm vị trí một món hàng trên sàn cửa hàng.
        // Luồng xử lý: Game dùng geometry, số món trong node.shopOffer và slot để xác định vị trí món hàng.
        // Gọi MerchandisePosition trong RoomGrid.cs.
        V2 ShopFloorPosition(RoomNode node, RoomGeometry geometry, int slot)
        {
            return RoomStations.MerchandisePosition(geometry, node.shopOffer.Length, slot);
        }

        // Tổng quan: Tìm món hàng chưa bán gần người chơi nhất.
        // Luồng xử lý: Nếu không ở cửa hàng hợp lệ hoặc đang trong hành lang, game không chọn món. Nếu có thể tìm, game bỏ qua món đã bán và chọn món gần nhất trong phạm vi 1,5 đơn vị.
        // Gọi Distance trong ArenaTypes.cs.
        int NearestShopSlot()
        {
            if (currentNode == null || currentNode.type != RoomType.Shop || currentNode.shopOffer == null || battle == null || inCorridor)
                return -1;
            int best = -1;
            float distance = ShopInteractionRange;
            for (int i = 0; i < currentNode.shopOffer.Length; i++)
            {
                if ((currentNode.shopMask & (1 << i)) != 0)
                    continue;
                float d = V2.Distance(battle.Player, ShopFloorPosition(currentNode, roomGeometry, i));
                if (d >= distance)
                    continue;
                distance = d;
                best = i;
            }

            return best;
        }

        // Tổng quan: Chuẩn bị thông tin người mua từ trạng thái hiện tại.
        // Luồng xử lý: Game lấy vàng, máu, máu tối đa, giáp và bộ lá đang có để dùng khi kiểm tra hoặc mua hàng.
        ShopBuyer CurrentShopBuyer() => new ShopBuyer
        {
            Gold = TestingAvailableGold,
            Hp = battle?.Hp ?? hp,
            MaxHp = maxHp,
            Shield = battle?.Shield ?? runShield,
            Pool = pool
        };

        // Tổng quan: Mở bảng xem và mua một món hàng.
        // Luồng xử lý: Game kiểm tra slot và phòng cửa hàng, rồi lấy món tương ứng. Nếu có món, game tạm dừng, hiện hình, giá và điều kiện mua; nút mua chỉ bật khi người chơi đủ điều kiện.
        // Gọi MoneyReadout trong ActionGame.GoldHud.cs.
        // Gọi Label trong RealtimeBindings.cs.
        // Gọi Modal, ResumeScreen trong ActionGame.ScreenHelpers.cs.
        // Gọi SkillCard trong ActionGame.SkillCard.cs.
        // Gọi Clear, Label, Button trong UiFactory.cs.
        // Gọi Item, CanBuy trong RoomShop.cs.
        // Gọi Get trong SkillCatalog.cs.
        void OpenShopItem(int slot)
        {
            if (slot < 0 || currentNode == null || currentNode.type != RoomType.Shop || slot >= currentNode.shopOffer.Length)
                return;
            var item = RoomShop.Item(currentNode.shopOffer[slot]);
            if (item == null)
                return;
            shopSelection = slot;
            shopOpen = true;
            paused = true;
            interactionOpenedFrame = Time.frameCount;
            UiFactory.Clear(overlay);
            var panel = Modal(item.Name.ToUpperInvariant(), "", 740, 700);
            MoneyReadout(panel, "Purchase cost", item.Price, 270, 123, 200, 50);
            stationDialog = panel;
            if (item.Kind == ShopItemKind.Skill)
                SkillCard(panel, Skills.Get(item.Id), 250, 184, 240, 328);
            else
            {
                ItemSymbol(panel, item, 270, 200, 200);
                UiFactory.Label("Item description", panel, item.Description, 60, 425, 620, 100, 26, Ink, TextAnchor.MiddleCenter);
            }

            bool allowed = RoomShop.CanBuy(currentNode, slot, CurrentShopBuyer(), out var reason);
            UiFactory.Label("Buy hint", panel, allowed ? "[" + bindings.Label(ActionRole.Interact) + "] TO BUY" : reason, 55, 527, 630, 40, 24, allowed ? Moss : Red, TextAnchor.MiddleCenter);
            var buy = UiFactory.Button(panel, "BUY", 90, 605, 250, 60, CommitShopItem, true, true);
            buy.interactable = allowed;
            UiFactory.Button(panel, "CANCEL", 400, 605, 250, 60, ResumeScreen);
        }

        // Tổng quan: Hoàn tất mua món hàng đang chọn.
        // Luồng xử lý: Game yêu cầu bảng mua đang mở và giao dịch hợp lệ. Khi mua thành công, game cập nhật vàng, máu, giáp và trang bị, lưu lượt chơi, trở lại phòng và làm mới giao diện; nếu món là kỹ năng, game hiện màn nhận thẻ.
        // Gọi ShowCardAcquisition trong ActionGame.CardAcquisition.cs.
        // Gọi RefreshWorldPreviews trong ActionGame.WorldRendering.cs.
        // Gọi RenderHud trong ActionGame.Hud.cs.
        // Gọi SaveRunCheckpoint trong ActionGame.Save.cs.
        // Gọi ResumeScreen trong ActionGame.ScreenHelpers.cs.
        // Gọi Buy, Item trong RoomShop.cs.
        // Gọi SyncEquippedSkills trong ActionGame.SkillDeck.cs.
        // Gọi FillNewSlots trong SkillEquipment.cs.
        void CommitShopItem()
        {
            if (!shopOpen || shopSelection < 0 || !StationDialogActive)
                return;
            var buyer = CurrentShopBuyer();
            if (!RoomShop.Buy(currentNode, shopSelection, buyer))
                return;
            runShield = buyer.Shield;
            battle.Shield = runShield;
            if (!testingUnlimitedGold)
                gold = buyer.Gold;
            hp = buyer.Hp;
            maxHp = buyer.MaxHp;
            battle.Hp = hp;
            battle.MaxHp = maxHp;
            var purchased = RoomShop.Item(currentNode.shopOffer[shopSelection]);
            SkillEquipment.FillNewSlots(loadout, pool, 0, unlockedSlots);
            SyncEquippedSkills();
            SaveRunCheckpoint();
            ResumeScreen();
            RefreshWorldPreviews();
            RenderHud();
            if (purchased.Kind == ShopItemKind.Skill)
                ShowCardAcquisition(purchased.Id);
        }


        // ---------------- GIAO DIỆN, ÂM THANH VÀ HIỆU ỨNG ----------------
        // Tổng quan: Vẽ các món hàng và giá trên sàn cửa hàng.
        // Luồng xử lý: Nếu chưa có danh sách hàng, game dừng. Nếu hình hàng của phòng chưa được tạo, game tạo thẻ hoặc hình vật phẩm cùng nền chọn và giá cho từng món hợp lệ; sau đó game chỉ hiện những món chưa bán.
        // Gọi MoneyReadout trong ActionGame.GoldHud.cs.
        // Gọi RoundedPriceSprite trong ActionGame.ScreenHelpers.cs.
        // Gọi SkillCard trong ActionGame.SkillCard.cs.
        // Gọi WorldPoint, Disc, Place trong ActionGame.WorldViewTools.cs.
        // Gọi Rect, Panel trong UiFactory.cs.
        // Gọi Item trong RoomShop.cs.
        // Gọi Get trong SkillCatalog.cs.
        void DrawFloorShop(RoomNode node, RoomGeometry geometry, V2 origin, Transform parent)
        {
            if (node.shopOffer == null)
                return;
            if (!shopFloorViews.TryGetValue(node.id, out var views))
            {
                views = new List<GroundShopView>();
                shopFloorViews[node.id] = views;
                for (int i = 0; i < node.shopOffer.Length; i++)
                {
                    var item = RoomShop.Item(node.shopOffer[i]);
                    if (item == null)
                        continue;
                    var point = WorldPoint(origin, ShopFloorPosition(node, geometry, i));
                    var holder = UiFactory.Rect("Shop floor item " + i, parent, point.x - 56, point.y - 155, 112, 210);
                    Graphic art;
                    if (item.Kind == ShopItemKind.Skill)
                    {
                        var card = SkillCard(holder, Skills.Get(item.Id), 8, 0, FloorCardWidth, FloorCardHeight);
                        var frame = card.Find("Sketch card frame") ?? card.Find("Card fallback");
                        art = frame ? frame.GetComponent<Image>() : card.GetComponentInChildren<Image>();
                    }
                    else
                    {
                        var image = Disc("Floor item", holder, 94, Color.white);
                        Place(image.rectTransform, new Vector2(56, 80));
                        var edge = image.gameObject.AddComponent<Outline>();
                        edge.effectColor = Ink;
                        edge.effectDistance = new Vector2(2, -2);
                        ItemSymbol(image.rectTransform, item, 14, 14, 66);
                        art = image;
                    }

                    art.raycastTarget = false;
                    var highlight = UiFactory.Panel("Orange selected merchandise", holder, 3, -5, 106, 142, new Color(1, .53f, .10f, .85f));
                    highlight.raycastTarget = false;
                    highlight.transform.SetAsFirstSibling();
                    highlight.enabled = false;
                    var price = UiFactory.Panel("Price badge", holder, -8, 143, 128, 42, Paper);
                    price.sprite = RoundedPriceSprite();
                    price.type = Image.Type.Sliced;
                    price.raycastTarget = false;
                    var rim = price.gameObject.AddComponent<Outline>();
                    rim.effectColor = Ink;
                    rim.effectDistance = new Vector2(1, -1);
                    MoneyReadout(price.transform, "Item price", item.Price, 6, 0, 116, 42);
                    views.Add(new GroundShopView { Root = holder, Slot = i, Highlight = highlight });
                }
            }

            foreach (var view in views)
                view.Root.gameObject.SetActive((node.shopMask & (1 << view.Slot)) == 0);
        }

        // Tổng quan: Hiện hình minh họa cho một vật phẩm cửa hàng.
        // Luồng xử lý: Game dùng ảnh bình hồi máu nếu có; nếu thiếu ảnh, game hiện dấu cộng với màu theo loại item.
        // Gọi ShowSprite trong ActionGame.Assets.cs.
        // Gọi Sprite trong RealtimeAssets.cs.
        // Gọi Label trong UiFactory.cs.
        void ItemSymbol(RectTransform parent, ShopItem item, float x, float y, float size)
        {
            string resource = "Realtime/Items/healing-vial";
            var sprite = RealtimeAssets.Sprite(resource);
            if (sprite)
            {
                ShowSprite("Item art", parent, sprite, x, y, size, size);
                return;
            }

            UiFactory.Label("Item mark", parent, "+", x, y, size, size, Mathf.RoundToInt(size * .68f), item.Kind == ShopItemKind.Healing ? Red : Moss, TextAnchor.MiddleCenter);
        }
    }
}
