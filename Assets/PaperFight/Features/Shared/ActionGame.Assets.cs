// ============================================================================
// CHỨC NĂNG: CÔNG CỤ DÙNG CHUNG
// ============================================================================

using System;
using System.Linq;
using PaperFight.Realtime;
using UnityEngine;
using UnityEngine.UI;

namespace PaperFight.Unity
{
    public sealed partial class ActionGame
    {

        // ---------------- HÀM VẼ DÙNG CHUNG ----------------
        // Tổng quan: Chọn màu minh họa cho một loại quái.
        // Luồng xử lý: Boss dùng màu tím, Mage dùng màu rêu, Archer dùng màu nâu và các loại còn lại dùng màu đỏ.
        // Dùng từ các thư mục Dungeon, Enemies.
        // Gọi IsBoss trong EnemyRoster.cs.
        static Color EnemyColor(EnemyKind kind) => EnemyRoster.IsBoss(kind) ? Violet : kind == EnemyKind.Mage ? Moss : kind == EnemyKind.Archer ? (Color)new Color32(154, 111, 59, 255) : Red;

        // Tổng quan: Vẽ hình minh họa cho kỹ năng, quái hoặc một số hình trong giao diện.
        // Luồng xử lý: Với kỹ năng, game ưu tiên hình boss cho chiêu cuối hoặc ảnh kỹ năng có sẵn; nếu không có ảnh kỹ năng, game vẽ dấu phù hợp với hồi máu, giáp, đâm, quét hoặc vòng tròn. Với quái, game vẽ hình thay thế theo màu loại quái; chân dung trống dùng dấu hỏi. Bản đồ dùng ảnh có sẵn hoặc hình giấy tự vẽ, còn sàn, mũi tên và dấu đâm được vẽ bằng các nét; hình quét và vòng được chuyển sang cách vẽ kỹ năng tương ứng.
        // Dùng từ các thư mục Hud, Shared, Skills.
        // Gọi IsPulsedUltimate trong UltimateSkills.cs.
        // Gọi Get trong EnemyAnimationBank.cs.
        // Gọi Disc, Place trong ActionGame.WorldViewTools.cs.
        // Gọi Sprite trong RealtimeAssets.cs.
        // Gọi Label, Panel trong UiFactory.cs.
        // Gọi BaseId, Get trong SkillCatalog.cs.
        void DrawAssetPreview(RectTransform parent, string kind, float width, float height)
        {
            if (kind.StartsWith("skill:"))
            {
                string id = Skills.BaseId(kind.Substring(6));
                var art = RealtimeAssets.SkillIcon(id);
                if (art)
                {
                    ShowSprite("Skill art", parent, art, 0, 0, width, height);
                    return;
                }
                if (id == PlayerSkills.PlayerUltimateId)
                {
                    DrawShadowPreview(parent, width, height);
                    return;
                }
                if (UltimateSkills.IsPulsedUltimate(id))
                {
                    var clip = EnemyAnimationBank.Get(EnemyKind.Boss);
                    if (clip != null)
                        ShowSprite("Ultimate portrait", parent, clip.Sprites[0], width * .06f, height * .06f, width * .88f, height * .88f);
                    return;
                }

                var skill = Skills.Get(id);
                if (skill.Shape == SkillShape.Special)
                {
                    DrawSpecialCardPreview(parent, id, width, height);
                    return;
                }
                float cx = width * .5f, cy = height * .5f, r = Mathf.Min(width, height) * .35f;
                if (skill.Shape == SkillShape.Buff)
                {
                    if (skill.Heal > 0)
                    {
                        InkLine(parent, new Vector2(cx - r * .8f, cy), new Vector2(cx + r * .8f, cy + 1), 5);
                        InkLine(parent, new Vector2(cx, cy - r * .8f), new Vector2(cx + 1, cy + r * .8f), 5);
                    }
                    else
                    {
                        var a = new Vector2(cx - r, cy - r * .8f);
                        var b = new Vector2(cx + r, cy - r * .8f);
                        var c = new Vector2(cx + r * .8f, cy + r * .4f);
                        var d = new Vector2(cx, cy + r);
                        var e = new Vector2(cx - r * .8f, cy + r * .4f);
                        InkLine(parent, a, b);
                        InkLine(parent, b, c);
                        InkLine(parent, c, d);
                        InkLine(parent, d, e);
                        InkLine(parent, e, a);
                    }
                }
                else if (skill.Shape == SkillShape.Thrust)
                {
                    InkLine(parent, new Vector2(cx - r, cy + r * .6f), new Vector2(cx + r, cy - r * .6f), 5);
                    InkLine(parent, new Vector2(cx + r, cy - r * .6f), new Vector2(cx + r * .35f, cy - r * .7f));
                    InkLine(parent, new Vector2(cx + r, cy - r * .6f), new Vector2(cx + r * .9f, cy));
                }
                else
                {
                    int strokes = skill.Shape == SkillShape.Ring ? 20 : 13;
                    float span = skill.Shape == SkillShape.Ring ? 360 : 150;
                    Vector2 previous = Vector2.zero;
                    for (int i = 0; i <= strokes; i++)
                    {
                        float a = (-125 + span * i / strokes) * Mathf.Deg2Rad;
                        var point = new Vector2(cx + Mathf.Cos(a) * r, cy + Mathf.Sin(a) * r);
                        if (i > 0)
                            InkLine(parent, previous, point, 4);
                        previous = point;
                    }

                    if (skill.Hits > 1)
                        UiFactory.Label("Hit count", parent, "×" + skill.Hits, cx - r, cy - r * .2f, r * 2, r, 24, Ink, TextAnchor.MiddleCenter);
                }

                return;
            }

            if (kind.StartsWith("enemy:"))
            {
                var enemy = (EnemyKind)Enum.Parse(typeof(EnemyKind), kind.Substring(6));
                var body = Disc("Enemy placeholder", parent, Mathf.Min(width, height) * .66f, EnemyColor(enemy));
                Place(body.rectTransform, new Vector2(width * .5f, height * .54f));
                var outline = body.gameObject.AddComponent<Outline>();
                outline.effectColor = Ink;
                outline.effectDistance = new Vector2(2, -2);
                UiFactory.Label("Eyes", parent, "· ·", 0, height * .29f, width, height * .4f, 30, Color.white, TextAnchor.MiddleCenter);
                return;
            }

            if (kind == "portrait")
            {
                UiFactory.Label("Empty portrait", parent, "?", 0, 0, width, height, 50, Ink, TextAnchor.MiddleCenter);
                return;
            }

            if (kind == "map")
            {
                var sprite = RealtimeAssets.Sprite("Realtime/UI/map-placeholder");
                if (sprite)
                {
                    ShowSprite("Map picture", parent, sprite, 0, 0, width, height);
                    return;
                }

                var paper = UiFactory.Panel("Map paper", parent, 5, 8, width - 10, height - 16, Color.white);
                paper.raycastTarget = false;
                Vector2[] corners =
                {
                    new Vector2(5, 10),
                    new Vector2(width * .36f, 6),
                    new Vector2(width * .68f, 13),
                    new Vector2(width - 6, 7),
                    new Vector2(width - 4, height - 9),
                    new Vector2(width * .67f, height - 4),
                    new Vector2(width * .35f, height - 12),
                    new Vector2(7, height - 5)
                };
                for (int i = 0; i < corners.Length; i++)
                    InkLine(parent, corners[i], corners[(i + 1) % corners.Length], 2);
                InkLine(parent, new Vector2(width * .35f, 10), new Vector2(width * .35f, height - 8), 2);
                InkLine(parent, new Vector2(width * .68f, 12), new Vector2(width * .68f, height - 7), 2);
                InkLine(parent, new Vector2(width * .15f, height * .7f), new Vector2(width * .44f, height * .3f), 3);
                InkLine(parent, new Vector2(width * .44f, height * .3f), new Vector2(width * .79f, height * .5f), 3);
                return;
            }

            if (kind == "floor")
            {
                var floor = UiFactory.Panel("Paper floor", parent, 0, 0, width, height, new Color32(234, 227, 207, 255));
                floor.raycastTarget = false;
                for (int i = 0; i < 7; i++)
                {
                    float x = 8 + (i * 31) % Mathf.Max(1, width - 16), y = 8 + (i * 23) % Mathf.Max(1, height - 16);
                    InkLine(parent, new Vector2(x, y), new Vector2(x + 5, y - 5), 1);
                }

                return;
            }

            if (kind == "arrow" || kind == "thrust")
            {
                InkLine(parent, new Vector2(8, height * .5f), new Vector2(width - 8, height * .5f), 4);
                InkLine(parent, new Vector2(width - 8, height * .5f), new Vector2(width - 25, height * .3f), 3);
                InkLine(parent, new Vector2(width - 8, height * .5f), new Vector2(width - 25, height * .7f), 3);
                return;
            }

            if (kind == "sweep" || kind == "ring")
            {
                DrawAssetPreview(parent, kind == "ring" ? "skill:small_spin" : "skill:side_sweep", width, height);
                return;
            }
        }

        // Tổng quan: Vẽ một nét đen trong phần minh họa.
        // Luồng xử lý: Game nối a với b trong parent bằng nét đen có độ rộng width.
        // Gọi Line trong UiFactory.cs.
        static void InkLine(Transform parent, Vector2 a, Vector2 b, float width = 3) => UiFactory.Line(parent, a, b, Color.black, width);

        // Tổng quan: Đặt một hình ảnh vào khu vực giao diện.
        // Luồng xử lý: Game tạo khung trong parent, đặt sprite vào, giữ tỉ lệ ảnh và tắt việc hình nhận thao tác trỏ. Sau đó game đặt tâm và vị trí của hình theo x, y, width và height.
        // Dùng từ các thư mục CardRewards, Hud, Shared, Shop, Skills.
        // Gọi Panel trong UiFactory.cs.
        static Image ShowSprite(string name, Transform parent, Sprite sprite, float x, float y, float width, float height)
        {
            var image = UiFactory.Panel(name, parent, x, y, width, height, Color.white);
            image.sprite = sprite;
            image.preserveAspect = true;
            image.raycastTarget = false;
            image.rectTransform.pivot = new Vector2(.5f, .5f);
            image.rectTransform.anchoredPosition = new Vector2(x + width * .5f, -y - height * .5f);
            return image;
        }
    }
}
