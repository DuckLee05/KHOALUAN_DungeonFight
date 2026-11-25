// ============================================================================
// CHỨC NĂNG: BÀI VÀ DÃY KỸ NĂNG
// ============================================================================

using System;
using System.Collections.Generic;
using System.Linq;

namespace PaperFight.Realtime
{
    public sealed partial class ArenaBattle
    {

        // ---------------- KHAI BÁO VÀ DỮ LIỆU CẦN DÙNG ----------------
        public readonly float[] ComboCooldowns = new float[2];

        readonly int[] comboPositions = new int[2];

        readonly float[] comboResetTimes = new float[2];

        sealed class ComboRun
        {

            // ---------------- KHAI BÁO VÀ DỮ LIỆU CẦN DÙNG ----------------
            public Skill[] Cards;

            public int Next, Group;

            public float Wait;

            public string Displayed;
        }

        // Tổng quan: Các lá tự hoạt động sau khi tung có thể dùng ngay cả khi player đang lướt.
        static bool IsInstantSkill(Skill skill) => skill.Id == PlayerSkills.StormId || skill.Id == PlayerSkills.BombId ||
            skill.Id == PlayerSkills.ShurikenId || skill.Id == PlayerSkills.BladeRainId;

        readonly List<ComboRun> comboRuns = new List<ComboRun>();

        readonly int[][] cachedGroupSlots = new int[2][];

        readonly Skill[][] cachedGroupCards = new Skill[2][];

        readonly string[] cachedEquipment = new string[SkillEquipment.SlotCount];

        readonly int[] cachedUnlocks =
        {
            -1,
            -1
        };


        // ---------------- ĐIỀU KIỆN VÀ XỬ LÝ CHÍNH ----------------
        // Tổng quan: Tìm các ô có lá kỹ năng đang dùng được trong một dãy.
        // Luồng xử lý: Nếu group không thuộc hai dãy thì không có ô nào. Với dãy hợp lệ, game xem số ô đã mở và các lá đang trang bị; khi có thay đổi, game cập nhật lại những ô chứa lá cùng thông tin của chúng, còn không thì dùng kết quả đã ghi nhớ.
        // Gọi Get trong SkillCatalog.cs.
        // Gọi IsCard trong SkillEquipment.cs.
        int[] GroupSlots(int group)
        {
            if (group < 0 || group >= 2)
                return Array.Empty<int>();
            int start = group * SkillEquipment.SlotsPerGroup, count = Math.Max(0, Math.Min(SkillEquipment.SlotsPerGroup, UnlockedSkillSlots / 2));
            bool changed = cachedGroupSlots[group] == null || cachedUnlocks[group] != count;
            for (int i = start; i < start + SkillEquipment.SlotsPerGroup; i++)
                if (cachedEquipment[i] != Loadout[i])
                    changed = true;
            if (changed)
            {
                cachedUnlocks[group] = count;
                for (int i = start; i < start + SkillEquipment.SlotsPerGroup; i++)
                    cachedEquipment[i] = Loadout[i];
                cachedGroupSlots[group] = Enumerable.Range(start, count).Where(i => SkillEquipment.IsCard(Loadout[i])).ToArray();
                cachedGroupCards[group] = cachedGroupSlots[group].Select(i => Skills.Get(Loadout[i])).ToArray();
            }

            return cachedGroupSlots[group];
        }

        // Tổng quan: Cho biết các lá kỹ năng trong một dãy.
        // Luồng xử lý: Game cập nhật thông tin dãy group nếu cần, rồi đưa ra các lá trong dãy hợp lệ; nếu group không hợp lệ thì không có lá nào.
        public Skill[] GroupCards(int group)
        {
            GroupSlots(group);
            return group >= 0 && group < 2 ? cachedGroupCards[group] : Array.Empty<Skill>();
        }

        // Tổng quan: Cho biết lá sẽ được chọn tiếp theo trong dãy.
        // Luồng xử lý: Game tìm các ô có lá của group. Nếu không có lá thì không chọn gì; nếu có, game lấy lá tại vị trí hiện tại và không chọn vượt quá lá cuối.
        public string ComboCardId(int group)
        {
            var slots = GroupSlots(group);
            return slots.Length == 0 ? null : Loadout[slots[Math.Min(comboPositions[group], slots.Length - 1)]];
        }

        // Tổng quan: Cho biết thời gian hồi của lá tiếp theo trong dãy.
        // Luồng xử lý: Nếu group có lá được chọn tiếp theo, game lấy thời gian hồi của lá đó; nếu không có thì thời gian là 0.
        // Gọi CooldownDuration trong ArenaBattle.SkillProgress.cs.
        // Gọi Get trong SkillCatalog.cs.
        public float ComboCooldownDuration(int group) => ComboCardId(group)is string id ? CooldownDuration(Skills.Get(id)) : 0;

        // Tổng quan: Đưa một dãy đòn về lá đầu tiên.
        // Luồng xử lý: Nếu group hợp lệ, game đưa vị trí về đầu, xóa thời gian chờ đưa dãy về đầu và cập nhật thời gian hồi của lá hiện tại.
        public void ResetCombo(int group)
        {
            if (group < 0 || group >= 2)
                return;
            comboPositions[group] = 0;
            comboResetTimes[group] = 0;
            RefreshComboCooldown(group);
        }

        // Tổng quan: Cập nhật thời gian hồi được ghi nhận cho lá hiện tại của dãy.
        // Luồng xử lý: Nếu group không có lá thì đặt thời gian hồi của dãy bằng 0. Nếu có, game lấy thời gian hồi còn lại của lá đang được chọn, không chọn vượt quá lá cuối.
        void RefreshComboCooldown(int group)
        {
            var slots = GroupSlots(group);
            ComboCooldowns[group] = slots.Length == 0 ? 0 : Cooldowns[slots[Math.Min(comboPositions[group], slots.Length - 1)]];
        }

        // Tổng quan: Thử dùng lá tiếp theo trong một dãy đòn.
        // Luồng xử lý: Game từ chối nếu group không hợp lệ, người chơi đã thua, đã qua cửa, đang choáng, đang tung ulti, dãy trống hoặc lá đang chọn chưa hồi xong. Nếu dùng được, game đặt thời gian hồi cho lá, ghi thời gian đưa dãy về đầu khi đây là lá đầu, rồi chuyển lựa chọn sang lá tiếp theo và quay về đầu sau lá cuối. Game chuẩn bị lượt dùng; nếu đang lướt thì đợi, còn không thì ra đòn ngay.
        // Gọi CooldownDuration trong ArenaBattle.SkillProgress.cs.
        // Gọi Get trong SkillCatalog.cs.
        public bool UseCombo(int group)
        {
            if (group < 0 || group >= 2 || Lost || ExitedDoor.HasValue || Stun > 0 || HasUltimateMotion)
                return false;
            var slots = GroupSlots(group);
            if (slots.Length == 0)
                return false;
            int position = Math.Min(comboPositions[group], slots.Length - 1), slot = slots[position];
            if (Cooldowns[slot] > 0)
            {
                RefreshComboCooldown(group);
                return false;
            }

            var skill = Skills.Get(Loadout[slot]);
            bool instant = IsInstantSkill(skill);
            InterruptBasicCast();
            Cooldowns[slot] = SkipPlayerCooldowns ? 0 : CooldownDuration(skill);
            if (position == 0)
                comboResetTimes[group] = CooldownDuration(skill);
            comboPositions[group] = (position + 1) % slots.Length;
            RefreshComboCooldown(group);
            var run = new ComboRun
            {
                Cards = new[]
                {
                    skill
                },
                Group = group
            };
            comboRuns.Add(run);
            if (instant || DashTime <= 0)
            {
                DispatchComboCard(run);
                if (run.Wait <= 0)
                    comboRuns.Remove(run);
            }
            return true;
        }

        // Tổng quan: Bắt đầu ra đòn từ lá đã chọn trong dãy.
        // Luồng xử lý: Game lấy lá tiếp theo của run, bắt đầu đòn với tốc độ 1,4 lần, ghi nhận việc sử dụng và đặt thời gian chờ theo thời gian chuẩn bị, ra đòn và hồi của lá.
        // Gọi ArenaEvent trong ArenaTypes.cs.
        // Gọi StartCast trong ArenaBattle.Casting.cs.
        void DispatchComboCard(ComboRun run)
        {
            const float speed = 1.4f;
            var skill = run.Cards[run.Next++];
            if (skill.Shape == SkillShape.Special)
            {
                UseSpecialCard(skill);
                run.Displayed = skill.CopyId;
                // Nhịp tung ngắn. Hiệu ứng sau khi rời tay chạy riêng.
                run.Wait = IsInstantSkill(skill) ? 0 : ThousandCutsDuration;
            }
            else
            {
                StartCast(skill, 0, speed, run);
                run.Wait = (skill.Windup + Math.Max(0, skill.Hits - 1) * skill.Gap + skill.Stroke + skill.Recovery) / speed;
            }
            Events.Add(new ArenaEvent(ArenaSignal.Used, Player, 0, skill.Name) { SkillId = skill.Id });
        }

        // Tổng quan: Cập nhật hai dãy đòn và những lượt dùng lá đang chờ.
        // Luồng xử lý: Game giảm thời gian đưa từng dãy về đầu, đưa về lá đầu khi hết giờ và cập nhật thời gian hồi. Nếu người chơi đang lướt hoặc choáng, game tạm dừng xử lý các lượt dùng lá; khi có thể tiếp tục, lượt chưa ra đòn sẽ được bắt đầu, còn lượt đã bắt đầu được chờ đến hết thời gian rồi bỏ khỏi danh sách xử lý.
        void AdvanceCombos(float dt)
        {
            for (int group = 0; group < 2; group++)
            {
                if (comboResetTimes[group] > 0)
                {
                    comboResetTimes[group] = Math.Max(0, comboResetTimes[group] - dt);
                    if (comboResetTimes[group] <= 0)
                        comboPositions[group] = 0;
                }

                RefreshComboCooldown(group);
            }

            if (DashTime > 0 || Stun > 0)
                return;
            for (int i = comboRuns.Count - 1; i >= 0; i--)
            {
                var run = comboRuns[i];
                if (run.Next == 0)
                {
                    DispatchComboCard(run);
                    continue;
                }

                run.Wait -= dt * AttackSpeedFactor;
                if (run.Wait <= 0)
                    comboRuns.RemoveAt(i);
            }
        }
    }
}
