// ============================================================================
// CHỨC NĂNG: PHÒNG, HÀNH LANG VÀ TẦNG
// ============================================================================

using System;
using System.Collections.Generic;
using System.Linq;
using PaperFight.Realtime;
using UnityEngine;
using UnityEngine.UI;

namespace PaperFight.Unity
{
    public sealed partial class ActionGame
    {

        // ---------------- ĐIỀU KIỆN VÀ XỬ LÝ CHÍNH ----------------
        // Tổng quan: Bắt đầu chuyển sang tầng tiếp theo sau phòng boss.
        // Luồng xử lý: Nếu đang có đoạn chuyển cảnh, chưa có phòng hiện tại, phòng không phải boss hoặc chưa được dọn, game không chuyển. Khi đủ điều kiện, game bắt đầu hiệu ứng qua cổng rồi chuyển sang bước tiếp theo.
        // Gọi PortalScreenCentre trong ActionGame.BossPortal.cs.
        // Gọi StartDoorTransition trong ActionGame.Cinematics.cs.
        void AdvanceChain()
        {
            if (cinematicActive || currentNode == null || currentNode.type != RoomType.Boss || !currentNode.cleared)
                return;
            StartDoorTransition(AdvanceChainImmediately, PortalScreenCentre());
        }

        // Tổng quan: Chuyển tầng hoặc kết thúc lượt chơi sau khi hoàn tất hiệu ứng qua cổng.
        // Luồng xử lý: Nếu đã ở tầng cuối, game hiện kết quả thắng và xóa bản lưu lượt chơi. Nếu chưa, game tăng tầng, tạo bản đồ mới từ runSeed, xóa phía cửa đi vào trước đó rồi vào phòng hiện tại của tầng mới.
        // Gọi EnterCurrentRoom trong ActionGame.Run.cs.
        // Gọi Generate trong RoomContent.cs.
        // Gọi ShowResult trong ActionGame.Menus.cs.
        // Gọi ClearRunSave trong ActionGame.Save.cs.
        void AdvanceChainImmediately()
        {
            if (chainIndex >= RunMapGenerator.ChainCount - 1)
            {
                ShowResult(true);
                ClearRunSave();
                return;
            }

            chainIndex++;
            runMap = RunMapGenerator.Generate(runSeed, chainIndex, templates.Values.ToArray());
            entrySide = null;
            EnterCurrentRoom();
        }
    }
}
