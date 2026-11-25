// ============================================================================
// CHỨC NĂNG: CỬA HÀNG
// ============================================================================

using System.Collections.Generic;
using System.Linq;
using System;

namespace PaperFight.Realtime
{
    public sealed partial class ArenaBattle
    {

        // ---------------- KHAI BÁO VÀ DỮ LIỆU CẦN DÙNG ----------------
        RoomNode shopStation;


        // ---------------- ĐIỀU KIỆN VÀ XỬ LÝ CHÍNH ----------------
        // Tổng quan: Ghi nhận cửa hàng gắn với trận hiện tại.
        // Luồng xử lý: Game lưu shop vào shopStation để các phần khác của trận dùng.
        public void SetShopStation(RoomNode shop)
        {
            shopStation = shop;
        }
    }
}
