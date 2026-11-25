// ============================================================================
// CHỨC NĂNG: CHUYỂN CẢNH
// ============================================================================

using System;
using System.Collections;
using System.Linq;
using PaperFight.Realtime;
using UnityEngine;
using UnityEngine.UI;

namespace PaperFight.Unity
{
    public sealed partial class ActionGame
    {

        // ---------------- KHAI BÁO VÀ DỮ LIỆU CẦN DÙNG ----------------
        DoorTransitionView doorTransition;

        RectTransform cachedDoorLayer;

        DoorTransitionView cachedDoorView;

        Vector2 cinematicBoardPosition;

        bool cinematicZoomApplied;


        // ---------------- ĐIỀU KIỆN VÀ XỬ LÝ CHÍNH ----------------
        // Tổng quan: Chuẩn bị lớp cửa chuyển cảnh để có thể dùng lại.
        // Luồng xử lý: Nếu lớp cửa đã có, game giữ nguyên. Nếu chưa, game tạo lớp cửa, chuẩn bị hình hiển thị và ẩn lớp đó cho đến khi cần.
        // Gọi Initialize trong DoorTransitionView.cs.
        // Gọi NewCinematicLayer trong ActionGame.CinematicLayer.cs.
        void EnsureDoorTransition()
        {
            if (cachedDoorLayer)
                return;
            cachedDoorLayer = NewCinematicLayer("Dungeon doors floor transition");
            cachedDoorLayer.gameObject.AddComponent<DoorViewport>();
            cachedDoorView = cachedDoorLayer.gameObject.AddComponent<DoorTransitionView>();
            cachedDoorView.Initialize(Vector2.zero);
            cachedDoorLayer.gameObject.SetActive(false);
        }

        // Tổng quan: Bắt đầu cảnh cửa đóng để chuyển sang khu vực khác.
        // Luồng xử lý: Nếu đang có cảnh chuyển, game không bắt đầu thêm. Nếu không, game tạm dừng, chuẩn bị lớp cửa, hiện hình ban đầu rồi bắt đầu cảnh đóng cửa và thực hiện load; centre hiện không làm thay đổi cách đặt cảnh trong hàm này.
        // Gọi RenderAt trong DoorTransitionView.cs.
        // Gọi ClearCinematicLayer trong ActionGame.CinematicLayer.cs.
        // Gọi UpdateInteractionPrompt trong ActionGame.RoomInteractions.cs.
        void StartDoorTransition(Action load, Vector2 centre)
        {
            if (cinematicActive)
                return;
            int version = ++cinematicVersion;
            cinematicActive = true;
            paused = true;
            UpdateInteractionPrompt();
            ClearCinematicLayer();
            EnsureDoorTransition();
            cinematicLayer = cachedDoorLayer;
            doorTransition = cachedDoorView;
            cinematicLayer.gameObject.SetActive(true);
            cinematicLayer.SetAsLastSibling();
            doorTransition.RenderAt(0, false, 0);
            StartCoroutine(DoorTransitionRoutine(version, load, doorTransition));
        }

        // Tổng quan: Phát cảnh cửa đóng, đổi khu vực rồi mở cửa.
        // Luồng xử lý: Game cho cửa đóng và thu khung trận (giữ góc zoom nếu vừa thua), giữ cửa đóng trong lúc chuẩn bị rồi thực hiện load. Sau đó game giữ cửa một nhịp, mở cửa và đưa khung trận về bình thường; nếu cảnh bị hủy thì dừng. Khi hoàn tất, game tiếp tục trận và dọn lớp cảnh; nếu đổi khu vực gặp lỗi, game khôi phục trạng thái liên quan rồi báo lỗi.
        // Gọi RenderAt trong DoorTransitionView.cs.
        // Gọi ApplyCinematicZoom, RestoreCinematicZoom, ClearCinematicLayer trong ActionGame.CinematicLayer.cs.
        IEnumerator DoorTransitionRoutine(int version, Action load, DoorTransitionView view)
        {
            bool keepDefeatZoom = page == Page.Defeat;
            float started = Time.realtimeSinceStartup, age;
            while ((age = Time.realtimeSinceStartup - started) < DoorTransitionView.ClosingSeconds && version == cinematicVersion)
            {
                view.RenderAt(age / DoorTransitionView.ClosingSeconds, false, age);
                if (!keepDefeatZoom)
                    ApplyCinematicZoom(Mathf.Lerp(1, .88f, Mathf.SmoothStep(0, 1, age / DoorTransitionView.ClosingSeconds)));
                yield return null;
            }

            if (version != cinematicVersion)
                yield break;
            while ((age = Time.realtimeSinceStartup - started) < DoorTransitionView.SettledAge && version == cinematicVersion)
            {
                view.RenderAt(1, false, age);
                if (!keepDefeatZoom)
                    ApplyCinematicZoom(.88f);
                yield return null;
            }

            if (version != cinematicVersion)
                yield break;
            view.RenderAt(1, false, DoorTransitionView.SettledAge);
            Canvas.ForceUpdateCanvases();
            yield return new WaitForEndOfFrame();
            yield return null;
            if (version != cinematicVersion)
                yield break;
            RestoreCinematicZoom();
            try
            {
                load();
            }
            catch
            {
                cinematicActive = false;
                paused = false;
                RestoreCinematicZoom();
                ClearCinematicLayer();
                throw;
            }

            paused = true;
            ApplyCinematicZoom(.88f);
            Canvas.ForceUpdateCanvases();
            yield return new WaitForEndOfFrame();
            yield return null;
            for (float hold = Time.realtimeSinceStartup; Time.realtimeSinceStartup - hold < .10f && version == cinematicVersion;)
            {
                view.RenderAt(1, false, DoorTransitionView.SettledAge);
                yield return null;
            }

            started = Time.realtimeSinceStartup;
            while ((age = Time.realtimeSinceStartup - started) < DoorTransitionView.OpeningSeconds && version == cinematicVersion)
            {
                view.RenderAt(age / DoorTransitionView.OpeningSeconds, true, DoorTransitionView.SettledAge + .10f + age);
                ApplyCinematicZoom(Mathf.Lerp(.88f, 1, Mathf.SmoothStep(0, 1, age / DoorTransitionView.OpeningSeconds)));
                yield return null;
            }

            if (version != cinematicVersion)
                yield break;
            cinematicActive = false;
            paused = false;
            transitioning = false;
            RestoreCinematicZoom();
            ClearCinematicLayer();
        }
    }
}
