// ============================================================================
// CHỨC NĂNG: VA CHẠM VÀ VÙNG TRÚNG
// ============================================================================

using System;
using System.Collections.Generic;

namespace PaperFight.Realtime
{
    public sealed partial class ArenaBattle
    {

        // ---------------- KHAI BÁO VÀ DỮ LIỆU CẦN DÙNG ----------------
        const float ActorCell = 2;

        readonly Dictionary<(int, int), List<Foe>> collisionCells = new Dictionary<(int, int), List<Foe>>();

        readonly Stack<List<Foe>> collisionLists = new Stack<List<Foe>>();

        readonly Dictionary<Foe, (int, int)> collisionLocations = new Dictionary<Foe, (int, int)>();

        bool collisionGridActive;

        float largestFoot;


        // ---------------- ĐIỀU KIỆN VÀ XỬ LÝ CHÍNH ----------------
        // Tổng quan: Xác định ô chứa một vị trí trong khu vực trận đấu.
        // Luồng xử lý: Game chia vị trí point theo kích thước ô ActorCell rồi làm tròn xuống để biết ô theo chiều ngang và chiều dọc.
        static (int, int) Cell(V2 point) => ((int)Math.Floor(point.X / ActorCell), (int)Math.Floor(point.Y / ActorCell));

        // Tổng quan: Sắp xếp lại quái còn sống vào các ô để tìm quái gần một chỗ nhanh hơn.
        // Luồng xử lý: Nếu cách chia ô chưa được bật, game không làm gì. Khi đã bật, game xóa vị trí cũ, giữ lại các danh sách để dùng lại, rồi ghi từng quái còn sống vào ô tương ứng và nhớ bán kính lớn nhất.
        void BuildCollisionGrid()
        {
            if (!collisionGridActive)
                return;
            foreach (var list in collisionCells.Values)
            {
                list.Clear();
                collisionLists.Push(list);
            }

            collisionCells.Clear();
            collisionLocations.Clear();
            largestFoot = 0;
            foreach (var foe in Foes)
                if (foe.Hp > 0)
                {
                    largestFoot = Math.Max(largestFoot, foe.Radius);
                    IndexFoe(foe);
                }
        }

        // Tổng quan: Ghi nhận hoặc cập nhật ô hiện tại của một con quái.
        // Luồng xử lý: Nếu cách chia ô chưa được bật, game không làm gì. Nếu foe vẫn ở ô cũ thì giữ nguyên; nếu đã sang ô khác, game bỏ quái khỏi ô cũ, đưa vào ô mới và ghi nhớ ô đó. Khi cần, game dùng lại danh sách trống hoặc tạo danh sách mới.
        void IndexFoe(Foe foe)
        {
            if (!collisionGridActive)
                return;
            var cell = Cell(foe.Footprint.Center);
            if (collisionLocations.TryGetValue(foe, out var old))
            {
                if (old == cell)
                    return;
                collisionCells[old].Remove(foe);
            }

            if (!collisionCells.TryGetValue(cell, out var list))
                collisionCells[cell] = list = collisionLists.Count > 0 ? collisionLists.Pop() : new List<Foe>();
            list.Add(foe);
            collisionLocations[foe] = cell;
        }

        // Tổng quan: Kiểm tra có quái nào cản vùng chân đang xét không.
        // Luồng xử lý: Nếu chưa bật cách chia ô, game xem lần lượt mọi quái. Nếu đã bật, game chỉ tìm trong các ô có thể chứa quái chạm vùng foot, dựa thêm vào kích thước quái lớn nhất; gặp một con đang cản thì báo ngay.
        // Gọi Overlaps trong ActorFootprint.cs.
        bool FoeBlocksFoot(ActorFootprint foot, Foe ignore)
        {
            // Tổng quan: Kiểm tra một con quái có cản vùng chân đang xét không.
            // Luồng xử lý: Game bỏ qua foe nếu đó là quái cần bỏ qua trong ignore, đã hết máu, đang ẩn hoặc đang bay trong đòn đặc biệt. Các quái còn lại được xem là cản nếu vùng chân của chúng lấn vào foot.
            bool Blocks(Foe foe) => foe != ignore && foe.Hp > 0 && !foe.BossHidden && foe.SpecialFlight <= 0 && foot.Overlaps(foe.Footprint);
            if (!collisionGridActive)
            {
                foreach (var foe in Foes)
                    if (Blocks(foe))
                        return true;
                return false;
            }

            int x0 = (int)Math.Floor((foot.Center.X - foot.HalfWidth - largestFoot) / ActorCell), x1 = (int)Math.Floor((foot.Center.X + foot.HalfWidth + largestFoot) / ActorCell);
            int y0 = (int)Math.Floor((foot.Center.Y - foot.HalfHeight - largestFoot * ActorFootprint.Aspect) / ActorCell), y1 = (int)Math.Floor((foot.Center.Y + foot.HalfHeight + largestFoot * ActorFootprint.Aspect) / ActorCell);
            for (int y = y0; y <= y1; y++)
                for (int x = x0; x <= x1; x++)
                    if (collisionCells.TryGetValue((x, y), out var list))
                        foreach (var foe in list)
                            if (Blocks(foe))
                                return true;
            return false;
        }
    }
}
