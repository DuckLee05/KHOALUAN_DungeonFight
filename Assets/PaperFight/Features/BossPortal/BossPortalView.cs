// ============================================================================
// CHỨC NĂNG: CỔNG BOSS VÀ QUA TẦNG
// ============================================================================

using UnityEngine;
using UnityEngine.UI;

namespace PaperFight.Unity
{
    public sealed class BossPortalView : MonoBehaviour
    {

        // ---------------- KHAI BÁO VÀ DỮ LIỆU CẦN DÙNG ----------------
        public float Age { get; private set; }

        public float PreviewAge = -1;

        // Tổng quan: Cho biết cổng boss đã mở xong chưa.
        // Luồng xử lý: Game báo cổng mở khi Age đạt ít nhất 1,65 giây.
        public bool Open => Age >= 1.65f;

        public bool Warming { get; private set; }

        Image floor;

        WhitePortalGraphic surface, floorGlow;

        RectTransform left, right;

        CanvasGroup reveal;

        float height;

        static Sprite doorSprite;

        RewardArrivalGraphic arrival;


        // ---------------- ĐIỀU KIỆN VÀ XỬ LÝ CHÍNH ----------------
        // Tổng quan: Cập nhật chuyển động cổng boss theo thời gian.
        // Luồng xử lý: Nếu không đang chuẩn bị trước, game dùng PreviewAge khi được đặt hoặc tăng Age theo thời gian của trận, rồi cập nhật hình cổng.
        void Update()
        {
            if (!Warming)
                RenderAt(PreviewAge >= 0 ? PreviewAge : Age + PresentationClock.WorldDelta);
        }

        // Tổng quan: Dọn ánh sáng trên sàn khi hình cổng bị xóa.
        // Luồng xử lý: Nếu floor còn tồn tại, game xóa phần ánh sáng đó.
        void OnDestroy()
        {
            if (floor)
                Destroy(floor.gameObject);
        }


        // ---------------- GIAO DIỆN, ÂM THANH VÀ HIỆU ỨNG ----------------
        // Tổng quan: Tải trước hình khung và cánh cổng boss.
        // Luồng xử lý: Game lấy ảnh khung cổng và chuẩn bị ảnh cánh cửa để dùng sau.
        // Gọi Sprite trong RealtimeAssets.cs.
        public static void WarmAssets()
        {
            _ = RealtimeAssets.Sprite("Realtime/World/boss-portal-frame");
            _ = DoorSprite();
        }

        // Tổng quan: Ẩn cổng boss và ánh sáng trên sàn sau khi chuẩn bị.
        // Luồng xử lý: Game kết thúc trạng thái chuẩn bị trước rồi ẩn cổng cùng phần sàn.
        public void PrepareHidden()
        {
            Warming = false;
            gameObject.SetActive(false);
            floor.gameObject.SetActive(false);
        }

        // Tổng quan: Tạm bật cổng boss để chuẩn bị hình trước.
        // Luồng xử lý: Game đánh dấu đang chuẩn bị, bật cổng cùng sàn, đặt cảnh về thời điểm đầu và cho phép các hình trong cổng được chuẩn bị cả khi trong suốt.
        public void EnableForWarmup()
        {
            Warming = true;
            floor.gameObject.SetActive(true);
            gameObject.SetActive(true);
            RenderAt(0);
            foreach (var graphic in GetComponentsInChildren<Graphic>())
                graphic.canvasRenderer.cullTransparentMesh = false;
            floor.canvasRenderer.cullTransparentMesh = false;
        }

        // Tổng quan: Cho cổng boss bắt đầu xuất hiện.
        // Luồng xử lý: Game kết thúc trạng thái chuẩn bị, bật cổng cùng sàn và bắt đầu cảnh từ thời điểm 0.
        public void Appear()
        {
            Warming = false;
            floor.gameObject.SetActive(true);
            gameObject.SetActive(true);
            RenderAt(0);
        }

        // Tổng quan: Dựng hình cổng boss và các phần ánh sáng.
        // Luồng xử lý: Game xác định kích thước theo width và ảnh khung, chuẩn bị ánh sáng sàn, mặt cổng, hai cánh cửa, khung đá và hiệu ứng xuất hiện. Sau đó game đặt cảnh về thời điểm đầu.
        // Gọi Sprite trong RealtimeAssets.cs.
        // Gọi Rect, Panel trong UiFactory.cs.
        public void Initialize(float width, Image floorLight)
        {
            floor = floorLight;
            var root = (RectTransform)transform;
            var frame = RealtimeAssets.Sprite("Realtime/World/boss-portal-frame");
            height = width * (frame ? frame.rect.height / frame.rect.width : 1.2f);
            root.sizeDelta = new Vector2(width, height);
            reveal = gameObject.AddComponent<CanvasGroup>();
            reveal.blocksRaycasts = false;
            floor.enabled = false;
            var glow = UiFactory.Rect("White glow on floor", floor.transform, 0, 0, floor.rectTransform.rect.width, floor.rectTransform.rect.height);
            floorGlow = glow.gameObject.AddComponent<WhitePortalGraphic>();
            floorGlow.Ground = true;
            floorGlow.raycastTarget = false;
            float x = width * .255f, y = height * .177f, w = width * .49f, h = height * .715f;
            var light = UiFactory.Rect("Swirling brilliant white light", transform, x, y, w, h);
            surface = light.gameObject.AddComponent<WhitePortalGraphic>();
            surface.raycastTarget = false;
            var door = DoorSprite();
            left = Leaf("Left opening door", door, x, y, w * .5f, h, false);
            right = Leaf("Right opening door", door, x + w, y, w * .5f, h, true);
            var stone = UiFactory.Panel("Monumental ink portal frame", transform, 0, 0, width, height, Color.white);
            stone.sprite = frame;
            stone.raycastTarget = false;
            var dust = UiFactory.Rect("Portal stone arrival pulse", transform, width * .5f, height, width * 2, width);
            dust.pivot = new Vector2(.5f, .5f);
            dust.anchoredPosition = new Vector2(width * .5f, -height);
            dust.SetAsFirstSibling();
            arrival = dust.gameObject.AddComponent<RewardArrivalGraphic>();
            arrival.raycastTarget = false;
            arrival.Radius = width * .75f;
            RenderAt(0);
        }

        // Tổng quan: Tạo một cánh cửa của cổng boss.
        // Luồng xử lý: Game đặt hình art theo vị trí và kích thước đã cho; nếu mirror được chọn, game lật cánh cửa.
        // Gọi Panel trong UiFactory.cs.
        RectTransform Leaf(string name, Sprite art, float x, float y, float w, float h, bool mirror)
        {
            var leaf = UiFactory.Panel(name, transform, x, y, w, h, Color.white);
            leaf.sprite = art;
            leaf.raycastTarget = false;
            leaf.rectTransform.pivot = new Vector2(0, 1);
            leaf.rectTransform.anchoredPosition = new Vector2(x, -y);
            if (mirror)
                leaf.rectTransform.localScale = new Vector3(-1, 1, 1);
            return leaf.rectTransform;
        }

        // Tổng quan: Lấy hình cánh cửa boss đã cắt phần trong suốt.
        // Luồng xử lý: Nếu hình đã có, game dùng lại. Nếu chưa, game tải ảnh, tìm vùng có phần rõ rồi cắt thành hình cánh cửa và giữ lại; nếu không có ảnh thì trả trống.
        static Sprite DoorSprite()
        {
            if (doorSprite)
                return doorSprite;
            var texture = Resources.Load<Texture2D>("Realtime/World/boss-portal-door");
            if (!texture)
                return null;
            var data = texture.GetPixels32();
            int x0 = texture.width, y0 = texture.height, x1 = 0, y1 = 0;
            for (int y = 0; y < texture.height; y++)
                for (int x = 0; x < texture.width; x++)
                    if (data[y * texture.width + x].a > 220)
                    {
                        x0 = Mathf.Min(x0, x);
                        x1 = Mathf.Max(x1, x);
                        y0 = Mathf.Min(y0, y);
                        y1 = Mathf.Max(y1, y);
                    }

            doorSprite = Sprite.Create(texture, new Rect(x0, y0, x1 - x0 + 1, y1 - y0 + 1), new Vector2(.5f, .5f), 100);
            return doorSprite;
        }

        // Tổng quan: Cập nhật cảnh cổng boss xuất hiện và mở cửa.
        // Luồng xử lý: Game ghi seconds vào Age, cho khung cổng hiện dần, bật hiệu ứng xuất hiện trong thời gian đầu và mở hai cánh. Ánh sáng trong cổng cùng trên sàn thay đổi theo tiến độ xuất hiện và mở cửa.
        // Gọi RenderAt trong WhitePortalGraphic.cs.
        public void RenderAt(float seconds)
        {
            Age = seconds;
            if (!reveal)
                return;
            float emerge = Mathf.SmoothStep(0, 1, Mathf.Clamp01(Age / .55f));
            float opening = Mathf.SmoothStep(0, 1, Mathf.Clamp01((Age - .55f) / 1.10f));
            reveal.alpha = emerge;
            transform.localScale = Vector3.one * Mathf.Lerp(.86f, 1, emerge);
            if (arrival)
            {
                arrival.Age = Age;
                arrival.enabled = Age < .95f;
                if (arrival.enabled)
                    arrival.SetVerticesDirty();
            }

            left.localScale = new Vector3(1 - opening * .985f, 1, 1);
            right.localScale = new Vector3(-1 + opening * .985f, 1, 1);
            surface.RenderAt(Age, emerge * (.25f + opening * .75f));
            floorGlow.RenderAt(Age, emerge * opening);
        }
    }
}
