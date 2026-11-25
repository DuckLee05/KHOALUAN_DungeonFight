// ============================================================================
// CHỨC NĂNG: BÀI VÀ DÃY KỸ NĂNG
// ============================================================================

using System;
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
        bool skillLibraryOpen;


        // ---------------- GIAO DIỆN, ÂM THANH VÀ HIỆU ỨNG ----------------
        // Tổng quan: Vẽ danh sách thẻ kỹ năng có thể cuộn.
        // Luồng xử lý: Game tạo vùng xem và sắp skills thành các hàng năm thẻ. Nếu danh sách dài hơn vùng xem, người chơi có thể cuộn theo chiều dọc.
        // Gọi SkillCard trong ActionGame.SkillCard.cs.
        // Gọi Panel, Rect trong UiFactory.cs.
        void DrawSkillGrid(RectTransform panel, IReadOnlyList<Skill> skills, float x, float y, float width, float height)
        {
            var viewport = UiFactory.Panel("Card viewport", panel, x, y, width, height, new Color32(250, 247, 239, 255));
            viewport.gameObject.AddComponent<RectMask2D>();
            const int columns = 5;
            float cardWidth = (width - 90) / columns, cardHeight = cardWidth * 1.36f, rowHeight = cardHeight + 24;
            int rows = Mathf.CeilToInt(skills.Count / (float)columns);
            var content = UiFactory.Rect("Full skill cards", viewport.transform, 0, 0, width, Mathf.Max(height, rows * rowHeight + 18));
            var scroll = viewport.gameObject.AddComponent<ScrollRect>();
            scroll.viewport = viewport.rectTransform;
            scroll.content = content;
            scroll.horizontal = false;
            scroll.vertical = true;
            scroll.movementType = ScrollRect.MovementType.Clamped;
            scroll.scrollSensitivity = 170;
            for (int i = 0; i < skills.Count; i++)
            {
                float cardX = 18 + (i % columns) * (cardWidth + 14), cardY = 10 + (i / columns) * rowHeight;
                SkillCard(content, skills[i], cardX, cardY, cardWidth, cardHeight);
            }
        }

        // Tổng quan: Mở thư viện để xem các thẻ kỹ năng.
        // Luồng xử lý: Nếu đang đổi phím, game không mở. Nếu không, game tạm dừng, hiện đòn cơ bản cùng các kỹ năng người chơi trong một danh sách. Game thêm nút quay lại phần điều khiển.
        // Gọi ShowSettings trong ActionGame.Settings.cs.
        // Gọi Modal trong ActionGame.ScreenHelpers.cs.
        // Gọi Clear, Button trong UiFactory.cs.
        // Gọi BasicFor, ForPlayer trong SkillCatalog.cs.
        void ShowSkillLibrary()
        {
            if (rebindRole >= 0)
                return;
            settingsOpen = false;
            skillLibraryOpen = true;
            paused = true;
            UiFactory.Clear(overlay);
            var panel = Modal("SKILL LIBRARY", "", 1620, 980);
            var cards = Skills.Catalog().ToArray();
            DrawSkillGrid(panel, cards, 40, 138, 1540, 733);
            UiFactory.Button(panel, "BACK TO CONTROLS", 610, 897, 400, 58, () =>
            {
                settingsTab = 2;
                ShowSettings();
            });
        }
    }
}
