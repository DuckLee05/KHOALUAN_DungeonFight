// ============================================================================
// CHỨC NĂNG: SỨC MẠNH BOSS
// ============================================================================

using System.Collections.Generic;
using System.Linq;
using PaperFight.Realtime;
using UnityEngine;
using UnityEngine.UI;

namespace PaperFight.Unity
{
    public sealed partial class ActionGame
    {

        // ---------------- KHAI BÁO VÀ DỮ LIỆU CẦN DÙNG ----------------
        readonly HashSet<string> claimedUltimates = new HashSet<string>();

        // Tổng quan: Cho biết phòng boss còn sức mạnh hợp lệ chưa nhận không.
        // Luồng xử lý: Game kiểm tra currentNode là phòng boss, phần thưởng chưa được nhận và mã phần thưởng thuộc nhóm chiêu cuối.
        // Gọi IsUltimate trong SkillCatalog.cs.
        bool UltimateRewardPending => currentNode != null && currentNode.type == RoomType.Boss && !currentNode.rewardClaimed && !currentNode.ultimateRewardClaimed && Skills.IsUltimate(currentNode.ultimateRewardId);


        // ---------------- ĐIỀU KIỆN VÀ XỬ LÝ CHÍNH ----------------
        // Tổng quan: Nhận và trang bị chiêu cuối đang chờ.
        // Luồng xử lý: Nếu không ở màn thưởng hoặc không có sức mạnh hợp lệ đang chờ, game dừng. Nếu có, game đánh dấu và lưu vào danh sách đã nhận, trang bị chiêu, nạp đầy năng lượng, tạo hiệu ứng cho ô chiêu cuối rồi hoàn tất rương và trở lại trận.
        // Gọi EquipUltimate trong ArenaBattle.PulsedUltimates.cs.
        // Gọi CommitChest trong ActionGame.ChestRewards.cs để đóng bảng, cập nhật giao diện và lưu lượt.
        void ReceiveUltimateReward()
        {
            if (page != Page.Reward || !UltimateRewardPending)
                return;
            string id = currentNode.ultimateRewardId;
            currentNode.ultimateRewardClaimed = true;
            claimedUltimates.Add(id);
            ultimate = Skills.NewCopy(id);
            pool.Add(ultimate);
            battle.EquipUltimate(ultimate);
            battle.UltimateCharge = battle.UltimateChargeRequired;
            slotBounce[3] = .42f;
            CommitChest(null);
        }


        // ---------------- GIAO DIỆN, ÂM THANH VÀ HIỆU ỨNG ----------------
        // Tổng quan: Hiện thẻ chiêu cuối và lựa chọn nhận hoặc bỏ qua.
        // Luồng xử lý: Game lấy sức mạnh đã ghi ở phòng hiện tại, xóa nội dung bảng cũ rồi hiện thẻ cùng nút nhận. Bấm Skip hoàn tất rương và trở lại trận.
        // Gọi Modal trong ActionGame.ScreenHelpers.cs.
        // Gọi SkillCard trong ActionGame.SkillCard.cs.
        // Gọi Clear, Button trong UiFactory.cs.
        // Gọi Get trong SkillCatalog.cs.
        void DrawUltimateReward()
        {
            string id = currentNode.ultimateRewardId;
            var skill = Skills.Get(id);
            UiFactory.Clear(overlay);
            var panel = Modal("ULTIMATE", "", 1000, 750);
            SkillCard(panel, skill, 370, 188, 260, 355);
            UiFactory.Button(panel, "RECEIVE & EQUIP", 250, 606, 500, 65, ReceiveUltimateReward, true, true);
            UiFactory.Button(panel, "SKIP", 345, 680, 310, 43, () => CommitChest(null));
        }
    }
}
