// ============================================================================
// CHỨC NĂNG: QUÁI VÀ ĐỢT QUÁI
// ============================================================================

using System;
using System.Collections.Generic;
using System.Linq;

namespace PaperFight.Realtime
{

    // === EnemySpawnDrop ===
    public sealed class EnemySpawnDrop
    {

        // ---------------- KHAI BÁO VÀ DỮ LIỆU CẦN DÙNG ----------------
        public Foe Foe;

        public float Age, Delay;

        // Tổng quan: Cho biết quái đang rơi xuống đến đâu trước khi xuất hiện.
        // Luồng xử lý: Game nhìn thời gian đã chờ Age so với Delay; trong 0,38 giây cuối, mức rơi tăng dần từ 0 đến 1 và không vượt hai mức đó.
        public float FallProgress => Math.Max(0, Math.Min(1, (Age - Delay + .38f) / .38f));

        // Tổng quan: Cho biết đã đến lúc bắt đầu cho quái rơi xuống chưa.
        // Luồng xử lý: Khi Age còn cách Delay nhiều nhất 0,38 giây, game xem quái đã bắt đầu rơi.
        public bool Falling => Age >= Delay - .38f;
    }


    // === Foe ===
    public sealed partial class Foe
    {

        // ---------------- KHAI BÁO VÀ DỮ LIỆU CẦN DÙNG ----------------
        public BossSpecial Special;

        public bool HalfHealthTriggered, BossHidden, FlightHit;

        public int SpecialBeat;

        public float SpecialClock, SpecialCooldown, SpecialFlight, FlightElapsed;

        public V2 FlightStart, FlightEnd, SpecialLanding;

        public float PerimeterDirection;
    }


    // === ArenaBattle ===
    public sealed partial class ArenaBattle
    {

        // ---------------- KHAI BÁO VÀ DỮ LIỆU CẦN DÙNG ----------------
        public readonly List<EnemySpawnDrop> SpawnDrops = new List<EnemySpawnDrop>();

        // Tổng quan: Cho biết mức dùng để tính tốc độ tấn công.
        // Luồng xử lý: Hiện mức này luôn là 1.
        public float AttackSpeedFactor => 1;

        public const float PhaseGap = 1, SpawnStagger = .20f;


        // ---------------- ĐIỀU KIỆN VÀ XỬ LÝ CHÍNH ----------------
        // Tổng quan: Chuẩn bị quái và thông báo cho một đợt trong phòng.
        // Luồng xử lý: Game chọn những quái thuộc phase, tạo từng con và tìm chỗ đứng tránh người chơi, vật cản cùng những quái đã có hoặc đang chờ. Các con được hẹn xuất hiện cách nhau 0,2 giây sau khoảng chờ đầu tiên; sau đó game ghi nhận thông báo số đợt.
        // Gọi MakeEncounterFoe trong ArenaBattle.EnemyFactory.cs.
        // Gọi Kind trong EnemyRoster.cs.
        // Gọi Find trong RoomSpawnSafety.cs.
        // Gọi ArenaEvent trong ArenaTypes.cs.
        void SchedulePhase(int phase)
        {
            int index = 0;
            foreach (var item in enemyBlueprint.Where(x => Math.Max(1, x.phase) == phase))
            {
                var kind = EnemyRoster.Kind(item.kind);
                var foe = MakeEncounterFoe(item);
                var reserved = Foes.Concat(SpawnDrops.Select(d => d.Foe)).ToArray();
                foe.Position = RoomSpawnSafety.Find(foe, Room, Obstacles, reserved, Player);
                SpawnDrops.Add(new EnemySpawnDrop { Foe = foe, Delay = PhaseGap + index++ * SpawnStagger });
            }

            Events.Add(new ArenaEvent(ArenaSignal.Phase, Room.Center, phase, "PHASE " + phase + " / " + PhaseCount));
        }

        // Tổng quan: Đưa những quái đã chờ đủ vào trận và tạo hiệu ứng xuất hiện.
        // Luồng xử lý: Game tăng Age của từng con đang chờ. Con nào chưa đủ Delay thì tiếp tục chờ; con đã đủ sẽ được tìm lại chỗ an toàn, đưa vào trận, bỏ khỏi danh sách chờ và tạo hiệu ứng ở chân.
        // Gọi DamageArea trong DamageArea.cs.
        // Gọi Find trong RoomSpawnSafety.cs.
        // Gọi EnemySpell trong EnemySpellEffect.cs.
        // Gọi V2 trong ArenaTypes.cs.
        void AdvanceSpawnDrops(float dt)
        {
            for (int i = 0; i < SpawnDrops.Count;)
            {
                var drop = SpawnDrops[i];
                drop.Age += dt;
                if (drop.Age < drop.Delay)
                {
                    i++;
                    continue;
                }

                drop.Foe.Position = RoomSpawnSafety.Find(drop.Foe, Room, Obstacles, Foes, Player);
                Foes.Add(drop.Foe);
                SpawnDrops.RemoveAt(i);
                EnemySpell(drop.Foe, EnemySpellKind.SpawnImpact, new DamageArea(drop.Foe.Footprint.Center, new V2(1, 0), SkillShape.Ring, .45f, 360), .35f);
            }
        }
    }
}
