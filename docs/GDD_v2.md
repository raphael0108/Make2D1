# GDD v2 – Poinpy (gộp từ Game.pdf + Tóm tắt Kế hoạch Update)

> Quy tắc gộp: **Kế hoạch Update là bản mới hơn → thắng khi hai tài liệu lệch nhau.** Các chỗ lệch và các chỗ còn trống được liệt kê ở mục 10 "Quyết định mở". Claude Code dùng giá trị mặc định ở đó cho tới khi người dùng sửa.

## 1. Tổng quan
- Thể loại: platformer leo cao, phóng nhảy kiểu Poinpy, mobile.
- Nhân vật: Poinpy (mèo), 8 skin: Classic_Cat, Sakura_Cat, Galaxy_Cat, Golden_King, Panda_Poinpy, Dino_Poinpy, Devil_Poinpy, Angel_Poinpy.
- Chế độ: **Solo (1P)**, **Co-op 1 thiết bị**, **Co-op 2 thiết bị (Photon PUN 2)**.

## 2. Điều khiển
### Solo
- Chạm giữ → kéo để ngắm (hiện đường ngắm, thời gian chậm lại) → thả để phóng theo hướng ngược lại. **Không có dây.**
- Số lần phóng trên không: 2 (mặc định); chạm đất/platform thì hồi.
- Màn hình dọc.
### Co-op 1 thiết bị
- Màn hình ngang. 2 cụm joystick ảo ở 2 góc dưới (P1 trái, P2 phải, khác màu).
- Mỗi joystick dùng như vùng kéo-thả của người đó: kéo để ngắm, thả để phóng (mặc định, xem Quyết định mở #4).
- Hai Poinpy nối bằng **dây đàn hồi**: dây căng sẽ kéo người kia, có thể "quăng" bạn hoặc kéo bạn lên khi bạn rơi.
- Camera tự zoom-out tỉ lệ với khoảng cách hai người (giới hạn min/max); ở zoom xa nhất nhân vật và coin vẫn phải đọc được.
### Co-op 2 thiết bị
- Photon PUN 2. Tạo phòng/nhập **mã 4 số**, màn chờ đối tác, báo mất kết nối, icon độ trễ.
- Host (Master Client) tính vật lý dây; Client đồng bộ vị trí, vận tốc, trạng thái bằng **interpolation**.

## 3. Cấu trúc Run
- **FTUE / Intro Stage**: chỉ ở phiên đầu. Lưu `FTUE_Completed = true` (PlayerPrefs) → các phiên sau bỏ qua. Có Tutorial Hub để chơi lại từng bài.
- **1 Run = 1 Biome = 4 ải độc lập**, chuyển ải room-to-room qua **Portal**:

| Ải | Loại | Mục tiêu | Độ cao tới Portal |
|---|---|---|---|
| 1 | Speed Rush | Đua thời gian, ăn quả tích điểm (như Poinpy gốc) | 150 units |
| 2 | Survival | Né bẫy liên tục + chướng ngại di động | 250 units |
| 3 | Hybrid | 50% thu thập quả + 50% né bẫy | 300 units |
| 4 | Boss | Như ải 3 + 1 boss lớn ở góc trên, tung skill liên tục | 150 units |

- Biome: Khu Vườn (1) → Băng Tuyết (2) → Dung Nham (3) → … mở khoá tuần tự (thắng biome mới nhất thì mở biome kế).
- Run đầu tiên là Khu Vườn. Sau khi một run kết thúc (thắng hay thua), run tiếp theo **chọn ngẫu nhiên** trong các biome đã mở.
- Boss gợi ý theo biome: Khu Vườn = King_Slime, Băng Tuyết = Bat_King, Dung Nham = Lava_Golem.
- Checkpoint trong ải: dùng cho hồi sinh, có trạng thái chưa/đã kích hoạt.

## 4. Điểm & Combo
- **Solo**: `Điểm ải = (điểm ăn quả + điểm diệt quái) × hệ số Combo + điểm độ cao`.
- **Combo** = số lần phóng liên tiếp không chạm đất:
  - 0–4 lần: ×1.0
  - 5 lần: ×1.5, tăng tuyến tính đến 10 lần: ×2.0
  - > 10 lần: giữ ×2.0
  - Chạm đất → reset combo.
- Điểm độ cao: 1 điểm / 1 unit độ cao mới đạt được (mặc định, chỉnh trong GameBalance).
- **Co-op**: điểm riêng từng người + chỉ số đồng đội (xem Quyết định mở #3).

## 5. Kinh tế
- Quy đổi: **100 điểm gameplay = 1 Fruit Coin** (cộng thêm Fruit Coin nhặt trực tiếp trong màn).
- Thắng cả 4 ải: **×2 Fruit Coin cả run** + 1 **Huy hiệu vinh danh** (nguyên liệu chế tạo skin – hiện chỉ lưu số lượng).
- Thua giữa chừng: giữ **100%** Fruit Coin đã nhặt.
- Buff coin của skin áp dụng trên tổng coin cuối run.

## 6. Skin, Gacha, Shop, Tủ đồ
| Độ hiếm | Tỷ lệ Gacha | Buff |
|---|---|---|
| Common | 70% | không |
| Rare | 20% | +5% coin |
| Epic | 9% | +5% lực phóng, +5% coin |
| Legendary | 1% | +1 lần phóng trên không, +10% coin, +1 khiên bảo vệ mỗi ải |

- Gán độ hiếm mặc định cho 8 skin: Common = Classic_Cat (skin mặc định, sở hữu sẵn), Panda_Poinpy, Dino_Poinpy · Rare = Sakura_Cat, Angel_Poinpy · Epic = Galaxy_Cat, Devil_Poinpy · Legendary = Golden_King.
- Gacha: **500 coin / 1 lượt**, **4.500 coin / 10 lượt**. Pity: **chắc chắn Legendary ở lượt thứ 50** kể từ Legendary gần nhất. Trùng skin → hoàn **50%** giá lượt đó (250 coin).
- Màn kết quả: 1 lượt (lật thẻ) và lưới 10 ô; thanh Pity; bảng tỷ lệ; mức sáng hiệu ứng tăng dần Common → Legendary, Legendary có hoạt ảnh riêng.
- Shop mua thẳng: 2.000 – 10.000 coin theo độ hiếm (Common 2.000 · Rare 4.000 · Epic 7.000 · Legendary 10.000), nhãn "Đã sở hữu", trạng thái thiếu coin.
- Tủ đồ: lưới skin (+ Rope Trail sau này), nhãn đang mặc, nút Trang bị, xem trước nhân vật + buff.
- Khung độ hiếm 4 bậc dùng thống nhất ở Tủ đồ, Shop, Gacha.

## 7. Bổ trợ & vòng kết thúc
- **Buff roguelike**: hết mỗi ải (trừ ải 4), chọn 1 trong 3 buff ngẫu nhiên. Pool khởi đầu: mở rộng phạm vi dây (Co-op) / tăng lực phóng (Solo), trường hút trái cây, +1 mạng dự phòng. Buff chỉ kéo dài trong run.
- **Hồi sinh**: khi rơi vực/chết → bảng hồi sinh, nền đen mờ 50–70%, dòng "Bạn đã rơi xuống vực!", đếm ngược **5 giây**, 3 nút: Hồi sinh (Xem video – icon quảng cáo), Chơi lại từ đầu, Về sảnh. Xem quảng cáo (AdMob Rewarded) → hồi sinh ở checkpoint gần nhất + **2 giây bất tử**. Hết giờ → Game Over.
- **Game Over**: tổng điểm, coin nhận được, nút Chơi lại, Về sảnh.

## 8. Sảnh & UI
- Top bar: Fruit Coin, (Huy hiệu), nút Cài đặt.
- Bottom bar: nút **Play** lớn nhất ở giữa; Gacha/Shop, Tủ đồ, Bảng xếp hạng, Thành tựu.
- Popup chọn chế độ: 1 người / 2 người (chọn 1 hay 2 thiết bị).
- Trung tâm sảnh: bệ đứng Poinpy (skin đang mặc), hạt theo độ hiếm, khung buff ("+10% Fruit Coin").
- HUD trận: điểm, coin trong trận, combo, nút tạm dừng, (thời gian ở Speed Rush).
- Menu tạm dừng: Tiếp tục, Chơi lại, Về sảnh, Cài đặt.
- Cài đặt: âm lượng nhạc/hiệu ứng, ngôn ngữ (vi/en), chất lượng đồ hoạ, mở lại Tutorial.
- Bảng xếp hạng & Thành tựu: P2 (làm cuối).
- Thông báo nổi: "+Coin", "Combo x1.5".

## 9. Ưu tiên (từ Game.pdf)
P0: player + 1 loại quái + quả + coin + 1 biome + checkpoint + vực + HUD + hồi sinh + Game Over + UI kit + sảnh cơ bản + popup chế độ.
P1: skin 4 độ hiếm, Gacha, Shop, Tủ đồ, Co-op, thêm quái/biome, VFX, Cài đặt.
P2: Bảng xếp hạng, Thành tựu, hạt ở sảnh, vật trang trí.

## 10. Quyết định mở (mặc định đang dùng)
| # | Vấn đề | Game.pdf | Kế hoạch Update | Mặc định đang dùng |
|---|---|---|---|---|
| 1 | Pity | 30 lượt | 50 lượt | **50** |
| 2 | Tỷ lệ | 70/22/7/1 | 70/20/9/1 | **70/20/9/1** |
| 3 | Chỉ số điểm đồng đội Co-op | – | để trống | Điểm đội = tổng 2 người × (1 + 0.1 × số lần cứu bạn, tối đa ×1.5); hiển thị riêng từng người |
| 4 | Joystick Co-op làm gì | joystick ảo | "lực kéo/bắn" | Kéo-thả để phóng như Solo, trong vùng joystick của mỗi người |
| 5 | Kim cương / vé Gacha | "nếu có" | không nhắc | **Không có** – chỉ Fruit Coin |
| 6 | Bảng xếp hạng lưu ở đâu | – | – | Cục bộ trước; online (Photon/Firebase/UGS) để sau |
| 7 | Huy hiệu dùng để làm gì | – | "nguyên liệu chế tạo skin" | Chỉ lưu số lượng; chưa có màn chế tạo |
| 8 | Giá Shop theo độ hiếm | 2.000–10.000 | – | 2.000 / 4.000 / 7.000 / 10.000 |
