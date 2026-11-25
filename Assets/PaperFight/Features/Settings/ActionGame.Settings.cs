// ============================================================================
// CHỨC NĂNG: CÀI ĐẶT VÀ PHÍM
// ============================================================================

using PaperFight.Realtime;
using System.Collections.Generic;
using System.Collections;
using System.Linq;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem.UI;
using UnityEngine.InputSystem;
using System;
using UnityEngine;
using UnityEngine.UI;

namespace PaperFight.Unity
{
    public sealed partial class ActionGame
    {

        // ---------------- KHAI BÁO VÀ DỮ LIỆU CẦN DÙNG ----------------
        bool settingsOpen;

        int rebindRole = -1;

        bool rebindExtra;

        GamePreferences preferences;

        GameAudio gameAudio;

        int settingsTab;

        bool settingsFromPause;


        // ---------------- ĐIỀU KIỆN VÀ XỬ LÝ CHÍNH ----------------
        // Tổng quan: Mở màn hình cài đặt.
        // Luồng xử lý: Game ghi nhớ có đang ở màn tạm dừng hay không, đóng thư viện kỹ năng và tạm dừng. Sau đó game tạo các mục hình ảnh, âm thanh, điều khiển, trải nghiệm và hiện nội dung của mục đang chọn.
        // Gọi Modal trong ActionGame.ScreenHelpers.cs.
        // Gọi Clear, Button trong UiFactory.cs.
        void ShowSettings()
        {
            if (!settingsOpen && !skillLibraryOpen)
                settingsFromPause = page == Page.Battle && paused;
            skillLibraryOpen = false;
            settingsOpen = true;
            paused = true;
            UiFactory.Clear(overlay);
            var panel = Modal("SETTINGS", settingsTab == 2 && rebindRole >= 0 ? "PRESS KEY OR MOUSE BUTTON · BACKSPACE CLEARS EXTRA · ESC CANCELS" : "", 1580, 960);
            string[] tabs =
            {
                "GRAPHICS",
                "SOUNDS",
                "CONTROLS",
                "UX"
            };
            for (int i = 0; i < tabs.Length; i++)
            {
                int index = i;
                UiFactory.Button(panel, (settingsTab == i ? "• " : "") + tabs[i], 145 + i * 330, 165, 300, 58, () =>
                {
                    settingsTab = index;
                    rebindRole = -1;
                    ShowSettings();
                });
            }

            if (settingsTab == 0)
                DrawGraphicsSettings(panel);
            else if (settingsTab == 1)
                DrawSoundSettings(panel);
            else if (settingsTab == 2)
                DrawControlsSettings(panel);
            else
                DrawUxSettings(panel);
            UiFactory.Button(panel, "DONE", 625, 875, 330, 60, CloseSettings, true, true);
        }

        // Tổng quan: Đóng cài đặt và trở lại màn hình phù hợp.
        // Luồng xử lý: Game hủy việc chờ đổi phím, đóng cài đặt rồi trở lại. Nếu cài đặt được mở từ màn tạm dừng trong trận, game mở lại màn tạm dừng; nếu đang ở trận, game cập nhật giao diện.
        // Gọi RenderHud trong ActionGame.Hud.cs.
        // Gọi TogglePause trong ActionGame.Pause.cs.
        // Gọi ResumeScreen trong ActionGame.ScreenHelpers.cs.
        void CloseSettings()
        {
            bool pause = settingsFromPause;
            rebindRole = -1;
            settingsOpen = false;
            paused = false;
            ResumeScreen();
            if (pause && page == Page.Battle)
                TogglePause();
            if (page == Page.Battle && battle != null)
                RenderHud();
        }

        // Tổng quan: Đọc thao tác trong lúc người chơi đang đổi phím.
        // Luồng xử lý: Escape hủy, Delete hoặc Backspace xóa phím phụ. Phím hoặc nút chuột hợp lệ được lưu vào vị trí đang đổi rồi game mở lại bảng Cài đặt.
        // Gọi Rebind trong RealtimeBindings.cs.
        void ReadBindingChange()
        {
            var keyboard = Keyboard.current;
            if (keyboard != null)
            {
                if (keyboard.escapeKey.wasPressedThisFrame)
                {
                    rebindRole = -1;
                    ShowSettings();
                    return;
                }

                if (rebindExtra && (keyboard.backspaceKey.wasPressedThisFrame || keyboard.deleteKey.wasPressedThisFrame))
                {
                    bindings.Rebind((ActionRole)rebindRole, 0, true);
                    rebindRole = -1;
                    ShowSettings();
                    return;
                }

                foreach (var key in keyboard.allKeys)
                    if (key.wasPressedThisFrame)
                    {
                        bindings.Rebind((ActionRole)rebindRole, (int)key.keyCode, rebindExtra);
                        rebindRole = -1;
                        ShowSettings();
                        return;
                    }
            }

            var mouse = Mouse.current;
            if (mouse != null)
            {
                int trigger = mouse.leftButton.wasPressedThisFrame ? RealtimeBindings.LeftMouse : mouse.rightButton.wasPressedThisFrame ? RealtimeBindings.RightMouse : mouse.middleButton.wasPressedThisFrame ? RealtimeBindings.MiddleMouse : mouse.backButton.wasPressedThisFrame ? RealtimeBindings.Mouse4 : mouse.forwardButton.wasPressedThisFrame ? RealtimeBindings.Mouse5 : 0;
                if (trigger != 0)
                {
                    bindings.Rebind((ActionRole)rebindRole, trigger, rebindExtra);
                    rebindRole = -1;
                    ShowSettings();
                }
            }
        }


        // ---------------- GIAO DIỆN, ÂM THANH VÀ HIỆU ỨNG ----------------
        // Tổng quan: Tạo một dòng chọn cài đặt bằng nút trái và phải.
        // Luồng xử lý: Game hiện title, value cùng hai nút để chọn mức trước hoặc sau; enabled quyết định có cho bấm không.
        // Gọi Label, Button trong UiFactory.cs.
        void SettingChoice(RectTransform panel, string title, string value, float y, Action previous, Action next, bool enabled = true)
        {
            UiFactory.Label(title, panel, title, 145, y, 525, 66, 28, Ink, TextAnchor.MiddleLeft);
            UiFactory.Button(panel, "<", 690, y, 72, 66, previous, enabled);
            UiFactory.Label(title + " value", panel, value, 780, y, 540, 66, 25, Ink, TextAnchor.MiddleCenter);
            UiFactory.Button(panel, ">", 1340, y, 72, 66, next, enabled);
        }

        // Tổng quan: Vẽ các lựa chọn hình ảnh.
        // Luồng xử lý: Game hiện chế độ cửa sổ, độ phân giải, giới hạn hình và đồng bộ hình. Người chơi có thể chuyển từng lựa chọn; độ phân giải chỉ được đổi trong chế độ cửa sổ.
        // Gọi ApplyGraphics, WindowSizes trong GamePreferences.cs.
        // Gọi Label trong UiFactory.cs.
        void DrawGraphicsSettings(RectTransform panel)
        {
            // Tổng quan: Chuyển chế độ cửa sổ.
            // Luồng xử lý: Game đổi chế độ theo step, quay vòng qua ba chế độ, áp dụng rồi vẽ lại cài đặt.
            void Mode(int step)
            {
                preferences.WindowMode = (preferences.WindowMode + step + 3) % 3;
                preferences.ApplyGraphics();
                ShowSettings();
            }

            SettingChoice(panel, "WINDOW MODE", new[] { "FULLSCREEN", "FULLSCREEN WINDOW", "WINDOWED" }[preferences.WindowMode], 275, () => Mode(-1), () => Mode(1));
            var sizes = GamePreferences.WindowSizes();
            var selected = new Vector2Int(preferences.WindowWidth, preferences.WindowHeight);
            int sizeIndex = sizes.IndexOf(selected);
            if (sizeIndex < 0)
                sizeIndex = Math.Max(0, sizes.Count - 1);
            // Tổng quan: Chuyển kích thước cửa sổ.
            // Luồng xử lý: Game chọn kích thước trước hoặc sau theo step, lưu chiều rộng và cao, áp dụng rồi vẽ lại cài đặt.
            void Size(int step)
            {
                var size = sizes[(sizeIndex + step + sizes.Count) % sizes.Count];
                preferences.WindowWidth = size.x;
                preferences.WindowHeight = size.y;
                preferences.ApplyGraphics();
                ShowSettings();
            }

            var displayed = preferences.WindowMode == 2 ? selected : GamePreferences.DesktopSize;
            SettingChoice(panel, "RESOLUTION", displayed.x + " × " + displayed.y + (preferences.WindowMode == 2 ? "" : " · AUTO"), 380, () => Size(-1), () => Size(1), preferences.WindowMode == 2);
            // Tổng quan: Chuyển giới hạn số hình mỗi giây.
            // Luồng xử lý: Game chọn mức trước hoặc sau theo step, áp dụng mà không đổi cửa sổ rồi vẽ lại cài đặt.
            void Limit(int step)
            {
                var options = GamePreferences.FrameLimits;
                int i = Array.IndexOf(options, preferences.FrameLimit);
                preferences.FrameLimit = options[(i + step + options.Length) % options.Length];
                preferences.ApplyGraphics(false);
                ShowSettings();
            }

            SettingChoice(panel, "FRAME LIMIT", preferences.FrameLimit < 0 ? "UNLIMITED" : preferences.FrameLimit + " FPS", 485, () => Limit(-1), () => Limit(1));
            // Tổng quan: Bật hoặc tắt đồng bộ hình.
            // Luồng xử lý: Game đảo trạng thái VSync, áp dụng mà không đổi cửa sổ rồi vẽ lại cài đặt.
            void Sync()
            {
                preferences.VSync = !preferences.VSync;
                preferences.ApplyGraphics(false);
                ShowSettings();
            }

            SettingChoice(panel, "VSYNC", preferences.VSync ? "ON" : "OFF", 590, Sync, Sync);
            UiFactory.Label("Graphics hint", panel, preferences.VSync ? "VSync follows monitor refresh. Turn it off to use the selected FPS limit." : "Fullscreen Window uses this display's native size. Windowed allows a resolution and aspect ratio of your choice.", 175, 716, 1230, 95, 23, Moss, TextAnchor.MiddleCenter);
        }

        // Tổng quan: Tạo thanh kéo để chỉnh một mức cài đặt.
        // Luồng xử lý: Game hiện tên, thanh kéo từ 0 đến 100% và số phần trăm. Khi kéo, game cập nhật mức, áp dụng âm lượng nếu audio được chọn và lưu cài đặt.
        // Gọi ApplyVolumes trong GameAudio.cs.
        // Gọi Save trong GamePreferences.cs.
        // Gọi Label, Rect, Panel, Fill trong UiFactory.cs.
        void VolumeSlider(RectTransform panel, string name, float y, float value, Action<float> changed, bool audio = true)
        {
            UiFactory.Label(name, panel, name, 170, y, 440, 65, 28, Ink, TextAnchor.MiddleLeft);
            var rt = UiFactory.Rect(name + " slider", panel, 645, y + 16, 600, 36);
            var slider = rt.gameObject.AddComponent<Slider>();
            slider.minValue = 0;
            slider.maxValue = 1;
            slider.wholeNumbers = false;
            var track = UiFactory.Panel("Track", rt, 0, 10, 600, 16, new Color(.64f, .64f, .59f));
            track.raycastTarget = true;
            var fillArea = UiFactory.Rect("Fill area", rt, 0, 10, 600, 16);
            UiFactory.Fill(fillArea);
            fillArea.offsetMin = new Vector2(0, 10);
            fillArea.offsetMax = new Vector2(0, -10);
            var fill = UiFactory.Panel("Volume fill", fillArea, 0, 0, 600, 16, Moss);
            UiFactory.Fill(fill.rectTransform);
            fill.raycastTarget = false;
            slider.fillRect = fill.rectTransform;
            var handles = UiFactory.Rect("Handle area", rt, 0, 0, 600, 36);
            UiFactory.Fill(handles);
            var handle = UiFactory.Panel("Handle", handles, 0, 0, 24, 36, Gold);
            slider.handleRect = handle.rectTransform;
            slider.targetGraphic = handle;
            slider.SetValueWithoutNotify(value);
            var label = UiFactory.Label(name + " percentage", panel, Mathf.RoundToInt(value * 100) + "%", 1290, y, 150, 65, 27, Ink, TextAnchor.MiddleCenter);
            slider.onValueChanged.AddListener(v =>
            {
                changed(v);
                label.text = Mathf.RoundToInt(v * 100) + "%";
                if (audio && gameAudio)
                    gameAudio.ApplyVolumes();
                preferences.Save();
            });
        }

        // Tổng quan: Vẽ phần cài đặt rung màn hình.
        // Luồng xử lý: Game tạo thanh chỉnh độ rung, nút thử rung và lời giải thích; khi chỉnh về 0, game dừng độ rung đang có.
        // Gọi ClearDamageShake, PushDamageShake trong ActionGame.DamageShake.cs.
        // Gọi Button, Label trong UiFactory.cs.
        void DrawUxSettings(RectTransform panel)
        {
            VolumeSlider(panel, "SCREEN SHAKE", 335, preferences.ScreenShake, v =>
            {
                preferences.ScreenShake = v;
                if (v <= 0)
                    ClearDamageShake();
            }, false);
            UiFactory.Button(panel, "TRY SHAKE", 625, 480, 330, 58, PushDamageShake);
            UiFactory.Label("UX hint", panel, "0% disables shake. 50% is the default. Arrow damage always stays steady.", 195, 610, 1190, 90, 23, Moss, TextAnchor.MiddleCenter);
        }

        // Tổng quan: Vẽ phần cài đặt âm thanh.
        // Luồng xử lý: Game tạo thanh âm lượng tổng, nhạc và hiệu ứng, cùng nút thử tiếng và lời giải thích.
        // Gọi Effect trong GameAudio.cs.
        // Gọi Button, Label trong UiFactory.cs.
        void DrawSoundSettings(RectTransform panel)
        {
            VolumeSlider(panel, "MASTER VOLUME", 300, preferences.Master, v => preferences.Master = v);
            VolumeSlider(panel, "MUSIC VOLUME", 435, preferences.Music, v => preferences.Music = v);
            VolumeSlider(panel, "EFFECTS VOLUME", 570, preferences.Effects, v => preferences.Effects = v);
            UiFactory.Button(panel, "TEST EFFECT", 625, 705, 330, 58, () => gameAudio.Effect("ui_click"));
            UiFactory.Label("Sound hint", panel, "Music and effects keep their own levels under the master volume.", 195, 790, 1190, 45, 22, Moss, TextAnchor.MiddleCenter);
        }

        // Tổng quan: Vẽ phần cài đặt phím điều khiển.
        // Luồng xử lý: Game hiện các thao tác với nút chính và nút phụ để chọn lại, cùng các phím tắt cố định. Game thêm nút khôi phục mặc định và mở thư viện kỹ năng.
        // Gọi RoleName, Label, ExtraLabel, Reset, Save trong RealtimeBindings.cs.
        // Gọi Label, Button trong UiFactory.cs.
        // Gọi ShowSkillLibrary trong ActionGame.SkillLibrary.cs.
        void DrawControlsSettings(RectTransform panel)
        {
            var roles = new[]
            {
                ActionRole.Up,
                ActionRole.Down,
                ActionRole.Left,
                ActionRole.Right,
                ActionRole.Dash,
                ActionRole.Basic,
                ActionRole.Skill1,
                ActionRole.Skill2,
                ActionRole.Ultimate,
                ActionRole.Interact
            };
            for (int row = 0; row < roles.Length; row++)
            {
                int i = (int)roles[row], index = i;
                float x = 65 + (row / 6) * 760, y = 266 + (row % 6) * 77;
                UiFactory.Label("Role", panel, RealtimeBindings.RoleName((ActionRole)i), x, y, 260, 53, 22, Ink);
                UiFactory.Button(panel, rebindRole == i && !rebindExtra ? "INPUT..." : bindings.Label((ActionRole)i), x + 265, y, 170, 53, () =>
                {
                    rebindRole = index;
                    rebindExtra = false;
                    ShowSettings();
                });
                UiFactory.Button(panel, rebindRole == i && rebindExtra ? "INPUT..." : bindings.ExtraLabel((ActionRole)i), x + 447, y, 130, 53, () =>
                {
                    rebindRole = index;
                    rebindExtra = true;
                    ShowSettings();
                });
            }

            UiFactory.Button(panel, "RESET DEFAULTS", 355, 800, 380, 54, () =>
            {
                bindings.Reset();
                bindings.Save();
                rebindRole = -1;
                ShowSettings();
            });
            UiFactory.Button(panel, "SKILL LIBRARY", 845, 800, 380, 54, ShowSkillLibrary);
        }
    }
}
