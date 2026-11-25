// ============================================================================
// CHỨC NĂNG: BOSS VÀ GIỚI THIỆU
// ============================================================================

using PaperFight.Realtime;
using System.Collections;
using System.Linq;
using System;
using UnityEngine.UI;
using UnityEngine;

namespace PaperFight.Unity
{
    public sealed partial class ActionGame
    {

        // ---------------- KHAI BÁO VÀ DỮ LIỆU CẦN DÙNG ----------------
        BossIntroView bossIntro;


        // ---------------- ĐIỀU KIỆN VÀ XỬ LÝ CHÍNH ----------------
        // Tổng quan: Bắt đầu giới thiệu boss nếu trận có boss còn sống.
        // Luồng xử lý: Game không bắt đầu nếu đang có cảnh khác, không có trận, trận đã thắng hoặc không tìm thấy boss sống. Nếu đủ điều kiện, game tạm dừng, tạo cảnh giới thiệu theo loại boss rồi bắt đầu phát.
        // Gọi Initialize trong BossIntroView.cs.
        // Gọi ClearCinematicLayer, NewCinematicLayer trong ActionGame.CinematicLayer.cs.
        // Gọi UpdateInteractionPrompt trong ActionGame.RoomInteractions.cs.
        void StartBossIntroIfNeeded()
        {
            if (cinematicActive || battle == null || battle.Won)
                return;
            var boss = battle.Foes.FirstOrDefault(f => f.IsBoss && f.Hp > 0);
            if (boss == null)
                return;
            int version = ++cinematicVersion;
            var encounter = battle;
            cinematicActive = true;
            paused = true;
            UpdateInteractionPrompt();
            ClearCinematicLayer();
            cinematicLayer = NewCinematicLayer("Boss introduction");
            bossIntro = cinematicLayer.gameObject.AddComponent<BossIntroView>();
            bossIntro.Initialize(boss.Kind);
            StartCoroutine(BossIntroRoutine(version, encounter, bossIntro));
        }

        // Tổng quan: Phát cảnh giới thiệu boss rồi tiếp tục trận phù hợp.
        // Luồng xử lý: Game cập nhật hình giới thiệu trong hai giây theo thời gian thực. Nếu cảnh đã bị hủy thì dừng; nếu phát xong, game dọn lớp cảnh và chỉ tiếp tục trận khi người chơi vẫn ở cùng trận đó.
        // Gọi RenderAt trong BossIntroView.cs.
        // Gọi ClearCinematicLayer trong ActionGame.CinematicLayer.cs.
        IEnumerator BossIntroRoutine(int version, ArenaBattle encounter, BossIntroView view)
        {
            float started = Time.realtimeSinceStartup, age;
            while ((age = Time.realtimeSinceStartup - started) < 2 && version == cinematicVersion)
            {
                view.RenderAt(age);
                yield return null;
            }

            if (version != cinematicVersion)
                yield break;
            cinematicActive = false;
            ClearCinematicLayer();
            if (page == Page.Battle && battle == encounter)
            {
                paused = false;
                transitioning = false;
            }
        }
    }
}
