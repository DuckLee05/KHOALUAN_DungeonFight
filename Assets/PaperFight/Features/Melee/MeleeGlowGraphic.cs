// ============================================================================
// CHỨC NĂNG: ĐÁNH SONG ĐAO VÀ CHẠM ĐÒN
// ============================================================================

using PaperFight.Realtime;
using UnityEngine;
using UnityEngine.UI;

namespace PaperFight.Unity
{
    [RequireComponent(typeof(CanvasRenderer))]
    public sealed class MeleeGlowGraphic : MaskableGraphic
    {

        // ---------------- KHAI BÁO VÀ DỮ LIỆU CẦN DÙNG ----------------
        [System.NonSerialized]
        public MeleeImpact Impact;

        public float Unit = 96;

        public bool Guard;

        public float GuardAge;

        static Material sharedGlow;

        static Texture2D contactFalloff;

        // Tổng quan: Chọn hình nền dùng để tạo ánh sáng cận chiến.
        // Luồng xử lý: Nếu đang có Impact, game dùng hình ánh sáng tại điểm chạm; các trường hợp khác dùng hình trắng.
        public override Texture mainTexture => Impact != null ? ContactTexture : Texture2D.whiteTexture;

        public static Texture2D ContactTexture
        {
            // Tổng quan: Chuẩn bị hình ánh sáng mềm cho điểm chạm.
            // Luồng xử lý: Nếu hình đã có, game dùng lại. Nếu chưa, game tạo hình sáng ở giữa và mờ dần ra mép, rồi giữ lại để dùng tiếp.
            get
            {
                if (contactFalloff)
                    return contactFalloff;
                const int size = 64;
                var pixels = new Color[size * size];
                for (int y = 0; y < size; y++)
                    for (int x = 0; x < size; x++)
                    {
                        float u = x / (float)(size - 1) * 2 - 1, v = y / (float)(size - 1) * 2 - 1;
                        float a = Mathf.Clamp01((Mathf.Exp(-4 * (u * u + v * v)) - Mathf.Exp(-4)) / (1 - Mathf.Exp(-4)));
                        pixels[y * size + x] = new Color(1, 1, 1, a);
                    }

                contactFalloff = new Texture2D(size, size, TextureFormat.RGBA32, false, true)
                {
                    name = "Shared soft contact light",
                    filterMode = FilterMode.Bilinear,
                    wrapMode = TextureWrapMode.Clamp,
                    hideFlags = HideFlags.HideAndDontSave
                };
                contactFalloff.SetPixels(pixels);
                contactFalloff.Apply(false, true);
                return contactFalloff;
            }
        }

        public int GlowVertexCount { get; private set; }

        public static Material GlowMaterial
        {
            // Tổng quan: Chuẩn bị cách hiển thị ánh sáng dùng chung.
            // Luồng xử lý: Nếu chưa có, game tìm phần hiển thị ánh sáng đã chuẩn bị và tạo cách dùng chung; nếu không tìm thấy thì không tạo được.
            get
            {
                if (!sharedGlow)
                {
                    var shader = Resources.Load<Shader>("Realtime/VFX/MeleeGlow");
                    if (shader)
                        sharedGlow = new Material(shader)
                        {
                            hideFlags = HideFlags.HideAndDontSave
                        };
                }

                return sharedGlow;
            }
        }


        // ---------------- GIAO DIỆN, ÂM THANH VÀ HIỆU ỨNG ----------------
        // Tổng quan: Chuẩn bị phần hiển thị ánh sáng cận chiến.
        // Luồng xử lý: Khi tạo phần này, hàm không thực hiện thêm công việc nào.
        public MeleeGlowGraphic()
        {
        }

        // Tổng quan: Thêm một mảnh hình màu có bốn góc vào ánh sáng.
        // Luồng xử lý: Game nối các điểm a, b, c và d để tạo mảnh hình màu tint.
        static void Quad(VertexHelper vh, Vector2 a, Vector2 b, Vector2 c, Vector2 d, Color tint)
        {
            int n = vh.currentVertCount;
            vh.AddVert(a, tint, Vector2.zero);
            vh.AddVert(b, tint, Vector2.zero);
            vh.AddVert(c, tint, Vector2.zero);
            vh.AddVert(d, tint, Vector2.zero);
            vh.AddTriangle(n, n + 1, n + 2);
            vh.AddTriangle(n, n + 2, n + 3);
        }

        // Tổng quan: Tạo một vùng sáng mềm quanh điểm chạm.
        // Luồng xử lý: Game đặt hình chữ nhật quanh tâm theo radius và dùng tint để tô ánh sáng.
        static void SoftContact(VertexHelper vh, Vector2 radius, Color tint)
        {
            int n = vh.currentVertCount;
            vh.AddVert(new Vector2(-radius.x, -radius.y), tint, new Vector2(0, 0));
            vh.AddVert(new Vector2(radius.x, -radius.y), tint, new Vector2(1, 0));
            vh.AddVert(new Vector2(radius.x, radius.y), tint, new Vector2(1, 1));
            vh.AddVert(new Vector2(-radius.x, radius.y), tint, new Vector2(0, 1));
            vh.AddTriangle(n, n + 1, n + 2);
            vh.AddTriangle(n, n + 2, n + 3);
        }

        // Tổng quan: Vẽ một nét sáng có mép mềm.
        // Luồng xử lý: Game chồng nhiều nét dọc từ a đến b, thay đổi độ rộng và độ mờ để tạo ánh sáng theo width và color.
        static void SoftLine(VertexHelper vh, Vector2 a, Vector2 b, float width, Color color)
        {
            var normal = new Vector2(-(b - a).y, (b - a).x).normalized;
            for (int i = 5; i >= 1; i--)
            {
                float w = width * i / 5;
                var c = color;
                c.a *= .09f + (6 - i) * .022f;
                Quad(vh, a - normal * w, b - normal * w, b + normal * w, a + normal * w, c);
            }
        }

        // Tổng quan: Vẽ một đốm sáng mềm.
        // Luồng xử lý: Game tạo nhiều lớp sáng quanh p, dùng radius để xác định kích thước và làm ánh sáng mờ về mép.
        static void Blob(VertexHelper vh, Vector2 p, Vector2 radius, Color tint)
        {
            const int segments = 24;
            for (int ring = 5; ring >= 1; ring--)
            {
                float size = ring / 5f;
                var center = tint;
                center.a *= .11f;
                var edge = center;
                edge.a = 0;
                for (int i = 0; i < segments; i++)
                {
                    float a = i * Mathf.PI * 2 / segments, b = (i + 1) * Mathf.PI * 2 / segments;
                    int n = vh.currentVertCount;
                    vh.AddVert(p, center, Vector2.zero);
                    vh.AddVert(p + new Vector2(Mathf.Cos(a) * radius.x, Mathf.Sin(a) * radius.y) * size, edge, Vector2.zero);
                    vh.AddVert(p + new Vector2(Mathf.Cos(b) * radius.x, Mathf.Sin(b) * radius.y) * size, edge, Vector2.zero);
                    vh.AddTriangle(n, n + 1, n + 2);
                }
            }
        }

        // Tổng quan: Vẽ ánh sáng cho giáp hoặc điểm đánh trúng.
        // Luồng xử lý: Game xóa hình cũ, rồi vẽ ánh sáng theo phần đang có: viền giáp hoặc ánh xanh nước tại điểm chạm. Cuối cùng game ghi số điểm đã dùng để vẽ.
        // Gọi Opacity, Scale, ContactScale trong MeleeImpactGraphic.cs.
        protected override void OnPopulateMesh(VertexHelper vh)
        {
            {
                vh.Clear();
                GlowVertexCount = 0;
                if (Guard)
                {
                    var points = new[]
                    {
                        new Vector2(0, 44),
                        new Vector2(28, 30),
                        new Vector2(22, -10),
                        new Vector2(0, -32),
                        new Vector2(-22, -10),
                        new Vector2(-28, 30)
                    };
                    float a = Mathf.Clamp01((.60f - GuardAge) / .18f);
                    for (int i = 0; i < points.Length; i++)
                        SoftLine(vh, points[i], points[(i + 1) % points.Length], 8, new Color(1, 1, 1, a * .6f));
                }

                if (Impact != null)
                {
                    float alpha = MeleeImpactGraphic.Opacity(Impact.Age), size = MeleeImpactGraphic.Scale(Impact.Age) * MeleeImpactGraphic.ContactScale(Impact, Unit);
                    SoftContact(vh, new Vector2(42, 9) * size, new Color(.05f, .72f, 1, alpha * .67f));
                    SoftContact(vh, new Vector2(30, 11) * size, new Color(.21f, .90f, 1, alpha * .55f));
                }

                GlowVertexCount = vh.currentVertCount;
            }
        }
    }
}
