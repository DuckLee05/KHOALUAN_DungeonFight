// ============================================================================
// CHỨC NĂNG: PHẢN HỒI TRONG TRẬN
// ============================================================================

using UnityEngine;
using UnityEngine.UI;

namespace PaperFight.Unity
{
    [RequireComponent(typeof(CanvasRenderer))]
    public sealed class InkDeathBurstGraphic : MaskableGraphic
    {

        // ---------------- KHAI BÁO VÀ DỮ LIỆU CẦN DÙNG ----------------
        public const float Lifetime = .6f;

        public float Age, BodyRadius = 50;

        public int Seed;

        public bool AutoAdvance = true;

        public System.Action<InkDeathBurstGraphic> Finished;

        public int RenderedVertexCount { get; private set; }


        // ---------------- GIAO DIỆN, ÂM THANH VÀ HIỆU ỨNG ----------------
        // Tổng quan: Chuẩn bị hiệu ứng mực khi quái chết.
        // Luồng xử lý: Khi tạo phần này, hàm không thực hiện thêm công việc nào.
        public InkDeathBurstGraphic()
        {
        }

        // Tổng quan: Cập nhật thời gian của hiệu ứng mực.
        // Luồng xử lý: Nếu AutoAdvance không bật, game không tự cập nhật. Nếu bật, game tăng Age theo thời gian của trận; khi hết 0,6 giây, game trả hiệu ứng cho nơi quản lý nếu có, hoặc xóa nó. Khi chưa hết, game yêu cầu vẽ lại.
        void Update()
        {
            if (!AutoAdvance)
                return;
            Age += PresentationClock.WorldDelta;
            if (Age >= Lifetime)
            {
                if (Finished != null)
                    Finished(this);
                else
                    Destroy(gameObject);
            }
            else
                SetVerticesDirty();
        }

        // Tổng quan: Vẽ các cụm mực và nét văng khi quái chết.
        // Luồng xử lý: Game xóa hình cũ, tính độ mờ theo Age rồi tạo các cụm sáng tối và nét mực lan ra theo kích thước BodyRadius. Khi đã mờ hết, game không vẽ thêm.
        protected override void OnPopulateMesh(VertexHelper vh)
        {
            vh.Clear();
            RenderedVertexCount = 0;
            float t = Mathf.Clamp01(Age / Lifetime), fade = 1 - Mathf.SmoothStep(0, 1, Mathf.InverseLerp(.25f, 1, t));
            if (fade <= 0)
                return;
            for (int i = 0; i < 7; i++)
            {
                float a = (i * 2.39996f + Seed * .7f), distance = BodyRadius * (.12f + 1.3f * t);
                var center = new Vector2(Mathf.Cos(a), Mathf.Sin(a) * .7f) * distance;
                float radius = BodyRadius * (.30f + .18f * Mathf.Sin(i * 1.7f + 1)) * (.6f + Mathf.Sin(t * Mathf.PI) * .6f);
                Puff(vh, center, radius + 2.5f, new Color(.05f, .05f, .05f, fade), i);
                Puff(vh, center, radius, new Color(.97f, .97f, .94f, fade), i);
            }

            for (int i = 0; i < 12; i++)
            {
                float a = i * Mathf.PI * 2 / 12 + Seed * .37f;
                var d = new Vector2(Mathf.Cos(a), Mathf.Sin(a));
                var p = new Vector2(-d.y, d.x);
                var center = d * BodyRadius * (.45f + t * 1.9f);
                float length = BodyRadius * (.15f + (i % 3) * .045f) * (1 - t * .7f), width = 2.2f;
                int start = vh.currentVertCount;
                var ink = new Color(.06f, .06f, .06f, fade);
                vh.AddVert(center - d * length, ink, Vector2.zero);
                vh.AddVert(center + p * width, ink, Vector2.zero);
                vh.AddVert(center + d * length * .5f, ink, Vector2.zero);
                vh.AddVert(center - p * width, ink, Vector2.zero);
                vh.AddTriangle(start, start + 1, start + 2);
                vh.AddTriangle(start, start + 2, start + 3);
            }

            RenderedVertexCount = vh.currentVertCount;
        }

        // Tổng quan: Vẽ một cụm mực có viền không đều.
        // Luồng xử lý: Game tạo hình quanh center theo radius, tint và seed để các mép có độ lồi lõm khác nhau.
        static void Puff(VertexHelper vh, Vector2 center, float radius, Color tint, int seed)
        {
            for (int j = 0; j < 12; j++)
            {
                float a = j * Mathf.PI / 6, b = (j + 1) * Mathf.PI / 6;
                float ra = radius * (1 + .10f * Mathf.Sin(j * 2.1f + seed)), rb = radius * (1 + .10f * Mathf.Sin((j + 1) * 2.1f + seed));
                int start = vh.currentVertCount;
                vh.AddVert(center, tint, Vector2.zero);
                vh.AddVert(center + new Vector2(Mathf.Cos(a), Mathf.Sin(a)) * ra, tint, Vector2.zero);
                vh.AddVert(center + new Vector2(Mathf.Cos(b), Mathf.Sin(b)) * rb, tint, Vector2.zero);
                vh.AddTriangle(start, start + 1, start + 2);
            }
        }
    }
}
