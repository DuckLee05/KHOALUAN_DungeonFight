// ============================================================================
// CHỨC NĂNG: ĐIỀU HÀNH GAME
// ============================================================================

using System;
using System.Collections;
using System.Reflection;
using System.Runtime.InteropServices;
using UnityEngine;

namespace PaperFight.Unity
{
    public sealed class DungeonBranding : MonoBehaviour
    {

        // ---------------- KHAI BÁO VÀ DỮ LIỆU CẦN DÙNG ----------------
        public const string DisplayTitle = "Dungeon Fight";

        delegate bool WindowCallback(IntPtr window, IntPtr data);


        // ---------------- TRÌNH TỰ ĐIỀU HÀNH ----------------
        // Tổng quan: Gắn phần đặt tên cửa sổ vào game và kiểm tra chế độ kiểm thử riêng.
        // Luồng xử lý: Game gắn phần đặt tên vào game; nếu có yêu cầu kiểm thử dungeon-revision-qa khi khởi động, game thử gọi bước kiểm thử tương ứng nếu có.
        public static void Attach(ActionGame game)
        {
            game.gameObject.AddComponent<DungeonBranding>();
            if (Array.IndexOf(Environment.GetCommandLineArgs(), "--dungeon-revision-qa") >= 0)
                typeof(ActionGame).GetMethod("BeginDungeonRevision", BindingFlags.Instance | BindingFlags.NonPublic)?.Invoke(game, null);
        }

        // Tổng quan: Đặt tên cửa sổ sau khi game bắt đầu.
        // Luồng xử lý: Game chờ một khung hình rồi đặt tên, sau đó chờ một giây theo thời gian thực và đặt lại tên.
        IEnumerator Start()
        {
            yield return null;
            SetTitle();
            yield return new WaitForSecondsRealtime(1);
            SetTitle();
        }

        // Tổng quan: Đặt tên Dungeon Fight cho cửa sổ đang hiện của game.
        // Luồng xử lý: Game xem các cửa sổ, tìm những cửa sổ đang hiện thuộc tiến trình hiện tại rồi đổi tên từng cửa sổ đó.
        public static void SetTitle()
        {
            uint own = (uint)System.Diagnostics.Process.GetCurrentProcess().Id;
            EnumWindows((window, data) =>
            {
                uint process;
                GetWindowThreadProcessId(window, out process);
                if (process == own && IsWindowVisible(window))
                    SetWindowText(window, DisplayTitle);
                return true;
            }, IntPtr.Zero);
        }

        // Tổng quan: Nhờ Windows lần lượt xét các cửa sổ.
        // Luồng xử lý: Game cung cấp bước kiểm tra để Windows gọi khi duyệt từng cửa sổ.
        [DllImport("user32.dll")]
        static extern bool EnumWindows(WindowCallback callback, IntPtr data);

        // Tổng quan: Nhờ Windows xác định tiến trình sở hữu cửa sổ.
        // Luồng xử lý: Game cung cấp window và nhận thông tin tiến trình tương ứng.
        [DllImport("user32.dll")]
        static extern uint GetWindowThreadProcessId(IntPtr window, out uint process);

        // Tổng quan: Nhờ Windows kiểm tra cửa sổ có đang hiện không.
        // Luồng xử lý: Game đưa window cần kiểm tra và nhận kết quả hiển thị.
        [DllImport("user32.dll")]
        static extern bool IsWindowVisible(IntPtr window);

        // Tổng quan: Nhờ Windows đổi tên cửa sổ.
        // Luồng xử lý: Game đưa window cùng text cần đặt để Windows thực hiện.
        [DllImport("user32.dll", CharSet = CharSet.Unicode)]
        static extern bool SetWindowText(IntPtr window, string text);
    }
}
