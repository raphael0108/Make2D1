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
| 4 | Boss | Như ải 3 + 1 boss **bất tử** treo ở đỉnh màn (dưới hàng HUD), tung skill liên tục; qua ải = né skill và leo tới Portal | 150 units |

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
| Epic | 9% | +5% `maxLaunchHeight` (độ cao phóng tối đa), +5% coin *(#42, thay "+5% lực phóng")* |
| Legendary | 1% | +1 lần phóng (`extraLaunches`), +10% coin, +1 khiên bảo vệ mỗi ải |

- Gán độ hiếm mặc định cho 8 skin: Common = Classic_Cat (skin mặc định, sở hữu sẵn), Panda_Poinpy, Dino_Poinpy · Rare = Sakura_Cat, Angel_Poinpy · Epic = Galaxy_Cat, Devil_Poinpy · Legendary = Golden_King.
- Gacha: **500 coin / 1 lượt**, **4.500 coin / 10 lượt**. Pity: **chắc chắn Legendary ở lượt thứ 50** kể từ Legendary gần nhất. Trùng skin → hoàn **50%** giá lượt đó (250 coin).
- Màn kết quả: 1 lượt (lật thẻ) và lưới 10 ô; thanh Pity; bảng tỷ lệ; mức sáng hiệu ứng tăng dần Common → Legendary, Legendary có hoạt ảnh riêng.
- Shop mua thẳng: 2.000 – 10.000 coin theo độ hiếm (Common 2.000 · Rare 4.000 · Epic 7.000 · Legendary 10.000), nhãn "Đã sở hữu", trạng thái thiếu coin.
- Tủ đồ: lưới skin (+ Rope Trail sau này), nhãn đang mặc, nút Trang bị, xem trước nhân vật + buff.
- Khung độ hiếm 4 bậc dùng thống nhất ở Tủ đồ, Shop, Gacha.

## 7. Bổ trợ & vòng kết thúc
- **Buff roguelike**: hết mỗi ải (trừ ải 4), chọn 1 trong 3 buff ngẫu nhiên. Pool Solo: +1 unit `maxLaunchHeight`, trường hút quả/coin, +1 mạng dự phòng, +1 lượt phóng, +20% coin cuối run (#42–#44); Co-op thêm mở rộng phạm vi dây. Buff chỉ kéo dài trong run.
- **Hồi sinh**: khi rơi vực/chết → bảng hồi sinh, nền đen mờ 50–70%, dòng "Bạn đã rơi xuống vực!", đếm ngược **5 giây**, 3 nút: Hồi sinh (Xem video – icon quảng cáo), Chơi lại từ đầu, Về sảnh. Xem quảng cáo (AdMob Rewarded) → hồi sinh ở checkpoint gần nhất + **2 giây bất tử**. Quảng cáo chỉ dùng được **1 lần cho cả run** (xem #23); đã dùng rồi thì bảng hồi sinh không có nút quảng cáo (chỉ Chơi lại / Về sảnh, vẫn đếm ngược rồi Game Over). Hết giờ → Game Over.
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
> Mục 9–30 do người dùng chốt ngày 2026-12-02 (trả lời `docs/LEGACY_AUDIT.md` §5). Khi các mục này lệch với §1–§9 ở trên thì **§10 thắng**. Mọi con số ở đây đều phải có trường tương ứng trong `GameBalance` (xem §11).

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

### Đã chốt 2026-12-02
| # | Chủ đề | Quyết định |
|---|---|---|
| 9 | Máu | **Không có máu.** Chạm bẫy, quái (sai hướng), đạn boss hoặc rơi vực = chết ngay → bảng hồi sinh. Bỏ hệ 3 tim. |
| 10 | Khiên (Legendary) | Chặn 1 đòn chết mỗi ải (bẫy/quái/đạn). Hồi lại khi sang ải mới. Không chặn rơi vực *(giả định của Claude – vực không có "đòn" để chặn)*. |
| 11 | Buff "+1 mạng dự phòng" | Lần chết kế tiếp tự hồi sinh tại checkpoint gần nhất, không cần quảng cáo, có 2s bất tử. Dùng xong là hết (trong run). Không tính vào giới hạn hồi sinh bằng quảng cáo. |
| 12 | Ground Slam | ~~Bỏ~~ **Bị #40 thay thế** (thêm lại dưới tên Dậm xuống). |
| 13 | Hồi lần phóng | ~~Ăn quả hoặc diệt quái hồi 1 lần~~ **Bị #34 thay thế.** |
| 14 | Đếm combo | Mỗi lần phóng +1 combo, kể cả lần phóng đầu từ mặt đất. Chỉ chạm đất mới reset. |
| 15 | Diệt quái | Đáp/phóng trúng quái **từ phía trên** → quái chết, người chơi nảy lên. Chạm cạnh hoặc từ dưới → người chơi chết. |
| 16 | Điểm | Quả **10**, quái **25** (trước combo). Hệ số combo áp dụng **tại thời điểm** ăn quả/diệt quái. Fruit Coin nhặt được là coin trực tiếp, **không** cộng điểm. |
| 17 | Điểm độ cao | 1 điểm / 1 unit, tính theo độ cao **cao nhất** đã đạt trong ải (rơi xuống leo lại không tính lại). Không nhân combo. |
| 18 | Speed Rush | Giới hạn **90 giây**. Hết giờ → bảng hồi sinh: xem quảng cáo = **+15 giây** (hồi sinh tại chỗ – *giả định của Claude*), tính là lần hồi sinh quảng cáo duy nhất của run (#23); không xem → Game Over. Không thưởng thời gian còn lại. |
| 19 | Fruit Challenge cũ | **Bỏ hẳn.** Quả rải dọc đường đi. Giữ enum `FruitType`. |
| 20 | Boss (ải 4) | Thắng ải = tới Portal ở 150 units. Boss là nguồn nguy hiểm, **bất tử** (không có cách giết, không +500 điểm; *thay quyết định cũ "3 lần dẫm điểm yếu"*). |
| 21 | Coin cuối run | `coin = floor((coinNhặt + điểm/100) × (1 + buffCoinSkin + buffCoinRoguelike) × (2 nếu thắng cả 4 ải, ngược lại 1))`. `điểm/100` không làm tròn riêng. |
| 22 | Coin khi thua | `coin = floor((coinNhặt + điểm/100) × (1 + buffCoinSkin))` – không ×2, không buff coin roguelike. |
| 23 | Hồi sinh bằng quảng cáo | Tối đa **1 lần cho cả run (4 ải)** – *đổi 2026-12-04, trước đây 1 lần/ải*; không reset khi sang ải, chỉ reset khi run mới. Hồi sinh ở checkpoint gần nhất; chưa chạm checkpoint → điểm bắt đầu ải. Sau hồi sinh: combo reset, điểm giữ nguyên, 2s bất tử. |
| 24 | Checkpoint | Đặt khoảng mỗi **50 units** độ cao. |
| 25 | Gacha – Legendary trùng | Chấp nhận cho bản đầu: Legendary trùng → hoàn tiền như skin trùng khác. |
| 26 | Gacha – hoàn tiền | Hoàn **50% giá thực trả mỗi lượt**: lượt lẻ 250, mỗi lượt trong gói x10 **225**. Pity chỉ reset khi ra Legendary (kể cả Legendary trùng). |
| 27 | Lưu trữ | `SaveSystem` JSON cho mọi dữ liệu. `FTUE_Completed` ghi **cả** vào JSON lẫn PlayerPrefs. |
| 28 | Random biome run sau | Chọn trong các biome đã mở; **không trùng** biome của run liền trước nếu đã mở ≥ 2 biome. Không bắt buộc quay lại biome vừa thua. |
| 29 | Huy hiệu | Mỗi lần thắng trọn run +1 Huy hiệu, kể cả biome đã thắng trước đó. |
| 30 | Buff roguelike | ~~Tăng lực phóng +10%/lần~~ **→ #42**; trường hút trái cây ~~bán kính 2 units~~ **→ #44 (2.5)**; mở rộng phạm vi dây (Co-op) **+20%** *(tạm, chỉnh ở Phase 5)*; được cộng dồn khi chọn trùng. ~~Buff "+% lực phóng" nhân vào hệ số lực~~ **→ #42**. Mật độ spawn và mọi số liệu buff nằm trong `GameBalance` để chỉnh sau. |
| 31 | Lực phóng | Bỏ `launchForce` của code cũ. Độ cao đỉnh khi phóng thẳng đứng: `maxLaunchHeight` = **7 units** (kéo hết tầm `maxDragDistance`), `minLaunchHeight` = **1.5 units** (kéo tối thiểu `minDragDistance`), nội suy tuyến tính theo độ kéo. Vận tốc `v = sqrt(2·g·h)` với `g = |Physics2D.gravity.y| × playerGravityScale` (gravityScale thực tế). Phóng trên không dùng cùng công thức. Phóng chéo cùng tốc độ `v` nên đỉnh thấp hơn 7; buff +% lực nhân vào `v`. |
| 32 | Phóng từ mặt đất | ~~Không trừ lượt~~ **Bị #39 thay thế.** |
| 33 | Tường hai bên | Mỗi màn có tường dọc liền ở mép trái và phải suốt chiều cao màn, layer riêng `Wall`, sprite theo role `Tile_Garden_Wall`. Chạm tường → nảy ra: `vx_mới = −vx_cũ × wallBounceFactor` (**0.6**), giữ nguyên vận tốc dọc. Chạm tường **không** hồi lượt, **không** reset combo. Tường dùng PhysicsMaterial2D friction 0 (không dính/trượt). |
| 34 | Luật hồi lượt phóng (thay #13) | Hồi **đầy** lượt + reset combo **chỉ** khi đáp xuống mặt trên đất/platform: vận tốc dọc ≤ 0 lúc chạm **và** pháp tuyến tiếp xúc `normal.y ≥ landingNormalThreshold` (0.5). Bay xuyên platform một chiều từ dưới lên, chạm cạnh/đáy platform: không tính. Dẫm đầu quái: +`launchRefillOnKill` (1) lượt, không vượt tối đa, **không** reset combo. Ăn quả: **không** hồi lượt (chỉ cộng điểm; bỏ `launchRefillOnFruit`). Phóng từ đất: xem #39 (trừ lượt). |
| 35 | Ground một chiều | Đất và platform gộp **một** tilemap `Ground` (layer Ground), **toàn bộ** là platform một chiều (PlatformEffector2D useOneWay, surfaceArc 170, CompositeCollider2D Used By Effector): bắn xuyên từ dưới lên ở mọi chỗ. Không còn tilemap/layer `Platforms`/`OneWayPlatform` riêng. Tường (#33) vẫn tách riêng, là vật cứng. Hệ quả: tấm đá chắn ở hàng nảy tường cũng xuyên được từ dưới. |
| 36 | Điều kiện "đáp" (bổ sung #34) | Chỉ tính đáp (hồi đầy + reset combo) khi đủ cả ba: đang rơi `vy ≤ landingMaxVerticalSpeed` (0.05, bù sai số solver); pháp tuyến tiếp xúc `normal.y ≥ landingNormalThreshold` (0.5); **đáy collider player ≥ mặt tiếp xúc − `landingSurfaceTolerance`** (0.05). Bay xuyên từ dưới lên, hoặc đổi chiều rơi khi còn ở giữa thân platform: **không** hồi lượt, **không** reset combo. |
| 37 | Đặt item | Quả, Fruit Coin chỉ đặt vào ô trống cách ô Ground (và Wall) ≥ `itemClearance` (**1**) ô theo cả ngang lẫn dọc; nếu ô mong muốn không đạt thì dời sang ô gần nhất đạt. Quả/coin là trigger, không Rigidbody động. Quái đứng trên mặt platform: ô thân phải trống. Builder tự kiểm tra và log lỗi đỏ nếu có item chồng lên Ground/Wall. |
| 38 | Collider player | CapsuleCollider2D tính từ vùng pixel đặc (alpha ≥ 128) của frame Idle 0 của Classic_Cat (pivot Bottom Center): đáy collider = đáy pixel đặc (chân), tâm = giữa thân. Dùng chung cho prefab mọi skin. Bỏ `playerColliderRadius` khỏi GameBalance. *(Hiện tại: size 1.04×1.18, đáy cách pivot 0.408 unit = 31 px trống dưới chân trong ô frame.)* |
| 39 | Lượt phóng (thay #32) | Phóng từ mặt đất **trừ 1 lượt** (`groundLaunchConsumesCharge` = true). Tổng lượt = `maxLaunches` = **2**, gồm cả cú phóng từ đất (đổi tên từ `maxAirLaunches`); skin Legendary +1 (`extraLaunches`, đổi tên từ `extraAirLaunches`) → 3. Đáp đất hồi đầy về tổng này. Áp buff skin vào trận vẫn ở Phase 3. |
| 40 | Dậm xuống (thay #12) | Kích hoạt: PC = phím **S**, **↓** hoặc **chuột phải**; điện thoại (và chuột trái) = chạm rồi thả nhanh: giữ ≤ `tapMaxDuration` (**0.2 s**, thời gian thật) **và** kéo < `minDragDistance`. Kéo ≥ `minDragDistance` luôn là phóng (không xung đột). Đường ngắm/slow-mo chỉ hiện khi kéo đủ xa hoặc giữ quá `tapMaxDuration`, nên chạm nhanh không làm nháy đường ngắm; đã hiện đường ngắm rồi kéo về tâm và thả = huỷ, không dậm. Chỉ dùng trên không (trên đất bỏ qua), **không tốn lượt**. Hiệu ứng: vận tốc = (0, −`diveSpeed`) (mặc định code **25** từ `slamForce` code cũ; **asset `GameBalance.asset` đã chỉnh tay còn 15** sau khi test tay – giá trị đang dùng), giữ mỗi bước vật lý tới khi chạm đất/quái; huỷ ngắm + slow-mo nếu đang ngắm. Trúng đầu quái = stomp (diệt, +`launchRefillOnKill`, nảy `stompBounceVelocity`). Đáp đất sau dậm = đáp thường (qua `LandingRules`: hồi đầy + reset combo). Platform một chiều chặn từ trên nên dậm không xuyên. Đang dậm vẫn kéo-thả phóng được nếu còn lượt (phóng huỷ dậm). Animator: state `Dive` dùng clip Fall. |
| 41 | Rơi vực & KillZone (Q1) | **Không** có vạch chết đuổi theo. Camera Solo **chỉ đi lên** (không đi xuống). Player rơi khỏi mép dưới khung camera cộng lề `fallMargin` = rơi vực (`DeathCause.Fall`). KillZone bám theo đáy camera (cao nhất từng đạt). Hệ quả: rơi xuống tầng dưới còn nằm trong khung thì vẫn sống. |
| 42 | Buff độ cao phóng (Q2, thay #30 phần lực) | Buff phóng tính theo **độ cao đỉnh**, không nhân vào vận tốc: roguelike **+1 unit** `maxLaunchHeight` mỗi lần chọn (cộng dồn); skin Epic **+5% `maxLaunchHeight`** (sửa §6 và #30). Cách kết hợp: `maxLaunchHeightHiệuDụng = (maxLaunchHeight + 1 × số lần chọn) × (1 + buffSkin)`; `minLaunchHeight` không đổi; nội suy theo độ kéo như #31. Trường `SkinRarityBuff.launchForceBonus` đổi tên `launchHeightBonus`. |
| 43 | Buff +lượt phóng (Q3) | Roguelike +1 `maxLaunches` mỗi lần chọn, cộng dồn **tối đa +2 trong một run** (`roguelikeExtraLaunchesCap`). Cộng với `extraLaunches` skin Legendary. |
| 44 | Buff coin & hút (Q4) | Pool có buff **+20% coin cuối run**, cộng dồn → đây là `buffCoinRoguelike` trong #21 (không áp khi thua, #22). Trường hút hút **cả quả và Fruit Coin**, bán kính **2.5 units** (thay 2 của #30); chọn trùng không tăng bán kính. |
| 45 | Boss bất tử (thay Q5 cũ) | **Không có điểm yếu / máu / dẫm boss / phát sáng hồi sức / +500.** Chạm **thân** boss, sóng, slime con (sai hướng) = chết; player thường không với tới thân boss (camera đặt player thấp hơn ở ải Boss, `bossPlayerScreenY`; boss treo ngay dưới hàng HUD). **Vị trí:** luôn ở đỉnh khung camera, ngay dưới hàng HUD (`bossHudReserveRatio`), đung đưa ngang nhẹ (`bossSwayRange`/`bossSwaySpeed`); ở đỉnh ải boss treo trên Portal, đáy boss cách Portal ≥ `bossPortalClearance` nên Portal không bị che và vẫn chạm được. **Kích thước:** rộng `bossWidthRatio` (0.55 = 50–60%) × bề ngang giữa hai tường. |
| 46 | Skill boss (Q6, sửa) | Mỗi boss **2 skill**, **Telegraph ≥ 1 giây** (`telegraphSeconds`, anim Telegraph + vùng/đường báo) rồi mới gây sát thương; né bằng cách đổi độ cao/vị trí. **King_Slime** = *dậm tạo sóng* (dải ngang quét qua vùng đang chơi tại độ cao player, khoá vị trí sau 50% telegraph) + *đẻ slime con* (rơi từ đáy boss, vẫn dẫm được: +1 lượt). **Bat_King** (lao xuống + đạn mưa) và **Lava_Golem** (mưa thiên thạch + cột lửa) dùng cùng mô hình boss bất tử ở Phiên 4b. Độ dày skill tăng nhẹ theo tiến độ độ cao: số dải/slime × (1 + `bossIntensityBonus` × độ cao/Portal). Số liệu nằm trong `GameBalance.bosses[]` + trường `boss*` của `GameBalance`. |
| 47 | Art bẫy (Q8) | Dùng prop có sẵn, **UNSURE – người dùng xem lại**: Khu Vườn `ENV_Environment_Prop_13` (bụi gai), Băng Tuyết `ENV_Environment_Prop_09` (băng nhọn), Dung Nham `ENV_Environment_Prop_22..24` (lửa) / `ENV_Platforms_Prop_01` (khối dung nham). Chướng ngại di động = sprite bẫy của biome gắn trên khối trôi. Gán role trong `sprite_roles.csv` ở Phiên 3. |
| 48 | Mặc định Phase 2 còn lại (Q7, Q9–Q13) | Quái: Vườn = Slime, Snail · Băng = Bat, Ghost · Dung Nham = Mushroom, Cactus. Biome run sau chọn **lúc bấm Play**, hiện tên biome ở màn fade đầu ải 1, không ép biome mới mở. HUD điểm = **tổng run**; sang ải: combo reset, lượt hồi đầy. "Chơi lại" giữa run = chốt coin thua (#22) rồi chơi lại **cả run, cùng biome, seed mới**. Seed run ngẫu nhiên (seed cố định chỉ để debug). Các số "khởi đầu – Claude đặt" của Phase 2 dùng tạm, chỉnh sau test tay. |

### Đã chốt 2026-12-04 (Phase 3 – trả lời `docs/archive/PHASE3_PLAN.md` §9)
| # | Chủ đề | Quyết định |
|---|---|---|
| 49 | Pity & bảng tỷ lệ (Q1) | Giữ pity 50 + 1% gốc (Legendary thực tế ≈ 2.53%). Bảng tỷ lệ hiển thị: Common 70% · Rare 20% · Epic 9% · **"Legendary 1% – Bảo đảm ở lượt 50"**. |
| 50 | Art có chữ vẽ sẵn (Q2) | Shop/Tủ đồ/lưới dùng `Large_Poses` + `RarityFrame` + TMP. Reveal chạy 10 frame, đè tấm tên TMP che dải chữ đáy. Không dùng `Cards/` và nút `Kit/Draw_*`. |
| 51 | Chọn skin trong độ hiếm (Q3) | Đều nhau, không ưu tiên skin chưa có. |
| 52 | Khiên vỡ (Q4, bổ sung #10) | Quái không chết, player nảy (`shieldBreakBounceVelocity` 6) + bất tử 1s (`shieldBreakInvulnerableSeconds`). **Khiên chỉ chặn chết do trúng đòn (quái, bẫy, skill/đạn boss); KHÔNG cứu khi rơi vực (`Fall`) hay hết giờ (`TimeUp`).** Thứ tự: khiên → mạng dự phòng (#11) → bảng hồi sinh quảng cáo. |
| 53 | Bottom bar Hub (Q5) | Gộp "Xếp hạng & Thành tựu" thành 1 ô; 5 ô đối xứng quanh Play; Toast "Sắp ra mắt". |
| 54 | Thứ tự lật lưới x10 (Q6) | Lật theo thứ tự lượt; nếu có Legendary thì **Legendary lật cuối cùng**. Có nút "Lật hết". |
| 55 | Art khiên (Q7) | Icon `ITM_R2_C7` + bong bóng sinh bằng code; thay art ở Phase 7. |
| 56 | Tự trang bị (Q8) | Mua/quay ra skin mới **không** tự trang bị; màn kết quả (Shop/Gacha) có nút **"Trang bị ngay"** cho skin mới. |
| 57 | Tên skin (Q9) | Qua `strings.csv`: vi = tên Việt (Mèo Cổ Điển, Mèo Anh Đào, Mèo Thiên Hà, Vua Vàng, Gấu Trúc, Khủng Long, Mèo Quỷ, Mèo Thiên Thần); en = tên gốc. Độ hiếm: Thường / Hiếm / Sử thi / Huyền thoại. |
| 58 | UI kit (Q10) | Nút 3 trạng thái Sprite Swap + popup 9-slice dời sang Phase 7; Phase 3 dùng ColorTint + `PopupAnimator`. |
| 59 | Thiếu xu (Q11) | Shop: thẻ mờ + giá đỏ nhưng vẫn bấm được → Toast "Thiếu N xu". Gacha: x1/x10 mờ và không bấm được. |
| 60 | Màu khung độ hiếm (Q12) | Xám / Xanh dương / Tím / Vàng, chỉnh trong `RarityTheme`. |
| 61 | FTUE: số bước & độ dài (P4-Q1) | ~~13 bước~~ → 12 bước từ #67 (không phải 9 của README). Mỗi bước chữ tối đa 1–2 dòng ngắn; toàn bộ FTUE mục tiêu ~2–3 phút. |
| 62 | Panel/Hub tutorial (P4-Q2, Q3) | Dựng bằng `UiFactory` + TMP (không dùng PNG có chữ vẽ sẵn). Gợi ý Tap/Drag dùng vòng tròn + mũi tên (gói không có bàn tay). |
| 63 | Khi nào chạy FTUE (P4-Q4, Q10) | Ngay lần mở game đầu (Boot → Tutorial), có nút Bỏ qua ở mọi bước (có xác nhận). |
| 64 | Người chơi cũ (P4-Q5) | Save đã có tiến trình (từng chơi run / coin > 0 / sở hữu skin ngoài Classic / có huy hiệu) → tự đánh dấu `ftueCompleted`, không ép tutorial. |
| 65 | Bước Combo (P4-Q11) | Yêu cầu combo ≥ 2 khi ăn quả, kèm dòng giải thích "Liên tục 5 lần không chạm đất → x1.5". |
| 66 | Phase 4 còn lại (P4-Q6–Q9, Q12, Q13) | Theo mặc định trong PHASE4_PLAN §9: skin chỉ ngoại hình (không buff); HUD hiện coin nhưng không lưu, quả đã ăn không hồi; Tutorial Hub không lưu ✓; buff chọn có tác dụng trong tutorial; chất lượng đồ hoạ + Cài đặt trong Pause để Phase 7. |
| 67 | FTUE sau test tay 4b (2026-12-06) | **12 bước** (thay 13): Ngắm + Phóng gộp thành một bước "kéo rồi thả" (không bắt kéo lại). Trái cây & Fruit Coin và Combo là **thẻ ghi chú** (~2.5s hoặc chạm để đóng, tự chuyển, không đòi thao tác, không khoá input). Đáp lên bục cao hơn đích = bước coi như xong. Dậm xuống: vòng Tap + slow-mo nhẹ chỉ khi player đang trên không. Khung hướng dẫn nằm ngoài HUD và né player; nhãn ải tutorial ghi "Hướng dẫn". Thay đổi #61 (13 → 12 bước) và #65 (Combo chỉ là thẻ giải thích, không đòi combo ≥ 2). |
| 68 | FTUE đoạn kết (2026-12-06, sau test tay 4c) | **11 bước**: bỏ bước Chọn buff riêng; buff chỉ hiện khi player **chạm Cổng đích** (bước Portal = chạm Cổng → chọn 1/3 buff). Chọn buff xong → màn kết: phủ tối toàn màn, chữ to "Bạn đã sẵn sàng!" giữa màn, ~2s (`tutorialReadySeconds`) hoặc chạm để tiếp, rồi tự lưu `ftueCompleted` và về Hub. Màn kết không có nút Bỏ qua / Vào sảnh và không còn thẻ "Tuyệt vời!". Bước Phóng hoàn thành khi **đáp** lên bục sáng. Thay đổi #67 (12 → 11 bước). |
| 69 | Dòng mục tiêu đầu ải (2026-12-06) | Mỗi ải, ngay sau fade vào, hiện banner giữa màn ~2.5s (`stageGoalHoldSeconds`) rồi mờ dần (`stageGoalFadeSeconds`), không chặn input, không đè HUD: Speed Rush "Về đích trước khi hết giờ!", Survival "Né bẫy và vượt chướng ngại để về đích!", Hybrid "Ăn quả, né bẫy và về đích!", Boss "Né đòn của Boss và về đích!" (strings.csv vi/en). Cài đặt có tuỳ chọn "Hiện mục tiêu ải" (mặc định bật, lưu `settings.showStageGoal`). |
| 70 | Cài đặt Phase 4d | Cài đặt ở Hub: Xem lại hướng dẫn → Tutorial Hub 5 bài; âm lượng Nhạc/Hiệu ứng (lưu save khi nhả tay/đóng; chưa có âm thanh thật); ngôn ngữ vi/en đổi ngay toàn UI + lưu; "Hiện mục tiêu ải". Chất lượng đồ hoạ và Cài đặt trong menu Tạm dừng giữ ở Phase 7 (Q12/Q13). |

### Đã chốt 2026-12-06 (Phase 7 – trả lời `docs/archive/PHASE7_PLAN.md` §7)
| # | Chủ đề | Quyết định |
|---|---|---|
| 71 | UI kit & âm thanh (Q1, Q2, Q4–Q7, Q9, Q11–Q19) | Theo mặc định trong PHASE7_PLAN §7: UI kit sinh bằng code (9-slice, tông tím đậm + cam + viền kem + bóng đáy, nét mượt); Cài đặt trong Tạm dừng (ẩn "Xem lại hướng dẫn"); Rung màn hình có toggle; âm thanh placeholder tự sinh rồi thay file CC0; nhạc Hub/Gameplay/Boss + 2 jingle; bảng xếp hạng cục bộ top 10; UMP ở Phase 8; quảng cáo chưa sẵn sàng = nút mờ, không mất lượt; Flower = Khu Vườn, Bird = Băng Tuyết; hoãn Rope Trail/VFX cứu sau Phase 5; art khiên/icon buff chọn qua contact sheet; viền boss ghi đè + sao lưu; prop sảnh Khu Vườn cố định; số juice/âm thanh/chất lượng trong SO `FeelConfig`; khung dừng cảnh báo bẫy luôn có (kể cả Replay/Lesson). |
| 72 | Chất lượng đồ hoạ (Q3) | 3 mức Thấp (30fps, tắt hạt phụ/trail/parallax xa) / Vừa (60fps, hạt 50%) / Cao (60fps đủ). **Mặc định = Vừa** (thay vì Cao). |
| 74 | Quái mới (7h, Q13) | Khu Vườn = Slime, Snail, **Flower** (đứng yên trên platform, dẫm được; platform có Flower phải còn ≥ `safeLandingCells` + `stationaryExtraLandingCells` (1) ô trống). Băng Tuyết = Bat, Ghost, **Bird** (bay ngang như Bat, nhanh hơn `birdSpeed` 1.8, lượn nông `birdWaveAmplitude` 0.35). Số khởi đầu – chỉnh sau test tay. |
| 73 | Hit-stop (Q8) | Có hit-stop: dẫm quái ~60ms, chết ~120ms. **Dẫm liên tiếp trong combo (chưa chạm đất giữa các lần dẫm) chỉ hit-stop lần dẫm đầu tiên.** Q10 (danh sách + số thưởng Thành tựu) **đã duyệt ở 7i (2026-12-08)**: giữ nguyên số, tổng 7.700 xu; "collector" hạ còn 7 skin (chỉ 1 Legendary nên 8 skin bắt buộc Legendary). |

### Đã chốt 2026-12-09 (Phase 5/6 Co-op – trả lời `docs/PHASE5_PLAN.md` §7, theo mặc định)
| # | Chủ đề | Quyết định |
|---|---|---|
| 75 | Co-op Q1–Q20 | Theo **mặc định** trong PHASE5_PLAN §7: **Q1** mạng = Photon PUN 2 sau lớp `ICoopTransport` (đã kiểm tra 2026-12: PUN 2 v2.55 còn trên Asset Store, hỗ trợ Unity 2022; dự phòng Fusion 2). **Q2** 1 máy = màn ngang, cột chơi 12u giữa + 2 dải điều khiển hai bên, camera khung theo chiều cao. **Q3** tắt slow-mo ngắm trong co-op. **Q4** chết do bẫy/quái/boss (hoặc rơi vực mà dây không giữ) = *gục* 3s (`coopDownedSeconds`) rồi hồi cạnh bạn + bất tử 2s (`coopRespawnInvulnerableSeconds`; bất tử không chặn rơi vực); đội thua khi **cả hai** cùng gục. **Q5** dây dài tối đa 4u, căng từ 3.5u, tự cuộn 3u/s sau 0.4s (số `coopRope*` trong `GameBalance`, chỉnh sau test tay). **Q6** tự cuộn kéo người treo lên; người treo vẫn phóng được. **Q7** 1 lần cứu = người treo đã xuống dưới vạch rơi của mình (hoặc hết lượt + đang rơi) rồi đáp an toàn nhờ dây, tối đa 1/lần treo. **Q8** buff áp cả đội (1 máy: ai chạm thẻ trước; online: luân phiên host/khách); RopeRange +20%/lần, **trần 3 lần** (`coopRopeRangeStackCap`). **Q9** coin = #21/#22 trên điểm đội + coin cả đội, không chia đôi; mỗi máy × buff skin của mình; huy hiệu mỗi máy +1. **Q10** P2 chọn trong skin đã sở hữu (được trùng P1) và có buff skin; tint P1 cam / P2 xanh. **Q11** 1 lượt quảng cáo hồi sinh chung đội cho cả run, hồi cả hai; mạng dự phòng 1 lượt chung; khiên riêng từng người. **Q12** boss luân phiên P1/P2 mỗi skill, `KeepAbovePlayer` theo người cao nhất. **Q13** mất kết nối online: chờ 10s (`coopReconnectGraceSeconds`) rồi kết thúc như thua. **Q14** run co-op không vào bảng xếp hạng cục bộ; thành tựu tích luỹ vẫn tính. **Q15** không FTUE riêng, lần đầu hiện thẻ 2 dòng. **Q16** hai người đi xuyên nhau, quả thuộc người chạm trước, 1 người chạm Portal là cả đội qua. **Q17** online: Tạm dừng không dừng trận. **Q18** VFX cứu bạn ở 5f; Rope Trail = chỉ màu dây theo độ hiếm skin P1 (món Tủ đồ riêng để sau). **Q19** Phase 5 → 6 → 8. **Q20** người dùng tự cài ParrelSync ở 6b. Chi tiết gốc + lý do: PHASE5_PLAN. |

## 11. Đặc tả `GameBalance` (ScriptableObject)
Một asset duy nhất `Assets/_Project/Data/GameBalance.asset`. Code không được hard-code các số dưới đây. "Khởi đầu" = giá trị ban đầu, chỉnh tự do.

| Nhóm | Trường | Giá trị | Nguồn |
|---|---|---|---|
| Phóng | `maxLaunches` | 2 (gồm phóng từ đất) | §2, #39 |
| | `maxLaunchHeight`, `minLaunchHeight`, `maxDragDistance`, `aimSlowMoScale` | 7 / 1.5 / 3 / 0.2 (`maxDragDistance`, `aimSlowMoScale` khởi đầu từ code cũ) | #31 |
| | `groundLaunchConsumesCharge` | true | #39 |
| Dậm xuống | `tapMaxDuration`, `diveSpeed` | 0.2 / 15 (asset; mặc định code 25) | #40 |
| | `launchRefillOnKill`, `landingNormalThreshold`, `wallBounceFactor` | 1 / 0.5 / 0.6 | #33, #34 |
| | `landingMaxVerticalSpeed`, `landingSurfaceTolerance` | 0.05 / 0.05 | #36 |
| Đặt item | `itemClearance` | 1 | #37 |
| | `stompNormalThreshold` | 0.5 (pháp tuyến va chạm y > 0.5 = từ trên) | #15, LEGACY |
| | `stompBounceVelocity` | 6 (khởi đầu) | LEGACY |
| Combo | `comboStartLaunches` / `comboStartMultiplier` | 5 / 1.5 | §4 |
| | `comboMaxLaunches` / `comboMaxMultiplier` | 10 / 2.0 | §4 |
| Điểm | `fruitPoints`, `enemyKillPoints` | 10 / 25 | #16 |
| | `heightPointsPerUnit` | 1 | §4, #17 |
| Ải | `stageHeights` (SpeedRush/Survival/Hybrid/Boss) | 150 / 250 / 300 / 150 | §3 |
| | `speedRushTimeLimit`, `speedRushReviveBonusSeconds` | 90 / 15 | #18 |
| | `checkpointSpacing` | 50 | #24 |
| Boss | `bossWidthRatio` / `bossHudReserveRatio` / `bossPortalClearance` / `bossPlayerScreenY` | 0.55 / 0.12 / 4u / 0.38 | #45 |
| | `bossSwayRange` / `bossSwaySpeed` / `bossIntensityBonus` | 0.8 / 0.6 rad/s / 0.5 | #45, #46 |
| Spawn (mỗi loại ải) | `fruitRate` / `enemyRate` / `hazardRate` (%) | SpeedRush 100/0/0 · Survival 10/50/40 · Hybrid 50/25/25 · Boss 40/30/30 (khởi đầu, từ LevelConfig cũ) | #30, LEGACY |
| | `spawnIntervalY` | 5 (khởi đầu) | LEGACY |
| Hồi sinh | `reviveCountdownSeconds` | 5 | §7 |
| | `reviveInvulnerableSeconds` | 2 | §7 |
| | `adRevivesPerRun` | 1 | #23 |
| Kinh tế | `pointsPerFruitCoin` | 100 | §5 |
| | `fullRunCoinMultiplier`, `badgesPerFullRun` | 2 / 1 | §5, #29 |
| Gacha | `singlePullCost`, `tenPullCost` | 500 / 4.500 | §6 |
| | `rates` Common/Rare/Epic/Legendary | 70 / 20 / 9 / 1 (%) | §6, #2 |
| | `pityPulls` | 50 | §6, #1 |
| | `duplicateRefundRatio` | 0.5 (trên giá thực trả mỗi lượt) | #26 |
| Shop | `shopPrices` Common/Rare/Epic/Legendary | 2.000 / 4.000 / 7.000 / 10.000 | #8 |
| Buff skin | Rare | +5% coin | §6 |
| | Epic | +5% `maxLaunchHeight`, +5% coin | §6, #42 |
| | Legendary | +1 lần phóng (`extraLaunches`), +10% coin, +1 khiên/ải | §6, #10 |
| Buff roguelike | `roguelikeLaunchHeightBonus`, `roguelikeFruitMagnetRadius`, `roguelikeRopeRangeBonus`, `roguelikeExtraLifeCount` | +1u / 2.5 / +20% / 1 | #11, #30, #42, #44 |
| | `roguelikeExtraLaunches` / `roguelikeExtraLaunchesCap`, `roguelikeCoinBonus` | 1 / 2, +20% | #43, #44 |
| | `buffChoicesPerStage` | 3 | §7 |
| Co-op | `teamRescueBonusPerSave`, `teamMultiplierCap` | 0.1 / 1.5 | #3 |
