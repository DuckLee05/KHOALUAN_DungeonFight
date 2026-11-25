// ============================================================================
// CHỨC NĂNG: CỔNG BOSS VÀ QUA TẦNG
// ============================================================================

using UnityEngine;
using UnityEngine.UI;

namespace PaperFight.Unity
{
    [RequireComponent(typeof(CanvasRenderer))]
    public sealed class WhitePortalGraphic : MaskableGraphic
    {

        // ---------------- KHAI BÁO VÀ DỮ LIỆU CẦN DÙNG ----------------
        public float Age, Opacity;

        public bool Ground;


        // ---------------- GIAO DIỆN, ÂM THANH VÀ HIỆU ỨNG ----------------
        // Tổng quan: Vẽ ánh sáng trắng trong cổng hoặc trên sàn.
        // Luồng xử lý: Game xóa hình cũ rồi tính màu và độ mờ cho các phần của hình. Nếu Ground được chọn, game tạo ánh sáng mờ dần về mép; nếu không, game tạo ánh sáng xoáy thay đổi theo Age và giới hạn trong dáng cổng.
        protected override void OnPopulateMesh(VertexHelper mesh)
        {
            mesh.Clear();
            var rect = GetPixelAdjustedRect();
            const int columns = 40, rows = 56;
            for (int y = 0; y <= rows; y++)
                for (int x = 0; x <= columns; x++)
                {
                    float u = (float)x / columns, v = (float)y / rows, alpha, brightness;
                    if (Ground)
                    {
                        float dx = (u - .5f) * 2, dy = (v - .5f) * 2;
                        alpha = Mathf.Pow(Mathf.Clamp01(1 - dx * dx - dy * dy), 2) * .65f;
                        brightness = 1;
                    }
                    else
                    {
                        float dx = u - .5f, dy = (v - .5f) * .88f;
                        float radius = Mathf.Sqrt(dx * dx + dy * dy), angle = Mathf.Atan2(dy, dx), t = Age * .38f;
                        float spiral = angle + radius * 9 + t * 2.4f + .20f * Mathf.Sin(angle * 3 + radius * 13 + t * 1.7f);
                        float ribbon = Mathf.Pow((Mathf.Sin(spiral * 3) + 1) * .5f, 3);
                        brightness = Mathf.Lerp(.91f, 1, ribbon);
                        brightness = Mathf.Lerp(1, brightness, Mathf.SmoothStep(0, 1, radius / .16f));
                        float crown = v > .68f ? Mathf.Sqrt(Mathf.Pow((u - .5f) * 2, 2) + Mathf.Pow((v - .68f) / .32f, 2)) : Mathf.Abs((u - .5f) * 2);
                        alpha = (1 - Mathf.SmoothStep(0, 1, Mathf.InverseLerp(.94f, 1, crown))) * Mathf.Clamp01(v / .025f);
                    }

                    var tint = new Color(brightness, brightness, brightness, alpha * Opacity) * color;
                    mesh.AddVert(new Vector3(rect.x + u * rect.width, rect.y + v * rect.height), tint, new Vector2(u, v));
                }

            for (int y = 0; y < rows; y++)
                for (int x = 0; x < columns; x++)
                {
                    int a = y * (columns + 1) + x, b = a + columns + 1;
                    mesh.AddTriangle(a, b, b + 1);
                    mesh.AddTriangle(a, b + 1, a + 1);
                }
        }

        // Tổng quan: Cập nhật thời gian và độ rõ của ánh sáng cổng.
        // Luồng xử lý: Game lưu age và opacity rồi yêu cầu vẽ lại hình.
        public void RenderAt(float age, float opacity)
        {
            Age = age;
            Opacity = opacity;
            SetVerticesDirty();
        }
    }
}
