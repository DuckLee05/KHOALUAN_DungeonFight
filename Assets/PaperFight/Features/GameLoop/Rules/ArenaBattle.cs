// ============================================================================
// CHỨC NĂNG: ĐIỀU HÀNH GAME
// ============================================================================

using System;
using System.Collections.Generic;
using System.Linq;

namespace PaperFight.Realtime
{
    public sealed partial class ArenaBattle
    {

        // ---------------- KHAI BÁO VÀ DỮ LIỆU CẦN DÙNG ----------------
        public const float Width = 28, Height = 16, PlayerRadius = .45f, PlayerSpeed = 4.4f;

        public readonly List<Foe> Foes = new List<Foe>();

        public readonly List<ArenaObstacle> Obstacles = new List<ArenaObstacle>();

        public readonly List<Shot> Shots = new List<Shot>();

        public readonly List<ArenaEvent> Events = new List<ArenaEvent>();

        public readonly List<DamageArea> DamageAreas = new List<DamageArea>();

        readonly List<Cast> castTickBuffer = new List<Cast>();

        public readonly string[] Loadout;

        public readonly float[] Cooldowns = new float[SkillEquipment.SlotCount];

        public float Elapsed { get; private set; }

        public readonly RoomGeometry Room;

        public RunWorldGeometry World { get; private set; }

        public V2 WorldOrigin { get; private set; }

        public DoorSide? ExitedDoor { get; private set; }

        // Gọi V2 trong ArenaTypes.cs.
        public V2 Player = new V2(3, 5.5f), Facing = new V2(1, 0), MoveInput, KnockVelocity, ManualAim = new V2(1, 0);

        public const float PlayerBodyOffset = .48f, PlayerHurtRadius = .45f;

        public const float ThrustHalfWidth = .24f;

        // Tổng quan: Xác định tâm cơ thể người chơi để xét trúng đòn.
        // Luồng xử lý: Game lấy vị trí Player và dịch lên một khoảng PlayerBodyOffset.
        // Gọi V2 trong ArenaTypes.cs.
        public V2 PlayerHurtCenter => Player + new V2(0, -PlayerBodyOffset);

        // Tổng quan: Xác định vùng chân người chơi để xét chỗ đứng.
        // Luồng xử lý: Game tạo vùng chân dựa trên vị trí Player hiện tại.
        // Gọi Player trong ActorFootprint.cs.
        public ActorFootprint PlayerFootprint => ActorFootprint.Player(Player);

        public int Hp, MaxHp = 100, Shield;

        public int UnlockedSkillSlots = 4;

        public const float PlayerWallClearance = ActorFootprint.PlayerHalfWidth, PlayerTopWallClearance = ActorFootprint.PlayerHalfWidth * ActorFootprint.Aspect - ActorFootprint.PlayerOffsetY, PlayerBottomWallClearance = ActorFootprint.PlayerHalfWidth * ActorFootprint.Aspect + ActorFootprint.PlayerOffsetY;

        public const int EnemyStunChancePercent = 15;

        public float BasicCooldown, DashCooldown, DashTime, Stun, KnockTime, UltimateCharge, PlayerHitFlash;
        public bool SuppressPlayerDamage { get; set; }
        public bool SkipPlayerCooldowns { get; set; }
        public int PlayerMoveSpeedMultiplier { get; set; } = 1;

        public bool Won, Lost;

        public int CurrentPhase { get; private set; }

        public int PhaseCount { get; private set; }

        // Tổng quan: Cho biết trận đã kết thúc theo trạng thái thắng hoặc thua chưa.
        // Luồng xử lý: Chỉ cần Won hoặc Lost được ghi nhận thì game xem trận đã kết thúc.
        public bool Finished => Won || Lost;

        // Tổng quan: Cho biết mã kỹ năng của đòn đang hoạt động chính.
        // Luồng xử lý: Nếu có đòn active, game lấy mã kỹ năng của đòn đó; nếu không thì không có mã.
        public string ActiveId => active?.Skill.Id;

        // Tổng quan: Cho biết mã lượt đánh đang hoạt động chính.
        // Luồng xử lý: Nếu có đòn active, game lấy mã của lượt đó; nếu không thì dùng 0.
        public int ActiveCastId => active?.Id ?? 0;

        // Tổng quan: Cho biết mã kỹ năng của đòn đầu tiên đang chờ.
        // Luồng xử lý: Nếu pendingCasts còn đòn chờ, game lấy mã kỹ năng của đòn đầu hàng; nếu không thì không có mã.
        public string QueuedId => pendingCasts.Count > 0 ? pendingCasts.Peek().Skill.Id : null;

        Cast active;

        readonly List<Cast> concurrentCasts = new List<Cast>();

        // Tổng quan: Đếm những đòn đang được xử lý.
        // Luồng xử lý: Game đếm các đòn trong concurrentCasts và cộng thêm một nếu có đòn active.
        public int RunningCastCount => concurrentCasts.Count + (active == null ? 0 : 1);

        readonly Queue<Cast> pendingCasts = new Queue<Cast>();

        int nextCastId, nextShotId, nextSwingSequence;

        readonly ArenaRng combatRng;

        readonly List<RoomObjectData> enemyBlueprint = new List<RoomObjectData>();

        readonly RoomTemplateData roomContent;

        ArenaObstacle chest;

        bool hazardsDisabled;

        sealed class Cast
        {

            // ---------------- KHAI BÁO VÀ DỮ LIỆU CẦN DÙNG ----------------
            public ComboRun Combo;
            public Foe FollowTarget;

            public Skill Skill;

            public int Id, HitsDone;

            public float Time, AdvanceDone, AdvanceStart = -1;

            public bool Swing, CallsStorm;

            public V2 Aim;

            public float Charge, PlaybackSpeed = 1;

            public HashSet<Foe> RushHits;
        }


        // ---------------- TRÌNH TỰ ĐIỀU HÀNH ----------------
        // Tổng quan: Chuẩn bị trạng thái ban đầu của một trận đấu và bố trí phòng.
        // Luồng xử lý: Game kiểm tra các lá thường và chiêu cuối được đưa vào, rồi lưu trang bị, cấp nâng, máu và các thông tin cần cho trận. Nếu có nội dung phòng, game đặt vật cản, thu thập quái theo đợt và bắt đầu đợt đầu; phòng đã dọn không thêm các quái đó. Nếu không có nội dung phòng, game chọn nhóm quái có sẵn theo room và điều chỉnh vị trí khi có thông tin phòng. Game cũng kiểm tra thông tin phòng cần thiết và ghi nhận thua nếu máu ban đầu bằng 0.
        // Gọi SpawnPhase trong ArenaBattle.Rooms.cs.
        // Gọi WorldPosition trong RoomContent.cs.
        // Gọi Block trong RoomTerrain.cs.
        // Gọi Foe trong Foe.cs.
        // Gọi EnemyHealth trong ArenaBalance.cs.
        // Gọi ArenaRng, V2 trong ArenaTypes.cs.
        // Gọi Exists, Get trong SkillCatalog.cs.
        public ArenaBattle(int room, string[] loadout, string ultimate = null, int hp = 100, RoomGeometry geometry = null, RoomTemplateData content = null, Dictionary<string, int> upgrades = null, int maxHp = 100, uint combatSeed = 1, bool cleared = false)
        {
            if (loadout == null || loadout.Length < 1 || loadout.Length > SkillEquipment.SlotCount || loadout.Any(id => id != null && (!Skills.Exists(id) || Skills.Get(id).Ultimate)))
                throw new ArgumentException("Up to eight ordinary skill slots required");
            Loadout = new string[SkillEquipment.SlotCount];
            Array.Copy(loadout, Loadout, loadout.Length);
            UltimateId = ultimate;
            combatRng = new ArenaRng(combatSeed);
            impactRng = new ArenaRng(combatSeed ^ 0x6D2B79F5u);
            Room = geometry;
            roomContent = content;
            hazardsDisabled = cleared;
            if (Room != null)
                Player = Room.Center;
            if (ultimate != null && !Skills.Get(ultimate).Ultimate)
                throw new ArgumentException("Ultimate slot requires an ultimate");
            MaxHp = Math.Max(1, maxHp);
            Hp = Math.Max(0, Math.Min(MaxHp, hp));
            Lost = Hp == 0;
            skillUpgrades = upgrades == null ? new Dictionary<string, int>() : new Dictionary<string, int>(upgrades);
            if (content != null)
            {
                if (Room == null)
                    throw new ArgumentException("Authored room content requires room geometry.");
                foreach (var item in content.objects)
                {
                    if (item == null)
                        continue;
                    var position = content.WorldPosition(item, Room);
                    if (item.IsEnemy)
                    {
                        if (!cleared)
                        {
                            enemyBlueprint.Add(item);
                            PhaseCount = Math.Max(PhaseCount, Math.Max(1, item.phase));
                        }
                    }
                    else if (item.kind == RoomObjectKind.Wall)
                        Obstacles.Add(RoomTerrain.Block(position));
                }

                if (PhaseCount > 0)
                {
                    CurrentPhase = enemyBlueprint.Min(e => Math.Max(1, e.phase));
                    SpawnPhase(CurrentPhase);
                }
                else
                    Won = true;
            }
            else if (room == 0)
            {
                Foes.Add(new Foe(EnemyKind.Sweeper, new V2(12, 3.5f), ArenaBalance.EnemyHealth(EnemyKind.Sweeper)));
                Foes.Add(new Foe(EnemyKind.Archer, new V2(16, 7.5f), ArenaBalance.EnemyHealth(EnemyKind.Archer)));
            }
            else if (room == 1)
            {
                Foes.Add(new Foe(EnemyKind.Runner, new V2(12, 8), ArenaBalance.EnemyHealth(EnemyKind.Runner)));
                Foes.Add(new Foe(EnemyKind.Sweeper, new V2(13, 3), ArenaBalance.EnemyHealth(EnemyKind.Sweeper)));
                Foes.Add(new Foe(EnemyKind.Mage, new V2(16, 8), ArenaBalance.EnemyHealth(EnemyKind.Mage)));
            }
            else
                Foes.Add(new Foe(EnemyKind.Boss, new V2(14, 5.5f), ArenaBalance.EnemyHealth(EnemyKind.Boss)));
            if (Room != null && content == null)
            {
                var c = Room.Center;
                Player = c + new V2(-Math.Min(3, (Room.Right - Room.Left) * .28f), 0);
                if (room == 0)
                {
                    Foes[0].Position = c + new V2(2, -1.8f);
                    Foes[1].Position = c + new V2(4, 1.6f);
                }
                else if (room == 1)
                {
                    Foes[0].Position = c + new V2(1.5f, 2);
                    Foes[1].Position = c + new V2(2, -2);
                    Foes[2].Position = c + new V2(3, 1);
                }
                else
                    Foes[0].Position = c + new V2(2.2f, 0);
            }
            else if (Room != null)
                Player = Room.Center;
        }

        // Tổng quan: Cập nhật trận đấu theo khoảng thời gian vừa trôi qua.
        // Luồng xử lý: Nếu đã thua, đã qua cửa hoặc delta không lớn hơn 0, game không cập nhật. Nếu còn tiếp tục, game giới hạn worldScale từ 0 đến 1, bật cách tìm quái theo ô khi có ít nhất 24 quái, rồi chia thời gian thành các bước không quá 0,02 giây để cập nhật trận. Sau cùng game tắt cách tìm theo ô, kể cả khi có lỗi xảy ra.
        public void Tick(float delta, float worldScale = 1)
        {
            if (Lost || ExitedDoor.HasValue || delta <= 0)
                return;
            worldScale = Math.Max(0, Math.Min(1, worldScale));
            collisionGridActive = Foes.Count >= 24;
            try
            {
                while (delta > 0 && !Lost && !ExitedDoor.HasValue)
                {
                    float step = Math.Min(.02f, delta);
                    TickStep(step, step * Math.Min(worldScale, UltimateWorldScale));
                    delta -= step;
                }
            }
            finally
            {
                collisionGridActive = false;
            }
        }

        // Tổng quan: Cập nhật một bước của trận: người chơi, đòn đánh, quái và các hiệu ứng.
        // Luồng xử lý: Game cập nhật thời gian, quái đang chờ xuất hiện, vùng đánh và thời gian hồi. Sau đó game xử lý người chơi bị đẩy, lướt hoặc đi bộ, rồi cập nhật các đòn, dãy chiêu, chiêu cuối và hiệu ứng; nếu đủ điều kiện, đòn đang chờ được tiếp tục. Khi chưa thắng hoặc thua, game cập nhật quái còn sống, va chạm tiếp xúc và phát bắn; sau chiến thắng, game vẫn xét cửa ra trong trường hợp phòng tương ứng.
        // Gọi AdvancePulsedUltimates trong ArenaBattle.PulsedUltimates.cs.
        // Gọi BuildCollisionGrid, IndexFoe trong ArenaBattle.CollisionGrid.cs.
        // Gọi PlayerExitAt trong RoomGeometry.cs.
        // Gọi AdvanceEnemy trong ArenaBattle.Enemies.cs.
        // Gọi AdvanceSpawnDrops trong ArenaBattle.EnemyWaves.cs.
        // Gọi AdvanceShots trong ArenaBattle.EnemyProjectiles.cs.
        // Gọi AdvanceEnemySpells trong EnemySpellEffect.cs.
        // Gọi AdvanceCast trong ArenaBattle.Hits.cs.
        // Gọi AdvanceMeleeImpacts trong ArenaBattle.MeleeImpacts.cs.
        // Gọi AdvanceContact trong ArenaBattle.PlayerDamage.cs.
        // Gọi AdvancePlayerMovement trong ArenaBattle.Movement.cs.
        // Gọi ActivateCast trong ArenaBattle.Casting.cs.
        // Gọi AdvanceCombos trong ArenaBattle.Combos.cs.
        // Gọi AdvanceDualEffects và ResolveBladeTrailHits trong ArenaBattle.DualEffects.cs, ResumeAttackAfterDash trong ArenaBattle.DashAttackQueue.cs.
        void TickStep(float dt, float worldDt)
        {
            // Tính hồi sét một lần trước khi các đòn của bước này có thể gọi sét.
            stormStrikeWait = Math.Max(0, stormStrikeWait - dt);
            Elapsed += worldDt;
            if (World != null)
                World.Time += worldDt;
            AdvanceSpawnDrops(worldDt);
            BuildCollisionGrid();
            for (int i = DamageAreas.Count - 1; i >= 0; i--)
            {
                var area = DamageAreas[i];
                area.Remaining -= area.Enemy ? worldDt : dt;
                if (area.Remaining <= 0)
                    DamageAreas.RemoveAt(i);
                else
                    DamageAreas[i] = area;
            }

            ultimateProtection = Math.Max(0, ultimateProtection - dt);
            contactGrace = Math.Max(0, contactGrace - worldDt);
            BasicCooldown = Math.Max(0, BasicCooldown - dt);
            DashCooldown = Math.Max(0, DashCooldown - dt);
            for (int i = 0; i < Cooldowns.Length; i++)
                Cooldowns[i] = Math.Max(0, Cooldowns[i] - dt);
            Stun = Math.Max(0, Stun - dt);
            PlayerHitFlash = Math.Max(0, PlayerHitFlash - dt);
            if (HasUltimateMotion)
                KnockTime = Math.Max(0, KnockTime - dt);
            else
                AdvancePlayerMovement(dt);

            if (Won && Room != null && World == null && !HasUltimateMotion)
                ExitedDoor = Room.PlayerExitAt(Player);
            float attackDt = dt * AttackSpeedFactor;
            if (Stun <= 0 && DashTime <= 0)
            {
                castTickBuffer.Clear();
                castTickBuffer.AddRange(concurrentCasts);
                foreach (var cast in castTickBuffer)
                    AdvanceCast(cast, attackDt);
                if (active != null)
                    AdvanceCast(attackDt);
            }

            AdvanceCombos(dt);
            AdvancePulsedUltimates(dt);
            AdvancePlayerUltimate(dt);
            AdvanceSpecialCards(dt);
            AdvanceMeleeImpacts(dt);
            AdvanceEnemySpells(worldDt, dt);
            ResumeAttackAfterDash();
            AdvanceDualEffects(attackDt);
            if (active == null && pendingCasts.Count > 0 && Stun <= 0 && DashTime <= 0)
                ActivateCast(pendingCasts.Dequeue());
            if (Lost)
                return;
            if (Won)
            {
                return;
            }

            foreach (var foe in Foes)
                if (foe.Hp > 0)
                {
                    AdvanceEnemy(foe, worldDt);
                    IndexFoe(foe);
                }

            if (!Finished)
                ResolveBladeTrailHits();
            if (!Finished)
                AdvanceContact(worldDt);
            if (!Finished)
                AdvanceShots(worldDt);
        }
    }
}
