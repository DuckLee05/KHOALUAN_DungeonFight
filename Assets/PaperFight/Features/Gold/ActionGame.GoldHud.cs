// ============================================================================
// CHỨC NĂNG: VÀNG VÀ NHẶT ĐỒ
// ============================================================================

using System.Linq;
using System.Globalization;
using PaperFight.Realtime;
using UnityEngine;
using UnityEngine.UI;

namespace PaperFight.Unity
{
    public sealed partial class ActionGame
    {

        // ---------------- KHAI BÁO VÀ DỮ LIỆU CẦN DÙNG ----------------
        Text moneyValue;

        Sprite roundedPrice;

        Image moneyIcon;

        Vector2 moneyIconRest;

        int moneyShown;

        float moneyTick, moneyBounce;


        // ---------------- GIAO DIỆN, ÂM THANH VÀ HIỆU ỨNG ----------------
        // Tổng quan: Định dạng số vàng để hiển thị.
        // Luồng xử lý: Game giữ value trong khoảng từ 0 đến 99.999 rồi thêm dấu phân cách hàng nghìn.
        static string GoldText(int value) => Mathf.Clamp(value, 0, 99999).ToString("N0", CultureInfo.InvariantCulture);

        // Tổng quan: Cho số vàng hiển thị tăng hoặc giảm dần đến số hiện có.
        // Luồng xử lý: Nếu có số và hình đồng xu, game điều chỉnh số đang hiện từng đơn vị mỗi 0,02 giây về gold trong giới hạn hiển thị, đồng thời cho đồng xu nảy. Khi đã khớp, game dừng đếm và đưa đồng xu về chỗ cũ.
        void AnimateMoney(float dt)
        {
            if (!moneyValue || !moneyIcon)
                return;
            if (testingUnlimitedGold)
            {
                moneyValue.text = "∞";
                return;
            }
            int target = Mathf.Clamp(gold, 0, 99999);
            if (moneyShown != target)
            {
                moneyTick += dt;
                moneyBounce += dt;
                while (moneyTick >= .02f && moneyShown != target)
                {
                    moneyTick -= .02f;
                    moneyShown += moneyShown < target ? 1 : -1;
                }

                moneyValue.text = GoldText(moneyShown);
                moneyIcon.rectTransform.anchoredPosition = moneyIconRest + Vector2.up * (Mathf.Abs(Mathf.Sin(moneyBounce * 18)) * 7);
            }
            else
            {
                moneyTick = 0;
                moneyBounce = 0;
                moneyIcon.rectTransform.anchoredPosition = moneyIconRest;
            }
        }

        // Tổng quan: Đặt số vàng hiển thị ngay về số hiện có.
        // Luồng xử lý: Game giới hạn gold trong khoảng hiển thị, xóa thời gian đếm và nảy rồi cập nhật số cùng vị trí đồng xu nếu chúng đã được tạo.
        void ResetMoneyCounter()
        {
            moneyShown = Mathf.Clamp(gold, 0, 99999);
            moneyTick = moneyBounce = 0;
            if (moneyValue)
                moneyValue.text = testingUnlimitedGold ? "∞" : GoldText(moneyShown);
            if (moneyIcon)
                moneyIcon.rectTransform.anchoredPosition = moneyIconRest;
        }

        // Tổng quan: Tạo phần hiển thị số vàng và hình đồng xu.
        // Luồng xử lý: Game tạo vùng hiển thị, thêm khung nếu frame được chọn, rồi đặt đồng xu và số amount với kích thước phù hợp. Nếu có khung, game ghi nhớ hình đồng xu và vị trí ban đầu để tạo chuyển động sau đó.
        // Gọi ById trong RealtimeAssets.cs.
        // Gọi Rect, Panel, Label trong UiFactory.cs.
        Text MoneyReadout(Transform parent, string name, int amount, float x, float y, float width, float height, bool frame = false)
        {
            var holder = UiFactory.Rect(name, parent, x, y, width, height);
            if (frame)
            {
                var background = UiFactory.Panel("Money ink frame", holder, 0, 0, width, height, Color.white);
                var source = RealtimeAssets.ById("ui.money");
                background.sprite = Sprite.Create(source.texture, source.rect, new Vector2(.5f, .5f), 300, 0, SpriteMeshType.FullRect, new Vector4(140, 140, 140, 140));
                background.type = Image.Type.Sliced;
                background.raycastTarget = false;
            }

            float size = height * (frame ? .46f : .70f);
            float valueWidth = frame ? width - height - 12 : Mathf.Min(width - size - 12, GoldText(amount).Length * height * .28f + 12);
            float iconX = frame ? height * .37f : (width - size - 10 - valueWidth) * .5f;
            var icon = UiFactory.Panel("Coin", holder, iconX, (height - size) * .5f, size, size, Color.white);
            icon.sprite = RealtimeAssets.ById("ui.coin");
            icon.preserveAspect = true;
            icon.raycastTarget = false;
            float available = valueWidth;
            var value = UiFactory.Label("Amount", holder, GoldText(amount), frame ? height : iconX + size + 10, 0, available, height, Mathf.RoundToInt(Mathf.Min(height * (frame ? .38f : .55f), available / Mathf.Max(1.5f, GoldText(amount).Length * .55f))), Ink, TextAnchor.MiddleCenter);
            value.fontStyle = FontStyle.Bold;
            if (frame)
            {
                moneyIcon = icon;
                moneyIconRest = icon.rectTransform.anchoredPosition;
            }

            value.raycastTarget = false;
            return value;
        }
    }
}
