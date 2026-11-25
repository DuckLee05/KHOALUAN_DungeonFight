// ============================================================================
// CHỨC NĂNG: CÔNG CỤ DÙNG CHUNG
// ============================================================================

using System;
using System.Linq;
using UnityEngine;
using UnityEngine.UI;

namespace PaperFight.Unity
{
    [RequireComponent(typeof(CanvasRenderer))]
    public sealed class InkIllustration : MaskableGraphic
    {

        // ---------------- KHAI BÁO VÀ DỮ LIỆU CẦN DÙNG ----------------
        public string assetId = "SKILL_SWEEP";

        public Color wash = new Color32(90, 123, 95, 255);


        // ---------------- HÀM DÙNG CHUNG VÀ CÁCH XỬ LÝ ----------------
        // Tổng quan: Vẽ hình minh họa thay thế cho thẻ kỹ năng.
        // Luồng xử lý: Game xóa hình cũ rồi chọn cách vẽ theo assetId: hình giáp cho hỗ trợ, vòng cho đòn tròn, mũi nhọn cho đòn đâm và các nét chém cho trường hợp kỹ năng còn lại. Màu phụ được lấy từ wash.
        protected override void OnPopulateMesh(VertexHelper vh)
        {
            vh.Clear();
            float w = rectTransform.rect.width, h = rectTransform.rect.height;
            Action<Vector2[], Color> poly = (points, tint) =>
            {
                int start = vh.currentVertCount;
                foreach (var p in points)
                    vh.AddVert(new Vector3(rectTransform.rect.xMin + p.x * w, rectTransform.rect.yMax - p.y * h, 0), tint, Vector2.zero);
                for (int i = 1; i < points.Length - 1; i++)
                    vh.AddTriangle(start, start + i, start + i + 1);
            };
            Action<float, float, float, float, Color> ellipse = (x, y, rx, ry, c) =>
            {
                var pts = new Vector2[24];
                for (int i = 0; i < 24; i++)
                {
                    float a = i * Mathf.PI * 2 / 24;
                    pts[i] = new Vector2(x + Mathf.Cos(a) * rx, y + Mathf.Sin(a) * ry);
                }

                poly(pts, c);
            };
            Action<float, float, float, float, float, Color> line = (x, y, xx, yy, thick, c) =>
            {
                Vector2 a = new Vector2(x, y), b = new Vector2(xx, yy), n = new Vector2(-(yy - y), xx - x).normalized * thick;
                poly(new[] { a - n, a + n, b + n, b - n }, c);
            };
            var ink = UiFactory.Ink;
            string id = assetId ?? "";
            if (id.StartsWith("SKILL_"))
            {
                if (id == "SKILL_BUFF")
                {
                    poly(new[] { new Vector2(.5f, .13f), new Vector2(.75f, .27f), new Vector2(.7f, .67f), new Vector2(.5f, .85f), new Vector2(.3f, .67f), new Vector2(.25f, .27f) }, ink);
                    poly(new[] { new Vector2(.5f, .22f), new Vector2(.67f, .33f), new Vector2(.63f, .62f), new Vector2(.5f, .75f), new Vector2(.37f, .62f), new Vector2(.33f, .33f) }, wash);
                }
                else if (id == "SKILL_RING")
                {
                    ellipse(.5f, .5f, .34f, .34f, ink);
                    ellipse(.5f, .5f, .28f, .28f, UiFactory.Cream);
                    ellipse(.5f, .5f, .14f, .14f, wash);
                    for (int i = 0; i < 8; i++)
                    {
                        float a = i * Mathf.PI / 4;
                        line(.5f + Mathf.Cos(a) * .36f, .5f + Mathf.Sin(a) * .36f, .5f + Mathf.Cos(a) * .44f, .5f + Mathf.Sin(a) * .44f, .022f, ink);
                    }
                }
                else if (id == "SKILL_THRUST")
                {
                    line(.15f, .72f, .76f, .3f, .05f, ink);
                    line(.17f, .73f, .72f, .33f, .025f, wash);
                    poly(new[] { new Vector2(.67f, .18f), new Vector2(.89f, .23f), new Vector2(.81f, .45f) }, ink);
                }
                else
                {
                    line(.18f, .64f, .53f, .29f, .06f, ink);
                    line(.36f, .76f, .8f, .3f, .065f, ink);
                    line(.22f, .67f, .58f, .31f, .022f, wash);
                    line(.4f, .78f, .83f, .32f, .022f, wash);
                }

                return;
            }
        }
    }
}
