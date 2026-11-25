// ============================================================================
// CHỨC NĂNG: CÔNG CỤ DÙNG CHUNG
// ============================================================================

using System;
using UnityEngine;
using UnityEngine.UI;

namespace PaperFight.Unity
{
    public static class UiFactory
    {

        // ---------------- KHAI BÁO VÀ DỮ LIỆU CẦN DÙNG ----------------
        public static readonly Color Ink = new Color32(44, 52, 45, 255), Paper = new Color32(242, 233, 211, 255), Cream = new Color32(253, 247, 230, 255), Green = new Color32(49, 78, 65, 255), Gold = new Color32(176, 126, 49, 255), Muted = new Color32(106, 112, 99, 255);

        static Sprite inkPanelSkin;

        // Tổng quan: Lấy kiểu chữ dùng chung cho giao diện.
        // Luồng xử lý: Game lấy kiểu chữ có sẵn của Unity mang tên LegacyRuntime.ttf.
        public static Font Font => Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");


        // ---------------- HÀM DÙNG CHUNG VÀ CÁCH XỬ LÝ ----------------
        // Tổng quan: Lấy hình khung mực dùng chung trong giao diện.
        // Luồng xử lý: Nếu hình đã lưu vẫn dùng được, game lấy lại. Nếu chưa, game tìm ảnh khung; khi có ảnh, game chuẩn bị hình có thể co giãn và giữ lại, còn nếu không có thì trả trống.
        // Dùng từ các thư mục Boss, Hud, Shared, Skills.
        // Gọi Sprite trong RealtimeAssets.cs.
        public static Sprite InkPanelSkin()
        {
            if (inkPanelSkin && inkPanelSkin.texture)
                return inkPanelSkin;
            var source = RealtimeAssets.Sprite("Realtime/UI/ink-modal-frame");
            if (!source)
                return null;
            inkPanelSkin = Sprite.Create(source.texture, source.rect, new Vector2(.5f, .5f), 300, 0, SpriteMeshType.FullRect, new Vector4(180, 180, 180, 180));
            return inkPanelSkin;
        }

        // Tổng quan: Lấy hình khung mực dùng cho nút.
        // Luồng xử lý: Game dùng cùng hình khung với các bảng giao diện.
        static Sprite InkButtonSkin() => InkPanelSkin();

        // Tổng quan: Tạo một vùng đặt nội dung trong giao diện.
        // Luồng xử lý: Game đặt vùng có tên name vào parent, lấy góc trên bên trái làm mốc rồi đặt vị trí x, y và kích thước width, height.
        // Dùng từ các thư mục ArenaView, Boss, BossPortal, CardRewards, Cinematics, CombatFeedback, Dungeon, Enemies, EnemyAttacks, Forge, GameLoop, Gold, Hud, Map, Melee, Menus, PlayerDeath, PlayerHealth, PlayerMovement, Settings, Shared, Shop, Skills, Stations.
        public static RectTransform Rect(string name, Transform parent, float x, float y, float width, float height)
        {
            var go = new GameObject(name, typeof(RectTransform));
            var rt = go.GetComponent<RectTransform>();
            rt.SetParent(parent, false);
            rt.anchorMin = rt.anchorMax = new Vector2(0, 1);
            rt.pivot = new Vector2(0, 1);
            rt.anchoredPosition = new Vector2(x, -y);
            rt.sizeDelta = new Vector2(width, height);
            return rt;
        }

        // Tổng quan: Tạo một vùng hình màu trong giao diện.
        // Luồng xử lý: Game tạo vùng tại vị trí, kích thước đã cho rồi đặt hình với color lên vùng đó.
        // Dùng từ các thư mục ArenaView, Boss, BossPortal, CardRewards, Cinematics, Dungeon, EnemyAttacks, Forge, GameLoop, Gold, Hud, Map, Melee, Menus, PlayerDeath, PlayerMovement, Settings, Shared, Shop, Skills, Stations.
        public static Image Panel(string name, Transform parent, float x, float y, float w, float h, Color color)
        {
            var rt = Rect(name, parent, x, y, w, h);
            var image = rt.gameObject.AddComponent<Image>();
            image.color = color;
            return image;
        }

        // Tổng quan: Tạo một dòng hoặc vùng chữ trong giao diện.
        // Luồng xử lý: Game đặt content, kiểu chữ, màu, kích thước và cách căn theo thông tin được cung cấp; chữ được xuống dòng và không cản thao tác chuột.
        // Dùng từ các thư mục Boss, CardRewards, CombatFeedback, Enemies, Forge, Gold, Hud, Map, Menus, Settings, Shared, Shop, Skills, Stations.
        public static Text Label(string name, Transform parent, string content, float x, float y, float w, float h, int size = 24, Color? color = null, TextAnchor align = TextAnchor.UpperLeft)
        {
            var t = Rect(name, parent, x, y, w, h).gameObject.AddComponent<Text>();
            t.font = Font;
            t.text = content;
            t.color = color ?? Ink;
            t.fontSize = size;
            t.alignment = align;
            t.horizontalOverflow = HorizontalWrapMode.Wrap;
            t.verticalOverflow = VerticalWrapMode.Truncate;
            t.raycastTarget = false;
            return t;
        }

        // Tổng quan: Tạo một nút có chữ và hành động khi bấm.
        // Luồng xử lý: Game tạo nền, dùng khung mực nếu có hoặc viền thay thế, rồi đặt chữ và trạng thái có thể bấm theo enabled. Khi bấm, game phát tiếng nếu được chọn và có âm thanh, sau đó thực hiện action nếu có; primary hiện không làm thay đổi nút trong hàm này.
        // Dùng từ các thư mục PulsedUltimates, CardRewards, Forge, Map, Menus, Pause, Save, Settings, Shop, Skills.
        // Gọi Effect trong GameAudio.cs.
        public static Button Button(Transform parent, string text, float x, float y, float w, float h, Action action, bool enabled = true, bool primary = false, bool playUiSound = true)
        {
            var image = Panel("Button", parent, x, y, w, h, Cream);
            var skin = InkButtonSkin();
            if (skin)
            {
                image.sprite = skin;
                image.type = Image.Type.Sliced;
                image.color = Color.white;
                image.pixelsPerUnitMultiplier = 3;
            }

            var b = image.gameObject.AddComponent<Button>();
            b.targetGraphic = image;
            var colors = b.colors;
            colors.normalColor = Color.white;
            colors.highlightedColor = new Color(.86f, .86f, .86f);
            colors.pressedColor = new Color(.7f, .7f, .7f);
            colors.disabledColor = new Color(.68f, .68f, .68f, .65f);
            b.colors = colors;
            if (!skin)
            {
                var outline = image.gameObject.AddComponent<Outline>();
                outline.effectColor = new Color(Ink.r, Ink.g, Ink.b, .6f);
                outline.effectDistance = new Vector2(1, -1);
            }

            int fontSize = Mathf.Min(26, Mathf.FloorToInt((h - 8) / 1.25f));
            Label("Label", image.transform, text, 10, 4, w - 20, h - 8, fontSize, Ink, TextAnchor.MiddleCenter);
            b.interactable = enabled;
            b.onClick.AddListener(() =>
            {
                if (playUiSound && GameAudio.Current)
                    GameAudio.Current.Effect("ui_click");
                if (action != null)
                    action();
            });
            return b;
        }

        // Tổng quan: Dọn các phần bên trong một vùng giao diện.
        // Luồng xử lý: Game lần lượt ẩn rồi xóa các phần nằm trong parent.
        // Dùng từ các thư mục ArenaView, PulsedUltimates, CardRewards, Dungeon, Forge, Hud, Map, Menus, Pause, PlayerDeath, Settings, Shared, Shop, Skills.
        public static void Clear(Transform parent)
        {
            for (int i = parent.childCount - 1; i >= 0; i--)
            {
                var go = parent.GetChild(i).gameObject;
                go.SetActive(false);
                UnityEngine.Object.Destroy(go);
            }
        }

        // Tổng quan: Cho một vùng giao diện phủ kín phần chứa của nó.
        // Luồng xử lý: Game kéo các mép của rt khớp với bốn mép của phần chứa.
        // Dùng từ các thư mục Boss, CardRewards, Cinematics, GameLoop, Hud, Melee, Menus, PlayerDeath, PlayerHealth, PlayerMovement, Settings, Shared.
        public static void Fill(RectTransform rt)
        {
            rt.anchorMin = Vector2.zero;
            rt.anchorMax = Vector2.one;
            rt.offsetMin = rt.offsetMax = Vector2.zero;
        }

        // Tổng quan: Vẽ một đường thẳng trong giao diện.
        // Luồng xử lý: Game tạo nét từ a đến b, xoay theo hướng của đường và đặt color cùng độ rộng width; nét không cản thao tác chuột.
        // Dùng từ các thư mục Boss, Map, Menus, Shared, Skills.
        public static void Line(Transform parent, Vector2 a, Vector2 b, Color color, float width = 3)
        {
            var delta = b - a;
            var r = Rect("Ink line", parent, a.x, a.y, delta.magnitude, width);
            r.pivot = new Vector2(0, .5f);
            r.localRotation = Quaternion.Euler(0, 0, -Mathf.Atan2(delta.y, delta.x) * Mathf.Rad2Deg);
            var i = r.gameObject.AddComponent<Image>();
            i.color = color;
            i.raycastTarget = false;
        }
    }
}
