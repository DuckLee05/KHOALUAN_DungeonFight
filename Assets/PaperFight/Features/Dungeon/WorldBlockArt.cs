// ============================================================================
// CHỨC NĂNG: PHÒNG, HÀNH LANG VÀ TẦNG
// ============================================================================

using System.Collections.Generic;
using UnityEngine;

namespace PaperFight.Unity
{
    public static class WorldBlockArt
    {

        // ---------------- KHAI BÁO VÀ DỮ LIỆU CẦN DÙNG ----------------
        const float FrontSourceFraction = .265f;

        static readonly Dictionary<string, Sprite> Cache = new Dictionary<string, Sprite>();


        // ---------------- ĐIỀU KIỆN VÀ XỬ LÝ CHÍNH ----------------
        // Tổng quan: Xóa các hình tường và cửa đã cắt khi khởi tạo lại.
        // Luồng xử lý: Game làm trống những hình đã lưu để lần sau lấy lại từ ảnh gốc.
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void Reset()
        {
            Cache.Clear();
        }


        // ---------------- GIAO DIỆN, ÂM THANH VÀ HIỆU ỨNG ----------------
        // Tổng quan: Lấy hình mặt trên của ô tường.
        // Luồng xử lý: Game lấy phần trên từ ảnh ô tường và dùng lại hình đã cắt nếu có.
        public static Sprite WallTop() => Slice("Realtime/World/ink-wall-cell", true);

        // Tổng quan: Lấy hình mặt trước của ô tường.
        // Luồng xử lý: Game lấy phần trước từ ảnh ô tường và dùng lại hình đã cắt nếu có.
        public static Sprite WallFront() => Slice("Realtime/World/ink-wall-cell", false);

        // Tổng quan: Lấy hình mặt trên của ô cửa đang đóng.
        // Luồng xử lý: Game lấy phần trên từ ảnh cửa đóng và dùng lại hình đã cắt nếu có.
        public static Sprite ClosedTop() => Slice("Realtime/World/ink-gate-cell-closed", true);

        // Tổng quan: Lấy hình mặt trước của ô cửa đang đóng.
        // Luồng xử lý: Game lấy phần trước từ ảnh cửa đóng và dùng lại hình đã cắt nếu có.
        public static Sprite ClosedFront() => Slice("Realtime/World/ink-gate-cell-closed", false);

        // Tổng quan: Cắt và lưu hình mặt trên hoặc mặt trước của tường hay cửa.
        // Luồng xử lý: Nếu hình đã lưu còn dùng được, game lấy lại; nếu không, game tải ảnh từ path. Game chia ảnh theo tỉ lệ mặt trước, chọn phần theo top và lưu hình; nếu thiếu ảnh hoặc phần chọn không có chiều cao hợp lệ thì trả trống.
        static Sprite Slice(string path, bool top)
        {
            string key = path + (top ? ":top" : ":front");
            if (Cache.TryGetValue(key, out var sprite))
            {
                if (sprite && sprite.texture)
                    return sprite;
                Cache.Remove(key);
            }

            var texture = Resources.Load<Texture2D>(path);
            if (!texture)
                return null;
            int front = Mathf.RoundToInt(texture.height * FrontSourceFraction);
            var rect = top ? new Rect(0, front, texture.width, texture.height - front) : new Rect(0, 0, texture.width, front);
            if (rect.height < 1)
                return null;
            sprite = Sprite.Create(texture, rect, new Vector2(.5f, .5f), 100);
            Cache[key] = sprite;
            return sprite;
        }
    }
}
