// ============================================================================
// CHỨC NĂNG: VÙNG TẤN CÔNG VÀ ĐẠN CỦA QUÁI
// ============================================================================

using PaperFight.Realtime;
using UnityEngine;
using UnityEngine.UI;

namespace PaperFight.Unity
{
    [RequireComponent(typeof(CanvasRenderer))]
    public sealed class GroundCastGraphic : MaskableGraphic
    {

        // ---------------- KHAI BÁO VÀ DỮ LIỆU CẦN DÙNG ----------------
        [System.NonSerialized]
        public ArenaBattle Battle;

        public V2 Origin;

        public float Unit = 96;

        public int VisibleCasts { get; private set; }

        public int VisibleLines { get; private set; }

        public int VisibleRegions { get; private set; }


        // ---------------- GIAO DIỆN, ÂM THANH VÀ HIỆU ỨNG ----------------
        // Tổng quan: Chuẩn bị phần hiển thị vùng báo đòn trên mặt đất.
        // Luồng xử lý: Khi tạo phần này, hàm không thực hiện thêm công việc nào.
        public GroundCastGraphic()
        {
        }

        // Tổng quan: Vẽ vùng cảnh báo đòn đánh xuống đất của quái.
        // Luồng xử lý: Game xóa hình và số lượng cũ, rồi xét quái còn sống đang chuẩn bị đòn xuống đất và không ở chiêu đặc biệt. Với mỗi vùng cảnh báo, game vẽ vùng đỏ theo hình đâm, quét hoặc tròn, tăng độ đậm theo tiến độ chuẩn bị và ghi nhận số vùng được vẽ.
        // Gọi WarningAreas trong ArenaBattle.BossAttacks.cs.
        // Gọi Quad, Line trong InkMesh.cs.
        protected override void OnPopulateMesh(VertexHelper vh)
        {
            {
                vh.Clear();
                VisibleCasts = VisibleLines = VisibleRegions = 0;
                if (Battle == null)
                    return;
                foreach (var foe in Battle.Foes)
                {
                    if (foe.Hp <= 0 || !foe.Winding || foe.Special != BossSpecial.None || !(foe.GroundCast))
                        continue;
                    VisibleCasts++;
                    var warnings = Battle.WarningAreas(foe);
                    foreach (var area in warnings)
                    {
                        var c = new Vector2((area.Origin.X + Origin.X) * Unit, -(area.Origin.Y + Origin.Y) * Unit);
                        float radius = area.Reach * Unit;
                        float span = area.Arc * Mathf.Deg2Rad;
                        float angle = area.Shape == SkillShape.Sweep ? Mathf.Atan2(area.Direction.Y, area.Direction.X) - span * .5f : 0;
                        var fill = new Color(1, .15f, .1f, .10f + .15f * foe.GroundProgress);
                        var edge = new Color(.95f, .1f, .08f, .95f);
                        VisibleRegions++;
                        if (area.Shape == SkillShape.Thrust && area.HalfWidth > 0)
                        {
                            var dir = new Vector2(area.Direction.X, -area.Direction.Y);
                            var side = new Vector2(-dir.y, dir.x) * area.HalfWidth * Unit;
                            var end = c + dir * radius;
                            InkMesh.Quad(vh, c - side, c + side, end + side, end - side, fill);
                            InkMesh.Line(vh, c - side, end - side, edge, 1.6f);
                            InkMesh.Line(vh, c + side, end + side, edge, 1.6f);
                            InkMesh.Line(vh, end - side, end + side, edge, 1.6f);
                            continue;
                        }

                        float inner = area.InnerRadius * Unit;
                        for (int i = 0; i < 48; i++)
                        {
                            float a = angle + i * span / 48, b = angle + (i + 1) * span / 48;
                            var da = new Vector2(Mathf.Cos(a), -Mathf.Sin(a));
                            var db = new Vector2(Mathf.Cos(b), -Mathf.Sin(b));
                            int start = vh.currentVertCount;
                            if (inner > 0)
                                InkMesh.Quad(vh, c + da * inner, c + da * radius, c + db * radius, c + db * inner, fill);
                            else
                            {
                                vh.AddVert(c, fill, Vector2.zero);
                                vh.AddVert(c + da * radius, fill, Vector2.zero);
                                vh.AddVert(c + db * radius, fill, Vector2.zero);
                                vh.AddTriangle(start, start + 1, start + 2);
                            }

                            if (inner > 0)
                                InkMesh.Line(vh, c + da * inner, c + db * inner, edge, 1.5f);
                            start = vh.currentVertCount;
                            vh.AddVert(c + da * Mathf.Max(0, radius - 2), edge, Vector2.zero);
                            vh.AddVert(c + da * (radius + 2), edge, Vector2.zero);
                            vh.AddVert(c + db * (radius + 2), edge, Vector2.zero);
                            vh.AddVert(c + db * Mathf.Max(0, radius - 2), edge, Vector2.zero);
                            vh.AddTriangle(start, start + 1, start + 2);
                            vh.AddTriangle(start, start + 2, start + 3);
                        }
                    }
                }
            }
        }
    }
}
