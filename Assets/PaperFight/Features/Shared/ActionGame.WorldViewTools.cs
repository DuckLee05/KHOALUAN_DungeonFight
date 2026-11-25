// ============================================================================
// CHỨC NĂNG: CÔNG CỤ DÙNG CHUNG
// ============================================================================

using PaperFight.Realtime;
using System.Collections.Generic;
using System.Collections;
using System.Linq;
using UnityEngine.InputSystem;
using UnityEngine.UI;
using UnityEngine;

namespace PaperFight.Unity
{
    public sealed partial class ActionGame
    {

        // ---------------- HÀM VẼ DÙNG CHUNG ----------------
        // Tổng quan: Đổi một vị trí trong phòng sang vị trí hiển thị trên tầng.
        // Luồng xử lý: Game cộng point với offset rồi điều chỉnh theo Unit.
        // Dùng từ các thư mục Dungeon, Gold, Shop.
        static Vector2 WorldPoint(V2 offset, V2 point) => new Vector2((offset.X + point.X) * Unit, (offset.Y + point.Y) * Unit);

        // Tổng quan: Tạo hình tròn trắng dùng chung khi hiển thị.
        // Luồng xử lý: Game tạo ảnh có phần tròn màu trắng và phần ngoài trong suốt, rồi trả hình để dùng trong giao diện trận.
        // Dùng từ các thư mục ArenaView.
        Sprite CircleSprite()
        {
            var texture = new Texture2D(64, 64, TextureFormat.RGBA32, false);
            var pixels = new Color32[64 * 64];
            for (int y = 0; y < 64; y++)
                for (int x = 0; x < 64; x++)
                {
                    float d = Vector2.Distance(new Vector2(x + .5f, y + .5f), new Vector2(32, 32));
                    pixels[y * 64 + x] = d <= 30 ? Color.white : Color.clear;
                }

            texture.SetPixels32(pixels);
            texture.Apply();
            texture.filterMode = FilterMode.Bilinear;
            return Sprite.Create(texture, new Rect(0, 0, 64, 64), new Vector2(.5f, .5f), 64);
        }

        // Tổng quan: Đổi vị trí của khu vực hiện tại sang vị trí hiển thị trên tầng.
        // Luồng xử lý: Game dùng sceneOrigin cùng point để tính vị trí hiển thị.
        // Dùng từ các thư mục ArenaView, BossPortal, CardRewards, CombatFeedback, EnemyAttacks, Melee, PlayerMovement, Skills, Stations.
        Vector2 ScreenPoint(V2 point) => WorldPoint(sceneOrigin, point);

        // Tổng quan: Đặt một hình tại vị trí trên màn chơi.
        // Luồng xử lý: Game dùng position và đổi chiều dọc để đặt rect.
        // Dùng từ các thư mục ArenaView, BossPortal, CombatFeedback, Dungeon, Enemies, Gold, Melee, PlayerMovement, Shared, Shop, Skills.
        static void Place(RectTransform rect, Vector2 position)
        {
            rect.anchoredPosition = new Vector2(position.x, -position.y);
        }

        // Tổng quan: Đặt một hình thành nét nối hai điểm.
        // Luồng xử lý: Game đặt image tại from, chỉnh chiều dài theo khoảng cách tới to, đặt độ rộng width và xoay theo hướng đoạn nối.
        // Dùng từ các thư mục ArenaView, Melee.
        static void Stroke(Image image, Vector2 from, Vector2 to, float width)
        {
            var delta = to - from;
            var rt = image.rectTransform;
            rt.pivot = new Vector2(0, .5f);
            Place(rt, from);
            rt.sizeDelta = new Vector2(delta.magnitude, width);
            rt.localRotation = Quaternion.Euler(0, 0, -Mathf.Atan2(delta.y, delta.x) * Mathf.Rad2Deg);
        }

        // Tổng quan: Tạo một hình tròn có màu trong giao diện trận.
        // Luồng xử lý: Game tạo hình tại parent với diameter, color và dùng hình tròn chung; hình không cản thao tác chuột.
        // Dùng từ các thư mục ArenaView, Dungeon, Enemies, Shared, Shop.
        // Gọi Panel trong UiFactory.cs.
        Image Disc(string name, Transform parent, float diameter, Color color)
        {
            var image = UiFactory.Panel(name, parent, 0, 0, diameter, diameter, color);
            image.sprite = circle;
            image.raycastTarget = false;
            image.rectTransform.pivot = new Vector2(.5f, .5f);
            return image;
        }
    }
}
