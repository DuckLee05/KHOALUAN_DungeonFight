// ============================================================================
// CHỨC NĂNG: VẼ VẾT THOUSAND CUTS VÀ MƯA MŨI TÊN BLADE RAIN
// ============================================================================
using PaperFight.Realtime;
using UnityEngine;
using UnityEngine.UI;

namespace PaperFight.Unity
{
    public sealed partial class SpecialCardGraphic
    {
        public Vector2 CutFrom;
        public float AreaPixels;

        // Tổng quan: Vẽ vết thẳng sắc nét với đầu nhọn và vài tia lẻ nhanh.
        // Luồng xử lý: Lõi hiện trên đúng đoạn gây sát thương, sau đó nhạt dần.
        void DrawRapidCut(VertexHelper vh)
        {
            float fade = Mathf.Pow(1 - Progress, 1.5f);
            var direction = -CutFrom.normalized;
            var side = new Vector2(-direction.y, direction.x);
            CutShard(vh, CutFrom, Vector2.zero, side * 15, new Color(.10f, .54f, 1, fade * .27f));
            CutShard(vh, CutFrom, Vector2.zero, side * 6.1f, new Color(.33f, .87f, 1, fade * .9f));
            CutShard(vh, CutFrom * .88f, Vector2.zero, side * 2.5f, new Color(.85f, .99f, 1, fade));
            for (int i = 0; i < 5; i++)
            {
                float u = .2f + Variation(i + 15) * .7f;
                var tip = CutFrom * u + side * ((Variation(i + 30) - .5f) * 32);
                InkMesh.Line(vh, tip, tip + direction * (12 + Variation(i + 3) * 24), new Color(.39f, .90f, 1, fade * .53f), .9f);
            }
        }

        // Tổng quan: Tạo một hình thu nhọn về hai đầu, đậm hơn ở giữa nét.
        static void CutShard(VertexHelper vh, Vector2 from, Vector2 to, Vector2 width, Color tint)
        {
            var middle = Vector2.Lerp(from, to, .61f);
            InkMesh.Quad(vh, from, middle - width, to, middle + width, tint);
        }

        // Tổng quan: Đánh dấu vùng đáp, cho một cụm mũi tên bay xuống, rồi lóe tại điểm chạm.
        void DrawBladeRain(VertexHelper vh)
        {
            float fall = Mathf.Clamp01(Age / ArenaBattle.BladeRainImpactTime);
            float flash = Mathf.Clamp01(1 - (Age - ArenaBattle.BladeRainImpactTime) / .18f);
            float aura = Age < ArenaBattle.BladeRainImpactTime ? .75f : flash;
            Disc(vh, Vector2.zero, new Vector2(AreaPixels, AreaPixels * .80f),
                new Color(.04f, .44f, .83f, aura * .20f), new Color(.20f, .76f, 1, aura * .038f));

            var down = new Vector2(-.24f, -1).normalized;
            var side = new Vector2(-down.y, down.x);
            const int arrowsPerWave = 11;
            for (int i = 0; i < arrowsPerWave; i++)
            {
                float angle = i * 2.399963f + Pattern * .68f;
                float radius = Mathf.Sqrt((i + .55f) / arrowsPerWave) * AreaPixels * .89f;
                var floor = new Vector2(Mathf.Cos(angle) * radius, Mathf.Sin(angle) * radius * .87f);
                if (fall >= 1)
                {
                    var ripple = new Vector2(6, 3) * Mathf.Lerp(.65f, 2.1f, 1 - flash);
                    Disc(vh, floor, ripple, new Color(.55f, .98f, 1, flash * .8f), Color.clear);
                    for (int j = 0; j < 3; j++)
                    {
                        float ray = angle + j * 2.094f;
                        var d = new Vector2(Mathf.Cos(ray), Mathf.Sin(ray) * .58f);
                        InkMesh.Line(vh, floor + d * 3, floor + d * (9 + 13 * (1 - flash)),
                            new Color(.32f, .89f, 1, flash * .6f), .7f);
                    }
                    continue;
                }

                float progress = Mathf.Pow(fall, 1.3f + Variation(i + 15) * 1.35f);
                var head = floor - down * ((1 - progress) * (197 + Variation(i) * 92));
                var tail = head - down * (44 + Variation(i + 15) * 41);
                CutShard(vh, tail, head, side * 9.2f, new Color(.06f, .57f, 1, .37f));
                CutShard(vh, tail, head, side * 3.1f, new Color(.42f, .94f, 1, .86f));
                InkMesh.Quad(vh, head, head - down * 19 + side * 8.1f, head - down * 12,
                    head - down * 19 - side * 8.1f, new Color(.76f, 1, 1, .96f));
            }
        }
    }
}
