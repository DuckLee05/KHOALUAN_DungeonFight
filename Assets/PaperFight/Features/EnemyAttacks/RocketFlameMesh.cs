// ============================================================================
// CHỨC NĂNG: VÙNG TẤN CÔNG VÀ ĐẠN CỦA QUÁI
// ============================================================================

using UnityEngine;
using UnityEngine.UI;

namespace PaperFight.Unity
{
    public static class RocketFlameMesh
    {
        // Tổng quan: Vẽ ngọn lửa kéo phía sau hiệu ứng lao hoặc đạn.
        // Luồng xử lý: Game xác định hướng và độ nhấp nhô theo phase, rồi chồng bốn lớp lửa từ màu tint đến lõi sáng, với kích thước và độ mờ được cung cấp.
        public static void Draw(VertexHelper vh, Vector2 nozzle, Vector2 aim, float length, float halfWidth, Color tint, float alpha, float phase)
        {
            var side = new Vector2(-aim.y, aim.x);
            float pulse = .94f + .06f * Mathf.Sin(phase * 51);
            // Tổng quan: Vẽ một lớp của ngọn lửa.
            // Luồng xử lý: Game điều chỉnh độ mờ của c theo alpha, tạo hình lửa từ nozzle theo hướng aim và kích thước scale, rồi thêm lớp đó vào hình đang vẽ.
            void Fan(float scale, Color c)
            {
                c.a *= alpha;
                int n = vh.currentVertCount;
                // Tổng quan: Tìm vị trí một điểm trên lớp lửa.
                // Luồng xử lý: Game lấy nozzle làm điểm bắt đầu, dịch theo aim và hướng bên cạnh dựa vào x, y, length, halfWidth và scale.
                Vector2 P(float x, float y) => nozzle + aim * (x * length * scale) + side * (y * halfWidth * scale);
                vh.AddVert(P(-.25f, 0), c, Vector2.zero);
                vh.AddVert(P(0, -1), c, Vector2.zero);
                vh.AddVert(P(-.32f, -.65f), c, Vector2.zero);
                vh.AddVert(P(-.68f, -.22f), c, Vector2.zero);
                vh.AddVert(P(-pulse, 0), c, Vector2.zero);
                vh.AddVert(P(-.68f, .22f), c, Vector2.zero);
                vh.AddVert(P(-.32f, .65f), c, Vector2.zero);
                vh.AddVert(P(0, 1), c, Vector2.zero);
                for (int i = 0; i < 6; i++)
                    vh.AddTriangle(n, n + 1 + i, n + 2 + i);
                vh.AddTriangle(n, n + 7, n + 1);
            }

            Fan(1.08f, new Color(tint.r, tint.g, tint.b, .20f));
            Fan(1, new Color(tint.r, tint.g, tint.b, .72f));
            var core = Color.Lerp(tint, Color.white, .74f);
            core.a = .87f;
            Fan(.68f, core);
            Fan(.42f, new Color(1, 1, .94f, .95f));
        }
    }
}
