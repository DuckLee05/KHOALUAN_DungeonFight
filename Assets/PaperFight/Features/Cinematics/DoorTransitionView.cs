// ============================================================================
// CHỨC NĂNG: CHUYỂN CẢNH
// ============================================================================

using UnityEngine;
using UnityEngine.UI;

namespace PaperFight.Unity
{

    // === DoorTransitionView ===
    public sealed class DoorTransitionView : MonoBehaviour
    {

        // ---------------- KHAI BÁO VÀ DỮ LIỆU CẦN DÙNG ----------------
        public const float ClosingSeconds = .55f, ImpactSeconds = .32f, SettledAge = ClosingSeconds + ImpactSeconds + .08f, OpeningSeconds = .70f;

        static Sprite leftArt, rightArt;

        Image left, right;

        DoorImpactGraphic impact;

        float renderedAge;

        public float Progress { get; private set; }

        public bool Revealing { get; private set; }

        // Tổng quan: Cho biết thời gian cảnh cửa đã được vẽ đến.
        // Luồng xử lý: Game dùng giá trị renderedAge hiện tại.
        public float Age => renderedAge;

        // Tổng quan: Cho biết cửa đã đóng và qua thời gian chờ ổn định chưa.
        // Luồng xử lý: Game chỉ báo đã ổn định khi không ở chiều mở, cửa đã đóng hết và renderedAge đã đến SettledAge.
        public bool Settled => !Revealing && Progress >= 1 && renderedAge >= SettledAge;

        // Tổng quan: Cho biết số điểm tạo hình của hiệu ứng va chạm cửa đang được vẽ.
        // Luồng xử lý: Nếu có hiệu ứng impact, game lấy số điểm của hình đó; nếu chưa có thì dùng 0.
        public int ImpactVertices => impact ? impact.RenderedVertexCount : 0;


        // ---------------- GIAO DIỆN, ÂM THANH VÀ HIỆU ỨNG ----------------
        // Tổng quan: Cập nhật lại hình cửa khi kích thước vùng hiển thị thay đổi.
        // Luồng xử lý: Nếu hai cánh cửa và hiệu ứng đã được chuẩn bị, game vẽ lại theo tiến độ, chiều mở và thời gian hiện tại.
        void OnRectTransformDimensionsChange()
        {
            if (left && right && impact)
                RenderAt(Progress, Revealing, renderedAge);
        }

        // Tổng quan: Chuẩn bị hai cánh cửa và hiệu ứng khi cửa chạm nhau.
        // Luồng xử lý: Nếu chưa có hình cửa, game tải ảnh và chia thành hai nửa. Sau đó game tạo hai cánh cùng lớp tia sáng, rồi đặt cảnh về trạng thái bắt đầu; ignored hiện không ảnh hưởng đến việc này.
        // Gọi Panel, Rect, Fill trong UiFactory.cs.
        public void Initialize(Vector2 ignored)
        {
            if (!leftArt)
            {
                var texture = Resources.Load<Texture2D>("Realtime/World/transition-doors");
                leftArt = Sprite.Create(texture, new Rect(0, 0, texture.width / 2f, texture.height), new Vector2(.5f, .5f), 100);
                rightArt = Sprite.Create(texture, new Rect(texture.width / 2f, 0, texture.width / 2f, texture.height), new Vector2(.5f, .5f), 100);
            }

            left = UiFactory.Panel("Left dungeon door", transform, 0, 0, 960, 1080, Color.white);
            left.sprite = leftArt;
            right = UiFactory.Panel("Right dungeon door", transform, 960, 0, 960, 1080, Color.white);
            right.sprite = rightArt;
            var r = UiFactory.Rect("Door seam sparks", transform, 0, 0, 1920, 1080);
            UiFactory.Fill(r);
            impact = r.gameObject.AddComponent<DoorImpactGraphic>();
            impact.raycastTarget = false;
            RenderAt(0, false, 0);
        }

        // Tổng quan: Cập nhật vị trí hai cánh cửa và hiệu ứng theo tiến độ chuyển cảnh.
        // Luồng xử lý: Game giữ progress trong khoảng từ 0 đến 1, xác định cửa đang mở hay đóng theo reveal, rồi chỉnh kích thước và vị trí hai cánh để phủ vùng hiển thị. Sau đó game cập nhật thời điểm hiệu ứng va chạm theo age.
        public void RenderAt(float progress, bool reveal, float age)
        {
            Progress = Mathf.Clamp01(progress);
            Revealing = reveal;
            renderedAge = age;
            float opening = reveal ? Progress * Progress * Progress : 1 - Progress * Progress * Progress;
            var rect = ((RectTransform)transform).rect;
            float w = rect.width > 1 ? rect.width : 1920, h = rect.height > 1 ? rect.height : 1080;
            float aspect = leftArt.rect.width / leftArt.rect.height, leafWidth = Mathf.Max(w * .5f, h * aspect), leafHeight = leafWidth / aspect;
            left.rectTransform.sizeDelta = right.rectTransform.sizeDelta = new Vector2(leafWidth + .5f, leafHeight);
            left.rectTransform.anchoredPosition = new Vector2(w * .5f - leafWidth - leafWidth * opening, (leafHeight - h) * .5f);
            right.rectTransform.anchoredPosition = new Vector2(w * .5f + leafWidth * opening, (leafHeight - h) * .5f);
            impact.Age = age - ClosingSeconds;
            impact.SetVerticesDirty();
        }
    }


    // === DoorImpactGraphic ===
    [RequireComponent(typeof(CanvasRenderer))]
    public sealed class DoorImpactGraphic : MaskableGraphic
    {

        // ---------------- KHAI BÁO VÀ DỮ LIỆU CẦN DÙNG ----------------
        public float Age;

        public int RenderedVertexCount { get; private set; }


        // ---------------- GIAO DIỆN, ÂM THANH VÀ HIỆU ỨNG ----------------
        // Tổng quan: Chuẩn bị phần hiệu ứng va chạm của cửa.
        // Luồng xử lý: Khi tạo phần này, hàm không thực hiện thêm công việc nào.
        public DoorImpactGraphic()
        {
        }

        // Tổng quan: Vẽ tia sáng khi hai cánh cửa chạm nhau.
        // Luồng xử lý: Game xóa hình cũ; nếu Age chưa đến hoặc đã hết thời gian va chạm thì không vẽ. Trong khoảng đó, game tạo các tia và đường sáng ở giữa cửa, cho chúng lan ra và mờ dần, rồi ghi lại số điểm của hình.
        // Gọi Line trong InkMesh.cs.
        protected override void OnPopulateMesh(VertexHelper vh)
        {
            vh.Clear();
            RenderedVertexCount = 0;
            if (Age < 0 || Age > DoorTransitionView.ImpactSeconds)
                return;
            float t = Age / DoorTransitionView.ImpactSeconds, fade = 1 - t;
            var tint = new Color(1, .78f, .32f, fade);
            for (int i = 0; i < 38; i++)
            {
                var c = new Vector2(rectTransform.rect.width * .5f, -rectTransform.rect.height * (.06f + i % 9 * .109f));
                float angle = i * 2.399f;
                var direction = new Vector2(Mathf.Cos(angle), Mathf.Sin(angle));
                var p = c + direction * (20 + 190 * t);
                InkMesh.Line(vh, p - direction * (28 * (1 - t) + 5), p, tint, 2.7f * fade);
                InkMesh.Line(vh, p - direction * 9, p, new Color(1, 1, 1, fade), 1.2f);
            }

            float centre = rectTransform.rect.width * .5f;
            InkMesh.Line(vh, new Vector2(centre, -rectTransform.rect.height), new Vector2(centre, 0), new Color(1, 1, .9f, fade * .65f), 8 * fade);
            RenderedVertexCount = vh.currentVertCount;
        }
    }
}
