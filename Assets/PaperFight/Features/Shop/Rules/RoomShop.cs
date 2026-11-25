// ============================================================================
// CHỨC NĂNG: CỬA HÀNG
// ============================================================================

using System;
using System.Collections.Generic;
using System.Linq;

namespace PaperFight.Realtime
{

    // === ShopItemKind ===
    public enum ShopItemKind
    {
        Skill = 0,
        Healing = 1
    }


    // === ShopItem ===
    public sealed class ShopItem
    {

        // ---------------- KHAI BÁO VÀ DỮ LIỆU CẦN DÙNG ----------------
        public readonly string Id, Name, Description;

        public readonly ShopItemKind Kind;

        public readonly int Price, Heal, MaxHealth;


        // ---------------- ĐIỀU KIỆN VÀ XỬ LÝ CHÍNH ----------------
        // Tổng quan: Chuẩn bị thông tin của một món hàng trong cửa hàng.
        // Luồng xử lý: Game lưu mã, tên, mô tả, loại, giá và lượng hồi máu hoặc tăng máu tối đa được cung cấp. unused hiện không làm thay đổi món hàng.
        public ShopItem(string id, string name, string description, ShopItemKind kind, int price, int heal = 0, int maxHealth = 0, string unused = null)
        {
            Id = id;
            Name = name;
            Description = description;
            Kind = kind;
            Price = price;
            Heal = heal;
            MaxHealth = maxHealth;
        }
    }


    // === ShopBuyer ===
    public sealed class ShopBuyer
    {
        public int Gold, Hp, MaxHp, Shield;
        public List<string> Pool;
    }


    // === RoomShop ===
    public static class RoomShop
    {

        // ---------------- KHAI BÁO VÀ DỮ LIỆU CẦN DÙNG ----------------
        public const string HealingId = "shop.healing";


        // ---------------- ĐIỀU KIỆN VÀ XỬ LÝ CHÍNH ----------------
        // Tổng quan: Tìm thông tin món hàng theo mã.
        // Luồng xử lý: Nếu id trống hoặc không phải kỹ năng hợp lệ, game không tạo món hàng; chiêu cuối cũng không được bán theo cách này. Mã bình hồi máu tạo món riêng, còn mã kỹ năng hợp lệ dùng tên, mô tả và giá của kỹ năng.
        // Gọi Exists, Get trong SkillCatalog.cs.
        public static ShopItem Item(string id)
        {
            if (string.IsNullOrEmpty(id))
                return null;
            if (id == HealingId)
                return new ShopItem(id, "Healing Vial", "Restores all missing HP.", ShopItemKind.Healing, 35);
            if (!Skills.Exists(id) || Skills.Get(id).Ultimate)
                return null;
            var skill = Skills.Get(id);
            return new ShopItem(id, skill.Name, skill.Hint.Replace("\n", " · "), ShopItemKind.Skill, skill.Price);
        }

        // Tổng quan: Chuẩn bị danh sách hàng bán và giữ trạng thái những món đã bán.
        // Luồng xử lý: Nếu node không phải cửa hàng, game dừng. Nếu hàng hiện có đã hợp lệ và có bình hồi máu, game giữ nguyên; nếu chưa có hàng, game lấy các lá được đưa ra. Sau đó game giữ tối đa ba kỹ năng hợp lệ khác nhau, thêm bình hồi máu và ghi lại trạng thái đã bán của những món vẫn còn trong danh sách.
        // Gọi Exists, Get trong SkillCatalog.cs.
        public static void EnsureStock(RoomNode node, Func<string[]> drawSkills)
        {
            if (node.type != RoomType.Shop)
                return;
            var cards = node.shopOffer;
            if (cards != null && cards.Any(id => id == HealingId) && cards.All(id => Item(id) != null))
                return;
            if (cards == null || cards.Length == 0)
                cards = drawSkills();
            var stock = new List<string>((cards ?? Array.Empty<string>()).Where(id => !string.IsNullOrEmpty(id) && Skills.Exists(id) && !Skills.Get(id).Ultimate).Distinct().Take(3));
            stock.Add(HealingId);
            int mask = 0;
            if (node.shopOffer != null)
                for (int i = 0; i < stock.Count; i++)
                {
                    int old = Array.IndexOf(node.shopOffer, stock[i]);
                    if (old >= 0 && (node.shopMask & (1 << old)) != 0)
                        mask |= 1 << i;
                }

            node.shopMask = mask;
            node.shopOffer = stock.ToArray();
        }

        // Tổng quan: Kiểm tra người mua có thể mua món ở ô đã chọn không.
        // Luồng xử lý: Game kiểm tra node là cửa hàng và slot có món hợp lệ chưa bán. Game từ chối bình hồi máu khi buyer đã đầy máu, hoặc bất kỳ món nào khi không đủ vàng; nếu từ chối, reason cho biết lý do.
        public static bool CanBuy(RoomNode node, int slot, ShopBuyer buyer, out string reason)
        {
            reason = "";
            if (node == null || node.type != RoomType.Shop || node.shopOffer == null || slot < 0 || slot >= node.shopOffer.Length)
            {
                reason = "Item unavailable.";
                return false;
            }

            var item = Item(node.shopOffer[slot]);
            if (item == null || (node.shopMask & (1 << slot)) != 0)
            {
                reason = "Sold out.";
                return false;
            }

            if (item.Kind == ShopItemKind.Healing && buyer.Hp >= buyer.MaxHp)
            {
                reason = "Health is already full.";
                return false;
            }

            if (buyer.Gold < item.Price)
            {
                reason = "Not enough coins.";
                return false;
            }

            return true;
        }

        // Tổng quan: Mua món hàng và áp dụng tác dụng cho người mua.
        // Luồng xử lý: Game kiểm tra điều kiện mua trước; nếu không đạt thì không mua. Nếu đạt, game trừ vàng, đánh dấu món đã bán, thêm lá kỹ năng vào bộ sở hữu hoặc áp dụng hỗ trợ ngay. Cuối cùng game cộng máu tối đa và hồi đầy máu nếu mua bình hồi.
        // Gọi Apply trong SupportPickup.cs.
        // Gọi Get trong SkillCatalog.cs.
        public static bool Buy(RoomNode node, int slot, ShopBuyer buyer)
        {
            if (!CanBuy(node, slot, buyer, out _))
                return false;
            var item = Item(node.shopOffer[slot]);
            buyer.Gold -= item.Price;
            node.shopMask |= 1 << slot;
            if (item.Kind == ShopItemKind.Skill)
            {
                if (SupportPickup.IsPickup(Skills.Get(item.Id)))
                    SupportPickup.Apply(Skills.Get(item.Id), buyer);
                else
                    buyer.Pool.Add(Skills.NewCopy(item.Id));
            }
            else
                ;
            buyer.MaxHp += item.MaxHealth;
            buyer.Hp = item.Kind == ShopItemKind.Healing ? buyer.MaxHp : Math.Min(buyer.MaxHp, buyer.Hp + item.Heal);
            return true;
        }
    }
}
