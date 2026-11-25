// ============================================================================
// CHỨC NĂNG: GIAO DIỆN TRẬN ĐẤU
// ============================================================================

using System.Globalization;
using System;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem.UI;
using UnityEngine.InputSystem;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using PaperFight.Realtime;
using UnityEngine;
using UnityEngine.UI;

namespace PaperFight.Unity
{
    public sealed partial class ActionGame
    {

        // ---------------- KHAI BÁO VÀ DỮ LIỆU CẦN DÙNG ----------------
        Text hpText, shieldText, dashText,  poolText, ultimateText, helpText;

        readonly List<SlotView> slots = new List<SlotView>();

        Button[] hudMouseButtons;

        bool? hudInputLocked;

        readonly float[] slotBounce = new float[7];

        Text bossName;

        RectTransform hud;

        HealthBarView playerHealth, bossHealth;

        readonly Dictionary<Foe, HealthBarView> foeHealth = new Dictionary<Foe, HealthBarView>();

        readonly Dictionary<Foe, Text> foeIntents = new Dictionary<Foe, Text>();

        Sprite healthFillSprite;

        sealed class SlotView
        {

            // ---------------- KHAI BÁO VÀ DỮ LIỆU CẦN DÙNG ----------------
            public RectTransform Root;

            public Vector2 RestPosition;

            public Text Name, Key, Cooldown;

            public Image Panel, Bar, Back, ArtImage;

            public RectTransform Art;

            public string SkillId;
        }

        sealed class HealthBarView
        {

            // ---------------- KHAI BÁO VÀ DỮ LIỆU CẦN DÙNG ----------------
            public RectTransform Root;

            public Image Fill, Trail, ShieldTint;

            public Text Value;

            public float Shown = 1, Delay, Width, Height;

            public int Last = -1, LastMax = -1;
        }

        sealed class HealthLossInk
        {

            // ---------------- KHAI BÁO VÀ DỮ LIỆU CẦN DÙNG ----------------
            public Image Image;

            public float Age;
        }

        readonly List<HealthLossInk> healthLossActive = new List<HealthLossInk>();

        readonly Stack<HealthLossInk> healthLossPool = new Stack<HealthLossInk>();


        // ---------------- GIAO DIỆN, ÂM THANH VÀ HIỆU ỨNG ----------------
        // Tổng quan: Chuẩn bị giao diện theo dõi trận đấu.
        // Luồng xử lý: Game tạo thanh máu, chân dung, chữ giáp và lướt, số vàng, nút tạm dừng, thanh máu boss và bản đồ nhỏ. Game chọn hình chân dung có sẵn hoặc hình thay thế, rồi chuẩn bị các nút và lời nhắc để cập nhật trong trận.
        // Gọi MoneyReadout trong ActionGame.GoldHud.cs.
        // Gọi ShowRunMap trong ActionGame.Map.cs.
        // Gọi TogglePause trong ActionGame.Pause.cs.
        // Gọi ShowSprite trong ActionGame.Assets.cs.
        // Gọi Sprite trong RealtimeAssets.cs.
        // Gọi Rect, Fill, Panel, Label, InkPanelSkin trong UiFactory.cs.
        // Gọi BuildDeckButton trong ActionGame.SkillDeck.cs.
        void BuildHud()
        {
            hud = UiFactory.Rect("Floating HUD", root, 0, 0, 1920, 1080);
            UiFactory.Fill(hud);
            hud.gameObject.AddComponent<Canvas>();
            hud.gameObject.AddComponent<GraphicRaycaster>();
            healthFillSprite = CapsuleSprite();
            playerHealth = HealthBar("Player health", hud, 24, 22, 650, 175, true);
            hpText = playerHealth.Value;
            var portrait = NinjaSprites.Portrait();
            bool closeUpPortrait = true;
            var avatar = UiFactory.Panel("Avatar", playerHealth.Root, 16, 13, 145, 145, new Color32(228, 219, 199, 255));
            avatar.raycastTarget = false;
            avatar.sprite = circle;
            if (portrait)
            {
                avatar.gameObject.AddComponent<Mask>().showMaskGraphic = true;
                if (closeUpPortrait)
                    ShowSprite("Portrait art", avatar.transform, portrait, 0, 0, 145, 145);
                else
                    ShowSprite("Portrait art", avatar.transform, portrait, -145, -102, 344, 412);
            }
            else
                UiFactory.Label("Empty avatar", avatar.transform, "?", 15, 28, 115, 86, 48, Ink, TextAnchor.MiddleCenter);
            avatar.transform.SetAsFirstSibling();
            shieldText = UiFactory.Label("Shield", hud, "", 210, 155, 210, 34, 22, Ink);
            dashText = UiFactory.Label("Dash", hud, "", 434, 155, 230, 34, 22, Ink);
            poolText = UiFactory.Label("Pool", hud, "", 705, 70, 525, 36, 19, Ink, TextAnchor.MiddleCenter);
            BuildDeckButton(hud);
            var pause = UiFactory.Panel("Pause button", hud, 1790, 23, 92, 92, Color.white);
            pause.sprite = RealtimeAssets.Sprite("Realtime/UI/pause-button");
            pause.preserveAspect = true;
            var button = pause.gameObject.AddComponent<Button>();
            button.targetGraphic = pause;
            button.onClick.AddListener(TogglePause);
            var colors = button.colors;
            colors.highlightedColor = new Color(.8f, .8f, .8f);
            colors.pressedColor = new Color(.65f, .65f, .65f);
            button.colors = colors;
            moneyValue = MoneyReadout(hud, "Current money", 0, 1530, 26, 220, 88, true);
            helpText = UiFactory.Label("Controls", hud, "", 25, 400, 300, 80, 18, Ink);
            helpText.gameObject.SetActive(false);
            bossHealth = HealthBar("Boss health", hud, 352, 992, 850, 72, false);
            bossName = UiFactory.Label("Boss title", hud, "", 352, 946, 850, 43, 28, Ink, TextAnchor.MiddleCenter);
            bossHealth.Root.gameObject.SetActive(false);
            bossName.gameObject.SetActive(false);
            var map = UiFactory.Panel("Explored map button", hud, 25, 887, 230, 165, Color.white);
            var mapFrame = UiFactory.InkPanelSkin();
            if (mapFrame)
            {
                map.sprite = mapFrame;
                map.type = Image.Type.Sliced;
                map.color = new Color(1, 1, 1, .84f);
            }

            var viewport = UiFactory.Rect("Live minimap viewport", map.transform, 32, 27, 166, 88);
            viewport.gameObject.AddComponent<RectMask2D>();
            minimapContent = UiFactory.Rect("Live minimap", viewport, -24, -17, 214, 119);
            UiFactory.Label("Map label", map.transform, "MAP [M]", 0, 119, 230, 26, 18, Ink, TextAnchor.MiddleCenter);
            var mapButton = map.gameObject.AddComponent<Button>();
            mapButton.targetGraphic = map;
            mapButton.onClick.AddListener(ShowRunMap);
            interactionText = UiFactory.Label("Interaction prompt", hud, "", 745, 845, 430, 52, 24, Ink, TextAnchor.MiddleCenter);
            foreach (var graphic in hud.GetComponentsInChildren<Graphic>())
                graphic.raycastTarget = false;
            hudMouseButtons = hud.GetComponentsInChildren<Button>();
            hudInputLocked = null;
        }

        // Tổng quan: Tạo một thanh máu cho người chơi hoặc quái.
        // Luồng xử lý: Game dựng nền, phần máu hiện tại, phần máu giảm chậm, khung và số máu. Nếu portrait được chọn, game thêm lớp màu giáp cho thanh của người chơi.
        // Gọi Sprite trong RealtimeAssets.cs.
        // Gọi Rect, Panel, Label trong UiFactory.cs.
        HealthBarView HealthBar(string name, Transform parent, float x, float y, float width, float height, bool portrait)
        {
            var host = UiFactory.Rect(name, parent, x, y, width, height);
            float bx = portrait ? width * .244f : width * .023f, by = portrait ? height * .36f : height * .21f, bw = portrait ? width * .729f : width * .954f, bh = portrait ? height * .28f : height * .58f;
            var window = UiFactory.Panel("HP cavity", host, bx, by, bw, bh, new Color32(225, 222, 217, 255));
            window.raycastTarget = false;
            window.sprite = healthFillSprite;
            var trail = UiFactory.Panel("Lost health trail", host, bx, by, bw, bh, new Color32(242, 177, 172, 255));
            trail.raycastTarget = false;
            trail.sprite = healthFillSprite;
            trail.type = Image.Type.Filled;
            trail.fillMethod = Image.FillMethod.Horizontal;
            var fill = UiFactory.Panel("Current HP", host, bx, by, bw, bh, Red);
            fill.raycastTarget = false;
            fill.sprite = healthFillSprite;
            fill.type = Image.Type.Filled;
            fill.fillMethod = Image.FillMethod.Horizontal;
            Image shield = null;
            if (portrait)
            {
                shield = UiFactory.Panel("Shield blue HP filter", host, bx, by, bw, bh, new Color(.12f, .70f, 1, .18f));
                shield.raycastTarget = false;
                shield.sprite = healthFillSprite;
                shield.type = Image.Type.Filled;
                shield.fillMethod = Image.FillMethod.Horizontal;
                shield.enabled = false;
            }

            var frame = UiFactory.Panel("Ink health frame", host, 0, 0, width, height, Color.white);
            frame.raycastTarget = false;
            frame.sprite = RealtimeAssets.Sprite("Realtime/UI/" + (portrait ? "player-health-frame" : "health-frame"));
            var value = UiFactory.Label("HP value", host, "", bx, by, bw, bh, portrait ? 24 : height < 40 ? 13 : 25, Color.white, TextAnchor.MiddleCenter);
            var outline = value.gameObject.AddComponent<Outline>();
            outline.effectColor = Color.black;
            outline.effectDistance = new Vector2(1, -1);
            return new HealthBarView
            {
                Root = host,
                Fill = fill,
                Trail = trail,
                ShieldTint = shield,
                Value = value,
                Width = bw,
                Height = bh
            };
        }

        // Tổng quan: Tạo hình bo tròn dùng để tô thanh máu.
        // Luồng xử lý: Game tạo hình trắng dài có hai đầu tròn, phần ngoài hình trong suốt, rồi giữ hình đó để dùng trên thanh máu.
        Sprite CapsuleSprite()
        {
            var texture = new Texture2D(128, 16, TextureFormat.RGBA32, false);
            var pixels = new Color32[128 * 16];
            for (int y = 0; y < 16; y++)
                for (int x = 0; x < 128; x++)
                {
                    float cx = Mathf.Clamp(x + .5f, 8, 120);
                    pixels[y * 128 + x] = Vector2.Distance(new Vector2(x + .5f, y + .5f), new Vector2(cx, 8)) <= 8 ? Color.white : Color.clear;
                }

            texture.SetPixels32(pixels);
            texture.Apply();
            return Sprite.Create(texture, new Rect(0, 0, 128, 16), new Vector2(.5f, .5f), 100);
        }

        // Tổng quan: Cập nhật số và phần máu trên một thanh.
        // Luồng xử lý: Nếu value và max chưa đổi, game giữ nguyên. Lần đầu hiện, game đặt cả hai phần máu theo giá trị mới; khi máu giảm, phần vệt cũ được giữ một lúc và tạo hiệu ứng mực; khi máu tăng, mức vệt được cập nhật. Sau đó game cập nhật phần máu hiện tại và dòng số.
        void SetHealth(HealthBarView view, int value, int max)
        {
            if (view.Last == value && view.LastMax == max)
                return;
            float fraction = Mathf.Clamp01((float)value / max);
            if (view.Last < 0)
            {
                view.Shown = fraction;
                view.Trail.fillAmount = fraction;
            }
            else if (value < view.Last)
            {
                view.Shown = Mathf.Max(view.Shown, view.Fill.fillAmount);
                view.Delay = .18f;
                BeginHealthInk(view, fraction);
            }
            else if (value > view.Last)
                view.Shown = fraction;
            view.Fill.fillAmount = fraction;
            view.Value.text = value + " / " + max;
            view.Last = value;
            view.LastMax = max;
        }

        // Tổng quan: Cập nhật chuyển động phần máu giảm của các thanh đang có.
        // Luồng xử lý: Game lần lượt cập nhật thanh người chơi, boss và các thanh quái còn hình hiển thị.
        void AnimateHealth(float dt)
        {
            if (playerHealth != null)
                AnimateHealth(playerHealth, dt);
            if (bossHealth != null)
                AnimateHealth(bossHealth, dt);
            foreach (var view in foeHealth.Values)
                if (view.Root)
                    AnimateHealth(view, dt);
        }

        // Tổng quan: Cho phần máu giảm trên một thanh dần trở về mức hiện tại.
        // Luồng xử lý: Game giảm thời gian chờ; khi hết chờ, phần vệt di chuyển dần đến phần máu hiện tại rồi được cập nhật lên thanh.
        static void AnimateHealth(HealthBarView view, float dt)
        {
            view.Delay = Mathf.Max(0, view.Delay - dt);
            if (view.Delay <= 0)
                view.Shown = Mathf.MoveTowards(view.Shown, view.Fill.fillAmount, dt * 2.3f);
            view.Trail.fillAmount = view.Shown;
        }

        // Tổng quan: Tạo hiệu ứng mực tại chỗ máu vừa giảm trên thanh.
        // Luồng xử lý: Nếu không có ảnh hiệu ứng, game dừng. Nếu có, game lấy lại hoặc tạo hình mực, đặt tại mức fraction của thanh view rồi hiện để chạy hiệu ứng.
        // Gọi Sprite trong RealtimeAssets.cs.
        // Gọi Panel trong UiFactory.cs.
        void BeginHealthInk(HealthBarView view, float fraction)
        {
            var sprite = RealtimeAssets.Sprite("Realtime/UI/health-loss-ink");
            if (!sprite)
                return;
            var rt = view.Fill.rectTransform;
            float size = Mathf.Clamp(view.Height * 1.8f, 24, 85);
            var ink = healthLossPool.Count > 0 ? healthLossPool.Pop() : new HealthLossInk
            {
                Image = UiFactory.Panel("Health loss ink", hud, 0, 0, size, size, Color.white)
            };
            var image = ink.Image;
            ink.Age = 0;
            image.transform.SetParent(view.Root, false);
            image.transform.SetAsLastSibling();
            image.rectTransform.sizeDelta = new Vector2(size, size);
            image.rectTransform.anchoredPosition = new Vector2(rt.anchoredPosition.x + view.Width * fraction - size * .4f, rt.anchoredPosition.y + size * .2f);
            image.rectTransform.localScale = Vector3.one;
            image.color = Color.white;
            image.sprite = sprite;
            image.raycastTarget = false;
            image.preserveAspect = true;
            image.gameObject.SetActive(true);
            healthLossActive.Add(ink);
        }

        // Tổng quan: Cất một hình mực mất máu để dùng lại.
        // Luồng xử lý: Game ẩn hình tại index nếu còn tồn tại, đưa hình về khu vực giao diện chung rồi bỏ khỏi các hiệu ứng đang chạy.
        void ReturnHealthInk(int index)
        {
            var ink = healthLossActive[index];
            if (ink.Image)
            {
                ink.Image.gameObject.SetActive(false);
                ink.Image.transform.SetParent(hud, false);
                healthLossPool.Push(ink);
            }

            healthLossActive.RemoveAt(index);
        }

        // Tổng quan: Dọn các hình mực mất máu đang chạy.
        // Luồng xử lý: Game lần lượt cất từng hình đang hoạt động để có thể dùng lại.
        void ClearHealthLossInk()
        {
            for (int i = healthLossActive.Count - 1; i >= 0; i--)
                ReturnHealthInk(i);
        }

        // Tổng quan: Cập nhật các hình mực mất máu theo thời gian.
        // Luồng xử lý: Game tăng thời gian của từng hình, cho hình dịch chuyển, lớn dần và mờ đi. Khi hình không còn dùng được, phần chứa bị ẩn hoặc đã qua 0,32 giây, game thu hình lại.
        void UpdateHealthLossInk(float dt)
        {
            for (int i = healthLossActive.Count - 1; i >= 0; i--)
            {
                var ink = healthLossActive[i];
                ink.Age += dt;
                if (!ink.Image || !ink.Image.transform.parent.gameObject.activeInHierarchy || ink.Age >= .32f)
                {
                    ReturnHealthInk(i);
                    continue;
                }

                ink.Image.rectTransform.anchoredPosition += new Vector2(40, 55) * dt;
                ink.Image.rectTransform.localScale = Vector3.one * (1 + ink.Age * .8f);
                ink.Image.color = new Color(1, 1, 1, 1 - ink.Age / .32f);
            }
        }

        // Tổng quan: Chuẩn bị bốn ô kỹ năng trên giao diện trận.
        // Luồng xử lý: Game tạo ô đánh thường, hai ô dãy kỹ năng và ô chiêu cuối; game đặt tên phím phía trên cả bốn ô và ẩn tên cùng số hồi chiêu ở ba ô sau.
        // Gọi Rect, Fill trong UiFactory.cs.
        void BuildSkillBar()
        {
            skillBar = UiFactory.Rect("Circular skills", hud, 0, 0, 1920, 1080);
            UiFactory.Fill(skillBar);
            float[] xs =
            {
                1280,
                1430,
                1580,
                1740
            }, ys =
            {
                902,
                902,
                902,
                888
            };
            // Giữ chỉ số đòn thường cho điều khiển nhưng chỉ tạo ba ô nhìn thấy.
            slots.Add(default);
            for (int i = 1; i < 4; i++)
            {
                var slot = CreateSlot(skillBar, xs[i], ys[i], i == 3 ? 145 : 122);
                slots.Add(slot);
                slot.Name.gameObject.SetActive(false);
                slot.Cooldown.gameObject.SetActive(false);
            }

            ultimateText = slots[3].Cooldown;
        }

        // Tổng quan: Tạo một ô kỹ năng hình tròn.
        // Luồng xử lý: Game dựng nền, chỗ đặt hình kỹ năng, phần che hồi chiêu, khung, tên, số hồi và tên nút; sau đó giữ vị trí ban đầu để dùng cho chuyển động.
        // Gọi Sprite trong RealtimeAssets.cs.
        // Gọi Rect, Panel, Label trong UiFactory.cs.
        SlotView CreateSlot(Transform parent, float x, float y, float size)
        {
            var host = UiFactory.Rect("Skill circle", parent, x, y, size, size + 42);
            host.pivot = new Vector2(.5f, .5f);
            host.anchoredPosition += new Vector2(size * .5f, -(size + 42) * .5f);
            var back = UiFactory.Panel("Skill back", host, 0, 0, size, size, Color.white);
            back.sprite = circle;
            back.raycastTarget = false;
            var art = UiFactory.Rect("Skill illustration", host, size * .20f, size * .20f, size * .60f, size * .60f);
            var shade = UiFactory.Panel("Cooldown sweep", host, size * .07f, size * .07f, size * .86f, size * .86f, new Color(0, 0, 0, .48f));
            shade.sprite = circle;
            shade.type = Image.Type.Filled;
            shade.fillMethod = Image.FillMethod.Radial360;
            shade.fillClockwise = true;
            shade.raycastTarget = false;
            var frame = UiFactory.Panel("Ink skill ring", host, 0, 0, size, size, Color.white);
            frame.sprite = RealtimeAssets.Sprite("Realtime/UI/skill-ring");
            frame.raycastTarget = false;
            var label = UiFactory.Label("Skill name", host, "", -25, -31, size + 50, 28, 18, Ink, TextAnchor.MiddleCenter);
            var cd = UiFactory.Label("Skill cooldown", host, "", size * .17f, size * .30f, size * .66f, size * .4f, 26, Color.white, TextAnchor.MiddleCenter);
            var edge = cd.gameObject.AddComponent<Outline>();
            edge.effectColor = Color.black;
            edge.effectDistance = new Vector2(1, -1);
            var key = UiFactory.Label("Key above button", host, "", 0, -43, size, 37, 27, Ink, TextAnchor.MiddleCenter);
            key.fontStyle = FontStyle.Bold;
            return new SlotView
            {
                Root = host,
                RestPosition = host.anchoredPosition,
                Panel = frame,
                Bar = shade,
                Back = back,
                Art = art,
                Name = label,
                Cooldown = cd,
                Key = key
            };
        }

        // Tổng quan: Cập nhật thông tin giao diện trận theo trạng thái hiện tại.
        // Luồng xử lý: Game cập nhật máu, giáp, lướt và thanh boss hoặc quái đang có. Với bốn ô kỹ năng, game chọn lá đang dùng hoặc lá tiếp theo trong dãy, cập nhật hình, phím, màu, thời gian hồi và năng lượng chiêu cuối; cuối cùng game cập nhật bản đồ nhỏ.
        // Gọi IsPulsedUltimate trong UltimateSkills.cs.
        // Gọi Get trong EnemyAnimationBank.cs.
        // Gọi UpdateMinimap trong ActionGame.Map.cs.
        // Gọi Label trong RealtimeBindings.cs.
        // Gọi ShowSprite, DrawAssetPreview trong ActionGame.Assets.cs.
        // Gọi Sprite trong RealtimeAssets.cs.
        // Gọi Clear trong UiFactory.cs.
        // Gọi TierColor trong ActionGame.SkillDeck.cs.
        // Gọi GroupCards, ComboCardId, ComboCooldownDuration trong ArenaBattle.Combos.cs.
        // Gọi Get, BasicFor, Exists, BaseId trong SkillCatalog.cs.
        void RenderHud()
        {
            poolText.text = "";
            SetCombatHudInput();
            SetHealth(playerHealth, battle?.Hp ?? hp, maxHp);
            shieldText.text = "SHIELD " + (battle?.Shield ?? 0);
            dashText.text = battle != null && battle.DashCooldown > 0 ? "DASH " + battle.DashCooldown.ToString("0.0") + "s" : "DASH READY";
            playerHealth.ShieldTint.enabled = (battle?.Shield ?? runShield) > 0;
            playerHealth.ShieldTint.fillAmount = playerHealth.Fill.fillAmount;
            interactionText.text = "";
            var boss = battle?.Foes.FirstOrDefault(f => f.IsBoss && f.Hp > 0);
            bossHealth.Root.gameObject.SetActive(boss != null);
            bossName.gameObject.SetActive(boss != null);
            if (boss != null)
            {
                SetHealth(bossHealth, boss.Hp, boss.MaxHp);
                bossName.text = boss.Name;
            }

            foreach (var pair in foeHealth)
                SetHealth(pair.Value, pair.Key.Hp, pair.Key.MaxHp);
            for (int i = 1; i < 4; i++)
            {
                var cards = i == 1 || i == 2 ? battle?.GroupCards(i - 1) : null;
                Skill skill = i == 0 ? Skills.BasicFor() : i == 3 ? (ultimate == null ? null : Skills.Get(ultimate)) : cards?.FirstOrDefault();
                var slot = slots[i];
                slot.Key.text = bindings.Label(i == 0 ? ActionRole.Basic : i == 3 ? ActionRole.Ultimate : i == 1 ? ActionRole.Skill1 : ActionRole.Skill2);
                string signature = (i == 1 || i == 2 ? battle?.ComboCardId(i - 1) : null) ?? skill?.CopyId ?? "none";
                if (Skills.Exists(signature))
                    skill = Skills.Get(signature);
                if (slot.SkillId != signature)
                {
                    slot.SkillId = signature;
                    Sprite picture = Skills.Exists(signature) ? RealtimeAssets.SkillIcon(signature) : null;
                    if (picture)
                    {
                        if (!slot.ArtImage)
                        {
                            UiFactory.Clear(slot.Art);
                            slot.ArtImage = ShowSprite("Current skill portrait", slot.Art, picture, 0, 0, slot.Art.rect.width, slot.Art.rect.height);
                        }

                        slot.ArtImage.sprite = picture;
                        slot.ArtImage.enabled = true;
                    }
                    else
                    {
                        UiFactory.Clear(slot.Art);
                        slot.ArtImage = null;
                        if (Skills.Exists(signature))
                            DrawAssetPreview(slot.Art, "skill:" + signature, slot.Art.rect.width, slot.Art.rect.height);
                    }
                }

                slot.Back.color = i == 0 ? Color.white : skill == null ? new Color(.72f, .72f, .70f) : TierColor(skill);
                slot.Name.text = i == 0 ? "" : i == 3 ? skill?.UpgradedName(ForgeLevel(signature)) ?? "NO ULTIMATE" : skill == null ? "EMPTY CHAIN" : "SKILL " + i + " · " + cards.Length;
                float cd = battle == null ? 0 : i == 0 ? battle.BasicCooldown : i == 3 ? 0 : battle.ComboCooldowns[i - 1];
                float charge = (battle?.UltimateCharge ?? 0) / (battle?.UltimateChargeRequired ?? ArenaBattle.BaseUltimateCharge);
                float duration = i == 1 || i == 2 ? battle?.ComboCooldownDuration(i - 1) ?? 0 : skill?.Cooldown ?? 0;
                slot.Bar.fillAmount = skill == null ? 1 : i == 3 ? 1 - charge : cd > 0 ? Mathf.Clamp01(cd / Mathf.Max(.01f, duration)) : 0;
                slot.Cooldown.text = i == 3 ? (skill == null ? "" : charge >= 1 ? "READY" : Mathf.FloorToInt(charge * 100) + "%") : cd > 0 ? cd.ToString("0.0") : "";
            }

            UpdateMinimap();
        }

        // Tổng quan: Cập nhật chuyển động các ô kỹ năng trên giao diện.
        // Luồng xử lý: Game giảm thời gian nảy và nhấn của từng ô, rồi điều chỉnh kích thước và vị trí ô. Ô chiêu cuối cũng phập phồng khi có chiêu và năng lượng đạt ít nhất 100.
        void AnimateSkillHud(float dt)
        {
            for (int i = 1; i < slots.Count; i++)
            {
                slotBounce[i] = Mathf.Max(0, slotBounce[i] - dt);
                skillPress[i] = Mathf.Max(0, skillPress[i] - dt);
                float pop = slotBounce[i] > 0 ? .20f * Mathf.Sin((1 - slotBounce[i] / .42f) * Mathf.PI) : 0;
                float press = skillPress[i] > 0 ? Mathf.Sin(Mathf.PI * skillPress[i] / SkillPressDuration) : 0;
                float ready = i == 3 && battle != null && battle.UltimateReady ? .025f * Mathf.Sin(Time.unscaledTime * 8) : 0;
                slots[i].Root.localScale = Vector3.one * (1 + pop + ready - .14f * press);
                slots[i].Root.anchoredPosition = slots[i].RestPosition + Vector2.down * (7 * press);
            }
        }

        // Tổng quan: Bật hoặc khóa các nút giao diện trong lúc chiến đấu.
        // Luồng xử lý: Khi đang trong trận, không tạm dừng và chưa thể sửa bộ bài, game khóa các nút đang quản lý trừ nút tạm dừng. Khi điều kiện thay đổi, game cập nhật lại khả năng bấm của từng nút.
        void SetCombatHudInput()
        {
            bool locked = page == Page.Battle && !paused && !CanEditDeck;
            if (hudInputLocked == locked)
                return;
            hudInputLocked = locked;
            var tint = locked ? new Color(.52f, .52f, .52f) : Color.white;
            if (deckPortrait) deckPortrait.color = tint;
            if (deckPortraitRing) deckPortraitRing.color = tint;
            foreach (var button in hudMouseButtons)
            {
                bool allowed = !locked || button.name == "Pause button";
                button.interactable = allowed;
                button.targetGraphic.raycastTarget = allowed;
            }
        }
    }
}
