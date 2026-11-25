// ============================================================================
// CHỨC NĂNG: MÀN GIỚI THIỆU BOSS
// ============================================================================
using PaperFight.Realtime;
using UnityEngine;
using UnityEngine.UI;

namespace PaperFight.Unity
{
    public sealed class BossIntroView : MonoBehaviour
    {
        public float Age { get; private set; }
        CanvasGroup fade;
        RectTransform art, text;
        static readonly Color Ink = new Color32(39, 42, 39, 255);

        // Tổng quan: Dựng hình toàn thân ở trái, tên và một câu mô tả ở phải.
        // Gọi Apply trong EnemyAnimationBank.cs và các hàm dựng màn trong UiFactory.cs.
        public void Initialize(EnemyKind kind)
        {
            var paper = UiFactory.Panel("Boss intro paper", transform, 0, 0, 1920, 1080, new Color32(247, 243, 232, 255));
            UiFactory.Fill(paper.rectTransform);
            fade = gameObject.AddComponent<CanvasGroup>();
            var frame = UiFactory.Panel("Boss intro ink border", transform, 45, 40, 1830, 1000, Color.white);
            frame.sprite = UiFactory.InkPanelSkin();
            if (frame.sprite) frame.type = Image.Type.Sliced;
            frame.pixelsPerUnitMultiplier = 3;
            frame.raycastTarget = false;
            art = UiFactory.Rect("Boss full portrait", transform, 78, 154, 794, 780);
            var body = UiFactory.Panel("Boss full body", art, 0, 0, 794, 780, Color.white);
            body.raycastTarget = false;
            EnemyAnimationBank.Apply(body, kind, 0, 635, new Vector2(360, 742), false);
            text = UiFactory.Rect("Boss title block", transform, 965, 292, 830, 530);
            var name = UiFactory.Label("Boss name", text, new Foe(kind, new V2(), 1).Name.ToUpperInvariant(),
                0, 10, 830, 235, 86, Ink, TextAnchor.MiddleLeft);
            name.fontStyle = FontStyle.Bold;
            UiFactory.Label("Boss description", text, "A spectral owl that commands wind and light.",
                0, 265, 830, 55, 28, Ink, TextAnchor.MiddleLeft);
            RenderAt(0);
        }

        // Tổng quan: Trượt hình và chữ vào vị trí rồi làm mờ cuối cảnh.
        public void RenderAt(float age)
        {
            Age = age;
            fade.alpha = Mathf.Min(Mathf.Clamp01(age / .16f), Mathf.Clamp01((2 - age) / .22f));
            float enter = Mathf.SmoothStep(0, 1, Mathf.Clamp01(age / .35f));
            art.anchoredPosition = new Vector2(78 - (1 - enter) * 95, -154);
            text.anchoredPosition = new Vector2(965 + (1 - enter) * 85, -292);
        }
    }
}