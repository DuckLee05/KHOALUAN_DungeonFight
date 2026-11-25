// ============================================================================
// CHỨC NĂNG: PHẢN HỒI TRONG TRẬN
// ============================================================================

using System.Collections;
using System.Collections.Generic;
using System.Linq;
using PaperFight.Realtime;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

namespace PaperFight.Unity
{
    public sealed partial class ActionGame
    {

        // ---------------- GIAO DIỆN, ÂM THANH VÀ HIỆU ỨNG ----------------
        // Tổng quan: Chuyển các sự kiện trong trận thành âm thanh và phản hồi người chơi thấy.
        // Luồng xử lý: Game lần lượt xét từng sự kiện để rung màn hình khi phù hợp, chọn âm thanh và cập nhật nút hoặc hiệu ứng kỹ năng. Tùy sự kiện, game hiện động tác đánh, số sát thương, chữ báo, hình quái ở đợt mới hoặc hiệu ứng quái chết; khi quái chết trong phòng, game còn tạo vàng và vết máu. Xử lý xong, game xóa các sự kiện đã đọc.
        // Gọi CreateActors trong ActionGame.ActorRendering.cs.
        // Gọi Effect trong GameAudio.cs.
        // Gọi EventCue trong SfxCatalog.cs.
        // Gọi EmitCombatText trong ActionGame.CombatFeedback.cs.
        // Gọi DrawBloodDecal trong ActionGame.WorldRendering.cs.
        // Gọi SpawnDeathLoot trong ActionGame.Loot.cs.
        // Gọi ShowEnemySwing, ShowProjectileCut trong ActionGame.WeaponAnimation.cs.
        // Gọi PushDamageShake trong ActionGame.DamageShake.cs.
        // Gọi Shakes trong DamageFeedback.cs.
        // Gọi PressSkillButton, FlashSkillHalo trong ActionGame.PlayerFeedback.cs.
        // Gọi BasicFor, Exists trong SkillCatalog.cs.
        void ProcessEvents()
        {
            foreach (var e in battle.Events)
            {
                if (DamageFeedback.Shakes(e))
                    PushDamageShake(e.UltimateHit ? 1.85f : 1f);
                if (e.Signal == ArenaSignal.UltimateChargeStart || e.Signal == ArenaSignal.UltimatePulse)
                    ShowPulsedUltimateMoment(e);
                if (gameAudio)
                {
                    string sound = SfxCatalog.EventCue(e);
                    if (sound != null && e.Signal != ArenaSignal.Lost && !(e.Signal == ArenaSignal.PlayerHit && battle.Lost))
                        gameAudio.Effect(sound, e.Signal == ArenaSignal.AttackSound && !e.Friendly || e.Signal == ArenaSignal.Hit || e.Signal == ArenaSignal.Death, SfxCatalog.EventGain(e, sound));
                }

                if (e.Signal == ArenaSignal.Used && e.SkillId == Skills.BasicFor().Id)
                    PressSkillButton(0);
                if (e.Signal == ArenaSignal.Used && Skills.Exists(e.SkillId) && e.SkillId != Skills.Basic.Id && e.SkillId != Skills.BasicFor().Id)
                    FlashSkillHalo();
                if (e.Signal == ArenaSignal.EnemySwing)
                    StartCoroutine(ShowEnemySwing(e));
                else if (e.Signal == ArenaSignal.ProjectileCut)
                    StartCoroutine(ShowProjectileCut(e));
                else if (e.Signal == ArenaSignal.Hit || e.Signal == ArenaSignal.PlayerHit)
                    EmitCombatText(e.Position, e.Amount.ToString(), Red, 38, e.Amount);
                else if (e.Signal == ArenaSignal.Death)
                {
                    if (currentNode != null && !inCorridor)
                    {
                        SpawnDeathLoot(e);
                        if (currentNode.bloodSpots == null)
                            currentNode.bloodSpots = new List<V2>();
                        int variant = currentNode.bloodSpots.Count;
                        currentNode.bloodSpots.Add(e.Position);
                        DrawBloodDecal(currentNode, e.Position, variant);
                    }

                    SpawnInkDeathBurst(e);
                }
                else if (e.Signal == ArenaSignal.Interrupted)
                    EmitCombatText(e.Position, e.Text, Red, 18);
                else if (e.Signal == ArenaSignal.Guard)
                    EmitCombatText(e.Position, (e.Text == "BLOCK" ? "BLOCK " : "SHIELD +") + e.Amount, Blue, 25);
                else if (e.Signal == ArenaSignal.Heal)
                    EmitCombatText(e.Position, "HEAL +" + e.Amount, Moss, 25);
                else if (e.Signal == ArenaSignal.Phase)
                    CreateActors();
                else if (e.Signal == ArenaSignal.Trap)
                    EmitCombatText(e.Position, e.Text, Red, 23);
            }

            battle.Events.Clear();
        }

        // Tổng quan: Tạo hiệu ứng mực bắn ra khi quái chết.
        // Luồng xử lý: Game lấy kích thước từ e hoặc loại quái, dùng lại một hiệu ứng đã cất nếu có, nếu không thì tạo mới. Sau đó game đặt hiệu ứng lên vị trí cơ thể quái, đưa thời gian về đầu và cho hiệu ứng chạy.
        // Gọi ReturnDeathBurst trong ActionGame.CombatFeedback.cs.
        // Gọi Foe trong Foe.cs.
        // Gọi Place, ScreenPoint trong ActionGame.WorldViewTools.cs.
        // Gọi V2 trong ArenaTypes.cs.
        // Gọi Rect trong UiFactory.cs.
        void SpawnInkDeathBurst(ArenaEvent e)
        {
            float radius = e.Reach > 0 ? e.Reach : new Foe(e.EnemyKind, e.Position, 1).Radius;
            InkDeathBurstGraphic graphic;
            if (deathBurstPool.Count > 0)
            {
                graphic = deathBurstPool.Pop();
                graphic.gameObject.SetActive(true);
            }
            else
            {
                var host = UiFactory.Rect("Enemy ink explosion", arenaFx, 0, 0, 1, 1);
                graphic = host.gameObject.AddComponent<InkDeathBurstGraphic>();
                graphic.raycastTarget = false;
                graphic.Finished = ReturnDeathBurst;
            }

            Place(graphic.rectTransform, ScreenPoint(e.Position + new V2(0, -radius * Foe.BodyCenterOffset)));
            graphic.Age = 0;
            graphic.AutoAdvance = true;
            graphic.BodyRadius = radius * Unit;
            graphic.Seed = (int)e.EnemyKind + 3;
            graphic.SetVerticesDirty();
            activeDeathBursts.Add(graphic);
        }
    }
}
