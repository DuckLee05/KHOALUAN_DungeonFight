// ============================================================================
// CHỨC NĂNG: SPRITE VÀ ĐIỂM NEO CHÂN NINJA
// ============================================================================
using System;
using UnityEngine;
using UnityEngine.UI;

namespace PaperFight.Unity
{
    public static class NinjaSprites
    {
        public const int Idle = 0, Glide = 8, Dash = 16, Fallen = 17;
        public const int ClothCount = 8;
        const string Resource = "Realtime/Hero/NinjaSheet";

        [Serializable] sealed class Frame
        {
            public int x, y, width, height;
            public float footX, footY;
        }

        [Serializable] sealed class Atlas
        {
            public int width, height;
            public float scale;
            public Frame[] frames;
        }

        static Sprite[] frames;
        static float[] scales;
        static Sprite portrait;

        // Tổng quan: Cắt hình theo bảng tọa độ. Điểm neo của mỗi tư thế
        // nằm tại chân trụ hoặc ngay dưới thân ở tư thế ngã.
        static void Load()
        {
            if (frames != null && frames[0])
                return;
            frames = new Sprite[Fallen + 1];
            scales = new float[frames.Length];
            LoadSheet("Realtime/Hero/NinjaIdleSheet", Idle, ClothCount);
            LoadSheet(Resource, Glide, ClothCount + 2);
        }

        // Tổng quan: Căn từng sheet về cùng tỷ lệ trong game, giữ điểm chân ổn định khi đổi tư thế.
        static void LoadSheet(string resource, int firstFrame, int expectedCount)
        {
            var image = Resources.Load<Texture2D>(resource);
            var file = Resources.Load<TextAsset>(resource + "-frames");
            if (!image || !file)
                throw new InvalidOperationException("Missing chibi sprites: " + resource);
            var atlas = JsonUtility.FromJson<Atlas>(file.text);
            if (atlas.frames.Length != expectedCount)
                throw new InvalidOperationException("Wrong frame count: " + resource);
            float sx = image.width / (float)atlas.width;
            float sy = image.height / (float)atlas.height;
            for (int i = 0; i < expectedCount; i++)
            {
                var f = atlas.frames[i];
                var rect = new Rect(f.x * sx, (atlas.height - f.y - f.height) * sy, f.width * sx, f.height * sy);
                var pivot = new Vector2(f.footX / f.width, f.footY / f.height);
                int slot = firstFrame + i;
                frames[slot] = Sprite.Create(image, rect, pivot, 100, 0, SpriteMeshType.FullRect);
                frames[slot].name = "Chibi pose " + slot;
                scales[slot] = atlas.scale / sy;
            }
        }

        // Tổng quan: Lấy hình ninja theo số khung trong bảng.
        public static Sprite Get(int index)
        {
            Load();
            return frames[index];
        }

        // Tổng quan: Lấy ảnh khuôn mặt từ chính bộ hình ninja cho thanh máu.
        public static Sprite Portrait()
        {
            if (portrait)
                return portrait;
            var pose = Get(Idle);
            var r = pose.rect;
            float side = Mathf.Min(r.width, r.height * .47f);
            var head = new Rect(r.x + (r.width - side) * .91f, r.yMax - side - r.height * .14f, side, side);
            portrait = Sprite.Create(pose.texture, head, new Vector2(.5f, .5f), 100);
            return portrait;
        }

        // Tổng quan: Đổi tư thế, giữ đúng tỷ lệ và điểm chân khi lật hướng.
        public static void Apply(Image target, int index, bool left)
        {
            var sprite = Get(index);
            float scale = scales[index];
            if (target.sprite != sprite || target.rectTransform.sizeDelta.x != sprite.rect.width * scale)
            {
                target.sprite = sprite;
                target.rectTransform.pivot = new Vector2(sprite.pivot.x / sprite.rect.width, sprite.pivot.y / sprite.rect.height);
                target.rectTransform.sizeDelta = new Vector2(sprite.rect.width * scale, sprite.rect.height * scale);
            }
            target.rectTransform.localScale = new Vector3(left ? -1 : 1, 1, 1);
        }
    }
}
