// ============================================================================
// CHỨC NĂNG: VÙNG TẤN CÔNG VÀ ĐẠN CỦA QUÁI
// ============================================================================

using System.Collections.Generic;
using PaperFight.Realtime;
using UnityEngine;
using UnityEngine.UI;

namespace PaperFight.Unity
{
    public sealed partial class ActionGame
    {

        // ---------------- KHAI BÁO VÀ DỮ LIỆU CẦN DÙNG ----------------
        GroundCastGraphic groundCastGraphic;

        EnemySpellGraphic enemySpellGraphic, enemyGroundGraphic;

        readonly Image[] bossPhantoms = new Image[12];


        // ---------------- ĐIỀU KIỆN VÀ XỬ LÝ CHÍNH ----------------
        // Tổng quan: Tạo một lớp hiển thị hiệu ứng đòn.
        // Luồng xử lý: Game đặt lớp trong parent, chọn chỉ vẽ phần mặt đất theo groundOnly, đặt kích thước sử dụng và không để lớp cản thao tác.
        // Gọi Rect trong UiFactory.cs.
        EnemySpellGraphic CreateSpellGraphic(Transform parent, string name, bool groundOnly)
        {
            var host = UiFactory.Rect(name, parent, 0, 0, 1920, 1080);
            var graphic = host.gameObject.AddComponent<EnemySpellGraphic>();
            graphic.GroundOnly = groundOnly;
            graphic.Unit = Unit;
            graphic.raycastTarget = false;
            return graphic;
        }

        // Tổng quan: Bật, ẩn hoặc cập nhật một lớp hiệu ứng đòn.
        // Luồng xử lý: Game hiện graphic theo visible; nếu đang hiện, game đưa thông tin trận và vị trí khu vực hiện tại vào rồi yêu cầu vẽ lại.
        void UpdateSpellGraphic(EnemySpellGraphic graphic, bool visible)
        {
            graphic.gameObject.SetActive(visible);
            if (!visible)
                return;
            graphic.Battle = battle;
            graphic.Origin = sceneOrigin;
            graphic.SetVerticesDirty();
        }


        // ---------------- GIAO DIỆN, ÂM THANH VÀ HIỆU ỨNG ----------------
        // Tổng quan: Chuẩn bị các lớp hiển thị vùng báo đòn và hiệu ứng trong trận.
        // Luồng xử lý: Game tạo lớp báo đòn trên mặt đất phía sau nhân vật, lớp hiệu ứng mặt đất và lớp hiệu ứng đã tung; các lớp này không cản thao tác của người chơi.
        // Gọi Rect trong UiFactory.cs.
        void BuildCombatHelpers()
        {
            var groundHost = UiFactory.Rect("Ground spell previews", board, 0, 0, 1920, 1080);
            groundHost.SetSiblingIndex(actors.GetSiblingIndex());
            groundCastGraphic = groundHost.gameObject.AddComponent<GroundCastGraphic>();
            groundCastGraphic.raycastTarget = false;
            groundCastGraphic.Unit = Unit;
            enemyGroundGraphic = CreateSpellGraphic(groundHost, "Ground impacts", true);
            enemySpellGraphic = CreateSpellGraphic(board, "Released spells", false);
            enemySpellGraphic.transform.SetSiblingIndex(arenaFx.GetSiblingIndex() + 1);
        }

        // Tổng quan: Cập nhật các lớp báo đòn, hiệu ứng và hình chim của sức mạnh boss.
        // Luồng xử lý: Nếu lớp báo đòn chưa có, game dừng. Khi đang hiển thị trận, game bật lớp báo đòn và cập nhật theo trận hiện tại; các lớp hiệu ứng được bật khi có hiệu ứng hoặc quái đang chờ xuất hiện phù hợp. Sau đó game cập nhật các hình chim của đòn lao thuộc phía người chơi.
        void RenderCombatHelpers()
        {
            if (!groundCastGraphic)
                return;

            bool visible = page == Page.Battle && battle != null && board.gameObject.activeInHierarchy;
            groundCastGraphic.gameObject.SetActive(visible);
            bool hasSpells = visible && battle.EnemySpells.Count > 0;
            UpdateSpellGraphic(enemyGroundGraphic, hasSpells);
            UpdateSpellGraphic(enemySpellGraphic, hasSpells || visible && battle.SpawnDrops.Count > 0);

            if (visible)
            {
                groundCastGraphic.Battle = battle;
                groundCastGraphic.Origin = sceneOrigin;
                groundCastGraphic.SetVerticesDirty();
            }

            RenderBossPhantoms(hasSpells);
        }

        // Tổng quan: Hiển thị hình chim của đòn lao thuộc phía người chơi.
        // Luồng xử lý: Khi visible, game tìm các hiệu ứng lao của người chơi, tạo hình nếu cần rồi đặt hình theo tiến độ bay, hướng và độ mờ của từng hiệu ứng. Các hình còn dư được ẩn đi; tối đa có 12 hình cùng lúc.
        // Gọi Apply trong EnemyAnimationBank.cs.
        // Gọi ScreenPoint trong ActionGame.WorldViewTools.cs.
        // Gọi Panel trong UiFactory.cs.
        void RenderBossPhantoms(bool visible)
        {
            int slot = 0;
            if (visible)
            {
                foreach (var effect in battle.EnemySpells)
                {
                    if (!effect.Friendly || effect.Kind != EnemySpellKind.Pounce || slot >= bossPhantoms.Length)
                        continue;
                    var pic = bossPhantoms[slot];
                    if (!pic)
                    {
                        pic = UiFactory.Panel("Player phantom bird", arenaFx, 0, 0, 100, 100, Color.white);
                        pic.raycastTarget = false;
                        bossPhantoms[slot] = pic;
                    }

                    pic.enabled = true;
                    var point = ScreenPoint(effect.Origin + effect.Aim * effect.Reach * Mathf.Clamp01(effect.Age / .32f));
                    EnemyAnimationBank.Apply(pic, EnemyKind.Boss, 10, Unit * 1.20f, point + new Vector2(0, Unit * .50f), effect.Aim.X < 0);
                    pic.color = new Color(.70f, .85f, 1, 1 - Mathf.Clamp01((effect.Age - .25f) / .17f));
                    slot++;
                }
            }

            for (int i = slot; i < bossPhantoms.Length; i++)
                if (bossPhantoms[i])
                    bossPhantoms[i].enabled = false;
        }
    }
}
