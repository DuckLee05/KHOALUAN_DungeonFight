// ============================================================================
// CHỨC NĂNG: CÀI ĐẶT VÀ PHÍM
// ============================================================================

using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace PaperFight.Unity
{
    public sealed class GamePreferences
    {

        // ---------------- KHAI BÁO VÀ DỮ LIỆU CẦN DÙNG ----------------
        const string Prefix = "DungeonFight.Settings.";

        public int WindowMode = 1, WindowWidth = 1280, WindowHeight = 720, FrameLimit = 60;

        public bool VSync;

        public float Master = 1, Music = .8f, Effects = 1;

        public float ScreenShake = .5f;

        // Tổng quan: Cho biết mức rung màn hình tính theo điểm ảnh.
        // Luồng xử lý: Game lấy mức ScreenShake nhân với 12.
        public float ShakePixels => ScreenShake * 12;

        // Tổng quan: Chọn chế độ cửa sổ theo cài đặt.
        // Luồng xử lý: WindowMode bằng 0 dùng toàn màn hình độc quyền, bằng 2 dùng cửa sổ; các giá trị còn lại dùng cửa sổ toàn màn hình.
        public FullScreenMode ScreenMode => WindowMode == 0 ? FullScreenMode.ExclusiveFullScreen : WindowMode == 2 ? FullScreenMode.Windowed : FullScreenMode.FullScreenWindow;

        public static Vector2Int DesktopSize
        {
            // Tổng quan: Cho biết kích thước màn hình máy tính.
            // Luồng xử lý: Game lấy kích thước màn hình chính, dùng thông tin thay thế nếu không đọc được từng chiều, và đảm bảo kết quả không nhỏ hơn 640 × 480.
            get
            {
                var display = Screen.mainWindowDisplayInfo;
                return new Vector2Int(Math.Max(640, display.width > 0 ? display.width : Display.main.systemWidth), Math.Max(480, display.height > 0 ? display.height : Display.main.systemHeight));
            }
        }

        public static readonly int[] FrameLimits =
        {
            30,
            60,
            90,
            120,
            144,
            165,
            180,
            240,
            -1
        };


        // ---------------- ĐIỀU KIỆN VÀ XỬ LÝ CHÍNH ----------------
        // Tổng quan: Đọc cài đặt đã lưu hoặc dùng các mức mặc định.
        // Luồng xử lý: Game đọc chế độ cửa sổ, kích thước, giới hạn hình, đồng bộ và âm lượng cùng độ rung. Những mức cần giới hạn được giữ trong khoảng cho phép; nếu giới hạn hình không nằm trong danh sách hỗ trợ, game dùng 60.
        public static GamePreferences Load()
        {
            var p = new GamePreferences();
            p.WindowMode = Mathf.Clamp(PlayerPrefs.GetInt(Prefix + "WindowMode", 1), 0, 2);
            p.WindowWidth = Math.Max(640, PlayerPrefs.GetInt(Prefix + "Width", 1280));
            p.WindowHeight = Math.Max(480, PlayerPrefs.GetInt(Prefix + "Height", 720));
            p.FrameLimit = PlayerPrefs.GetInt(Prefix + "FrameLimit", 60);
            if (!FrameLimits.Contains(p.FrameLimit))
                p.FrameLimit = 60;
            p.VSync = PlayerPrefs.GetInt(Prefix + "VSync", 0) != 0;
            p.Master = Mathf.Clamp01(PlayerPrefs.GetFloat(Prefix + "Master", 1));
            p.Music = Mathf.Clamp01(PlayerPrefs.GetFloat(Prefix + "Music", .8f));
            p.Effects = Mathf.Clamp01(PlayerPrefs.GetFloat(Prefix + "Effects", 1));
            p.ScreenShake = Mathf.Clamp01(PlayerPrefs.GetFloat(Prefix + "ScreenShake", .5f));
            return p;
        }

        // Tổng quan: Tạo danh sách kích thước cửa sổ có thể chọn.
        // Luồng xử lý: Game kết hợp các kích thước có sẵn với kích thước màn hình và các kích thước máy báo, bỏ mục trùng hoặc lớn hơn màn hình rồi sắp xếp theo chiều rộng và chiều cao.
        public static List<Vector2Int> WindowSizes()
        {
            var native = DesktopSize;
            var sizes = new List<Vector2Int>
            {
                new Vector2Int(800, 600),
                new Vector2Int(1024, 768),
                new Vector2Int(1280, 720),
                new Vector2Int(1280, 800),
                new Vector2Int(1366, 768),
                new Vector2Int(1600, 900),
                new Vector2Int(1920, 1080),
                new Vector2Int(2560, 1440),
                new Vector2Int(3440, 1440),
                new Vector2Int(3840, 2160),
                native
            };
            sizes.AddRange(Screen.resolutions.Select(r => new Vector2Int(r.width, r.height)));
            return sizes.Where(s => s.x <= native.x && s.y <= native.y).Distinct().OrderBy(s => s.x).ThenBy(s => s.y).ToList();
        }

        // Tổng quan: Áp dụng cài đặt hình ảnh và lưu lại.
        // Luồng xử lý: Game đặt đồng bộ hình cùng giới hạn hình. Nếu changeWindow được chọn, game chọn kích thước và chế độ cửa sổ; cửa sổ thường không lớn hơn màn hình, còn các chế độ toàn màn hình dùng kích thước màn hình. Cuối cùng game lưu cài đặt.
        public void ApplyGraphics(bool changeWindow = true)
        {
            QualitySettings.vSyncCount = VSync ? 1 : 0;
            Application.targetFrameRate = FrameLimit;
            if (changeWindow)
            {
                var native = DesktopSize;
                if (WindowMode == 2)
                {
                    WindowWidth = Math.Min(WindowWidth, native.x);
                    WindowHeight = Math.Min(WindowHeight, native.y);
                }

                var size = WindowMode == 2 ? new Vector2Int(WindowWidth, WindowHeight) : native;
                Screen.SetResolution(size.x, size.y, ScreenMode);
            }

            Save();
        }

        // Tổng quan: Lưu cài đặt hình ảnh, âm thanh và rung màn hình.
        // Luồng xử lý: Game ghi các mức hiện tại vào nơi lưu cài đặt của ứng dụng để dùng lại.
        public void Save()
        {
            PlayerPrefs.SetInt(Prefix + "WindowMode", WindowMode);
            PlayerPrefs.SetInt(Prefix + "Width", WindowWidth);
            PlayerPrefs.SetInt(Prefix + "Height", WindowHeight);
            PlayerPrefs.SetInt(Prefix + "FrameLimit", FrameLimit);
            PlayerPrefs.SetInt(Prefix + "VSync", VSync ? 1 : 0);
            PlayerPrefs.SetFloat(Prefix + "Master", Master);
            PlayerPrefs.SetFloat(Prefix + "Music", Music);
            PlayerPrefs.SetFloat(Prefix + "Effects", Effects);
            PlayerPrefs.SetFloat(Prefix + "ScreenShake", ScreenShake);
            PlayerPrefs.Save();
        }
    }
}
