// ============================================================================
// CHỨC NĂNG: PHÒNG, HÀNH LANG VÀ TẦNG
// ============================================================================

using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace PaperFight.Unity
{
    [RequireComponent(typeof(CanvasRenderer))]
    public sealed class FloorTileGraphic : MaskableGraphic
    {

        // ---------------- KHAI BÁO VÀ DỮ LIỆU CẦN DÙNG ----------------
        public readonly List<Vector2> Cells = new List<Vector2>();

        public Texture2D Texture;

        public float CellPixels;

        public int RenderedVertexCount { get; private set; }

        // Tổng quan: Chọn ảnh dùng để vẽ các ô sàn.
        // Luồng xử lý: Nếu Texture có ảnh, game dùng ảnh đó; nếu không, game dùng ảnh trắng.
        public override Texture mainTexture => Texture ? Texture : s_WhiteTexture;


        // ---------------- GIAO DIỆN, ÂM THANH VÀ HIỆU ỨNG ----------------
        // Tổng quan: Chuẩn bị phần hình các ô sàn.
        // Luồng xử lý: Khi tạo phần này, hàm không thực hiện thêm công việc nào.
        public FloorTileGraphic()
        {
        }

        // Tổng quan: Vẽ các ô sàn cùng loại.
        // Luồng xử lý: Game xóa hình cũ rồi đặt một ô hình vuông tại từng vị trí trong Cells với kích thước CellPixels. Sau đó game ghi số điểm đã dùng để vẽ.
        protected override void OnPopulateMesh(VertexHelper vh)
        {
            vh.Clear();
            foreach (var cell in Cells)
            {
                int start = vh.currentVertCount;
                float x = cell.x, y = -cell.y;
                vh.AddVert(new Vector3(x, y), color, new Vector2(0, 1));
                vh.AddVert(new Vector3(x + CellPixels, y), color, new Vector2(1, 1));
                vh.AddVert(new Vector3(x + CellPixels, y - CellPixels), color, new Vector2(1, 0));
                vh.AddVert(new Vector3(x, y - CellPixels), color, new Vector2(0, 0));
                vh.AddTriangle(start, start + 1, start + 2);
                vh.AddTriangle(start, start + 2, start + 3);
            }

            RenderedVertexCount = vh.currentVertCount;
        }
    }
}
