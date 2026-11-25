// ============================================================================
// CHỨC NĂNG: VẼ VỆT NĂNG LƯỢNG XANH NƯỚC
// ============================================================================
using PaperFight.Realtime;
using UnityEngine;
using UnityEngine.UI;

namespace PaperFight.Unity
{
    [RequireComponent(typeof(CanvasRenderer))]
    public sealed class BladeEnergyGraphic : MaskableGraphic
    {
        public static readonly Color Tint = new Color32(47, 206, 255, 255);
        public DualBladeEffect Effect;
        public float Unit;
        // Chuyển về false để dùng lại nét neon của đòn thường.
        static readonly bool usePaintedBasic = true;
        static Texture2D paintedBasicTexture;
        static Texture2D sweepTexture, ringTexture, thrustTexture;

        // Chuyển về false để quay lại các hiệu ứng trước lần chỉnh này.
        static readonly bool useRefinedTrails = true;

        // Tổng quan: Chọn họa tiết ứng với vệt quét, xoay hoặc đâm.
        // Dùng chung với DualRushGraphic.cs để đâm thường và phi đâm dùng cùng nét gió.
        internal static Texture2D RefinedTexture(SkillShape shape)
        {
            if (!useRefinedTrails)
                return null;
            switch (shape)
            {
                case SkillShape.Sweep:
                    return sweepTexture ??= Resources.Load<Texture2D>("Realtime/VFX/wind-sweep-strip");
                case SkillShape.Ring:
                    return ringTexture ??= Resources.Load<Texture2D>("Realtime/VFX/wind-ring-strip");
                case SkillShape.Thrust:
                    return thrustTexture ??= Resources.Load<Texture2D>("Realtime/VFX/wind-thrust-strip");
                default:
                    return null;
            }
        }

        // Tổng quan: Lấy texture mới. Khi tắt hoặc thiếu texture, dùng cách vẽ trước đó.
        Texture2D PaintedTexture()
        {
            if (Effect == null)
                return null;
            var refined = RefinedTexture(Effect.Skill.Shape);
            if (refined)
                return refined;
            if (!usePaintedBasic || Effect.Skill.Id != "player_basic")
                return null;
            if (!paintedBasicTexture)
                paintedBasicTexture = Resources.Load<Texture2D>("Realtime/VFX/painted-blade-strip");
            return paintedBasicTexture;
        }

        public override Texture mainTexture => PaintedTexture() ?? base.mainTexture;

        // Tổng quan: Tô những mảnh trận dùng để xét trúng theo độ dài đã quét.
        // Gọi Geometry trong DualBladeEffect.cs.
        protected override void OnPopulateMesh(VertexHelper vh)
        {
            vh.Clear();
            if (Effect == null)
                return;
            bool painted = PaintedTexture();
            foreach (var q in Effect.Geometry())
            {
                var a = Point(q.A);
                var b = Point(q.B);
                var c = Point(q.C);
                var d = Point(q.D);
                if (painted)
                {
                    PaintTexturedCrescent(vh, q, Vector2.LerpUnclamped(d, a, 1.13f), Vector2.LerpUnclamped(c, b, 1.13f), c, d);
                    continue;
                }
                var cyan = new Color(Tint.r, Tint.g, Tint.b, q.Alpha * .84f);
                var fade = new Color(Tint.r, Tint.g, Tint.b, q.Alpha * .12f);
                var white = new Color(.79f, .98f, 1f, q.Alpha);
                if (Effect.Skill.Shape != SkillShape.Thrust)
                {
                    PaintCrescent(vh, q, a, b, c, d);
                    continue;
                }
                Quad(vh, a, b, c, d, fade, cyan);
                Quad(vh, Vector2.Lerp(a, d, .88f), Vector2.Lerp(b, c, .88f), c, d, cyan, white);
            }
        }

        // Tổng quan: Mở dần texture theo góc kiếm đã quét sau khi rút đao.
        // Luồng xử lý: Dùng tọa độ trên toàn cung để các mảng màu không trượt khi vệt dài ra.
        // Texture đi cùng lưới trong DualBladeEffect.cs; xét sát thương ở ArenaBattle.DualEffects.cs.
        static void PaintTexturedCrescent(VertexHelper vh, BladeTrailQuad q, Vector2 a, Vector2 b, Vector2 c, Vector2 d)
        {
            int index = vh.currentVertCount;
            var tint = new Color(1, 1, 1, q.Alpha);
            vh.AddVert(a, tint, new Vector2(q.TextureStart, 0));
            vh.AddVert(b, tint, new Vector2(q.TextureEnd, 0));
            vh.AddVert(c, tint, new Vector2(q.TextureEnd, 1));
            vh.AddVert(d, tint, new Vector2(q.TextureStart, 1));
            vh.AddTriangle(index, index + 1, index + 2);
            vh.AddTriangle(index, index + 2, index + 3);
        }

        // Tổng quan: Tô lưỡi liềm xanh với thân đậm, dải sáng uốn lượn và đầu gần trắng.
        // Luồng xử lý: Tô từ mép trong sang mép ngoài, độ sáng tăng từ đuôi đến đầu đao.
        static void PaintCrescent(VertexHelper vh, BladeTrailQuad q, Vector2 a, Vector2 b, Vector2 c, Vector2 d)
        {
            var deep = new Color(.025f, .24f, .43f, q.Alpha * .66f);
            var blue = new Color(.025f, .42f, .68f, q.Alpha * .70f);
            Quad(vh, a, b, c, d, deep, blue);

            var left = Palette(q.Start, q.Alpha);
            var right = Palette(q.End, q.Alpha);
            GradientQuad(vh, Vector2.Lerp(a, d, left.Cut), Vector2.Lerp(b, c, right.Cut),
                Vector2.Lerp(b, c, .94f), Vector2.Lerp(a, d, .94f), left.Teal, right.Teal, right.Sky, left.Sky);
            GradientQuad(vh, Vector2.Lerp(a, d, left.Rim), Vector2.Lerp(b, c, right.Rim),
                c, d, left.Sky, right.Sky, right.Bright, left.Bright);
            PaintFilament(vh, q, a, b, c, d, .17f, .72f, .57f, .14f);
            PaintFilament(vh, q, a, b, c, d, .48f, .92f, .26f, .20f);
        }

        // Tổng quan: Vẽ một nét sáng phụ có hai đầu thu nhọn bên trong vệt chính.
        // Luồng xử lý: Nét dịch nhẹ về mép ngoài khi tiến tới đầu, rồi tan vào thân.
        static void PaintFilament(VertexHelper vh, BladeTrailQuad q, Vector2 a, Vector2 b, Vector2 c, Vector2 d,
            float begin, float end, float lane, float width)
        {
            if (q.End <= begin || q.Start >= end)
                return;
            float first = Mathf.InverseLerp(begin, end, q.Start);
            float last = Mathf.InverseLerp(begin, end, q.End);
            float firstWidth = width * Mathf.Sin(first * Mathf.PI);
            float lastWidth = width * Mathf.Sin(last * Mathf.PI);
            float firstLane = lane + .13f * Mathf.SmoothStep(0, 1, first);
            float lastLane = lane + .13f * Mathf.SmoothStep(0, 1, last);
            var tintA = new Color(.18f, .72f, .96f, q.Alpha * firstWidth / width * .48f);
            var tintB = new Color(.18f, .72f, .96f, q.Alpha * lastWidth / width * .48f);
            GradientQuad(vh, Vector2.Lerp(a, d, firstLane - firstWidth), Vector2.Lerp(b, c, lastLane - lastWidth),
                Vector2.Lerp(b, c, lastLane), Vector2.Lerp(a, d, firstLane),
                tintA, tintB, new Color(tintB.r, tintB.g, tintB.b, 0), new Color(tintA.r, tintA.g, tintA.b, 0));
        }

        // Tổng quan: Tạo các mảng sáng lệch nhau ở từng chỗ trên cung, sáng nhất gần đầu lưỡi liềm.
        static (float Cut, float Rim, Color Teal, Color Sky, Color Bright) Palette(float u, float alpha)
        {
            float glow = Mathf.SmoothStep(.16f, .98f, u);
            float crest = Mathf.SmoothStep(0, 1, Mathf.InverseLerp(.42f, .85f, u));
            float cut = .28f + .22f * Mathf.Sin(13 * u + .6f) * (1 - u);
            float rim = .96f - crest * (.36f + .22f * Mathf.Sin(16 * u));
            var teal = new Color(.055f, .60f, .87f, alpha * (.25f + .57f * glow));
            var sky = new Color(.23f, .83f, .99f, alpha * (.60f + .40f * glow));
            var bright = new Color(.79f, .98f, 1f, alpha * crest);
            return (cut, rim, teal, sky, bright);
        }

        // Tổng quan: Đổi một điểm trong trận sang vị trí trên lưới vẽ vệt.
        Vector2 Point(V2 p) => new Vector2(p.X - Effect.Origin.X, Effect.Origin.Y - p.Y) * Unit;

        // Tổng quan: Tô một mảnh vệt từ phần trong mờ đến viền ngoài sáng.
        static void Quad(VertexHelper vh, Vector2 a, Vector2 b, Vector2 c, Vector2 d, Color inner, Color edge) =>
            GradientQuad(vh, a, b, c, d, inner, inner, edge, edge);

        // Tổng quan: Nối màu ở bốn góc để không thấy đường nối giữa các mảnh.
        static void GradientQuad(VertexHelper vh, Vector2 a, Vector2 b, Vector2 c, Vector2 d,
            Color colorA, Color colorB, Color colorC, Color colorD)
        {
            int i = vh.currentVertCount;
            vh.AddVert(a, colorA, Vector2.zero);
            vh.AddVert(b, colorB, Vector2.zero);
            vh.AddVert(c, colorC, Vector2.zero);
            vh.AddVert(d, colorD, Vector2.zero);
            vh.AddTriangle(i, i + 1, i + 2);
            vh.AddTriangle(i, i + 2, i + 3);
        }
    }
}
