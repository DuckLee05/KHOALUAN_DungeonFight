// ============================================================================
// CHỨC NĂNG: BẢN ĐỒ VÀ KHÁM PHÁ
// ============================================================================

using System.Linq;

namespace PaperFight.Realtime
{
    public static class MapDiscovery
    {
        // Tổng quan: Kiểm tra một phòng có được hiện trên bản đồ không.
        // Luồng xử lý: Phòng được hiện nếu node đã được ghé hoặc đã dọn, hoặc có phòng nối trực tiếp đã được ghé hay đã dọn.
        // Gọi Doors, Neighbour trong RoomContent.cs.
        public static bool Visible(RunMap map, RoomNode node) => node.visited || node.cleared || node.Doors().Any(side => map.Neighbour(node, side)is RoomNode n && (n.visited || n.cleared));
        // Tổng quan: Kiểm tra loại của một phòng đã được biết trên bản đồ chưa.
        // Luồng xử lý: Loại phòng được biết nếu node đã được ghé hoặc đã dọn, hoặc có phòng nối trực tiếp đã được dọn.
        // Gọi Doors, Neighbour trong RoomContent.cs.
        public static bool TypeKnown(RunMap map, RoomNode node) => node.visited || node.cleared || node.Doors().Any(side => map.Neighbour(node, side)?.cleared == true);
    }
}
