// ============================================================================
// CHỨC NĂNG: PHÒNG, HÀNH LANG VÀ TẦNG
// ============================================================================

using System.Collections;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem.UI;
using UnityEngine.InputSystem;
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
        // Tổng quan: Kiểm tra người chơi đã đi qua cửa để chuyển phòng hoặc hành lang chưa.
        // Luồng xử lý: Game chỉ xét khi có trận đã thắng và chưa thua. Trong hành lang có khu vực chung, game kiểm tra người chơi đã vào phòng ở một trong hai đầu chưa; phòng chiến đấu chưa dọn yêu cầu toàn bộ vùng chân vào trong. Các trường hợp khác kiểm tra cửa đã vượt qua và trả về phía đi nếu đạt.
        // Gọi Player trong ActorFootprint.cs.
        // Gọi NodeGeometry trong ActionGame.WorldRendering.cs.
        // Gọi IsCombat, Opposite trong RoomContent.cs.
        // Gọi AllowsFootprint, PlayerExitAt trong RoomGeometry.cs.
        // Gọi RoomOffset trong RunWorldLayout.cs.
        bool TryTraversalExit(out DoorSide side)
        {
            side = DoorSide.North;
            if (battle == null || !battle.Won || battle.Lost)
                return false;
            if (inCorridor && runWorld != null)
            {
                for (int end = 0; end < 2; end++)
                {
                    int nextId = end == 0 ? corridorSource : corridorTarget;
                    var node = runMap.nodes[nextId];
                    var next = NodeGeometry(node);
                    var local = sceneOrigin + battle.Player - RunWorldLayout.RoomOffset(node);
                    bool combat = !node.cleared && (RoomCombat.IsCombat(node.type));
                    bool inside = combat ? next.AllowsFootprint(ActorFootprint.Player(local), false, true) : local.X > next.Left && local.X < next.Right && local.Y > next.Top && local.Y < next.Bottom;
                    if (!inside)
                        continue;
                    side = nextId == corridorTarget ? corridorDirection : RunMapGenerator.Opposite(corridorDirection);
                    return true;
                }

                return false;
            }

            var exit = runWorld == null ? battle.ExitedDoor : roomGeometry.PlayerExitAt(battle.Player);
            if (!exit.HasValue)
                return false;
            side = exit.Value;
            if (inCorridor)
            {
                int nextId = side == corridorDirection ? corridorTarget : corridorSource;
                var node = runMap.nodes[nextId];
                if (!node.cleared && (RoomCombat.IsCombat(node.type)))
                {
                    var next = NodeGeometry(node);
                    var local = sceneOrigin + battle.Player - RunWorldLayout.RoomOffset(node);
                    if (!next.AllowsFootprint(ActorFootprint.Player(local), false, true))
                        return false;
                }
            }

            return true;
        }

        // Tổng quan: Chuyển người chơi qua cửa sang hành lang hoặc phòng nối tiếp.
        // Luồng xử lý: Game ghi lại máu, vị trí và trạng thái người chơi. Nếu đang ở hành lang, game xác định phòng ở đầu vừa tới và vào phòng đó; nếu đang ở phòng, game tìm phòng nối theo side và vào hành lang khi có đường nối.
        // Gọi EnterCurrentRoom trong ActionGame.Run.cs.
        // Gọi Opposite, Link trong RoomContent.cs.
        void HandleDoorExit(DoorSide side)
        {
            hp = battle.Hp;
            pendingWorldPosition = sceneOrigin + battle.Player;
            arrivingPlayer = battle;
            arrivingOrigin = sceneOrigin;
            if (inCorridor)
            {
                bool forward = side == corridorDirection;
                runMap.current = forward ? corridorTarget : corridorSource;
                entrySide = forward ? RunMapGenerator.Opposite(corridorDirection) : corridorDirection;
                EnterCurrentRoom();
                return;
            }

            int target = currentNode.Link(side);
            if (target < 0)
            {
                return;
            }

            corridorSource = currentNode.id;
            corridorTarget = target;
            corridorDirection = side;
            EnterCorridor();
        }

        // Tổng quan: Chuẩn bị hành lang nối hai phòng và tiếp tục cho người chơi di chuyển.
        // Luồng xử lý: Game xác định hành lang giữa phòng nguồn và phòng đích, tạo trận cho hành lang, giữ giáp và khôi phục vị trí cùng trạng thái người chơi. Sau đó game dựng lại hình và giao diện trong khi giữ các phần thế giới cần thiết.
        // Gọi CreateActors, RenderArena trong ActionGame.ActorRendering.cs.
        // Gọi ClearPresentation trong ActionGame.Presentation.cs.
        // Gọi EnsureWorldGeometry, CombatSeedFor, ConfigureEncounterProgression, RestoreTraversal trong ActionGame.Run.cs.
        // Gọi DrawRoom trong ActionGame.WorldRendering.cs.
        // Gọi Corridor trong RunWorldGeometry.cs.
        // Gọi ArenaBattle trong ArenaBattle.cs.
        // Gọi RenderHud trong ActionGame.Hud.cs.
        void EnterCorridor()
        {
            flowVersion++;
            inCorridor = true;
            transitioning = false;
            roomCleared = true;
            page = Page.Battle;
            paused = false;
            var source = runMap.nodes[corridorSource];
            var target = runMap.nodes[corridorTarget];
            EnsureWorldGeometry();
            var corridor = runWorld.Corridor(source.id, target.id);
            roomGeometry = corridor.Geometry;
            sceneOrigin = corridor.Origin;
            var hall = new RoomTemplateData
            {
                id = "corridor",
                type = RoomType.Corridor
            };
            battle = new ArenaBattle(-1, loadout, ultimate, hp, roomGeometry, hall, upgrades, maxHp, CombatSeedFor(corridorSource ^ corridorTarget));
            battle.Shield = runShield;
            ConfigureEncounterProgression();
            RestoreTraversal();
            ClearPresentation(true);
            DrawRoom();
            CreateActors();
            RenderHud();
            RenderArena();
        }

        // Tổng quan: Bắt đầu rời phòng qua cửa đã chọn.
        // Luồng xử lý: Game ghi nhận đang chuyển khu vực rồi xử lý việc đi qua cửa ở phía side.
        void LeaveRoom(DoorSide side)
        {
            transitioning = true;
            HandleDoorExit(side);
        }
    }
}
