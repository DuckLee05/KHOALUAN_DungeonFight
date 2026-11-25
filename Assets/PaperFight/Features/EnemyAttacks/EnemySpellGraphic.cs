// ============================================================================
// CHỨC NĂNG: VÙNG TẤN CÔNG VÀ ĐẠN CỦA QUÁI
// ============================================================================

using PaperFight.Realtime;
using UnityEngine;
using UnityEngine.UI;

namespace PaperFight.Unity
{
    [RequireComponent(typeof(CanvasRenderer))]
    public sealed class EnemySpellGraphic : MaskableGraphic
    {

        // ---------------- KHAI BÁO VÀ DỮ LIỆU CẦN DÙNG ----------------
        [System.NonSerialized]
        public ArenaBattle Battle;

        public V2 Origin;

        public float Unit = 96;

        public int RenderedVertexCount { get; private set; }

        public bool GroundOnly;


        // ---------------- GIAO DIỆN, ÂM THANH VÀ HIỆU ỨNG ----------------
        // Tổng quan: Chuẩn bị phần hiển thị hiệu ứng đòn trong trận.
        // Luồng xử lý: Khi tạo phần này, hàm không thực hiện thêm công việc nào.
        public EnemySpellGraphic()
        {
        }

        // Tổng quan: Đổi vị trí trong trận sang vị trí dùng để vẽ hiệu ứng.
        // Luồng xử lý: Game cộng p với Origin, điều chỉnh theo Unit và đổi chiều dọc cho phù hợp cách hiển thị.
        Vector2 Point(V2 p) => new Vector2((p.X + Origin.X) * Unit, -(p.Y + Origin.Y) * Unit);

        // Tổng quan: Vẽ các hiệu ứng đòn và dấu quái đang rơi xuống.
        // Luồng xử lý: Game xóa hình cũ và dừng nếu chưa có trận. Sau đó game chọn các hiệu ứng phù hợp với lớp GroundOnly, vẽ vòng xung kích, vệt bay, tia, vết nứt hoặc dấu khác theo từng loại và làm chúng mờ theo thời gian. Với lớp không chỉ dành cho mặt đất, game còn vẽ dấu cho quái đang rơi; cuối cùng game ghi số điểm đã dùng để vẽ.
        // Gọi Line, Quad trong InkMesh.cs.
        protected override void OnPopulateMesh(VertexHelper vh)
        {
            {
                vh.Clear();
                if (Battle == null)
                    return;
                foreach (var e in Battle.EnemySpells)
                {
                    bool ground = e.Kind == EnemySpellKind.GroundCracks || e.Kind == EnemySpellKind.SpawnImpact || e.Kind == EnemySpellKind.GroundBurst || e.Kind == EnemySpellKind.ShockRing;
                    if (GroundOnly != (ground && !e.Friendly))
                        continue;
                    float t = Mathf.Clamp01(e.Age / e.Lifetime), fade = 1 - Mathf.SmoothStep(0, 1, t);
                    var red = e.Friendly ? new Color(.32f, .70f, 1, fade) : new Color(.95f, .13f, .12f, fade);
                    var ink = new Color(.05f, .03f, .03f, fade);
                    var white = new Color(1, .97f, .94f, fade);
                    if (e.Kind == EnemySpellKind.ShockRing)
                    {
                        var c = Point(e.Origin);
                        float radius = e.Reach * Unit * Mathf.Clamp01(e.Age / .38f);
                        for (int i = 0; i < 48; i++)
                        {
                            float a = i * Mathf.PI / 24, b = (i + 1) * Mathf.PI / 24;
                            var d = new Vector2(Mathf.Cos(a), Mathf.Sin(a));
                            var v = new Vector2(Mathf.Cos(b), Mathf.Sin(b));
                            int n = vh.currentVertCount;
                            vh.AddVert(c, new Color(red.r, red.g, red.b, fade * .16f), Vector2.zero);
                            vh.AddVert(c + d * radius, new Color(red.r, red.g, red.b, fade * .36f), Vector2.zero);
                            vh.AddVert(c + v * radius, new Color(red.r, red.g, red.b, fade * .36f), Vector2.zero);
                            vh.AddTriangle(n, n + 1, n + 2);
                        }

                        CircleEdge(vh, c, radius, red, 5);
                        CircleEdge(vh, c, Mathf.Max(0, radius - 4), white, 2);
                    }
                    else if (e.Kind == EnemySpellKind.FlightNose)
                    {
                        var dir = new Vector2(e.Aim.X, -e.Aim.Y);
                        var side = new Vector2(-dir.y, dir.x);
                        float size = e.Reach * Unit;
                        var nose = Point(e.Origin) + dir * size * .85f;
                        for (int band = 0; band < 3; band++)
                        {
                            Vector2 last = Vector2.zero;
                            for (int j = 0; j <= 18; j++)
                            {
                                float a = (-72 + j * 8) * Mathf.Deg2Rad;
                                var p = nose + dir * (Mathf.Cos(a) * size * (.30f + band * .12f)) + side * (Mathf.Sin(a) * size * (.72f + band * .08f));
                                if (j > 0)
                                {
                                    InkMesh.Line(vh, last, p, new Color(1, .10f, .10f, fade * (.62f - band * .12f)), 5 - band);
                                    if (band == 0)
                                        InkMesh.Line(vh, last, p, new Color(1, .88f, .83f, fade * .8f), 1);
                                }

                                last = p;
                            }
                        }

                        for (int i = -2; i <= 2; i++)
                            InkMesh.Line(vh, nose + side * i * size * .33f - dir * size * .45f, nose + side * i * size * .33f + dir * size * .2f, new Color(1, .14f, .12f, fade * .24f), 2);
                    }
                    else if (e.Kind == EnemySpellKind.GroundCracks)
                    {
                        var center = Point(e.Origin);
                        float radius = e.Reach * Unit;
                        for (int i = 0; i < 12; i++)
                        {
                            float a = i * Mathf.PI / 6 + e.Id * .31f;
                            var d = new Vector2(Mathf.Cos(a), Mathf.Sin(a));
                            var side = new Vector2(-d.y, d.x);
                            var p = center;
                            for (int j = 1; j <= 4; j++)
                            {
                                var next = center + d * radius * j / 4f + side * (j == 4 ? 0 : Mathf.Sin(i * 7 + j * 3) * radius * .10f);
                                InkMesh.Line(vh, p, next, ink, 4.4f - j * .55f);
                                InkMesh.Line(vh, p + side * 2, next + side * 2, white, 1);
                                if (j == 2 || j == 3)
                                    InkMesh.Line(vh, next, next - d * radius * .08f + side * (i % 2 == 0 ? 1 : -1) * radius * .14f, ink, 1.8f);
                                p = next;
                            }
                        }

                        CircleEdge(vh, center, radius, new Color(red.r, red.g, red.b, fade * .35f), 2);
                    }
                    else if (e.Kind == EnemySpellKind.FlightCue)
                    {
                        red.a = 1;
                        var c = Point(e.Origin);
                        InkMesh.Line(vh, c + new Vector2(0, 8), c + new Vector2(0, 43), Color.white, 5);
                        InkMesh.Line(vh, c + new Vector2(0, 8), c + new Vector2(0, 43), red, 3);
                        InkMesh.Quad(vh, c + new Vector2(-4, -5), c + new Vector2(-4, 3), c + new Vector2(4, 3), c + new Vector2(4, -5), red);
                    }
                    else if (e.Kind == EnemySpellKind.FlightTrail)
                    {
                        var c = Point(e.Origin);
                        var dir = new Vector2(e.Aim.X, -e.Aim.Y);
                        var side = new Vector2(-dir.y, dir.x);
                        for (int i = -2; i <= 2; i++)
                            InkMesh.Line(vh, c + side * i * 12 - dir * 60, c + side * i * 12 - dir * 5, new Color(1, .12f, .12f, fade * .30f), 2);
                    }
                    else if (e.Kind == EnemySpellKind.Vanish || e.Kind == EnemySpellKind.SpawnImpact)
                    {
                        var c = Point(e.Origin);
                        float radius = e.Reach * Unit;
                        for (int i = 0; i < 16; i++)
                        {
                            float a = i * Mathf.PI / 8 + e.Id;
                            var d = new Vector2(Mathf.Cos(a), Mathf.Sin(a));
                            var p = c + d * radius * (.3f + t);
                            InkMesh.Line(vh, p - d * 8, p + d * 8, ink, 3);
                            InkMesh.Line(vh, p - d * 6, p + d * 6, white, 1);
                        }
                    }
                    else if (e.Kind == EnemySpellKind.Beam)
                    {
                        var origin = Point(e.Origin);
                        var dir = new Vector2(e.Aim.X, -e.Aim.Y);
                        var side = new Vector2(-dir.y, dir.x);
                        var c = origin + dir * Mathf.Min(e.Muzzle, e.Reach) * Unit;
                        var end = origin + dir * e.Reach * Unit;
                        float width = e.Width * Unit;
                        var glow = red;
                        glow.a *= .30f;
                        SoftBeam(vh, c, end, width + 9, glow, e);
                        SoftBeam(vh, c, end, width, red, e);
                        SoftBeam(vh, c, end, Mathf.Max(2, width * .16f), white, e);
                        for (int i = 0; i < 8; i++)
                        {
                            var p = Vector2.Lerp(c, end, (i + .5f) / 8f) + side * Mathf.Sin(i * 2 + e.Id) * width * .6f;
                            InkMesh.Line(vh, p - dir * 6, p + dir * 11, white, 1);
                        }
                    }
                    else if (e.Kind == EnemySpellKind.Pounce)
                    {
                        var c = Point(e.Origin);
                        var dir = new Vector2(e.Aim.X, -e.Aim.Y);
                        var side = new Vector2(-dir.y, dir.x);
                        for (int i = 0; i < 3; i++)
                        {
                            var offset = side * (i - 1) * 10;
                            InkMesh.Line(vh, c + offset, c + offset + dir * e.Reach * Unit * Mathf.Min(1, t * 1.4f), new Color(red.r, red.g, red.b, fade * .72f), 3);
                        }
                    }
                    else
                    {
                        var center = Point(e.Origin);
                        float radius = e.Reach * Unit;
                        float inner = e.InnerRadius > 0 ? e.InnerRadius * Unit : radius * .72f;
                        for (int i = 0; i < 48; i++)
                        {
                            float a = i * Mathf.PI / 24, b = (i + 1) * Mathf.PI / 24;
                            var x = new Vector2(Mathf.Cos(a), -Mathf.Sin(a));
                            var y = new Vector2(Mathf.Cos(b), -Mathf.Sin(b));
                            InkMesh.Quad(vh, center + x * inner, center + x * radius, center + y * radius, center + y * inner, new Color(.94f, .2f, .17f, fade * .45f));
                            InkMesh.Line(vh, center + x * radius, center + y * radius, ink, 2);
                            InkMesh.Line(vh, center + x * (radius - 3), center + y * (radius - 3), white, 1.3f);
                        }

                        for (int i = 0; i < 8; i++)
                        {
                            float a = i * Mathf.PI / 4 + e.Id;
                            var d = new Vector2(Mathf.Cos(a), -Mathf.Sin(a));
                            var c = center + d * radius * (.3f + t * .9f);
                            InkMesh.Line(vh, c - d * 9, c + d * 9, ink, 2);
                        }
                    }
                }

                if (!GroundOnly)
                    foreach (var drop in Battle.SpawnDrops)
                    {
                        if (!drop.Falling)
                            continue;
                        var c = Point(drop.Foe.Footprint.Center);
                        float t = drop.FallProgress;
                        float height = (1 - t * t) * 310;
                        for (int i = -3; i <= 3; i++)
                        {
                            float x = i * 9;
                            var a = c + new Vector2(x, height + 35 + Mathf.Abs(i) * 7);
                            var b = c + new Vector2(x, height);
                            InkMesh.Line(vh, a, b, new Color(.06f, .06f, .06f, .85f), 2.5f);
                            InkMesh.Line(vh, a + Vector2.right, b + Vector2.right, Color.white, 1);
                        }

                        CircleEdge(vh, c, 18 + t * 12, new Color(.08f, .08f, .08f, .5f), 1.4f);
                    }

                RenderedVertexCount = vh.currentVertCount;
            }
        }

        // Tổng quan: Vẽ đường viền tròn cho hiệu ứng.
        // Luồng xử lý: Game nối các đoạn ngắn quanh tâm c theo radius, màu tint và độ rộng width.
        // Gọi Line trong InkMesh.cs.
        static void CircleEdge(VertexHelper vh, Vector2 c, float radius, Color tint, float width)
        {
            for (int i = 0; i < 32; i++)
            {
                float a = i * Mathf.PI / 16, b = (i + 1) * Mathf.PI / 16;
                InkMesh.Line(vh, c + new Vector2(Mathf.Cos(a), Mathf.Sin(a)) * radius, c + new Vector2(Mathf.Cos(b), Mathf.Sin(b)) * radius, tint, width);
            }
        }

        // Tổng quan: Vẽ một tia sáng có mép mềm dọc đường đòn.
        // Luồng xử lý: Game chia tia từ a đến b thành nhiều phần, làm tia thu lại ở hai đầu và chuyển độ mờ từ giữa ra mép. Độ mờ của từng phần cũng thay đổi theo thời gian của effect.
        static void SoftBeam(VertexHelper vh, Vector2 a, Vector2 b, float radius, Color tint, EnemySpellEffect effect)
        {
            var direction = (b - a).normalized;
            var side = new Vector2(-direction.y, direction.x);
            const int length = 32, across = 8;
            // Tổng quan: Chọn độ mờ tại một vị trí trong tia sáng.
            // Luồng xử lý: Game giữ màu tint, giảm độ mờ về phía mép theo band và làm từng đoạn mờ đi theo phase cùng thời gian của effect.
            Color ColorAt(float phase, float band)
            {
                var c = tint;
                c.a *= Mathf.Pow(1 - Mathf.Abs(band), 1.8f);
                c.a *= 1 - Mathf.SmoothStep(0, 1, Mathf.InverseLerp(.13f + phase * .13f, .26f + phase * .13f, effect.Age));
                return c;
            }

            for (int i = 0; i < length; i++)
            {
                float t0 = i / (float)length, t1 = (i + 1) / (float)length;
                float r0 = radius * Mathf.Pow(Mathf.Max(0, Mathf.Sin(t0 * Mathf.PI)), .22f), r1 = radius * Mathf.Pow(Mathf.Max(0, Mathf.Sin(t1 * Mathf.PI)), .22f);
                for (int j = 0; j < across; j++)
                {
                    float s0 = -1 + 2 * j / (float)across, s1 = -1 + 2 * (j + 1) / (float)across;
                    int n = vh.currentVertCount;
                    vh.AddVert(Vector2.Lerp(a, b, t0) + side * s0 * r0, ColorAt(t0, s0), Vector2.zero);
                    vh.AddVert(Vector2.Lerp(a, b, t1) + side * s0 * r1, ColorAt(t1, s0), Vector2.zero);
                    vh.AddVert(Vector2.Lerp(a, b, t1) + side * s1 * r1, ColorAt(t1, s1), Vector2.zero);
                    vh.AddVert(Vector2.Lerp(a, b, t0) + side * s1 * r0, ColorAt(t0, s1), Vector2.zero);
                    vh.AddTriangle(n, n + 1, n + 2);
                    vh.AddTriangle(n, n + 2, n + 3);
                }
            }
        }
    }
}
