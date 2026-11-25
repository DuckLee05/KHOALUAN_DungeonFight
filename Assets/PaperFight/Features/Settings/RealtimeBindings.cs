// ============================================================================
// CHỨC NĂNG: CÀI ĐẶT VÀ PHÍM
// ============================================================================

using System;
using System.IO;
using UnityEngine;
using UnityEngine.InputSystem;

namespace PaperFight.Unity
{

    // === ActionRole ===
    public enum ActionRole
    {
        Up = 0,
        Down = 1,
        Left = 2,
        Right = 3,
        Dash = 4,
        Basic = 5,
        Skill1 = 6,
        Skill2 = 7,
        Ultimate = 8,
        Interact = 9
    }


    // === RealtimeBindings ===
    [Serializable]
    public sealed class RealtimeBindings
    {

        // ---------------- KHAI BÁO VÀ DỮ LIỆU CẦN DÙNG ----------------
        public const int LeftMouse = -1, RightMouse = -2, MiddleMouse = -3, Mouse4 = -4, Mouse5 = -5;

        public int[] keys;

        public int[] extra;

        static readonly int[] Defaults =
        {
            (int)Key.W,
            (int)Key.S,
            (int)Key.A,
            (int)Key.D,
            (int)Key.LeftShift,
            LeftMouse,
            RightMouse,
            (int)Key.Q,
            (int)Key.R,
            (int)Key.Space
        };

        static readonly string[] Names =
        {
            "Move Up",
            "Move Down",
            "Move Left",
            "Move Right",
            "Dash",
            "Normal Attack",
            "Skill 1",
            "Skill 2",
            "Ultimate",
            "Interact"
        };

        // Tổng quan: Cho biết phím bàn phím chính của một thao tác.
        // Luồng xử lý: Nếu nút chính của role là phím bàn phím, game cho biết phím đó; nếu là nút chuột hoặc không có phím thì báo không có phím bàn phím.
        public Key this[ActionRole role] => keys[(int)role] > 0 ? (Key)keys[(int)role] : Key.None;

        static Keyboard ActiveKeyboard
        {
            // Tổng quan: Cho biết bàn phím hiện đang được game nhận.
            // Luồng xử lý: Game lấy bàn phím hiện tại; nếu không có thì không có bàn phím để đọc.
            get
            {
                return Keyboard.current;
            }
        }

        struct ButtonControlState
        {
            public bool held, pressed, released;
        }

        // Tổng quan: Cho biết nơi lưu cài đặt điều khiển trên máy.
        // Luồng xử lý: Game đặt tên tệp cài đặt trong thư mục dữ liệu lưu của ứng dụng.
        static string PathName => Path.Combine(Application.persistentDataPath, "dungeon-fight-player-bindings.json");


        // ---------------- ĐIỀU KIỆN VÀ XỬ LÝ CHÍNH ----------------
        // Tổng quan: Cho biết tên hiển thị của một thao tác điều khiển.
        // Luồng xử lý: Game lấy tên tương ứng với role trong danh sách tên thao tác.
        public static string RoleName(ActionRole role) => Names[(int)role];

        // Tổng quan: Cho biết tên nút chính đang gán cho thao tác.
        // Luồng xử lý: Game lấy nút chính của role và đổi thành tên để hiển thị.
        public string Label(ActionRole role) => TriggerName(keys[(int)role]);

        // Tổng quan: Cho biết tên nút phụ đang gán cho thao tác.
        // Luồng xử lý: Game lấy nút phụ của role và đổi thành tên để hiển thị.
        public string ExtraLabel(ActionRole role) => TriggerName(extra[(int)role]);

        // Tổng quan: Chọn tên hiển thị cho một phím hoặc nút chuột.
        // Luồng xử lý: Game dùng tên viết tắt cho các nút chuột, dấu cộng khi chưa gán, SHIFT cho phím Shift trái và tên viết hoa cho các phím còn lại.
        public static string TriggerName(int trigger)
        {
            switch (trigger)
            {
                case LeftMouse:
                    return "LMB";
                case RightMouse:
                    return "RMB";
                case MiddleMouse:
                    return "MMB";
                case Mouse4:
                    return "M4";
                case Mouse5:
                    return "M5";
                case 0:
                    return "+";
                default:
                    return trigger == (int)Key.LeftShift ? "SHIFT" : ((Key)trigger).ToString().ToUpperInvariant();
            }
        }

        // Tổng quan: Kiểm tra trạng thái của một nút chuột.
        // Luồng xử lý: Nếu không có chuột hoặc trigger không ứng với nút được hỗ trợ, game coi nút không được bấm. Nếu có, game ghi nhận nút đang giữ, vừa bấm hoặc vừa thả trong khung hình hiện tại.
        static ButtonControlState MouseButton(int trigger)
        {
            var mouse = Mouse.current;
            if (mouse == null)
                return default;
            var button = trigger == LeftMouse ? mouse.leftButton : trigger == RightMouse ? mouse.rightButton : trigger == MiddleMouse ? mouse.middleButton : trigger == Mouse4 ? mouse.backButton : trigger == Mouse5 ? mouse.forwardButton : null;
            return button == null ? default : new ButtonControlState
            {
                held = button.isPressed,
                pressed = button.wasPressedThisFrame,
                released = button.wasReleasedThisFrame
            };
        }

        // Tổng quan: Kiểm tra trạng thái của một phím hoặc nút chuột.
        // Luồng xử lý: Nếu trigger chưa được gán, thiết bị không có hoặc phím không hợp lệ, game báo không được bấm. Nếu hợp lệ, game kiểm tra đang giữ khi kind là 0, vừa bấm khi kind là 1 và vừa thả với các giá trị còn lại.
        static bool State(int trigger, int kind)
        {
            if (trigger == 0)
                return false;
            if (trigger < 0)
            {
                var state = MouseButton(trigger);
                return kind == 0 ? state.held : kind == 1 ? state.pressed : state.released;
            }

            var keyboard = ActiveKeyboard;
            if (keyboard == null)
                return false;
            var key = (Key)trigger;
            if (!Enum.IsDefined(typeof(Key), key) || key == Key.None)
                return false;
            var button = keyboard[key];
            return kind == 0 ? button.isPressed : kind == 1 ? button.wasPressedThisFrame : button.wasReleasedThisFrame;
        }

        // Tổng quan: Kiểm tra trạng thái của thao tác theo cả nút chính và nút phụ.
        // Luồng xử lý: Game xét hai nút gán cho role theo kind; chỉ cần một nút đạt trạng thái cần kiểm tra thì báo đạt.
        bool State(ActionRole role, int kind) => State(keys[(int)role], kind) || State(extra[(int)role], kind);

        // Tổng quan: Kiểm tra người chơi có đang giữ nút của thao tác không.
        // Luồng xử lý: Game xét cả nút chính và phụ của role để biết có nút nào đang được giữ.
        public bool Held(ActionRole role) => State(role, 0);

        // Tổng quan: Kiểm tra người chơi có vừa bấm nút của thao tác không.
        // Luồng xử lý: Game xét cả nút chính và phụ của role để biết có nút nào vừa được bấm trong khung hình này.
        public bool Pressed(ActionRole role) => State(role, 1);

        // Tổng quan: Kiểm tra thao tác có gán nút chuột không.
        // Luồng xử lý: Nếu nút chính hoặc nút phụ của role là nút chuột, game báo thao tác có dùng chuột.
        public bool UsesMouse(ActionRole role) => keys[(int)role] < 0 || extra[(int)role] < 0;

        // Tổng quan: Đưa các nút điều khiển về mặc định.
        // Luồng xử lý: Game sao chép các nút mặc định vào nút chính và để trống toàn bộ nút phụ.
        public void Reset()
        {
            keys = (int[])Defaults.Clone();
            extra = new int[Defaults.Length];
        }

        // Tổng quan: Đổi nút chính của một thao tác sang phím bàn phím.
        // Luồng xử lý: Game chuyển role và key sang bước kiểm tra, gán nút chính và lưu nếu hợp lệ.
        public void Rebind(ActionRole role, Key key) => Rebind(role, (int)key, false);

        // Tổng quan: Đổi và lưu nút chính hoặc nút phụ của một thao tác.
        // Luồng xử lý: Game từ chối Space cho thao tác khác tương tác, nút chính để trống, Escape và các mã ngoài phạm vi được chấp nhận. Nếu hợp lệ, game gán trigger vào nút chính hoặc phụ theo alternate rồi lưu cài đặt.
        public void Rebind(ActionRole role, int trigger, bool alternate)
        {
            if ((trigger == (int)Key.Space && role != ActionRole.Interact) || (trigger == 0 && !alternate) || trigger == (int)Key.Escape || trigger > 0 && !Enum.IsDefined(typeof(Key), trigger) || trigger < Mouse5)
                return;
            if (alternate)
                extra[(int)role] = trigger;
            else
                keys[(int)role] = trigger;
            Save();
        }

        // Tổng quan: Đọc cài đặt điều khiển đã lưu hoặc dùng mặc định.
        // Luồng xử lý: Game chuẩn bị sẵn nút mặc định, rồi đọc tệp nếu có và kiểm tra số lượng cùng các nút được lưu. Nếu thiếu tệp, dữ liệu không hợp lệ hoặc đọc gặp lỗi, game dùng mặc định; lỗi đọc cũng được ghi cảnh báo.
        public static RealtimeBindings Load()
        {
            var fallback = new RealtimeBindings();
            fallback.Reset();
            try
            {
                if (!File.Exists(PathName))
                    return fallback;
                var data = JsonUtility.FromJson<RealtimeBindings>(File.ReadAllText(PathName));
                if (data?.keys == null || data.keys.Length != Defaults.Length || data.extra == null || data.extra.Length != Defaults.Length)
                    return fallback;
                foreach (int trigger in data.keys)
                    if (trigger == 0 || trigger == (int)Key.Escape || trigger < Mouse5 || trigger > 0 && !Enum.IsDefined(typeof(Key), trigger))
                        return fallback;
                foreach (int trigger in data.extra)
                    if (trigger == (int)Key.Escape || trigger < Mouse5 || trigger > 0 && !Enum.IsDefined(typeof(Key), trigger))
                        return fallback;
                return data;
            }
            catch (Exception e)
            {
                Debug.LogWarning("Could not load controls; defaults restored. " + e.Message);
                return fallback;
            }
        }

        // Tổng quan: Lưu cài đặt điều khiển hiện tại.
        // Luồng xử lý: Game tạo thư mục lưu nếu cần, ghi vào tệp tạm rồi thay tệp cũ hoặc đưa tệp mới vào vị trí lưu. Nếu gặp lỗi, game ghi cảnh báo.
        public void Save()
        {
            try
            {
                Directory.CreateDirectory(Application.persistentDataPath);
                string temp = PathName + ".tmp";
                File.WriteAllText(temp, JsonUtility.ToJson(this, true));
                if (File.Exists(PathName))
                    File.Replace(temp, PathName, null);
                else
                    File.Move(temp, PathName);
            }
            catch (Exception e)
            {
                Debug.LogWarning("Could not save controls. " + e.Message);
            }
        }
    }
}
