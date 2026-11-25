// ============================================================================
// CHỨC NĂNG: QUÁI VÀ ĐỢT QUÁI
// ============================================================================

using System.Collections;
using System.Linq;
using UnityEngine.InputSystem;
using System.Collections.Generic;
using PaperFight.Realtime;
using UnityEngine;
using UnityEngine.UI;

namespace PaperFight.Unity
{
    public sealed partial class ActionGame
    {

        // ---------------- KHAI BÁO VÀ DỮ LIỆU CẦN DÙNG ----------------
        sealed class EnemyView
        {

            // ---------------- KHAI BÁO VÀ DỮ LIỆU CẦN DÙNG ----------------
            public RectTransform Root;

            public Image Body, Flash;

            public HealthBarView Health;

            public Text NameLabel, Intent;

            public (EnemyKind, float, bool) Key;


            // ---------------- GIAO DIỆN, ÂM THANH VÀ HIỆU ỨNG ----------------
            // Tổng quan: Bật hoặc tắt các dấu hiệu hiển thị trên đầu quái.
            // Luồng xử lý: Game dùng visible để hiện hoặc ẩn tên, thanh máu và dấu báo đòn cùng lúc.
            public void SetIndicatorsVisible(bool visible)
            {
                NameLabel.gameObject.SetActive(visible);
                Health.Root.gameObject.SetActive(visible);
                Intent.gameObject.SetActive(visible);
            }
        }

        readonly Dictionary<RectTransform, EnemyView> enemyViewRecords = new Dictionary<RectTransform, EnemyView>();

        readonly Dictionary<(EnemyKind, float, bool), Stack<EnemyView>> enemyViewPool = new Dictionary<(EnemyKind, float, bool), Stack<EnemyView>>();


        // ---------------- GIAO DIỆN, ÂM THANH VÀ HIỆU ỨNG ----------------
        // Tổng quan: Ẩn và cất hình của một con quái để có thể dùng lại.
        // Luồng xử lý: Nếu không tìm thấy hình của foe, game dừng. Nếu có, game thu lại hiệu ứng mất máu thuộc hình đó và ẩn hình; hình có thông tin để dùng lại sẽ được cất, còn hình không có thông tin đó bị xóa. Sau cùng game bỏ các liên kết hiển thị với con quái.
        // Gọi ReturnHealthInk trong ActionGame.Hud.cs.
        void ReleaseEnemyView(Foe foe)
        {
            if (!foeViews.TryGetValue(foe, out var root))
                return;
            for (int i = healthLossActive.Count - 1; i >= 0; i--)
                if (healthLossActive[i].Image && healthLossActive[i].Image.transform.IsChildOf(root))
                    ReturnHealthInk(i);
            root.gameObject.SetActive(false);
            if (enemyViewRecords.TryGetValue(root, out var view))
            {
                if (!enemyViewPool.TryGetValue(view.Key, out var pool))
                    enemyViewPool[view.Key] = pool = new Stack<EnemyView>();
                pool.Push(view);
            }
            else
                Destroy(root.gameObject);
            foeViews.Remove(foe);
            foeBodies.Remove(foe);
            foeFlashes.Remove(foe);
            foeLastPositions.Remove(foe);
            foeHealth.Remove(foe);
            foeIntents.Remove(foe);
        }

        // Tổng quan: Dọn toàn bộ hình quái đã được quản lý để dùng lại.
        // Luồng xử lý: Game ẩn và xóa từng hình còn tồn tại, rồi làm trống thông tin các hình đã lưu và các hình chờ dùng lại.
        void ClearEnemyViewPool()
        {
            foreach (var root in enemyViewRecords.Keys)
                if (root)
                {
                    root.gameObject.SetActive(false);
                    Destroy(root.gameObject);
                }

            enemyViewRecords.Clear();
            enemyViewPool.Clear();
        }

        // Tổng quan: Chuẩn bị hình hiển thị cho một con quái.
        // Luồng xử lý: Nếu có hình cùng loại và kích thước đã cất, game lấy ra, đặt lại thanh máu cùng dấu báo và gắn với foe. Nếu không, game tạo hình quái, bóng, hiệu ứng trúng đòn, tên, thanh máu và dấu báo tấn công; nếu thiếu hình quái thì dùng hình thay thế.
        // Gọi Apply trong EnemyAnimationBank.cs.
        // Gọi HealthBar trong ActionGame.Hud.cs.
        // Gọi EnemyColor trong ActionGame.Assets.cs.
        // Gọi Disc, Place trong ActionGame.WorldViewTools.cs.
        // Gọi Rect, Label trong UiFactory.cs.
        void CreateEnemyActor(Foe foe)
        {
            var key = (foe.Kind, foe.Radius, false);
            if (enemyViewPool.TryGetValue(key, out var spare) && spare.Count > 0)
            {
                var cached = spare.Pop();
                cached.Root.gameObject.SetActive(true);
                cached.Root.name = foe.Name;
                cached.Flash.enabled = false;
                cached.Health.Last = -1;
                cached.Health.Delay = 0;
                cached.Intent.text = "";
                cached.SetIndicatorsVisible(true);
                foeViews[foe] = cached.Root;
                foeBodies[foe] = cached.Body;
                foeFlashes[foe] = cached.Flash;
                foeHealth[foe] = cached.Health;
                foeIntents[foe] = cached.Intent;
                foeLastPositions[foe] = foe.Position;
                return;
            }

            float diameter = foe.Radius * Unit * 2;
            var view = UiFactory.Rect(foe.Name, actors, 0, 0, diameter, diameter + 40);
            view.pivot = new Vector2(.5f, 0);
            var shadow = Disc("Oval floor shadow", view, diameter, new Color(.14f, .14f, .14f, .28f));
            shadow.rectTransform.localScale = new Vector3(1, ActorFootprint.Aspect, 1);
            Place(shadow.rectTransform, new Vector2(diameter * .5f, diameter + 40 + diameter * .08f));
            Color color = EnemyColor(foe.Kind);
            var bodyPoint = new Vector2(diameter * .5f, diameter + 40 - foe.Radius * Foe.BodyCenterOffset * Unit);
            var body = Disc("Body", view, diameter, color);
            Place(body.rectTransform, bodyPoint);
            EnemyAnimationBank.Apply(body, foe.Kind, 0, diameter, new Vector2(diameter * .5f, diameter + 40 + diameter * .08f), foe.Aim.X < 0);
            var flash = Disc("Damage flash", view, diameter, new Color(1, 1, 1, .65f));
            Place(flash.rectTransform, bodyPoint);
            flash.enabled = false;
            if (!body.sprite)
                UiFactory.Label("Eyes", view, "· ·", 0, diameter * .28f + 8, diameter, 40, 30, Paper, TextAnchor.MiddleCenter);
            var nameLabel = UiFactory.Label("Name", view, foe.Name, -80, -47, diameter + 160, 29, 19, Ink, TextAnchor.MiddleCenter);
            foeHealth[foe] = HealthBar("Enemy health", view, (diameter - 160) * .5f, -15, 160, 30, false);
            foeIntents[foe] = UiFactory.Label("Attack cue", view, "", 0, -115, diameter, 100, 72, new Color32(235, 40, 35, 255), TextAnchor.MiddleCenter);
            foeIntents[foe].verticalOverflow = VerticalWrapMode.Overflow;
            var cueOutline = foeIntents[foe].gameObject.AddComponent<Outline>();
            cueOutline.effectColor = Color.white;
            cueOutline.effectDistance = new Vector2(2, -2);
            foeViews[foe] = view;
            foeBodies[foe] = body;
            foeFlashes[foe] = flash;
            foeLastPositions[foe] = foe.Position;
            enemyViewRecords[view] = new EnemyView
            {
                Root = view,
                Body = body,
                Flash = flash,
                Health = foeHealth[foe],
                NameLabel = nameLabel,
                Intent = foeIntents[foe],
                Key = key
            };
        }
    }
}
