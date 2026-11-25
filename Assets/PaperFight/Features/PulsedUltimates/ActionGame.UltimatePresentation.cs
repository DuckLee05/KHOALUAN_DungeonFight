// ============================================================================
// CHỨC NĂNG: HIỆU ỨNG KHI NGƯỜI CHƠI TUNG CHIÊU BOSS
// ============================================================================
using PaperFight.Realtime;
using UnityEngine;
using UnityEngine.UI;

namespace PaperFight.Unity
{
    public sealed partial class ActionGame
    {
        // ---------------- KHAI BÁO VÀ DỮ LIỆU CẦN DÙNG ----------------
        float pulsedUltimateZoom = 1, bossBurstAge, bossBurstLife, bossBlink;
        V2 bossBurstPosition;
        bool bossBurstIsCharge;
        int bossBurstSeed;
        PulsedUltimateBurstGraphic bossBurst;
        Material heroPowerOutline;

        // ---------------- GIAO DIỆN, ÂM THANH VÀ HIỆU ỨNG ----------------
        // Tổng quan: Phát cụm tia sáng khi lấy đà, sau đó lóe và rung theo từng nhịp.
        // Gọi PushDamageShake trong ActionGame.DamageShake.cs.
        void ShowPulsedUltimateMoment(ArenaEvent e)
        {
            bool pulse = e.Signal == ArenaSignal.UltimatePulse;
            bossBurstAge = 0;
            bossBurstIsCharge = !pulse;
            bossBurstLife = pulse ? .27f : ArenaBattle.UltimateWindup;
            bossBurstSeed++;
            bossBurstPosition = e.Position;
            bossBlink = pulse ? .20f : .15f;
            if (pulse)
                PushDamageShake();
        }

        // Tổng quan: Zoom cả khu vực trận nhẹ vào player khi tung chiêu.
        // Luồng xử lý: Dùng thời gian thật để camera tiến và lùi mượt trong khi thế giới chậm.
        void RenderPulsedUltimateCamera()
        {
            float target = battle.UltimateWindingUp ? 1.25f :
                battle.HasUltimateMotion ? 1.15f + .025f * (bossBlink / .20f) : 1;
            pulsedUltimateZoom = Mathf.MoveTowards(pulsedUltimateZoom, target, Time.unscaledDeltaTime * .57f);
            board.localScale = new Vector3(pulsedUltimateZoom, pulsedUltimateZoom, 1);
            PlaceArenaCamera();
        }

        // Tổng quan: Giữ điểm giữa màn hình cố định khi đổi tỷ lệ và cộng độ rung.
        // Dùng từ ActionGame.ActorRendering.cs và ActionGame.DamageShake.cs.
        void PlaceArenaCamera()
        {
            var center = new Vector2(960, -540);
            board.anchoredPosition = center + (cameraBasePosition - center) * pulsedUltimateZoom + damageShakeOffset;
        }

        // Tổng quan: Làm nổi viền thân player khi sẵn sàng hoặc khi phát một nhịp.
        // Luồng xử lý: Khi nạp đầy, viền trắng lên xuống rõ theo nhịp thở. Mỗi nhịp tấn công lóe vàng trắng rồi dịu đi.
        // Gọi Place và ScreenPoint trong ActionGame.WorldViewTools.cs.
        void RenderUltimatePresentation()
        {
            bool ready = battle.UltimateReady;
            float flash = Mathf.Clamp01(bossBlink / .20f);
            var tint = flash > 0
                ? new Color(1f, .94f, .67f, flash * .96f)
                : new Color(1, 1, 1, ready ? Mathf.SmoothStep(.1f, 1, Mathf.Clamp01(.71f + .63f * Mathf.Cos(Time.unscaledTime * 5.2f))) : 0);
            UpdatePowerOutline(tint);
            bossBlink = Mathf.Max(0, bossBlink - playerDelta);

            if (!bossBurst && bossBurstAge < bossBurstLife)
            {
                var host = UiFactory.Rect("Ultimate rays", fxBodyLayer, 0, 0, 1500, 1500);
                host.pivot = new Vector2(.5f, .5f);
                bossBurst = host.gameObject.AddComponent<PulsedUltimateBurstGraphic>();
                bossBurst.raycastTarget = false;
            }
            if (bossBurst)
            {
                bossBurst.gameObject.SetActive(bossBurstAge < bossBurstLife);
                if (bossBurst.gameObject.activeSelf)
                {
                    Place(bossBurst.rectTransform, ScreenPoint(bossBurstPosition));
                    bossBurst.Progress = bossBurstAge / bossBurstLife;
                    bossBurst.Charging = bossBurstIsCharge;
                    bossBurst.Pattern = bossBurstSeed;
                    bossBurst.SetVerticesDirty();
                }
            }
            bossBurstAge += playerDelta;
        }

        // Tổng quan: Shader lấy mép alpha và tô trắng thật trên hình thân hiện tại.
        // Chỉ gắn vật liệu lên hero. Shader đọc đúng khung sprite đang hiển thị.
        void UpdatePowerOutline(Color tint)
        {
            if (!hero)
                return;
            if (tint.a <= 0)
            {
                if (heroPowerOutline && hero.material == heroPowerOutline)
                    hero.material = null;
                return;
            }
            if (!heroPowerOutline)
            {
                var shader = Resources.Load<Shader>("Realtime/VFX/HeroReadyOutline");
                if (!shader)
                    return;
                heroPowerOutline = new Material(shader);
            }
            heroPowerOutline.SetColor("_RimTint", tint);
            var frame = hero.sprite.rect;
            var tex = hero.sprite.texture;
            heroPowerOutline.SetVector("_FrameUV",
                new Vector4(frame.xMin / tex.width, frame.yMin / tex.height, frame.xMax / tex.width, frame.yMax / tex.height));
            if (hero.material != heroPowerOutline)
                hero.material = heroPowerOutline;
        }

        // Tổng quan: Dọn lớp ánh sáng và trả camera về góc bình thường khi đổi phòng hay chết.
        void ResetUltimatePresentation()
        {
            pulsedUltimateZoom = 1;
            bossBlink = bossBurstAge = bossBurstLife = 0;
            if (board)
                board.localScale = Vector3.one;
            if (bossBurst)
                bossBurst.gameObject.SetActive(false);
            UpdatePowerOutline(Color.clear);
            if (playerDirectionGraphic) playerDirectionGraphic.gameObject.SetActive(false);
        }
    }

    [RequireComponent(typeof(CanvasRenderer))]
    public sealed class PulsedUltimateBurstGraphic : MaskableGraphic
    {
        public float Progress;
        public bool Charging;
        public int Pattern;

        // Tổng quan: Phủ thân bằng một quầng sáng và phát tia mảnh, thẳng từ tâm.
        // Luồng xử lý: Mỗi lượt có góc và độ dài khác nhau. Tia bung gần như tức thì,
        // giữ nguyên hướng và độ dài khi tan. Nhịp trúng chỉ lóe một quầng nhỏ.
        protected override void OnPopulateMesh(VertexHelper vh)
        {
            vh.Clear();
            float opacity = 1 - Mathf.SmoothStep(0, 1, Mathf.InverseLerp(Charging ? .47f : .08f, 1, Progress));
            float glare = opacity * Mathf.Lerp(1, .84f, Progress);
            DrawHalo(vh, Charging ? 112 : 19, Charging ? 208 : 73, Charging ? opacity : glare);
            int count = Charging ? 30 : 13;
            for (int i = 0; i < count; i++)
            {
                uint seed = (uint)(Pattern * 131 + i * 43);
                float length = Noise(seed);
                float angle = (i + .28f * Noise(seed + 19)) * Mathf.PI * 2 / count + Pattern * .41f;
                var direction = new Vector2(Mathf.Cos(angle), Mathf.Sin(angle));
                float reach = Charging ? Mathf.Lerp(115, 685, length * length) : Mathf.Lerp(34, 183, length);
                float intensity = opacity * Mathf.Lerp(.32f, .96f, Noise(seed + 31));
                Ray(vh, direction, reach, .47f + Noise(seed + 6) * .78f, intensity);

                float travel = reach * Mathf.Lerp(.16f, 1.04f, Progress) * (.35f + .65f * Noise(seed + 9));
                var spark = direction * travel;
                float width = 1.1f + 2.3f * Noise(seed + 22);
                InkMesh.Quad(vh, spark - Vector2.right * width, spark + Vector2.up * width,
                    spark + Vector2.right * width, spark - Vector2.up * width,
                    new Color(1, .90f, .54f, intensity * (1 - Progress)));
            }
        }

        // Tổng quan: Tô lõi trắng phủ nhân vật rồi tán dần ánh vàng ở viền.
        static void DrawHalo(VertexHelper vh, float inner, float outer, float alpha)
        {
            const int steps = 40;
            for (int i = 0; i < steps; i++)
            {
                float a = 2 * Mathf.PI * i / steps;
                float b = 2 * Mathf.PI * (i + 1) / steps;
                var p = new Vector2(Mathf.Cos(a), Mathf.Sin(a));
                var q = new Vector2(Mathf.Cos(b), Mathf.Sin(b));
                int k = vh.currentVertCount;
                vh.AddVert(Vector2.zero, new Color(1, 1, .96f, alpha), Vector2.zero);
                vh.AddVert(p * inner, new Color(1, .99f, .91f, alpha), Vector2.zero);
                vh.AddVert(q * inner, new Color(1, .99f, .91f, alpha), Vector2.zero);
                vh.AddVert(q * outer, new Color(1, .76f, .28f, 0), Vector2.zero);
                vh.AddVert(p * outer, new Color(1, .76f, .28f, 0), Vector2.zero);
                vh.AddTriangle(k, k + 1, k + 2);
                vh.AddTriangle(k + 1, k + 4, k + 3);
                vh.AddTriangle(k + 1, k + 3, k + 2);
            }
        }

        // Tổng quan: Vẽ tia có gốc ở tâm, lõi hẹp và đầu nhọn tản sáng.
        static void Ray(VertexHelper vh, Vector2 direction, float reach, float width, float alpha)
        {
            var across = new Vector2(-direction.y, direction.x) * width;
            int k = vh.currentVertCount;
            vh.AddVert(Vector2.zero, new Color(1, 1, .91f, alpha), Vector2.zero);
            vh.AddVert(direction * (reach * .39f) + across, new Color(1, .98f, .83f, alpha), Vector2.zero);
            vh.AddVert(direction * reach, new Color(1, .95f, .74f, alpha * .14f), Vector2.zero);
            vh.AddVert(direction * (reach * .39f) - across, new Color(1, .98f, .83f, alpha), Vector2.zero);
            vh.AddTriangle(k, k + 1, k + 3);
            vh.AddTriangle(k + 1, k + 2, k + 3);
        }

        // Tổng quan: Sinh các tỷ lệ khác nhau từ mã lượt để tia không nhảy hình giữa các khung.
        static float Noise(uint seed)
        {
            unchecked
            {
                seed = (seed ^ 61u) ^ (seed >> 16);
                seed *= 9u;
                seed ^= seed >> 4;
                seed *= 0x27d4eb2du;
                seed ^= seed >> 15;
                return (seed & 65535u) / 65535f;
            }
        }
    }
}
