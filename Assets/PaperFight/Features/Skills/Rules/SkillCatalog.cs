// ============================================================================
// CHỨC NĂNG: BÀI VÀ DÃY KỸ NĂNG
// ============================================================================

using System;
using System.Linq;
using System.Collections.Generic;

namespace PaperFight.Realtime
{

    // === Skill ===
    public sealed class Skill
    {

        // ---------------- KHAI BÁO VÀ DỮ LIỆU CẦN DÙNG ----------------
        public readonly string Id, Name, ProjectileAssetId;
        public string CopyId { get; private set; }

        // Tổng quan: Giữ thông số gốc và xác định đúng lá đang cầm để tìm cấp nâng cấp.
        internal Skill ForCopy(string id)
        {
            var copy = (Skill)MemberwiseClone();
            copy.CopyId = id;
            return copy;
        }

        public readonly SkillShape Shape;

        public readonly AttackMotion Motion;

        public readonly int Damage, Hits, Shield, Heal, Price;

        public readonly float Reach, Cooldown, Windup, Stroke, Gap, Recovery, Advance, Arc, ChargeBonus;

        public readonly bool Ultimate, Starter, ManualAim;

        public readonly int Tier;

        // Tổng quan: Tạo mô tả ngắn về tác dụng của kỹ năng.
        // Luồng xử lý: Với kỹ năng hỗ trợ, game ghi lượng giáp hoặc máu nhận được khi nhặt. Với đòn đánh, game ghi sát thương, số lượt nếu có nhiều lượt, hình dạng đòn, việc tiến tới nếu có và thông tin chiêu cuối khi phù hợp.
        public string Hint => Shape == SkillShape.Special ? PlayerSkills.SpecialHint(Id, Damage) : Shape == SkillShape.Buff ? (Shield > 0 ? "SHIELD +" + Shield : "HEAL +" + Heal) + "\nON PICKUP" : Damage + (Hits > 1 ? " × " + Hits : "") + " DMG\n" + (Shape == SkillShape.Ring ? "AROUND" : Shape == SkillShape.Thrust ? "THRUST · AIM" : "SWEEP · AIM") + (Advance > 0 ? " · ADVANCE" : "") + (Ultimate ? "\nULTIMATE" : "");


        // ---------------- ĐIỀU KIỆN VÀ XỬ LÝ CHÍNH ----------------
        // Tổng quan: Lưu đầy đủ thông tin để một kỹ năng có thể được dùng trong game.
        // Luồng xử lý: Game ghi lại tên, hình dạng, sát thương, tầm, thời gian, số lượt đánh, tác dụng hỗ trợ và các thông tin khác được cung cấp khi tạo kỹ năng.
        public Skill(string id, string name, SkillShape shape, int damage, float reach, float cooldown, int hits = 1, float advance = 0, int shield = 0, int heal = 0, bool ultimate = false, bool starter = false, int price = 80, float chargeBonus = 1, float windup = 0, float stroke = .1f, float gap = .12f, float recovery = .025f, float arc = 110, int tier = 1, bool manualAim = false, string projectileAssetId = "projectile.arrow.basic", AttackMotion motion = AttackMotion.Auto)
        {
            Motion = motion;
            Id = CopyId = id;
            Name = name;
            ProjectileAssetId = projectileAssetId;
            Shape = shape;
            Damage = damage;
            Reach = reach;
            Cooldown = cooldown;
            Hits = hits;
            Advance = advance;
            Shield = shield;
            Heal = heal;
            Ultimate = ultimate || tier >= 4;
            Starter = starter;
            Price = Ultimate ? 0 : price;
            ChargeBonus = chargeBonus;
            Windup = windup;
            Stroke = stroke;
            Gap = gap;
            Recovery = recovery;
            Arc = arc;
            Tier = tier;
            ManualAim = manualAim;
        }

        // Tổng quan: Tính lượng tác dụng sau khi nâng cấp.
        // Luồng xử lý: Nếu amount không lớn hơn 0, game giữ nguyên. Nếu lớn hơn 0, mỗi cấp làm tăng thêm một phần năm lượng ban đầu, phần tăng được làm tròn lên; levels âm được tính như 0.
        public static int UpgradeAmount(int amount, int levels = 1) => amount <= 0 ? amount : amount + (amount * Math.Max(0, levels) + 4) / 5;

        // Tổng quan: Tính thời gian hồi sau khi nâng cấp.
        // Luồng xử lý: Game lấy seconds nhân 0,85 cho mỗi cấp; nếu levels âm thì tính như chưa nâng cấp.
        public static float UpgradeCooldown(float seconds, int levels) => seconds * (float)Math.Pow(.85, Math.Max(0, levels));

        // Tổng quan: Chọn tên hiển thị của kỹ năng theo tình trạng nâng cấp.
        // Luồng xử lý: Nếu levels lớn hơn 0, game thêm dấu cộng sau Name; nếu chưa nâng thì giữ nguyên tên.
        public string UpgradedName(int levels) => Name + (levels > 0 ? " +" : "");

        // Tổng quan: Tạo mô tả kỹ năng sau khi nâng cấp.
        // Luồng xử lý: Nếu levels không lớn hơn 0, game dùng mô tả thông thường. Nếu là kỹ năng hỗ trợ, game hiển thị lượng giáp hoặc hồi máu đã nâng cùng thông báo nhận ngay; với đòn đánh, game thay số sát thương trong mô tả bằng lượng đã nâng.
        public string UpgradedHint(int levels)
        {
            if (levels <= 0)
                return Hint;
            if (Shape == SkillShape.Special)
                return PlayerSkills.SpecialHint(Id, UpgradeAmount(Damage, levels));
            if (Shape == SkillShape.Buff)
                return (Shield > 0 ? "SHIELD +" + UpgradeAmount(Shield, levels) : "HEAL +" + UpgradeAmount(Heal, levels)) + "\nON PICKUP";
            return UpgradeAmount(Damage, levels) + Hint.Substring(Damage.ToString().Length);
        }
    }


    // === Skills ===
    public static class Skills
    {

        // ---------------- KHAI BÁO VÀ DỮ LIỆU CẦN DÙNG ----------------
        public static readonly Skill Basic = PlayerSkills.Basics[0];

        // Tổng quan: Cho biết mã gốc dùng để nhận diện kỹ năng.
        // Luồng xử lý: Phần trước dấu ~ là loại kỹ năng dùng để lấy hình và luật; phần sau chỉ bản sao đã sở hữu.
        public static string BaseId(string id)
        {
            int separator = id?.IndexOf('~') ?? -1;
            return separator < 0 ? id : id.Substring(0, separator);
        }

        // Tổng quan: Tạo mã riêng mỗi khi nhận một lá mới, kể cả khi trùng loại.
        public static string NewCopy(string id) => BaseId(id) + "~" + Guid.NewGuid().ToString("N");

        // Tổng quan: Tìm thông tin của kỹ năng theo mã.
        // Luồng xử lý: Nếu id là mã đòn cơ bản, game lấy ngay đòn đó. Nếu không, game tìm trong bộ bài song đao và chiêu cuối; nếu không có mã phù hợp, việc tìm sẽ báo lỗi.
        public static Skill Get(string id)
        {
            string key = BaseId(id);
            var skill = key == Basic.Id ? Basic : key == PlayerSkills.PlayerUltimateId ? PlayerSkills.PlayerUltimate : PlayerSkills.All.Concat(UltimateSkills.All).First(s => s.Id == key);
            return id == key ? skill : skill.ForCopy(id);
        }

        // Tổng quan: Kiểm tra kỹ năng có tồn tại theo mã được cung cấp không.
        // Luồng xử lý: Game lấy mã gốc từ id, bỏ qua mã trống rồi tìm trong đòn cơ bản, bộ bài song đao và chiêu cuối.
        public static bool Exists(string id)
        {
            id = BaseId(id);
            return !string.IsNullOrEmpty(id) && (id == PlayerSkills.PlayerUltimateId || id == Basic.Id || PlayerSkills.All.Any(s => s.Id == id) || UltimateSkills.All.Any(s => s.Id == id));
        }

        // Tổng quan: Kiểm tra thẻ thuộc ô Ultimate, gồm cả ulti player và chiêu nhận từ boss.
        public static bool IsUltimate(string id) => Exists(id) && Get(id).Ultimate;

        // Tổng quan: Chọn đòn đánh cơ bản cho người chơi.
        // Luồng xử lý: Game lấy đòn đầu tiên trong PlayerSkills.Basics.
        public static Skill BasicFor() => PlayerSkills.Basics[0];

        // Tổng quan: Cho biết danh sách kỹ năng của người chơi.
        // Luồng xử lý: Game sao chép toàn bộ lá của PlayerSkills.All để bên gọi có thể dùng danh sách riêng.
        public static Skill[] ForPlayer() => PlayerSkills.All.ToArray();

        // Tổng quan: Danh mục dùng cho chỗ chọn thử, kho hình và thư viện.
        public static IEnumerable<Skill> Catalog() =>
            PlayerSkills.Basics.Concat(PlayerSkills.All).Concat(new[] { PlayerSkills.PlayerUltimate }).Concat(UltimateSkills.All);

        // Chọn đồng đều một Ultimate bậc đỏ chưa nhận từ rương boss.
        // Danh mục chung bao gồm cả Tenfold Shadow và các Ultimate được thêm sau.
        public static string DrawUltimateReward(ArenaRng rng, IEnumerable<string> claimed)
        {
            var received = new HashSet<string>(claimed.Select(BaseId));
            var options = Catalog().Where(s => s.Ultimate && s.Tier >= 4 && !received.Contains(s.Id)).ToArray();
            return options.Length == 0 ? null : options[rng.Next(options.Length)].Id;
        }

        // Tổng quan: Chọn ngẫu nhiên các lá thưởng cho người chơi.
        // Luồng xử lý: Game lấy kỹ năng người chơi không phải chiêu cuối. Game rút tối đa count lá theo mức lựa chọn của từng lá, bỏ lá đã rút khỏi lượt chọn tiếp theo; lá đã có trong owned có mức lựa chọn thấp hơn.
        // Gọi Next trong ArenaTypes.cs.
        // Gọi RarityWeight trong SkillEquipment.cs.
        public static string[] RewardFor(IEnumerable<string> owned, ArenaRng rng, int count = 3)
        {
            var options = ForPlayer().Where(s => !s.Ultimate && SkillEquipment.RarityWeight(s.Tier) > 0).ToList();
            var result = new List<string>();
            while (options.Count > 0 && result.Count < count)
            {
                // Tổng quan: Tính mức lựa chọn của một lá trong lần rút thưởng.
                // Luồng xử lý: Game lấy mức theo độ hiếm của s; nếu owned đã có lá đó, game chia mức này cho 5. Mức cuối cùng không thấp hơn 1.
                int Weight(Skill s) => Math.Max(1, SkillEquipment.RarityWeight(s.Tier) / (owned.Any(id => BaseId(id) == s.Id) ? 5 : 1));
                int weight = options.Sum(Weight), roll = rng.Next(weight), index = 0;
                for (; index < options.Count - 1; index++)
                {
                    roll -= Weight(options[index]);
                    if (roll < 0)
                        break;
                }

                result.Add(options[index].Id);
                options.RemoveAt(index);
            }

            return result.ToArray();
        }
    }
}
