// ============================================================================
// CHỨC NĂNG: CỔNG BOSS VÀ QUA TẦNG
// ============================================================================

using UnityEngine;
using UnityEngine.UI;

namespace PaperFight.Unity
{

    // === RewardArrivalView ===
    public sealed class RewardArrivalView : MonoBehaviour
    {

        // ---------------- KHAI BÁO VÀ DỮ LIỆU CẦN DÙNG ----------------
        Image art;

        CanvasGroup opacity;

        RewardArrivalGraphic pulse;

        Vector2 resting;

        float age;


        // ---------------- ĐIỀU KIỆN VÀ XỬ LÝ CHÍNH ----------------
        // Tổng quan: Tiếp tục cảnh phần thưởng xuất hiện theo thời gian trận.
        // Luồng xử lý: Game cộng thời gian vừa qua vào age rồi cập nhật hình.
        void Update() => RenderAt(age + PresentationClock.WorldDelta);


        // ---------------- GIAO DIỆN, ÂM THANH VÀ HIỆU ỨNG ----------------
        // Tổng quan: Chuẩn bị cảnh phần thưởng xuất hiện.
        // Luồng xử lý: Game ghi vị trí ban đầu của image, chuẩn bị điều chỉnh độ rõ và tạo hiệu ứng bụi cùng vòng sáng dưới đất theo width, rồi đặt cảnh về lúc bắt đầu.
        // Gọi Rect trong UiFactory.cs.
        public void Initialize(Image image, float width)
        {
            art = image;
            resting = image.rectTransform.anchoredPosition;
            opacity = image.GetComponent<CanvasGroup>();
            if (!opacity)
                opacity = image.gameObject.AddComponent<CanvasGroup>();
            opacity.blocksRaycasts = false;
            var host = UiFactory.Rect("Reward dust and ground pulse", transform, 0, 0, width * 1.8f, width * .9f);
            host.pivot = new Vector2(.5f, .5f);
            host.anchoredPosition = Vector2.zero;
            host.SetAsFirstSibling();
            pulse = host.gameObject.AddComponent<RewardArrivalGraphic>();
            pulse.raycastTarget = false;
            pulse.Radius = width * .52f;
            RenderAt(0);
        }

        // Tổng quan: Cập nhật hình phần thưởng và hiệu ứng xuất hiện.
        // Luồng xử lý: Game cho hình hiện rõ, dịch về vị trí cũ và lớn dần đến kích thước bình thường trong 0,65 giây. Hiệu ứng dưới đất chạy đến 0,95 giây rồi tắt phần cập nhật này.
        public void RenderAt(float seconds)
        {
            age = seconds;
            float t = Mathf.SmoothStep(0, 1, Mathf.Clamp01(age / .65f));
            opacity.alpha = t;
            art.rectTransform.anchoredPosition = resting + Vector2.down * (1 - t) * 32;
            art.rectTransform.localScale = Vector3.one * Mathf.Lerp(.86f, 1, t);
            pulse.Age = age;
            pulse.enabled = age < .95f;
            if (pulse.enabled)
                pulse.SetVerticesDirty();
            if (age >= .95f)
                enabled = false;
        }
    }


    // === RewardArrivalGraphic ===
    [RequireComponent(typeof(CanvasRenderer))]
    public sealed class RewardArrivalGraphic : MaskableGraphic
    {

        // ---------------- KHAI BÁO VÀ DỮ LIỆU CẦN DÙNG ----------------
        public float Age, Radius;


        // ---------------- GIAO DIỆN, ÂM THANH VÀ HIỆU ỨNG ----------------
        // Tổng quan: Chuẩn bị phần hình bụi và vòng sáng khi phần thưởng xuất hiện.
        // Luồng xử lý: Khi tạo phần này, hàm không thực hiện thêm công việc nào.
        public RewardArrivalGraphic()
        {
        }

        // Tổng quan: Vẽ một nét của hiệu ứng phần thưởng xuất hiện.
        // Luồng xử lý: Game tạo nét từ a đến b với độ rộng width và màu tint.
        static void Line(VertexHelper vh, Vector2 a, Vector2 b, float width, Color tint)
        {
            var n = new Vector2(-(b - a).y, (b - a).x).normalized * width * .5f;
            int k = vh.currentVertCount;
            vh.AddVert(a - n, tint, Vector2.zero);
            vh.AddVert(b - n, tint, Vector2.zero);
            vh.AddVert(b + n, tint, Vector2.zero);
            vh.AddVert(a + n, tint, Vector2.zero);
            vh.AddTriangle(k, k + 1, k + 2);
            vh.AddTriangle(k, k + 2, k + 3);
        }

        // Tổng quan: Vẽ vòng sáng và các hạt bay khi phần thưởng xuất hiện.
        // Luồng xử lý: Game xóa hình cũ, tính tiến độ theo Age rồi vẽ vòng vàng lan ra và các nét sáng bay lên; độ rõ thay đổi theo tiến độ.
        protected override void OnPopulateMesh(VertexHelper vh)
        {
            vh.Clear();
            float t = Mathf.Clamp01(Age / .95f), fade = Mathf.Sin(t * Mathf.PI);
            var gold = new Color(1, .71f, .24f, fade * .8f);
            float radius = Radius * (.35f + .65f * t);
            for (int i = 0; i < 40; i++)
            {
                float a = i * Mathf.PI / 20, b = (i + 1) * Mathf.PI / 20;
                Line(vh, new Vector2(Mathf.Cos(a), Mathf.Sin(a) * .28f) * radius, new Vector2(Mathf.Cos(b), Mathf.Sin(b) * .28f) * radius, 2, gold);
            }

            for (int i = 0; i < 14; i++)
            {
                float a = i * 2.399963f;
                var start = new Vector2(Mathf.Cos(a) * Radius * .68f, Mathf.Sin(a) * Radius * .17f);
                var p = start + new Vector2(Mathf.Cos(a) * 28, 20 + (i % 4) * 8) * t;
                var white = new Color(1, .96f, .8f, fade);
                Line(vh, p, p + new Vector2((i % 3 - 1) * 3, 5), 2, white);
            }
        }
    }
}
