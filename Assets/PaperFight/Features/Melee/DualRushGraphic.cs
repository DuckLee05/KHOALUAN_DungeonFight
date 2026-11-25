// ============================================================================
// CHỨC NĂNG: HIỆU ỨNG PHI SONG ĐAO
// ============================================================================
using PaperFight.Realtime;
using UnityEngine;
using UnityEngine.UI;

namespace PaperFight.Unity
{
    [RequireComponent(typeof(CanvasRenderer))]
    public sealed class DualRushGraphic : MaskableGraphic
    {
        public V2 Direction = new V2(1, 0);
        public float Unit = 96, Age, Duration = .2f;

        public override Texture mainTexture => BladeEnergyGraphic.RefinedTexture(SkillShape.Thrust) ?? base.mainTexture;

        // Tổng quan: Bật cách Unity dựng dải màu bằng lưới điểm.
        public DualRushGraphic() { useLegacyMeshGeneration = false; }

        // Tổng quan: Vẽ một đầu nhọn, lõi sáng và các dải xanh uốn về sau.
        // Luồng xử lý: Các dải dài ngắn khác nhau chuyển màu theo từng điểm,
        // nhấp nhô lệch nhịp và cùng thu về đầu đâm.
        protected override void OnPopulateMesh(VertexHelper mesh)
        {
            mesh.Clear();
            float alpha = Mathf.Clamp01((Duration + .09f - Age) / .09f) * Mathf.Clamp01(Age / .035f);
            if (alpha <= 0)
                return;
            var aim = new Vector2(Direction.X, -Direction.Y).normalized;
            var across = new Vector2(-aim.y, aim.x);
            if (BladeEnergyGraphic.RefinedTexture(SkillShape.Thrust))
            {
                PaintRushTrail(mesh, aim, across, alpha);
                return;
            }
            Ribbon(mesh, aim, across, 2.65f, .36f, 0, 0, alpha * .8f);
            Ribbon(mesh, aim, across, 1.85f, .19f, .31f, 1.3f, alpha * .83f);
            Ribbon(mesh, aim, across, 2.18f, .16f, -.31f, 2.9f, alpha * .8f);
            Ribbon(mesh, aim, across, 1.32f, .105f, -.50f, 4.9f, alpha * .54f);
            Ribbon(mesh, aim, across, 1.55f, .078f, .05f, .5f, alpha);
        }

        // Tổng quan: Đưa texture gió thu nhọn lên đường phi đang đi qua.
        // Luồng xử lý: Đầu nét hiện ngay lúc phi, đuôi dài ra sau theo tiến trình.
        void PaintRushTrail(VertexHelper mesh, Vector2 aim, Vector2 across, float alpha)
        {
            float travel = Mathf.Clamp01(Age / Mathf.Max(.01f, Duration));
            float back = Mathf.Lerp(.69f, 2.61f, Mathf.SmoothStep(0, 1, travel));
            const int segments = 18;
            int first = mesh.currentVertCount;
            var tint = new Color(1, 1, 1, alpha);
            for (int i = 0; i <= segments; i++)
            {
                float t = i / (float)segments;
                float x = Mathf.Lerp(-back, 1.39f, t);
                float taper = Mathf.Pow(Mathf.Max(0, Mathf.Sin(Mathf.PI * t)), .58f);
                float y = Mathf.Sin(t * 9f - Age * 15f) * .09f * (1 - t) * taper;
                var point = (aim * x + across * y) * Unit;
                var edge = across * (.04f + .62f * taper) * Unit;
                mesh.AddVert(point - edge, tint, new Vector2(t, 0));
                mesh.AddVert(point + edge, tint, new Vector2(t, 1));
                if (i == 0)
                    continue;
                int k = first + (i - 1) * 2;
                mesh.AddTriangle(k, k + 2, k + 3);
                mesh.AddTriangle(k, k + 3, k + 1);
            }
        }

        // Tổng quan: Tạo một dải từ đuôi mảnh đến mũi nhọn, phối đậm, xanh và trắng.
        void Ribbon(VertexHelper mesh, Vector2 aim, Vector2 across, float tail, float width,
            float curl, float phase, float alpha)
        {
            const int segments = 30;
            int first = mesh.currentVertCount;
            for (int i = 0; i <= segments; i++)
            {
                float t = i / (float)segments;
                float x = Mathf.Lerp(-tail, 1.34f, t);
                float taper = Mathf.Pow(Mathf.Max(0, Mathf.Sin(Mathf.PI * t)), .84f);
                float sway = Mathf.Sin(t * 8f - Age * 22f + phase) * (1 - t) * taper;
                float y = curl * taper + sway * (width * .46f + .055f);
                float w = width * taper * Mathf.Lerp(.42f, 1.55f, t);
                var dark = new Color(.03f, .28f, .49f, alpha * taper * .60f);
                var blue = new Color(.07f, .70f, .99f, alpha * taper * .95f);
                var pale = new Color(.74f, .98f, 1f, alpha * Mathf.SmoothStep(0, 1, t * 1.7f));
                var center = (aim * x + across * y) * Unit;
                mesh.AddVert(center - across * w * Unit, dark, Vector2.zero);
                mesh.AddVert(center - across * w * Unit * .35f, blue, Vector2.zero);
                mesh.AddVert(center + across * w * Unit * .41f, pale, Vector2.zero);
                mesh.AddVert(center + across * w * Unit, blue, Vector2.zero);
                if (i == 0)
                    continue;
                int row = first + (i - 1) * 4;
                for (int j = 0; j < 3; j++)
                {
                    int p = row + j;
                    mesh.AddTriangle(p, p + 4, p + 5);
                    mesh.AddTriangle(p, p + 5, p + 1);
                }
            }
        }
    }
}