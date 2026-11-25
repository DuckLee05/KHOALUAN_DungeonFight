// ============================================================================
// CHỨC NĂNG: BÀI VÀ DÃY KỸ NĂNG
// ============================================================================

using System;
using System.Collections.Generic;
using System.Linq;

namespace PaperFight.Realtime
{
    public static class SkillEquipment
    {

        // ---------------- KHAI BÁO VÀ DỮ LIỆU CẦN DÙNG ----------------
        public const int SlotCount = 8, GroupCount = 2, SlotsPerGroup = 4;


        // ---------------- ĐIỀU KIỆN VÀ XỬ LÝ CHÍNH ----------------
        // Tổng quan: Kiểm tra một ô trang bị kỹ năng đã được mở chưa.
        // Luồng xử lý: Game xét slot có nằm trong tám ô không, rồi so vị trí của ô trong dãy với một nửa unlockedSlots. Hai dãy được mở số ô bằng nhau theo cách tính này.
        public static bool IsUnlocked(int slot, int unlockedSlots) => slot >= 0 && slot < 8 && slot % 4 < unlockedSlots / 2;

        // Tổng quan: Kiểm tra một mã có phải lá kỹ năng được phép đặt vào dãy không.
        // Luồng xử lý: Game chỉ chấp nhận id tồn tại, dành cho ô kỹ năng thường. Lá hồi máu hoặc giáp áp dụng khi nhận.
        // Gọi Exists, Get trong SkillCatalog.cs.
        public static bool IsCard(string id) => Skills.Exists(id) && !Skills.Get(id).Ultimate &&
            !SupportPickup.IsPickup(Skills.Get(id));

        // Tổng quan: Chuẩn bị các ô trang bị ban đầu.
        // Luồng xử lý: Game tạo tám ô trống rồi đặt lá hợp lệ đầu tiên trong pool vào ô đầu; nếu không có lá phù hợp thì ô đó vẫn trống.
        public static string[] Initial(IEnumerable<string> pool)
        {
            var slots = new string[SlotCount];
            slots[0] = pool.FirstOrDefault(IsCard);
            return slots;
        }

        // Tổng quan: Tìm những lá đang sở hữu nhưng chưa được đặt vào ô trang bị.
        // Luồng xử lý: Game lấy các lá hợp lệ trong owned, sau đó bỏ đi từng bản đã có trong slots. Những bản còn lại là các lá dự trữ.
        public static List<string> Reserve(IEnumerable<string> owned, string[] slots)
        {
            var copies = owned.Where(IsCard).ToList();
            if (slots != null)
                foreach (var id in slots)
                    if (id != null)
                        copies.Remove(id);
            return copies;
        }

        // Tổng quan: Sắp xếp lại trang bị để chỉ giữ những lá hợp lệ và thực sự đang sở hữu.
        // Luồng xử lý: Game xét lần lượt tám ô: chỉ giữ lá từ source nếu ô đã mở, lá hợp lệ và vẫn còn một bản tương ứng trong owned. Mỗi bản chỉ được dùng một lần; ô không đạt điều kiện để trống.
        public static string[] Normalize(string[] source, IEnumerable<string> owned, int openedSlots)
        {
            var slots = new string[SlotCount];
            var copies = owned.Where(IsCard).ToList();
            for (int i = 0; i < SlotCount; i++)
            {
                string id = source != null && i < source.Length ? source[i] : null;
                if (IsUnlocked(i, openedSlots) && IsCard(id) && copies.Remove(id))
                    slots[i] = id;
            }

            return slots;
        }

        // Tổng quan: Đặt một lá vào ô được chọn hoặc đổi chỗ hai lá.
        // Luồng xử lý: Game từ chối nếu ô đích không hợp lệ, chưa mở hoặc id không phải lá được phép. Nếu chuyển từ sourceSlot, game kiểm tra lá nguồn rồi đổi nội dung hai ô; nếu lấy từ dự trữ, game kiểm tra còn sở hữu bản chưa trang bị. Khi hợp lệ, lá được đặt vào target.
        public static bool Equip(string[] slots, string id, int target, int openedSlots, IEnumerable<string> owned, int sourceSlot = -1)
        {
            if (slots == null || target < 0 || target >= slots.Length || !IsUnlocked(target, openedSlots) || !IsCard(id))
                return false;
            if (sourceSlot >= 0)
            {
                if (sourceSlot >= slots.Length || sourceSlot == target || slots[sourceSlot] != id)
                    return false;
                slots[sourceSlot] = slots[target];
            }
            else if (!Reserve(owned, slots).Remove(id))
                return false;
            slots[target] = id;
            return true;
        }

        // Tổng quan: Cho biết mức dùng khi tính khả năng xuất hiện theo độ hiếm.
        // Luồng xử lý: Game chọn mức 2 cho tier từ 4 trở lên, 10 cho bậc 3, 25 cho bậc 2 và 60 cho các bậc còn lại.
        public static int RarityWeight(int tier) => tier >= 4 ? 0 : tier == 3 ? 10 : tier == 2 ? 25 : 60;

        // Tổng quan: Điền lá dự trữ vào những ô đã mở còn trống.
        // Luồng xử lý: Nếu có slots, game lấy các lá chưa trang bị, ưu tiên bậc cao hơn rồi lần lượt điền vào các ô đã mở còn trống cho đến khi hết lá hoặc hết ô. previousSlots hiện không làm thay đổi việc lựa chọn này.
        // Gọi Get trong SkillCatalog.cs.
        public static void FillNewSlots(string[] slots, IEnumerable<string> owned, int previousSlots, int openedSlots)
        {
            if (slots == null)
                return;
            var unused = Reserve(owned, slots).OrderByDescending(id => Skills.Get(id).Tier).ToList();
            for (int i = 0; i < slots.Length && unused.Count > 0; i++)
            {
                if (!IsUnlocked(i, openedSlots) || slots[i] != null)
                    continue;
                slots[i] = unused[0];
                unused.RemoveAt(0);
            }
        }

        // Tổng quan: Cho biết tên độ hiếm theo bậc của lá.
        // Luồng xử lý: Game chọn UNIQUE cho tier 4, SUPER RARE cho bậc 3, RARE cho bậc 2 và COMMON cho các trường hợp còn lại.
        public static string TierName(int tier) => tier == 4 ? "UNIQUE" : tier == 3 ? "SUPER RARE" : tier == 2 ? "RARE" : "COMMON";
    }
}
