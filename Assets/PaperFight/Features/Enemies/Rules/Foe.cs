// ============================================================================
// CHỨC NĂNG: QUÁI VÀ ĐỢT QUÁI
// ============================================================================

using System;

namespace PaperFight.Realtime
{
    public sealed partial class Foe
    {

        // ---------------- KHAI BÁO VÀ DỮ LIỆU CẦN DÙNG ----------------
        public readonly EnemyKind Kind;

        public readonly float SizeScale;

        public V2 Position, Aim, Target, KnockVelocity, WanderDirection;

        public int Hp, MaxHp, AttackCount, ContactDamage, EncounterTier, BossBeat, BossCastCount;

        public float DifficultyDamageScale = 1;

        public float Clock = 1.5f, Stun, KnockTime, InterruptResist, ChaseTime = 1.15f, ChasePause, HitFlash, AttackPoseTime;

        public float WanderTime, LungeTime, LungeElapsed, VolleyWait;

        public int VolleyRemaining, VolleyBeat;

        public V2 LungeStart, LungeDirection;

        public bool LungeHit, LungeBoss;

        public bool Winding, SwingStarted;

        public BossAttack BossSkill, LastBossSkill;

        public const float BodyCenterOffset = .84f;

        // Tổng quan: Xác định tâm vùng cơ thể dùng để xét trúng đòn.
        // Luồng xử lý: Game lấy Position rồi dịch lên theo Radius và BodyCenterOffset.
        // Gọi V2 trong ArenaTypes.cs.
        public V2 HurtCenter => Position + new V2(0, -Radius * BodyCenterOffset);

        // Tổng quan: Cho biết bán kính dùng để xét quái trúng đòn.
        // Luồng xử lý: Game dùng cùng giá trị với Radius.
        public float HurtRadius => Radius;

        // Tổng quan: Xác định vùng chân của quái trong phòng.
        // Luồng xử lý: Game dựa vào Position và Radius để xác định vùng chân.
        // Gọi Enemy trong ActorFootprint.cs.
        public ActorFootprint Footprint => ActorFootprint.Enemy(Position, Radius);

        // Tổng quan: Cho biết con quái này có phải boss không.
        // Luồng xử lý: Game kiểm tra loại quái trong Kind; loại Boss được nhận là boss.
        // Gọi IsBoss trong EnemyRoster.cs.
        public bool IsBoss => EnemyRoster.IsBoss(Kind);

        // Tổng quan: Xác định bán kính của quái theo loại và kích thước.
        // Luồng xử lý: Game chọn bán kính gốc theo Kind, trong đó boss có bán kính lớn nhất, rồi điều chỉnh theo SizeScale.
        public float Radius => SizeScale * (IsBoss ? 1.05f : Kind == EnemyKind.Sweeper ? .55f : Kind == EnemyKind.Mage ? .5f : Kind == EnemyKind.Archer ? .43f : .44f);

        // Tổng quan: Cho biết đòn hiện tại được tính là đánh xa hay không.
        // Luồng xử lý: Archer và Mage được tính là đánh xa. Boss cũng được tính là đánh xa, trừ khi đang dùng FeatherDrive, GalePierce, WingCleave hoặc ShockNova.
        public bool Ranged => Kind == EnemyKind.GloomToad || Kind == EnemyKind.Archer || Kind == EnemyKind.Mage || IsBoss && BossSkill != BossAttack.FeatherDrive && BossSkill != BossAttack.GalePierce && BossSkill != BossAttack.WingCleave && BossSkill != BossAttack.ShockNova;

        // Tổng quan: Cho biết quái có dùng đòn đánh xuống đất không.
        // Luồng xử lý: Game chọn Mage và boss đang dùng StarRain; các trường hợp khác không được tính là đòn đánh xuống đất.
        public bool GroundCast => Kind == EnemyKind.Mage || IsBoss && (BossSkill == BossAttack.StarRain);

        // Tổng quan: Cho biết quái có được xem là không thể ngăn đòn không.
        // Luồng xử lý: Game áp dụng điều này cho boss.
        public bool Unstoppable => IsBoss;

        // Tổng quan: Cho biết tầm đánh của quái.
        // Luồng xử lý: Boss có tầm 2,25; Runner có tầm 1,05; các quái còn lại có tầm 1,4.
        public float Reach => Kind == EnemyKind.GloomToad ? 8 : IsBoss ? 2.25f : Kind == EnemyKind.Runner ? 1.05f : 1.4f;

        // Tổng quan: Cho biết độ rộng góc quét của đòn đánh.
        // Luồng xử lý: Runner có góc 50 độ, boss có góc 130 độ và các quái còn lại có góc 100 độ.
        public float Arc => Kind == EnemyKind.Runner ? 50 : IsBoss ? 130 : 100;

        // Tổng quan: Tính sát thương của quái.
        // Luồng xử lý: Game lấy sát thương theo loại và cách đánh, tăng theo EncounterTier rồi nhân với DifficultyDamageScale. Kết quả được làm tròn lên thành số nguyên.
        // Gọi EnemyDamage trong ArenaBalance.cs.
        public int Damage => (int)Math.Ceiling(ArenaBalance.EnemyDamage(Kind, Ranged) * (EncounterTier <= 0 ? 1 : EncounterTier == 1 ? 1.35f : 1.65f) * DifficultyDamageScale);

        // Tổng quan: Cho biết thời gian quái chuẩn bị đòn.
        // Luồng xử lý: Game dùng thời gian báo đòn WarningDuration, hiện là 0,8 giây.
        public float Windup => WarningDuration;

        public const float WarningDuration = .8f;

        // Tổng quan: Cho biết có đủ điều kiện báo trước đòn đánh không.
        // Luồng xử lý: Quái phải còn sống và đang chuẩn bị đòn; boss được báo ngay, còn quái khác chờ tư thế đánh trước đó kết thúc.
        public bool AttackWarning => Hp > 0 && Winding && (IsBoss || AttackPoseTime <= 0);

        // Tổng quan: Cho biết bán kính vùng đánh xuống đất.
        // Luồng xử lý: Boss dùng bán kính 1,05; quái khác dùng 0,75.
        public float GroundRadius => IsBoss ? 1.05f : .75f;

        // Gọi V2 trong ArenaTypes.cs.
        public V2 BossBeatAim
        {
            // Tổng quan: Xác định hướng đánh của từng lượt trong chuỗi của boss.
            // Luồng xử lý: Với WingCleave, game nghiêng hướng Aim luân phiên sang hai bên theo BossBeat. Những đòn khác giữ nguyên hướng Aim.
            get
            {
                if (BossSkill != BossAttack.WingCleave)
                    return Aim;
                float a = BossBeat % 2 == 0 ? -.28f : .28f;
                return new V2(Aim.X * (float)Math.Cos(a) - Aim.Y * (float)Math.Sin(a), Aim.X * (float)Math.Sin(a) + Aim.Y * (float)Math.Cos(a));
            }
        }

        // Tổng quan: Cho biết vị trí dùng làm tâm đòn đánh xuống đất của boss.
        // Luồng xử lý: Game dùng vị trí đã ngắm trong Target.
        public V2 BossGroundOrigin => Target;

        // Tổng quan: Cho biết vùng nguy hiểm của đòn boss.
        // Luồng xử lý: Game lấy vùng tương ứng với đòn đang dùng từ NewBossDangerArea.
        public DamageArea BossDangerArea => NewBossDangerArea;

        // Tổng quan: Cho biết tiến độ chuẩn bị đòn đánh xuống đất.
        // Luồng xử lý: Game so thời gian còn lại Clock với thời gian chuẩn bị Windup; mức tiến độ nằm trong khoảng từ 0 đến 1.
        public float GroundProgress => Math.Max(0, Math.Min(1, 1 - Clock / Windup));

        public float AttackPeriod
        {
            // Tổng quan: Cho biết khoảng thời gian dành cho một chu kỳ tấn công.
            // Luồng xử lý: Boss dùng 2,4 giây khi còn trên nửa máu và 1,7 giây khi còn từ nửa máu trở xuống. Runner dùng 2,6 giây và các quái khác dùng 3,4 giây.
            get
            {
                if (IsBoss)
                    return Kind == EnemyKind.Boss && Hp * 2 <= MaxHp ? 1.7f : 2.4f;
                return Kind == EnemyKind.GloomToad ? 4.8f : Kind == EnemyKind.Runner ? 2.6f : 3.4f;
            }
        }

        // Tổng quan: Cho biết thời gian nghỉ sau khi đánh.
        // Luồng xử lý: Game lấy thời gian của cả chu kỳ AttackPeriod trừ thời gian chuẩn bị Windup.
        public float Recovery => AttackPeriod - Windup;

        // Tổng quan: Cho biết tốc độ di chuyển của quái.
        // Luồng xử lý: Game dùng tốc độ cơ bản BaseSpeed của loại quái đó.
        public float Speed => BaseSpeed;

        // Tổng quan: Chọn tốc độ di chuyển cơ bản theo loại quái.
        // Luồng xử lý: Runner đi với tốc độ 2,8; boss 2,05; Mage 2,15; các quái còn lại 2,35.
        float BaseSpeed => Kind == EnemyKind.GloomToad ? 2.25f : Kind == EnemyKind.Runner ? 2.8f : IsBoss ? 2.05f : Kind == EnemyKind.Mage ? 2.15f : 2.35f;

        // Tổng quan: Chọn tên của quái.
        // Luồng xử lý: Game dựa vào Kind để chọn tên tương ứng; nếu không thuộc các loại được nêu riêng, tên là Moss Hexer.
        public string Name => Kind == EnemyKind.GloomToad ? "Gloom Toad" : Kind == EnemyKind.Boss ? "Hollow Sovereign" : Kind == EnemyKind.Sweeper ? "Thorn Sweeper" : Kind == EnemyKind.Runner ? "Briar Runner" : Kind == EnemyKind.Archer ? "Briar Archer" : "Moss Hexer";

        // Tổng quan: Tạo nội dung mô tả ý định tấn công của quái.
        // Luồng xử lý: Với boss, game ghi tên đòn, lượt đánh, sát thương và dòng UNSTOPPABLE. Các loại quái còn lại có nội dung tương ứng với cách đánh của chúng.
        public string Intent => IsBoss ? BossSkill.ToString().ToUpperInvariant() + " / BEAT " + (BossBeat + 1) + " / " + Damage + "\nUNSTOPPABLE" : Kind == EnemyKind.Runner ? "FORWARD POUNCE" : Kind == EnemyKind.Mage ? "GROUND HEX" : Kind == EnemyKind.Archer ? "AIMED ARROW" : Kind == EnemyKind.GloomToad ? "CONE SHOT" : "CLOSE CLAW SWEEP";


        // ---------------- ĐIỀU KIỆN VÀ XỬ LÝ CHÍNH ----------------
        // Tổng quan: Chuẩn bị thông tin ban đầu khi tạo một con quái.
        // Luồng xử lý: Game lưu loại và vị trí, đặt máu hiện tại và máu tối đa bằng hp, cho quái hướng sang trái và giới hạn size trong khoảng 0,65 đến 1,5. Thời gian chờ ban đầu được đặt bằng thời gian báo đòn trừ thời gian chuẩn bị đòn.
        // Gọi V2 trong ArenaTypes.cs.
        public Foe(EnemyKind kind, V2 position, int hp, float size = 1)
        {
            Kind = kind;
            Position = position;
            Hp = MaxHp = hp;
            Aim = new V2(-1, 0);
            SizeScale = Math.Max(.65f, Math.Min(1.5f, size));
            Clock = WarningDuration - Windup;
        }
    }
}
