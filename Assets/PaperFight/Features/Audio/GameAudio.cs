// ============================================================================
// CHỨC NĂNG: ÂM NHẠC VÀ ÂM THANH
// ============================================================================

using System.Collections.Generic;
using UnityEngine;
using PaperFight.Realtime;

namespace PaperFight.Unity
{
    public sealed class GameAudio : MonoBehaviour
    {

        // ---------------- KHAI BÁO VÀ DỮ LIỆU CẦN DÙNG ----------------
        public const float WeaponVolume = .59f;

        public static GameAudio Current { get; private set; }

        AudioSource music, effects, worldEffects, preview;

        GamePreferences preferences;

        public string LastPreviewCue { get; private set; }

        public int PreviewPlayCount { get; private set; }

        readonly Dictionary<string, AudioClip> clips = new Dictionary<string, AudioClip>();


        // ---------------- ĐIỀU KIỆN VÀ XỬ LÝ CHÍNH ----------------
        // Tổng quan: Xóa phần âm thanh hiện tại đã ghi nhớ khi khởi tạo lại môi trường chạy.
        // Luồng xử lý: Game đặt Current về trạng thái chưa có.
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStatics() => Current = null;

        // Tổng quan: Bỏ thông tin âm thanh hiện tại khi phần âm thanh bị hủy.
        // Luồng xử lý: Nếu Current chính là phần đang bị hủy, game đặt Current về trạng thái chưa có.
        void OnDestroy()
        {
            if (Current == this)
                Current = null;
        }

        // Tổng quan: Chuẩn bị nhạc, hiệu ứng và mức âm lượng của game.
        // Luồng xử lý: Game lưu settings, tạo các nguồn phát nhạc, hiệu ứng thường, hiệu ứng trong trận và nghe thử. Sau đó game tải tiếng hiệu ứng, áp dụng âm lượng và bắt đầu nhạc menu.
        public void Initialize(GamePreferences settings)
        {
            Current = this;
            preferences = settings;
            music = gameObject.AddComponent<AudioSource>();
            music.playOnAwake = false;
            music.loop = true;
            music.spatialBlend = 0;
            effects = gameObject.AddComponent<AudioSource>();
            effects.playOnAwake = false;
            effects.spatialBlend = 0;
            worldEffects = gameObject.AddComponent<AudioSource>();
            worldEffects.playOnAwake = false;
            worldEffects.spatialBlend = 0;
            preview = gameObject.AddComponent<AudioSource>();
            preview.playOnAwake = false;
            preview.spatialBlend = 0;
            RefreshEffects();
            ApplyVolumes();
            PlayMusic("menu");
        }

        // Tổng quan: Áp dụng âm lượng theo cài đặt.
        // Luồng xử lý: Game nhân âm lượng tổng với mức nhạc cho nguồn nhạc và với mức hiệu ứng cho các nguồn hiệu ứng đang có.
        public void ApplyVolumes()
        {
            if (music)
                music.volume = preferences.Master * preferences.Music;
            if (effects)
                effects.volume = preferences.Master * preferences.Effects;
            if (worldEffects)
                worldEffects.volume = preferences.Master * preferences.Effects;
            if (preview)
                preview.volume = preferences.Master * preferences.Effects;
        }

        // Tổng quan: Tải lại danh sách âm thanh hiệu ứng.
        // Luồng xử lý: Game xóa danh sách tiếng đã lưu rồi lấy các âm thanh trong thư mục hiệu ứng và ghi lại theo tên.
        public void RefreshEffects()
        {
            clips.Clear();
            foreach (var clip in Resources.LoadAll<AudioClip>("Audio/Effects"))
                clips[clip.name] = clip;
        }

        // Tổng quan: Chọn và phát nhạc phù hợp.
        // Luồng xử lý: Nếu không có nguồn nhạc thì dừng. Game chọn nhạc boss khi name là boss, còn lại dùng nhạc thường; nếu đang dùng đúng bản đó thì giữ nguyên, nếu không thì đổi bản và phát hoặc dừng khi không tìm thấy nhạc.
        public void PlayMusic(string name)
        {
            if (!music)
                return;
            var clip = Resources.Load<AudioClip>("Audio/Music/" + (name == "boss" ? "boss_music" : "normal_music"));
            if (music.clip == clip)
                return;
            music.clip = clip;
            if (clip)
                music.Play();
            else
                music.Stop();
        }

        // Tổng quan: Phát một tiếng hiệu ứng.
        // Luồng xử lý: Game chọn nguồn âm thanh trong trận hoặc nguồn thường theo world. Nếu tìm thấy tiếng name và nguồn còn hoạt động, game phát một lần với gain được giữ trong khoảng từ 0 đến 2 để có thể nâng mức của các tiếng nhỏ.
        public void Effect(string name, bool world = false, float gain = 1f)
        {
            var source = world ? worldEffects : effects;
            if (source && clips.TryGetValue(name, out var clip) && clip)
                source.PlayOneShot(clip, Mathf.Clamp(gain, 0f, 2f));
        }

        // Tổng quan: Phát tiếng vũ khí của người chơi theo kỹ năng.
        // Luồng xử lý: Game chọn tiếng theo skillId; nếu có tiếng phù hợp, game phát với mức WeaponVolume là 0,59.
        // Gọi SkillCue trong SfxCatalog.cs.
        public void HeroWeapon(string skillId)
        {
            var cue = SfxCatalog.SkillCue(skillId);
            if (cue != null)
                Effect(cue, false, WeaponVolume);
        }

        // Tổng quan: Điều chỉnh độ cao tiếng của hiệu ứng trong trận.
        // Luồng xử lý: Nếu nguồn hiệu ứng trong trận còn hoạt động, game đặt mức theo scale và giữ trong khoảng từ 0,25 đến 1.
        public void WorldPitch(float scale)
        {
            if (worldEffects)
                worldEffects.pitch = Mathf.Clamp(scale, .25f, 1);
        }
    }
}
