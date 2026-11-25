// ============================================================================
// CHỨC NĂNG: DẤU HƯỚNG DƯỚI CHÂN NGƯỜI CHƠI
// ============================================================================
using PaperFight.Realtime;
using UnityEngine;
using UnityEngine.UI;

namespace PaperFight.Unity
{
    public sealed partial class ActionGame
    {
        PlayerDirectionGraphic playerDirectionGraphic;

        // Tổng quan: Đặt vòng ở bóng chân và đưa mũi tên về hướng đang hiển thị của player.
        // Gọi PlayerDisplayFacing trong ActionGame.WeaponAnimation.cs để dùng cùng hướng với thân.
        // Gọi ScreenPoint và Place trong ActionGame.WorldViewTools.cs.
        void RenderPlayerDirection(V2 facing)
        {
            if (!playerDirectionGraphic)
            {
                var marker = UiFactory.Rect("Player ground direction", board, 0, 0, 164, 132);
                marker.pivot = new Vector2(.5f, .5f);
                marker.SetSiblingIndex(roomLayer.GetSiblingIndex() + 1);
                marker.gameObject.AddComponent<Canvas>();
                playerDirectionGraphic = marker.gameObject.AddComponent<PlayerDirectionGraphic>();
                playerDirectionGraphic.raycastTarget = false;
            }
            playerDirectionGraphic.gameObject.SetActive(!battle.Lost);
            Place(playerDirectionGraphic.rectTransform, ScreenPoint(battle.PlayerFootprint.Center));
            playerDirectionGraphic.SetDirection(new Vector2(facing.X, -facing.Y));
        }
    }

    [RequireComponent(typeof(CanvasRenderer))]
    public sealed class PlayerDirectionGraphic : MaskableGraphic
    {
        Vector2 direction = Vector2.right;

        // Tổng quan: Đổi hướng mũi tên trên mặt sàn.
        public void SetDirection(Vector2 heading)
        {
            if (heading.sqrMagnitude < .001f || (direction - heading).sqrMagnitude < .00001f)
                return;
            direction = heading.normalized;
            SetVerticesDirty();
        }

        // Tổng quan: Vẽ cung phía trước dài hơn một phần tư vòng, với mũi tên sáng ở giữa và hai đầu mờ dần.
        protected override void OnPopulateMesh(VertexHelper vh)
        {
            vh.Clear();
            const int segments = 24;
            float middle = Mathf.Atan2(direction.y / 39, direction.x / 50);
            for (int i = 0; i <= segments; i++)
            {
                float offset = Mathf.Lerp(-1, 1, i / (float)segments);
                float angle = middle + offset * Mathf.PI * .30f;
                var radial = new Vector2(Mathf.Cos(angle), Mathf.Sin(angle));
                var center = new Vector2(radial.x * 50, radial.y * 39);
                float strength = Mathf.SmoothStep(0, 1, 1 - Mathf.Abs(offset));
                var thickness = radial * (1.3f + 1.2f * strength);
                vh.AddVert(center - thickness, new Color(.18f, .45f, .52f, .30f * strength), Vector2.zero);
                vh.AddVert(center + thickness, new Color(.57f, .92f, .97f, .8f * strength), Vector2.zero);
                if (i == 0)
                    continue;
                int n = (i - 1) * 2;
                vh.AddTriangle(n, n + 2, n + 3);
                vh.AddTriangle(n, n + 3, n + 1);
            }

            DrawArrowhead(vh, new Vector2(Mathf.Cos(middle) * 50, Mathf.Sin(middle) * 39));
        }

        // Tổng quan: Mũi tên ở chính giữa cung, hướng ra ngoài theo hướng nhìn của player.
        void DrawArrowhead(VertexHelper vh, Vector2 center)
        {
            var across = new Vector2(-direction.y, direction.x);
            int n = vh.currentVertCount;
            vh.AddVert(center + direction * 12, new Color(.72f, .98f, 1, .95f), Vector2.zero);
            vh.AddVert(center - direction * 4 + across * 6, new Color(.52f, .88f, .96f, .7f), Vector2.zero);
            vh.AddVert(center - direction * 2, new Color(.56f, .94f, 1, .87f), Vector2.zero);
            vh.AddVert(center - direction * 4 - across * 6, new Color(.52f, .88f, .96f, .7f), Vector2.zero);
            vh.AddTriangle(n, n + 1, n + 2);
            vh.AddTriangle(n, n + 2, n + 3);
        }
    }
}
