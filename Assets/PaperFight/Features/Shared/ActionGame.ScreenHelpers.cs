// ============================================================================
// CHỨC NĂNG: CÔNG CỤ DÙNG CHUNG
// ============================================================================

using PaperFight.Realtime;
using System.Collections.Generic;
using System.Collections;
using System.Globalization;
using System.Linq;
using System;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem.UI;
using UnityEngine.InputSystem;
using UnityEngine.UI;
using UnityEngine;

namespace PaperFight.Unity
{
    public sealed partial class ActionGame
    {

        // ---------------- HÀM DÙNG CHUNG VÀ CÁCH XỬ LÝ ----------------
        // Tổng quan: Đóng các bảng đang mở và trở lại màn hình phù hợp.
        // Luồng xử lý: Nếu đang chuyển cảnh hoặc phát cảnh chết, game dừng. Nếu không, game đóng màn nhận thẻ, bản đồ, cài đặt, bộ bài và cửa hàng rồi dọn bảng phủ; tùy trang hiện tại, game hiện lại phần thưởng, menu hoặc kết quả.
        // Dùng từ các thư mục PulsedUltimates, CardRewards, Forge, GameLoop, Map, Pause, Settings, Shop, Skills.
        // Gọi HideCardRevealView trong ActionGame.CardAcquisition.cs.
        // Gọi DrawReward trong ActionGame.ChestRewards.cs.
        // Gọi ShowMenu, ShowResult trong ActionGame.Menus.cs.
        // Gọi Clear trong UiFactory.cs.
        void ResumeScreen()
        {
            if (cinematicActive || deathActive)
                return;
            cardAcquiring = false;
            cardRevealVersion++;
            HideCardRevealView();
            paused = false;
            mapOpen = false;
            settingsOpen = false;
            skillLibraryOpen = false;
            deckOpen = false;
            shopOpen = false;
            shopSelection = -1;
            forgeTalking = false;
            UiFactory.Clear(overlay);
            if (page == Page.Reward)
                DrawReward();
            else if (page == Page.Menu)
                ShowMenu();
            else if (page == Page.Victory)
                ShowResult(true);
            else if (page == Page.Defeat)
                ShowResult(false);
        }


        // ---------------- HÀM VẼ DÙNG CHUNG ----------------
        // Tổng quan: Tạo hình nền bo góc dùng cho phần giá.
        // Luồng xử lý: Nếu hình đã tạo, game dùng lại. Nếu chưa, game tạo hình trắng bo góc với phần ngoài trong suốt rồi giữ lại.
        // Dùng từ các thư mục Shop.
        Sprite RoundedPriceSprite()
        {
            if (roundedPrice)
                return roundedPrice;
            var texture = new Texture2D(32, 32, TextureFormat.RGBA32, false);
            var pixels = new Color32[32 * 32];
            for (int y = 0; y < 32; y++)
                for (int x = 0; x < 32; x++)
                {
                    float cx = Mathf.Clamp(x + .5f, 8, 24), cy = Mathf.Clamp(y + .5f, 8, 24);
                    pixels[y * 32 + x] = Vector2.Distance(new Vector2(x + .5f, y + .5f), new Vector2(cx, cy)) <= 8 ? Color.white : Color.clear;
                }

            texture.SetPixels32(pixels);
            texture.Apply();
            roundedPrice = Sprite.Create(texture, new Rect(0, 0, 32, 32), new Vector2(.5f, .5f), 100, 0, SpriteMeshType.FullRect, new Vector4(8, 8, 8, 8));
            return roundedPrice;
        }

        // Tổng quan: Bật hoặc ẩn phần hiển thị trận đấu.
        // Luồng xử lý: Game đặt trạng thái hiện của khu vực trận, giao diện và hiệu ứng chữ theo visible nếu các phần đó đã có.
        // Dùng từ các thư mục Dungeon, Menus.
        void SetGameplayVisible(bool visible)
        {
            if (board)
                board.gameObject.SetActive(visible);
            if (hud)
                hud.gameObject.SetActive(visible);
            if (combatFx)
                combatFx.gameObject.SetActive(visible);
        }

        // Tổng quan: Tạo một bảng thông báo phủ trên màn hình.
        // Luồng xử lý: Game tạo lớp nền tối, khung theo width và height, rồi thêm title cùng subtitle. Nếu có hình khung mực thì dùng hình đó; nếu không thì thêm đường viền thay thế.
        // Dùng từ các thư mục PulsedUltimates, CardRewards, Forge, Map, Menus, Pause, Save, Settings, Shop, Skills.
        // Gọi Panel, InkPanelSkin, Label trong UiFactory.cs.
        RectTransform Modal(string title, string subtitle, float width = 1060, float height = 690, Transform parent = null)
        {
            parent = parent ? parent : overlay;
            UiFactory.Panel("Shade", parent, 0, 0, 1920, 1080, new Color(0, 0, 0, .72f)).gameObject.AddComponent<ViewportShade>();
            var panel = UiFactory.Panel("Modal", parent, (1920 - width) * .5f, (1080 - height) * .5f, width, height, Paper);
            var skin = UiFactory.InkPanelSkin();
            if (skin)
            {
                panel.sprite = skin;
                panel.type = Image.Type.Sliced;
                panel.color = Color.white;
            }
            else
            {
                var o = panel.gameObject.AddComponent<Outline>();
                o.effectColor = Ink;
                o.effectDistance = new Vector2(3, -3);
            }

            UiFactory.Label("Title", panel.transform, title, 30, 24, width - 60, 80, 48, Ink, TextAnchor.MiddleCenter);
            UiFactory.Label("Subtitle", panel.transform, subtitle, 30, 108, width - 60, 55, 23, Moss, TextAnchor.MiddleCenter);
            return panel.rectTransform;
        }
    }
}
