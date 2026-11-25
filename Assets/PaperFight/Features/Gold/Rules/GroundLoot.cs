// ============================================================================
// CHỨC NĂNG: VÀNG VÀ NHẶT ĐỒ
// ============================================================================

using System;
using System.Collections.Generic;

namespace PaperFight.Realtime
{

    // === GroundLoot ===
    [Serializable]
    public sealed class GroundLoot
    {

        // ---------------- KHAI BÁO VÀ DỮ LIỆU CẦN DÙNG ----------------
        public V2 Position, Velocity;

        public int Amount;

        public bool Attracted;

        public float Age;
    }


    // === LootEconomy ===
    public static class LootEconomy
    {

        // ---------------- KHAI BÁO VÀ DỮ LIỆU CẦN DÙNG ----------------
        public const float MagnetRadius = ArenaBattle.PlayerHurtRadius * 6;


        // ---------------- ĐIỀU KIỆN VÀ XỬ LÝ CHÍNH ----------------
        // Tổng quan: Chọn lượng vàng rơi khi hạ một con quái.
        // Luồng xử lý: Nếu kind là boss, game chọn ngẫu nhiên từ 40 đến 60 vàng; với quái khác, game chọn từ 3 đến 8 vàng.
        // Gọi IsBoss trong EnemyRoster.cs.
        // Gọi Next trong ArenaTypes.cs.
        public static int KillGold(EnemyKind kind, ArenaRng rng) => EnemyRoster.IsBoss(kind) ? 40 + rng.Next(21) : 3 + rng.Next(6);

        // Tổng quan: Chia vàng thành các phần rơi và cho chúng văng ra từ vị trí ban đầu.
        // Luồng xử lý: Game tạo tối đa 10 phần nếu gold lớn hơn 20, hoặc tối đa 3 phần nếu không; số phần cũng không vượt quá lượng vàng. Mỗi phần bắt đầu ở position, mang một phần vàng và có hướng, tốc độ văng được chọn bằng visualRng.
        // Gọi Next, V2 trong ArenaTypes.cs.
        public static List<GroundLoot> Scatter(V2 position, int gold, ArenaRng visualRng)
        {
            var result = new List<GroundLoot>();
            // Tổng quan: Tạo các phần vàng rơi với tổng lượng đã cho.
            // Luồng xử lý: Game chia amount thành nhiều phần nhưng không vượt quá limit, phân đều vàng và chia phần dư cho những phần đầu. Mỗi phần được cho văng ra quanh position với độ lệch hướng và tốc độ ngẫu nhiên; coin hiện không làm thay đổi cách tạo.
            void Add(int amount, bool coin, int limit)
            {
                int pieces = Math.Min(amount, limit);
                for (int i = 0; i < pieces; i++)
                {
                    float angle = (i + visualRng.Next(40) * .01f) / pieces * (float)Math.PI * 2, speed = 3.2f + visualRng.Next(100) * .027f;
                    result.Add(new GroundLoot { Position = position, Amount = amount / pieces + (i < amount % pieces ? 1 : 0), Velocity = new V2((float)Math.Cos(angle), (float)Math.Sin(angle)) * speed });
                }
            }

            Add(gold, true, gold > 20 ? 10 : 3);
            return result;
        }

        // Tổng quan: Di chuyển một phần vàng và kiểm tra người chơi đã nhặt được chưa.
        // Luồng xử lý: Trong 0,45 giây đầu, vàng văng ra rồi chậm dần. Sau đó, nếu người chơi ở trong phạm vi hút có tính magnetFactor, vàng bắt đầu bay về phía người chơi và tiếp tục bị hút; khi đến đủ gần hoặc có thể tới trong bước này, game báo đã nhặt được.
        public static bool Advance(GroundLoot drop, V2 player, float dt, float magnetFactor = 1)
        {
            drop.Age += dt;
            if (drop.Age < .45f)
            {
                drop.Position += drop.Velocity * dt;
                drop.Velocity *= Math.Max(0, 1 - dt * 4);
                return false;
            }

            var delta = player - drop.Position;
            float distance = delta.Length;
            if (distance <= MagnetRadius * magnetFactor)
                drop.Attracted = true;
            if (!drop.Attracted)
                return false;
            float travel = (7 + Math.Min(10, drop.Age * 3)) * dt;
            if (distance <= Math.Max(.13f, travel))
                return true;
            drop.Position += delta.Normalized * travel;
            return false;
        }
    }
}
