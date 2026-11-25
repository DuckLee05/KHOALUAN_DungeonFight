# Dungeon Fight

Dungeon Fight là game hành động roguelike 2D chơi đơn trên Windows. Người chơi điều khiển nhân vật chibi áo choàng lơ lửng dùng song đao, lướt né đòn và sắp bài kỹ năng để vượt qua ba tầng hầm ngục.

## Trong game

- Khám phá bản đồ và các nhánh phòng thay đổi theo từng lượt. Mỗi tầng có phòng chiến đấu, rương, cửa hàng, lò rèn và phòng boss.
- Chiến đấu thời gian thực với năm loại quái thường, gồm ếch Gloom Toad ở tầng 2. Chém đúng lúc có thể cắt cả đạn và mũi tên.
- Nhặt hai lá phi cố định ở phòng đầu tầng một, **Pierce Step** và **Needle Dash**. Khi di chuyển, thân và song đao theo hướng đi; khi đứng yên theo chuột; khi đánh theo hướng tấn công.
- Thu thập và xếp bài vào hai dãy kỹ năng. Khi dùng một lá hợp lệ, dãy chuyển tới lá kế tiếp. Thắng hai trận boss đầu mở thêm ô cho cả hai dãy, tối đa tám ô.
- Gặp Hollow Sovereign ở cuối mỗi tầng. Rương boss có thể thưởng thẻ chiêu cuối Phantom Dive, Prism Beam hoặc Shock Nova. Người chơi có thể nhận và trang bị ngay hoặc bỏ qua. Khi đủ năng lượng, nhấn R để dùng chiêu cuối đang trang bị.
- Dùng vàng để mua bài, hồi máu hoặc nâng cấp kỹ năng. Chọn Continue trên menu để chơi tiếp lượt song đao.

## Điều khiển mặc định

| Thao tác | Phím |
| --- | --- |
| Di chuyển và ngắm | WASD và chuột |
| Đánh thường | Chuột trái |
| Dùng dãy kỹ năng | Chuột phải và Q |
| Lướt | Shift trái |
| Tương tác | Space |
| Dùng chiêu cuối | R |
| Mở Player hoặc bản đồ | Tab hoặc M |
| Tạm dừng hoặc đóng cửa sổ | Esc |

Có thể đổi phím trong **Settings → Controls** và xem các lá trong **Skill Library**.

## Chạy và build trong Unity

Nếu dùng bản Windows đã build trên máy, mở `Builds/DungeonFight/DungeonFight.exe` trong cả thư mục build.

1. Mở thư mục repo bằng **Unity 6000.5.8f1** với hỗ trợ build Windows.
2. Mở cảnh `Assets/PaperFight/Scenes/ActionFight.unity` và bấm **Play**.
3. Để xuất bản chơi, mở **File → Build Profiles**, chọn **Windows x86-64**, đưa cảnh ActionFight vào danh sách cảnh và build thành `DungeonFight.exe`.

Mã nguồn trong `Assets/PaperFight/Features` được gom theo chức năng. Thư mục `Rules` trong từng chức năng chứa luật; các tệp bên cạnh kết nối với Unity.
