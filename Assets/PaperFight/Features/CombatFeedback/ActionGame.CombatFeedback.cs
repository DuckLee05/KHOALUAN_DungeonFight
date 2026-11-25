// ============================================================================
// CHỨC NĂNG: PHẢN HỒI TRONG TRẬN
// ============================================================================

using System.Collections.Generic;
using PaperFight.Realtime;
using UnityEngine;
using UnityEngine.UI;

namespace PaperFight.Unity
{
    public sealed partial class ActionGame
    {

        // ---------------- KHAI BÁO VÀ DỮ LIỆU CẦN DÙNG ----------------
        sealed class CombatText
        {

            // ---------------- KHAI BÁO VÀ DỮ LIỆU CẦN DÙNG ----------------
            public Text Label;

            public Vector2 Point;

            public Color Tint;

            public float Age;

            public int Amount;

            public bool Damage;
        }

        readonly List<CombatText> feedback = new List<CombatText>();

        readonly Stack<CombatText> feedbackPool = new Stack<CombatText>();

        readonly Stack<InkDeathBurstGraphic> deathBurstPool = new Stack<InkDeathBurstGraphic>();

        readonly List<InkDeathBurstGraphic> activeDeathBursts = new List<InkDeathBurstGraphic>();

        readonly List<Foe> retiredFoes = new List<Foe>();


        // ---------------- GIAO DIỆN, ÂM THANH VÀ HIỆU ỨNG ----------------
        // Tổng quan: Hiện chữ hoặc số phản hồi tại vị trí xảy ra trong trận.
        // Luồng xử lý: Nếu damage lớn hơn 0 và có số sát thương cùng màu vừa xuất hiện rất gần, game cộng số đó vào chữ đang hiện. Nếu không, game dùng lại chữ đã cất, lấy chữ cũ nhất khi đã có quá nhiều hoặc tạo chữ mới; sau đó đặt nội dung, màu, kích thước và vị trí để hiển thị.
        // Gọi ScreenPoint trong ActionGame.WorldViewTools.cs.
        // Gọi Label trong UiFactory.cs.
        void EmitCombatText(V2 position, string value, Color tint, int size, int damage = 0)
        {
            var point = ScreenPoint(position);
            if (damage > 0)
                for (int i = feedback.Count - 1; i >= 0; i--)
                {
                    var text = feedback[i];
                    if (text.Damage && text.Age < .085f && text.Tint == tint && (text.Point - point).sqrMagnitude < 12 * 12)
                    {
                        text.Amount += damage;
                        text.Label.text = text.Amount.ToString();
                        return;
                    }
                }

            CombatText item;
            if (feedbackPool.Count > 0)
                item = feedbackPool.Pop();
            else if (feedback.Count >= 512)
            {
                item = feedback[0];
                feedback.RemoveAt(0);
            }
            else
                item = new CombatText
                {
                    Label = UiFactory.Label("Hit feedback", combatFx, "", 0, 0, 190, 70, size, tint, TextAnchor.MiddleCenter)
                };
            item.Point = point;
            item.Tint = tint;
            item.Age = 0;
            item.Amount = damage;
            item.Damage = damage > 0;
            item.Label.gameObject.SetActive(true);
            item.Label.text = value;
            item.Label.fontSize = size;
            item.Label.fontStyle = FontStyle.Bold;
            item.Label.color = tint;
            item.Label.raycastTarget = false;
            item.Label.rectTransform.pivot = new Vector2(.5f, .5f);
            PlaceCombatText(item);
            feedback.Add(item);
        }

        // Tổng quan: Cập nhật chữ phản hồi và hiệu ứng mất máu.
        // Luồng xử lý: Game cập nhật hiệu ứng mất máu, rồi cho từng dòng chữ di chuyển và mờ dần. Sau 0,7 giây, game ẩn chữ còn dùng được và cất lại để dùng sau.
        // Gọi UpdateHealthLossInk trong ActionGame.Hud.cs.
        void UpdateCombatFeedback(float delta)
        {
            UpdateHealthLossInk(delta);
            for (int i = feedback.Count - 1; i >= 0; i--)
            {
                var text = feedback[i];
                text.Age += delta;
                if (!text.Label || text.Age >= .7f)
                {
                    if (text.Label)
                    {
                        text.Label.gameObject.SetActive(false);
                        feedbackPool.Push(text);
                    }

                    feedback.RemoveAt(i);
                    continue;
                }

                PlaceCombatText(text);
                var tint = text.Tint;
                tint.a = text.Age < .35f ? 1 : 1 - (text.Age - .35f) / .35f;
                text.Label.color = tint;
            }
        }

        // Tổng quan: Chiếu điểm trúng theo camera của bàn đấu, kể cả lúc zoom hoặc rung.
        // Chữ nằm trên HUD nên chỉ vị trí thay đổi, kích thước chữ vẫn giữ như cũ.
        void PlaceCombatText(CombatText text)
        {
            var hit = board.TransformPoint(new Vector3(text.Point.x, -text.Point.y, 0));
            var point = combatFx.InverseTransformPoint(hit);
            text.Label.rectTransform.anchoredPosition = new Vector2(point.x, point.y + 22 + text.Age * 35);
        }

        // Tổng quan: Cất hiệu ứng mực khi quái chết để dùng lại.
        // Luồng xử lý: Game bỏ burst khỏi các hiệu ứng đang chạy, ẩn nó rồi giữ lại cho lần sau.
        void ReturnDeathBurst(InkDeathBurstGraphic burst)
        {
            activeDeathBursts.Remove(burst);
            burst.gameObject.SetActive(false);
            deathBurstPool.Push(burst);
        }

        // Tổng quan: Xóa thông tin phản hồi chiến đấu đang giữ.
        // Luồng xử lý: Game làm trống các danh sách chữ và hiệu ứng đang chạy hoặc được cất để dùng lại.
        void ClearCombatFeedback()
        {
            feedback.Clear();
            feedbackPool.Clear();
            deathBurstPool.Clear();
            activeDeathBursts.Clear();
        }

        // Tổng quan: Dọn hình của những quái đã chết.
        // Luồng xử lý: Game tìm quái hết máu trong các hình đang quản lý rồi lần lượt đưa hình của chúng ra khỏi phần hiển thị.
        // Gọi ReleaseEnemyView trong ActionGame.EnemyViewPool.cs.
        void RetireDeadActors()
        {
            retiredFoes.Clear();
            foreach (var pair in foeViews)
                if (pair.Key.Hp <= 0)
                    retiredFoes.Add(pair.Key);
            foreach (var foe in retiredFoes)
                ReleaseEnemyView(foe);
        }
    }
}
