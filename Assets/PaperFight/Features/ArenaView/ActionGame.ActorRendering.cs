// ============================================================================
// CHỨC NĂNG: HIỂN THỊ KHU VỰC VÀ NHÂN VẬT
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
        // Tổng quan: Dọn các hình nhân vật tạm thời trước khi dựng lại phòng.
        // Luồng xử lý: Nếu không có khu vực nhân vật, game dừng. Nếu có, game thu lại hình quái để dùng sau rồi xóa các hình tạm còn đang hiện, đồng thời giữ lại hình người chơi, vũ khí, bóng, ánh sáng và những vật đã có vị trí che khuất riêng.
        // Gọi ReleaseEnemyView trong ActionGame.EnemyViewPool.cs.
        void ClearTransientActors()
        {
            if (!actors)
                return;
            retiredFoes.Clear();
            retiredFoes.AddRange(foeViews.Keys);
            foreach (var foe in retiredFoes)
                ReleaseEnemyView(foe);
            for (int i = actors.childCount - 1; i >= 0; i--)
            {
                var go = actors.GetChild(i).gameObject;
                if (!go.activeSelf || wallDepth.ContainsKey(go.transform as RectTransform) || hero && go == hero.gameObject || heroWeapon && go == heroWeapon.gameObject || heroOffhandWeapon && go == heroOffhandWeapon.gameObject || heroShadow && go == heroShadow.gameObject || heroFlash && go == heroFlash.gameObject || skillHalo && go == skillHalo.gameObject)
                    continue;
                go.SetActive(false);
                Destroy(go);
            }
        }

        // Tổng quan: Chuẩn bị hình người chơi, quái và vật cản trong trận.
        // Luồng xử lý: Game dọn các hình tạm và thông tin hiển thị cũ, đặt lại thanh máu rồi vẽ vật cản khi chưa có hình phòng xem trước. Sau đó game tạo hình cho từng quái và chuẩn bị người chơi, bóng, hiệu ứng trúng đòn cùng vũ khí nếu chúng chưa có.
        // Gọi DrawObstacle trong ActionGame.WorldRendering.cs.
        // Gọi CreateEnemyActor trong ActionGame.EnemyViewPool.cs.
        // Gọi ScreenPoint, Disc trong ActionGame.WorldViewTools.cs.
        // Gọi ById trong RealtimeAssets.cs.
        // Gọi Panel trong UiFactory.cs.
        void CreateActors()
        {
            ClearTransientActors();
            foeViews.Clear();
            foeBodies.Clear();
            foeFlashes.Clear();
            foeLastPositions.Clear();
            actorDepthOrder.Clear();
            actorDepthBuffer.Clear();
            foeHealth.Clear();
            foeIntents.Clear();
            playerHealth.Last = -1;
            bossHealth.Last = -1;
            if (worldPreviewRooms.Count == 0)
            {
                foreach (var obstacle in battle.Obstacles)
                    DrawObstacle(actors, obstacle, ScreenPoint(obstacle.Position));
            }

            foreach (var foe in battle.Foes)
                CreateEnemyActor(foe);
            if (!hero)
            {
                heroShadow = Disc("Hero oval floor shadow", actors, ActorFootprint.PlayerHalfWidth * 2 * Unit, new Color(.14f, .14f, .14f, .27f));
                heroShadow.rectTransform.localScale = new Vector3(1, ActorFootprint.Aspect, 1);
                hero = UiFactory.Panel("Ninja sprite", actors, 0, 0, HeroWidth, HeroHeight, Color.white);
                hero.raycastTarget = false;
                hero.sprite = heroSprite;
                hero.preserveAspect = true;
                hero.rectTransform.pivot = new Vector2(.5f, 0);
                heroFlash = Disc("Hero damage flash", actors, HeroWidth * .9f, new Color(1, 1, 1, .55f));
                heroFlash.enabled = false;
                heroOffhandWeapon = CreatePlayerBlade("Rear hip blade", actors);
                heroWeapon = CreatePlayerBlade("Front hip blade", actors);
            }
        }

        // Tổng quan: Cập nhật hình người chơi, quái, cửa và đạn theo trạng thái trận.
        // Luồng xử lý: Game đưa góc nhìn theo người chơi, chọn hình đứng, đi hoặc lướt, cập nhật hai thanh đao và vệt năng lượng. Game cập nhật cửa, hình quái, dấu báo đòn, khiên và chuyển động boss; sau đó sắp thứ tự hình trước sau theo vị trí. Cuối cùng game cất hình đạn đã hết, tạo hoặc dùng lại hình cho đạn còn bay và đặt chúng theo vị trí, hướng bay.
        // Gọi EnsureCombatFxLayers trong ActionGame.FxLayers.cs.
        // Gọi RenderPulsedUltimateCamera và RenderUltimatePresentation trong ActionGame.UltimatePresentation.cs.
        // Gọi RenderPlayerDirection trong ActionGame.PlayerDirection.cs.
        // Gọi RenderBirdMotion trong ActionGame.BossMotion.cs.
        // Gọi RetireDeadActors trong ActionGame.CombatFeedback.cs.
        // Gọi SetGateCell, RefreshWorldFronts trong ActionGame.WorldRendering.cs.
        // Gọi CreateEnemyActor trong ActionGame.EnemyViewPool.cs.
        // Gọi Apply, FrameIndex trong EnemyAnimationBank.cs.
        // Gọi RenderMeleeImpacts trong ActionGame.MeleeImpacts.cs.
        // Gọi RenderPlayerBlades, PlayerDisplayFacing trong ActionGame.WeaponAnimation.cs.
        // Gọi RenderDualBladeEffects trong ActionGame.DualVfx.cs.
        // Gọi RenderNinjaBody trong ActionGame.NinjaAnimation.cs.
        // Gọi RenderDashTrail trong ActionGame.DashTrail.cs.
        // Gọi UpdateAim trong ArenaBattle.Movement.cs.
        // Gọi ScreenPoint, Place, Stroke trong ActionGame.WorldViewTools.cs.
        // Gọi Sprite trong RealtimeAssets.cs.
        // Gọi Distance trong ArenaTypes.cs.
        // Gọi Panel, Rect trong UiFactory.cs.
        void RenderArena()
        {
            if (battle == null || !hero)
                return;
            EnsureCombatFxLayers();
            var cameraTarget = ScreenPoint(battle.Player);
            cameraBasePosition = new Vector2(960 - cameraTarget.x, cameraTarget.y - 540);
            RenderPulsedUltimateCamera();
            if (heroShadow)
                Place(heroShadow.rectTransform, ScreenPoint(battle.PlayerFootprint.Center));
            if (heroFlash)
            {
                Place(heroFlash.rectTransform, ScreenPoint(battle.Player) + new Vector2(0, -55));
                heroFlash.enabled = !battle.Lost && battle.PlayerHitFlash > 0 && Mathf.FloorToInt(Time.unscaledTime * 30) % 2 == 0;
            }

            battle.UpdateAim();
            var restFacing = PlayerDisplayFacing();
            RenderNinjaBody(restFacing);
            RenderDashTrail();
            RenderDualBladeEffects();
            RenderMeleeImpacts();
            RenderSpecialCardViews();
            RenderPlayerBlades(restFacing);
            RenderPlayerDirection(restFacing);
            RenderUltimatePresentation();
            RenderPlayerUltimate();
            if (!inCorridor && currentNode != null && allGateViews.TryGetValue(currentNode.id, out var currentGates))
            {
                bool changed = false;
                foreach (var cells in currentGates.Values)
                    foreach (var cell in cells)
                        changed |= SetGateCell(cell, battle.Won);
                if (changed)
                    RefreshWorldFronts();
            }

            RetireDeadActors();
            foreach (var foe in battle.Foes)
                if (foe.Hp > 0 && !foeViews.ContainsKey(foe))
                    CreateEnemyActor(foe);
            foreach (var pair in foeViews)
            {
                var foe = pair.Key;
                pair.Value.gameObject.SetActive(foe.Hp > 0 && !foe.BossHidden);
                Place(pair.Value, ScreenPoint(foe.Position));
                if (foeBodies.TryGetValue(foe, out var body) && body)
                {
                    bool moving = foeLastPositions.TryGetValue(foe, out var old) && V2.Distance(old, foe.Position) > .003f;
                    float diameter = foe.Radius * Unit * 2;
                    bool left = body.rectTransform.localScale.x < 0;
                    if (foe.Winding || foe.AttackPoseTime > 0 || foe.LungeTime > 0)
                    {
                        if (Mathf.Abs(foe.Aim.X) > .1f)
                            left = foe.Aim.X < 0;
                    }
                    else if (moving && Mathf.Abs(foe.Position.X - old.X) > .0001f)
                        left = foe.Position.X < old.X;
                    EnemyAnimationBank.Apply(body, foe.Kind, EnemyAnimationBank.FrameIndex(foe, moving, battle.Elapsed), diameter, new Vector2(diameter * .5f, diameter + 40 + diameter * .08f - (foe.LungeTime > 0 ? Mathf.Sin(foe.LungeElapsed / foe.LungeTime * Mathf.PI) * (foe.IsBoss ? 38 : 24) : 0)), left);
                    body.enabled = true;
                    foeLastPositions[foe] = foe.Position;
                }

                if (foeFlashes.TryGetValue(foe, out var flash) && flash)
                    flash.enabled = foe.HitFlash > 0 && !impactedFoes.Contains(foe) && Mathf.FloorToInt(battle.Elapsed * 30) % 2 == 0;
                var cue = foeIntents[foe];
                cue.text = foe.AttackWarning ? "!" : "";
                cue.color = new Color32(235, 40, 35, 255);
                cue.fontSize = 72;
                float remaining = foe.Winding ? foe.Clock : Mathf.Max(0, foe.Clock) + foe.Windup;
                float warning = Mathf.Clamp01(1 - remaining / Foe.WarningDuration);
                cue.rectTransform.localScale = Vector3.one * (1 + Mathf.Sin(warning * Mathf.PI) * .4f);
                cue.rectTransform.anchoredPosition = new Vector2(-foe.Radius * Unit * .8f, 115 + warning * 18);
            }

            RenderBirdMotion();
            actorDepthBuffer.Clear();
            foreach (var rect in wallDepth.Keys)
                if (rect && rect.gameObject.activeSelf)
                {
                    float x = rect.anchoredPosition.x + (rect.childCount > 0 ? ((RectTransform)rect.GetChild(0)).anchoredPosition.x : 0);
                    if (Mathf.Abs(x - cameraTarget.x) < 1320 && Mathf.Abs(wallDepth[rect] - cameraTarget.y) < 960)
                        actorDepthBuffer.Add(rect);
                }

            foreach (var pair in foeViews)
                if (pair.Key.Hp > 0)
                    actorDepthBuffer.Add(pair.Value);
            actorDepthBuffer.Add(hero.rectTransform);
            if (heroShadow)
                actorDepthBuffer.Add(heroShadow.rectTransform);
            if (heroFlash)
                actorDepthBuffer.Add(heroFlash.rectTransform);
            if (skillHalo)
                actorDepthBuffer.Add(skillHalo.rectTransform);
            if (heroWeapon)
                actorDepthBuffer.Add(heroWeapon.rectTransform);
            if (heroOffhandWeapon)
                actorDepthBuffer.Add(heroOffhandWeapon.rectTransform);
            if (depthComparison == null)
                depthComparison = CompareDepth;
            actorDepthBuffer.Sort(depthComparison);
            bool depthChanged = actorDepthBuffer.Count != actorDepthOrder.Count;
            if (!depthChanged)
                for (int i = 0; i < actorDepthBuffer.Count; i++)
                    if (actorDepthBuffer[i] != actorDepthOrder[i])
                    {
                        depthChanged = true;
                        break;
                    }

            if (depthChanged)
            {
                actorDepthReorders++;
                for (int i = 0; i < actorDepthBuffer.Count; i++)
                    if (actorDepthBuffer[i].GetSiblingIndex() != i)
                        actorDepthBuffer[i].SetSiblingIndex(i);
                actorDepthOrder.Clear();
                actorDepthOrder.AddRange(actorDepthBuffer);
            }

            expiredShotIds.Clear();
            liveProjectileIds.Clear();
            foreach (var shot in battle.Shots)
                liveProjectileIds.Add(shot.Id);
            foreach (int id in shotViews.Keys)
            {
                if (!liveProjectileIds.Contains(id))
                    expiredShotIds.Add(id);
            }

            foreach (int id in expiredShotIds)
            {
                var old = shotViews[id];
                old.gameObject.SetActive(false);
                enemyShotPools[shotKinds[id]].Push(old);
                shotKinds.Remove(id);
                shotViews.Remove(id);
            }

            foreach (var shot in battle.Shots)
            {
                if (!shotViews.TryGetValue(shot.Id, out var arrow) || !arrow)
                {
                    int kind = shot.Orb ? 1 : 0;
                    if (enemyShotPools[kind].Count > 0)
                    {
                        arrow = enemyShotPools[kind].Pop();
                        arrow.gameObject.SetActive(true);
                    }
                    else
                    {
                        arrow = UiFactory.Panel("Travelling arrow", arenaFx, 0, 0, 24, 5, Red);
                        arrow.raycastTarget = false;
                        arrow.rectTransform.pivot = new Vector2(.5f, .5f);
                        var art = shot.Orb ? null : RealtimeAssets.Sprite("Realtime/VFX/arrow");
                        if (art)
                        {
                            arrow.sprite = art;
                            arrow.color = new Color(1, .22f, .12f);
                            arrow.rectTransform.sizeDelta = new Vector2(96, 30);
                            arrow.preserveAspect = true;
                        }

                        if (shot.Orb)
                        {
                            arrow.color = Color.clear;
                            arrow.rectTransform.sizeDelta = Vector2.one * 48;
                            var orbHost = UiFactory.Rect("Ink spell projectile", arrow.transform, 0, 0, 48, 48);
                            orbHost.anchorMin = orbHost.anchorMax = orbHost.pivot = new Vector2(.5f, .5f);
                            orbHost.anchoredPosition = Vector2.zero;
                            var orb = orbHost.gameObject.AddComponent<EnemyOrbGraphic>();
                            orb.raycastTarget = false;
                        }

                        if (!shot.Orb)
                        {
                            var outline = arrow.gameObject.AddComponent<Outline>();
                            outline.effectColor = new Color(1, .08f, .02f, .9f);
                            outline.effectDistance = new Vector2(2, -2);
                        }

                        if (!art && !shot.Orb)
                        {
                            var top = UiFactory.Panel("Arrow head", arrow.transform, 0, 0, 10, 3, Red);
                            top.raycastTarget = false;
                            Stroke(top, new Vector2(17, -4), new Vector2(29, 2.5f), 3);
                            var bottom = UiFactory.Panel("Arrow head", arrow.transform, 0, 0, 10, 3, Red);
                            bottom.raycastTarget = false;
                            Stroke(bottom, new Vector2(17, 9), new Vector2(29, 2.5f), 3);
                        }
                    }

                    shotViews[shot.Id] = arrow;
                    shotKinds[shot.Id] = kind;
                }

                Place(arrow.rectTransform, ScreenPoint(shot.Position));
                arrow.rectTransform.localRotation = Quaternion.Euler(0, 0, -Mathf.Atan2(shot.Velocity.Y, shot.Velocity.X) * Mathf.Rad2Deg);
            }
        }

        // Tổng quan: Xác định vị trí trước sau dùng để sắp lớp của một hình.
        // Luồng xử lý: Nếu rect có vị trí tường đã ghi, game dùng vị trí đó. Với bóng, ánh sáng, vũ khí và hiệu ứng người chơi, game đặt gần vị trí chân theo thứ tự riêng; các hình còn lại dùng vị trí đang hiển thị.
        // Gọi ScreenPoint trong ActionGame.WorldViewTools.cs.
        float DepthOf(RectTransform rect)
        {
            if (wallDepth.TryGetValue(rect, out float depth))
                return depth;
            float feet = ScreenPoint(battle.Player).y;
            if (hero && rect == hero.rectTransform) return feet;
            if (heroShadow && rect == heroShadow.rectTransform)
                return feet - .002f;
            if (skillHalo && rect == skillHalo.rectTransform)
                return feet - .001f;
            if (heroWeapon && rect == heroWeapon.rectTransform)
                return feet + .002f;
            if (heroOffhandWeapon && rect == heroOffhandWeapon.rectTransform)
                return feet - .0005f;
            if (heroFlash && rect == heroFlash.rectTransform)
                return feet + .003f;
            return -rect.anchoredPosition.y;
        }

        // Tổng quan: So sánh thứ tự trước sau của hai hình.
        // Luồng xử lý: Game so vị trí dùng để sắp lớp của a và b; nếu bằng nhau, game dùng thông tin nhận diện của hai hình để chọn thứ tự.
        int CompareDepth(RectTransform a, RectTransform b)
        {
            int order = DepthOf(a).CompareTo(DepthOf(b));
            return order != 0 ? order : a.GetEntityId().GetHashCode().CompareTo(b.GetEntityId().GetHashCode());
        }
    }
}
