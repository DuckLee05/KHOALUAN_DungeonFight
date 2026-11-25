// ============================================================================
// CHỨC NĂNG: QUÁI VÀ ĐỢT QUÁI
// ============================================================================

using System;
using System.Collections.Generic;
using PaperFight.Realtime;
using UnityEngine;
using UnityEngine.UI;

namespace PaperFight.Unity
{
    public static class EnemyAnimationBank
    {

        // ---------------- KHAI BÁO VÀ DỮ LIỆU CẦN DÙNG ----------------
        [Serializable]
        public sealed class Frame
        {
            public int x, y, width, height;
            public float footX;
        }

        [Serializable]
        public sealed class Sheet
        {
            public int rows, referenceHeight;
            public Frame[] frames;
        }

        public sealed class Clip
        {
            public Sheet Data;
            public Sprite[] Sprites;
        }

        static readonly Dictionary<EnemyKind, Clip> cache = new Dictionary<EnemyKind, Clip>();


        // ---------------- ĐIỀU KIỆN VÀ XỬ LÝ CHÍNH ----------------
        // Tổng quan: Xóa các hình chuyển động của quái đã lưu khi khởi tạo lại môi trường chạy.
        // Luồng xử lý: Game làm trống cache để những lần cần hình sau đó lấy lại dữ liệu.
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void Reset() => cache.Clear();

        // Tổng quan: Lấy bộ hình chuyển động của một loại quái.
        // Luồng xử lý: Nếu bộ hình của kind đã lưu và hình đầu cùng ảnh gốc vẫn còn, game dùng lại bộ đó; nếu không, game bỏ dữ liệu cũ. Game tìm ảnh và thông tin từng khung hình; thiếu một trong hai thì không có bộ hình. Khi có đủ, game cắt ảnh thành các hình theo thông tin đã lưu, đặt điểm chân và giữ lại bộ hình để dùng sau.
        public static Clip Get(EnemyKind kind)
        {
            if (cache.TryGetValue(kind, out var clip))
            {
                if (clip.Sprites.Length > 0 && clip.Sprites[0] && clip.Sprites[0].texture)
                    return clip;
                cache.Remove(kind);
            }

            string path = "Realtime/Enemies/Sketch/" + kind;
            var texture = Resources.Load<Texture2D>(path + "-sheet");
            var metadata = Resources.Load<TextAsset>(path + "-frames");
            if (!texture || !metadata)
                return null;
            var data = JsonUtility.FromJson<Sheet>(metadata.text);
            clip = new Clip
            {
                Data = data,
                Sprites = new Sprite[data.frames.Length]
            };
            for (int i = 0; i < clip.Sprites.Length; i++)
            {
                var f = data.frames[i];
                clip.Sprites[i] = Sprite.Create(texture, new Rect(f.x, f.y, f.width, f.height), new Vector2(f.footX / f.width, 0), 100);
                clip.Sprites[i].name = kind + " frame " + i;
            }

            cache[kind] = clip;
            return clip;
        }

        // Tổng quan: Chọn hàng hình tấn công tương ứng với đòn boss.
        // Luồng xử lý: Game xếp WingCleave, FeatherDrive và GalePierce vào hàng 2; PrismBeam vào hàng 3; StarRain và OrbitShards vào hàng 4; các đòn còn lại dùng hàng 5.
        public static int AttackRow(BossAttack attack) => attack == BossAttack.WingCleave || attack == BossAttack.FeatherDrive || attack == BossAttack.GalePierce ? 2 : attack == BossAttack.PrismBeam ? 3 : attack == BossAttack.StarRain || attack == BossAttack.OrbitShards ? 4 : 5;

        // Tổng quan: Chọn hình hiện tại của quái theo trạng thái chiến đấu và di chuyển.
        // Luồng xử lý: Nếu foe đang dùng chiêu đặc biệt, game chọn hình theo lúc chuẩn bị, đang bay hoặc giai đoạn còn lại. Nếu không, game lần lượt xét đang lao, vừa đánh hoặc chuẩn bị đánh; boss dùng hàng hình theo đòn tương ứng. Khi không ở các trạng thái đó, game đổi hình đứng yên hoặc chạy theo moving và clock.
        public static int FrameIndex(Foe foe, bool moving, float clock)
        {
            if (foe.Special != BossSpecial.None)
                return (foe.Special == BossSpecial.SkyDive ? 2 : 2) * 4 + (foe.Winding ? 1 : foe.SpecialFlight > 0 ? 2 : 3);
            int row = foe.IsBoss ? AttackRow(foe.AttackPoseTime > 0 ? foe.LastBossSkill : foe.BossSkill) : 2;
            if (foe.LungeTime > 0)
                return row * 4 + 2;
            if (foe.AttackPoseTime > 0)
                return row * 4 + (foe.AttackPoseTime > .11f ? 2 : 3);
            if (foe.Winding)
                return row * 4 + (foe.SwingStarted ? 2 : foe.GroundProgress < .45f ? 0 : 1);
            return (moving ? 4 : 0) + Mathf.FloorToInt(clock * (moving ? 9 : 3)) % 4;
        }

        // Tổng quan: Đặt hình, kích thước và hướng nhìn của quái lên hình đang hiển thị.
        // Luồng xử lý: Game lấy bộ hình của kind; nếu không có thì dừng. Nếu có, game giữ index trong phạm vi hình, chọn hình đó và tính kích thước theo diameter; sau đó đặt chân tại feet, lật hình nếu left được chọn và chỉnh lại màu cùng hướng xoay.
        public static void Apply(Image body, EnemyKind kind, int index, float diameter, Vector2 feet, bool left)
        {
            var clip = Get(kind);
            if (clip == null)
                return;
            index = Mathf.Clamp(index, 0, clip.Sprites.Length - 1);
            var f = clip.Data.frames[index];
            float scale = diameter / clip.Data.referenceHeight;
            if (body.sprite != clip.Sprites[index])
                body.sprite = clip.Sprites[index];
            if (body.color != Color.white)
                body.color = Color.white;
            if (body.preserveAspect)
                body.preserveAspect = false;
            var rt = body.rectTransform;
            var pivot = new Vector2(f.footX / f.width, 0);
            var size = new Vector2(f.width * scale, f.height * scale);
            var point = new Vector2(feet.x, -feet.y);
            var facing = new Vector3(left ? -1 : 1, 1, 1);
            if (rt.pivot != pivot)
                rt.pivot = pivot;
            if (rt.sizeDelta != size)
                rt.sizeDelta = size;
            if (rt.anchoredPosition != point)
                rt.anchoredPosition = point;
            if (rt.localScale != facing)
                rt.localScale = facing;
            if (rt.localRotation != Quaternion.identity)
                rt.localRotation = Quaternion.identity;
        }
    }
}
