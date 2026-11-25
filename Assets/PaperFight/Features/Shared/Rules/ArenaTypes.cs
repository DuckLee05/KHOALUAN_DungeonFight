// ============================================================================
// CHỨC NĂNG: CÔNG CỤ DÙNG CHUNG
// ============================================================================

using System;

namespace PaperFight.Realtime
{

    // === V2 ===
    [Serializable]
    public struct V2
    {

        // ---------------- KHAI BÁO VÀ DỮ LIỆU CẦN DÙNG ----------------
        public float X, Y;

        // Tổng quan: Cho biết bình phương độ dài của hướng hoặc khoảng cách đang xét.
        // Luồng xử lý: Game lấy X nhân với chính nó, làm tương tự với Y rồi cộng hai kết quả.
        public float LengthSquared => X * X + Y * Y;

        // Tổng quan: Cho biết độ dài của hướng hoặc khoảng cách đang xét.
        // Luồng xử lý: Game lấy căn bậc hai của LengthSquared để có độ dài thực tế.
        public float Length => (float)Math.Sqrt(LengthSquared);

        // Tổng quan: Cho biết hướng với độ dài được đưa về 1.
        // Luồng xử lý: Nếu Length đủ lớn, game giữ hướng cũ và đưa độ dài về 1; nếu quá nhỏ, game dùng hướng sang phải.
        public V2 Normalized => Length > .0001f ? this / Length : new V2(1, 0);


        // ---------------- HÀM DÙNG CHUNG VÀ CÁCH XỬ LÝ ----------------
        // Tổng quan: Tạo thông tin vị trí hoặc hướng trên mặt phẳng.
        // Luồng xử lý: Game lưu x thành X và y thành Y để dùng cho việc xác định vị trí, hướng hoặc khoảng cách.
        // Dùng từ các thư mục Boss, BossPortal, Collision, CombatFeedback, Dungeon, Enemies, EnemyAttacks, GameLoop, Gold, Melee, PlayerMovement, Stations.
        public V2(float x, float y)
        {
            X = x;
            Y = y;
        }

        // Tổng quan: Kết hợp hai vị trí hoặc hướng để tìm kết quả mới.
        // Luồng xử lý: Game cộng phần ngang của a với b, rồi làm tương tự với phần dọc.
        public static V2 operator +(V2 a, V2 b) => new V2(a.X + b.X, a.Y + b.Y);

        // Tổng quan: Tìm độ chênh giữa hai vị trí hoặc hướng.
        // Luồng xử lý: Game lấy phần ngang của a trừ b, rồi làm tương tự với phần dọc.
        public static V2 operator -(V2 a, V2 b) => new V2(a.X - b.X, a.Y - b.Y);

        // Tổng quan: Thay đổi độ dài của một hướng hoặc khoảng dịch chuyển.
        // Luồng xử lý: Game nhân cả phần ngang lẫn phần dọc của a với n.
        public static V2 operator *(V2 a, float n) => new V2(a.X * n, a.Y * n);

        // Tổng quan: Chia nhỏ một hướng hoặc khoảng dịch chuyển.
        // Luồng xử lý: Game chia cả phần ngang lẫn phần dọc của a cho n.
        public static V2 operator /(V2 a, float n) => new V2(a.X / n, a.Y / n);

        // Tổng quan: Tính mức độ cùng hướng của hai hướng để game dùng trong các phép xét.
        // Luồng xử lý: Game nhân phần ngang của a với b, làm tương tự với phần dọc rồi cộng hai kết quả; độ dài của hai hướng cũng ảnh hưởng đến kết quả.
        // Dùng từ các thư mục Collision, Melee, PlayerMovement.
        public static float Dot(V2 a, V2 b) => a.X * b.X + a.Y * b.Y;

        // Tổng quan: Tính khoảng cách giữa hai vị trí.
        // Luồng xử lý: Game tìm độ chênh từ a đến b rồi lấy độ dài của khoảng đó.
        // Dùng từ các thư mục ArenaView, BossPortal, Collision, Dungeon, Enemies, Gold, PlayerHealth, PlayerMovement, Shop, Stations.
        public static float Distance(V2 a, V2 b) => (a - b).Length;
    }


    // === SkillShape ===
    public enum SkillShape
    {
        Sweep = 0,
        Thrust = 1,
        Ring = 2,
        Buff = 3,
        Special = 4
    }


    // === EnemyKind ===
    public enum EnemyKind
    {
        Sweeper = 0,
        Runner = 1,
        Archer = 2,
        Mage = 3,
        Boss = 8,
        GloomToad = 9
    }


    // === BossAttack ===
    public enum BossAttack
    {
        WingCleave = 11,
        PrismBeam = 12,
        StarRain = 13,
        ShockNova = 14,
        OrbitShards = 15,
        FeatherDrive = 16,
        GalePierce = 17
    }


    // === BossSpecial ===
    public enum BossSpecial
    {
        None = 0,
        SkyDive = 3
    }


    // === ArenaSignal ===
    public enum ArenaSignal
    {
        Swing = 0,
        Hit = 1,
        PlayerHit = 2,
        Miss = 3,
        Interrupted = 4,
        Guard = 5,
        Heal = 6,
        EnemySwing = 7,
        Shot = 8,
        Won = 9,
        Lost = 10,
        Used = 11,
        Phase = 12,
        Trap = 13,
        Death = 14,
        AttackSound = 16,
        ProjectileCut = 18,
        UltimateChargeStart = 19,
        UltimatePulse = 20,
        BombBlast = 21
    }


    // === ArenaEvent ===
    public sealed class ArenaEvent
    {

        // ---------------- KHAI BÁO VÀ DỮ LIỆU CẦN DÙNG ----------------
        public ArenaSignal Signal;

        public EnemyKind EnemyKind;

        public BossAttack BossAttack;

        public BossSpecial BossSpecial;

        public bool Friendly;

        public V2 Position, Direction;

        public int Amount, HitIndex, CastId;

        public int SwingSequence = -1;

        public string Text, SkillId;

        public bool ArrowDamage, UltimateHit;

        public SkillShape Shape;

        public AttackMotion Motion;

        public float Reach, Duration, Arc;


        // ---------------- HÀM DÙNG CHUNG VÀ CÁCH XỬ LÝ ----------------
        // Tổng quan: Ghi lại thông tin ban đầu của một sự kiện trong trận.
        // Luồng xử lý: Game lưu loại sự kiện signal, vị trí position, lượng liên quan amount và nội dung text để những phần khác sử dụng.
        // Dùng từ các thư mục Audio, Boss, PulsedUltimates, Dungeon, Enemies, EnemyAttacks, Melee, PlayerHealth, PlayerMovement, Skills.
        public ArenaEvent(ArenaSignal signal, V2 position, int amount = 0, string text = "")
        {
            Signal = signal;
            Position = position;
            Amount = amount;
            Text = text;
        }
    }


    // === ArenaRng ===
    public sealed class ArenaRng
    {

        // ---------------- KHAI BÁO VÀ DỮ LIỆU CẦN DÙNG ----------------
        public uint State;


        // ---------------- HÀM DÙNG CHUNG VÀ CÁCH XỬ LÝ ----------------
        // Tổng quan: Chuẩn bị cách tạo dãy số ngẫu nhiên cho trận đấu.
        // Luồng xử lý: Game dùng seed làm điểm bắt đầu; nếu seed bằng 0 thì dùng 1.
        // Dùng từ các thư mục Dungeon, GameLoop, Gold, Save.
        public ArenaRng(uint seed)
        {
            State = seed == 0 ? 1 : seed;
        }

        // Tổng quan: Tạo số tiếp theo trong dãy số ngẫu nhiên.
        // Luồng xử lý: Game biến đổi State hiện tại qua nhiều bước, lưu kết quả mới vào State rồi đưa số đó ra. Cùng điểm bắt đầu sẽ cho cùng dãy kết quả.
        public uint Next()
        {
            uint x = State;
            x ^= x << 13;
            x ^= x >> 17;
            x ^= x << 5;
            return State = x;
        }

        // Tổng quan: Chọn số ngẫu nhiên trong giới hạn mong muốn.
        // Luồng xử lý: Nếu max nhỏ hơn 1, game báo lỗi vì không có khoảng hợp lệ. Nếu không, game lấy số tiếp theo và đưa về khoảng từ 0 đến nhỏ hơn max.
        // Dùng từ các thư mục Boss, PulsedUltimates, Dungeon, Enemies, Gold, Melee, Skills.
        public int Next(int max)
        {
            if (max < 1)
                throw new ArgumentOutOfRangeException(nameof(max));
            return (int)(Next() % (uint)max);
        }
    }
}
