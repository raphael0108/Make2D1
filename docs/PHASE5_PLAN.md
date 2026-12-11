# PHASE 5 (+6) – Kế hoạch Co-op

> Trạng thái: **Q1–Q20 đã chốt theo mặc định (2026-12-09, ghi ở GDD_v2 §10 #75)**; đang làm Phase 5. PUN 2 v2.55 đã kiểm tra còn trên Asset Store (hỗ trợ Unity 2022).
> Phạm vi: Phase 5 = Co-op **1 thiết bị** (ROADMAP), Phase 6 = Co-op **2 thiết bị** (mạng). Mục Phase 7 đã hoãn (Rope Trail theo skin, VFX cứu bạn) gộp vào đây.

---
## Tiến độ
- [x] **5a – Dữ liệu & logic thuần (2026-12-09).** Assembly `Poinpy.Coop` (tham chiếu `Poinpy.Runtime`; test EditMode tham chiếu thêm); nhóm `coop*` trong `GameBalance` (+ menu `Poinpy/Build/Apply Coop Balance`, đã ghi 15 trường vào asset); `RopeRules`, `RescueTracker`, `CoopDeathPolicy`, `TeamScore`, `CoopRewards`, `BossTargetSelector`; `BuffRules.RopeRangeCap` + `RunBuffs` chặn RopeRange ở trần (pool `BuffMode.Coop` đã có RopeRange); chuỗi vi/en `coop.*`. Quyết định thực thi: rơi vực mà dây không giữ cũng là *gục* (hồi cạnh bạn sau 3s) thay vì chết hẳn, để khớp "chỉ thua khi cả hai cùng rơi/gục". 44 test EditMode mới (861 → 905) + 106 PlayMode pass (bot ở 60 và 30 fps, `POINPY_BOT_FPS`).
- [x] **5b – Seam đa người chơi trong Runtime (2026-12-09).** `PlayerHandle`/`PlayerRoster` (lớp thuần, không phải MonoBehaviour: mỗi component dựng roster Solo trong `Awake` từ field cũ nên **scene không phải dựng lại**, có property `Roster` để co-op nạp roster 2 người); `FallDeathLine`, `SpeedRushClock`, `StageSession`, `RunDirector`, `GameFlowController` đọc roster; `IDeathPolicy` + `SoloDeathPolicy` (`GameFlowController.DeathPolicy`); `PlayerLauncher.PlayerIndex` + `GameEvents.PlayerLaunchedIndexed/PlayerLandedIndexed` (event Solo cũ vẫn bắn); `TimeScaleService.SlowMoAllowed`; `PointerZoneRouter`/`ZonedPointerSource` (chia chạm theo vùng + fingerId); `FeelDirector` lấy người chơi chính qua roster. Test: 8 EditMode mới (905 → 913) + `SoloRun_FixedSeed_BotSignatureUnchangedBySeamRefactor` (chữ ký run Solo seed 12345 chụp TRƯỚC refactor, giống nhau ở 60 và 30 fps). Kết quả cuối: 913 EditMode + 107 PlayMode pass ở 60 và 30 fps. **Chưa làm (để 5c–5e):** `TutorialDirector` giữ nguyên (chỉ Solo, theo kế hoạch); `BossController`/`KeepAbovePlayer` vẫn nhận một `PlayerLife` (chọn mục tiêu theo `IBossTargetSelector` làm ở 5e); khiên/buff roguelike vẫn gắn người chính; `ICameraTargetProvider` làm cùng `CoopCameraRig` ở 5d; `StageSession` tính độ cao/điểm theo người chính (điểm riêng từng người ở 5e).
- [x] **5c – Dây + sandbox (2026-12-09).** `RopeLink` (DistanceJoint2D maxDistanceOnly + lò xo giảm chấn + neo khối lượng ×`coopRopeAnchorMassRatio` + tự cuộn có chốt tới khi người treo đáp đất; neo bị ghim vị trí khi bạn treo DƯỚI; bạn bay ngang/lên (phóng/quăng) thì không cuộn/ghim), `RopeRenderer` (LineRenderer 16 đoạn, võng theo `RopeRules.SagDepth` khi chùng, thẳng + sáng khi căng; sprite `COOP_Rope` là ảnh minh hoạ 2 mèo + dây nên KHÔNG tile được → vẽ gradient cam–tím), `CoopSandbox` + menu `Poinpy/Debug/Coop Sandbox` (scene `Scenes/Debug/CoopSandbox.unity`: sàn trái/phải + hố 4u + 4 bục một chiều + tường nảy, 2 player prefab Solo tint P1 cam/P2 xanh, slow-mo tắt, bot P2 phím B). Hai người đi xuyên nhau bằng `Physics2D.IgnoreCollision` (không đụng ma trận layer). Input PC: nửa TRÁI màn hình = P1, nửa PHẢI = P2 (`PointerZoneRouter`); S/↓ = dậm P1/P2, R hồi về đầu. Chưa làm (để 5d–5e): vạch rơi nhóm thật, camera TargetGroup, chết/gục theo `CoopDeathPolicy`; `RescueTracker` mới chỉ nối trong sandbox (vạch rơi sandbox cố định). Test: +2 EditMode (913 → 915), PlayMode `CoopRopeSandboxTests` 5 test (dựng, treo+neo giữ+tự cuộn+đếm 1 lần cứu, neo phóng được, quăng kéo bạn, hai người cùng bay rồi hồi).
- [x] **5d – Scene CoopGame ngang + camera + Hub (2026-12-09).** Test tay 5c đạt (dây không giật, lực kéo ngược khi phóng lúc treo hợp lý, tốc độ cuộn vừa) → không đổi số `coopRope*`. Lỗi FTUE chập chờn ở 5c: chạy PlayMode 3 lần liên tiếp đều 112/112 → không tái hiện, giả thuyết rò `SlowMoAllowed` chưa chứng minh (cờ đã reset ở `TearDown` sandbox + `OnDestroy` bootstrap); theo dõi tiếp. Mới: `SceneId.CoopGame` (+ Build Settings, nhạc Gameplay), menu `Poinpy/Build/Coop Game Scene` (tái dùng `GameSceneBuilder.Build(target, extend)`, thêm `CoopGameBootstrap`), `CoopGameBootstrap` (order −500: màn ngang, tắt slow-mo, sinh P2 + skin Q10 + tint, đi xuyên nhau, nạp roster 2 người vào 5 component, dây, vạch rơi nhóm, chia chạm, bot P2 phím B), `CoopCameraRig` + `CoopCameraMath` (giữa 2 người, zoom min/max, sàn = trọn bề rộng cột), `CoopLayout` + `CoopZoneOverlay` (vùng chạm = chia đôi màn hình; hai dải bên cột chơi tô màu P1 cam/P2 xanh), `CoopBot` (tách từ sandbox). Seam Runtime (không tham chiếu Coop): `ICameraFramingProvider` + `GameCameraRig.FramingProvider`, `FallDeathLine.Exempt/MarginOverride`, `CoopLaunchIntent` (Hub→CoopGame, Chơi lại vào đúng scene), `SkinCycler`. Hub: nút "2 người" bật + hàng ‹ skin P2 › trong popup chọn chế độ; Hub luôn ép dọc. **Lệch kế hoạch có chủ đích:** vùng chạm là NỬA màn hình (không chỉ hai dải bên) để kéo thả trên cột chơi cũng được. **Chưa làm (→5e):** luật gục/đội thua (`CoopDeathPolicy`; hiện rơi vực dùng `FallDeathLine` Solo → người dưới vạch mà không được dây giữ = chết = bảng hồi sinh), HUD 2 người + popup bố cục ngang (HUD/Pause/Revive vẫn bố cục dọc – sẽ xấu ở màn ngang), buff skin P2, RopeRange từ buff, điểm riêng, boss nhắm P1/P2. Test: +13 EditMode (915 → 928), +1 PlayMode `HubCoopButton_LoadsCoopGame_…`; `HubFlowTests` đổi: nút Co-op mở. Kết quả cuối: 928 EditMode + 113 PlayMode pass ở 60 và 30 fps, 0 `error CS`, `SoloRun_FixedSeed` giữ nguyên.
- [ ] 5e – Luật đội + HUD + run trọn vẹn — **ĐANG LÀM (2026-12-09, phiên 1 dừng sớm).** Xong: lỗi 0a (gốc: co-op còn dùng `SoloDeathPolicy` → P2 bot rơi vực = cả đội mở bảng Hồi sinh, `timeScale=0` nên P1 hết điều khiển; input/lượt phóng đã riêng từng người, không phải gốc) → `CoopTeamDeathPolicy` cắm vào `GameFlowController.DeathPolicy` (một người chết = gục `coopDownedSeconds` rồi hồi cạnh bạn + bất tử; cả hai cùng chết = đội thua); `CoopGameBootstrap.UseInputSource` (seam test); PlayMode `CoopGame_BotPlayer2On_Player1KeepsLaunchingAfterEachLanding` pass; dọn `InitTestScene*` + .gitignore; CoopSandbox.unity chỉ đổi fileID → restore. **Còn lại:** rơi vực có dây giữ vs không (`FallDeathLine.Exempt` đã có, chưa nối `RescueTracker`/hệ số), hồi sinh quảng cáo chung đội (Q11), HUD 2 người (lượt phóng riêng, nhãn P1/P2, dải màu mọi biome, banner mục tiêu, pill nhỏ), popup ngang, buff cả đội/ai chạm trước, boss luân phiên, coin/điểm đội, Portal, không ghi Xếp hạng. **Phiên 2 (2026-12-10):** sửa vùng chạm (bot P2 bật → P1 cả màn hình; hai người: chấm màu điểm bắt đầu kéo + mũi tên chỉ về nhân vật ở nửa kia; xem CHANGELOG) + chẩn đoán FTUE chập chờn (không tái hiện, theo dõi tiếp). Kết quả: 929 EditMode + 114 PlayMode pass ở 60 fps; ở 30 fps 113/114 lần đầu (test bot-P2 chập chờn do seed ngẫu nhiên → đã ghim seed, pass 30+60), `SoloRun_FixedSeed` pass.
  - **5e-2b (2026-12-11) – luật đội xong:** điểm/combo riêng + điểm đội (`CoopTeamScoring`), coin theo điểm đội 1 lần/run (`CoopRunRewards`), đếm cứu (`RescueTracker` → hệ số + `RunRescues`), buff cả đội + RopeRange, boss luân phiên P1/P2 + tô màu cảnh báo, Co-op không ghi Xếp hạng (thành tựu vẫn tính). Quyết định: hệ số cứu áp tại lúc chốt từng ải; đòn boss chỉ trúng người bị nhắm; boss vẫn reset chu kỳ khi bất kỳ ai hồi (event cũ). **Còn lại của 5e:** HUD 2 người, popup ngang, hồi sinh quảng cáo chung đội (Q11), Portal kéo cả đội (Q16).
- [ ] 5f – Hoàn thiện + mục hoãn Phase 7

---
## 1. Tóm tắt Co-op theo GDD_v2

| Chủ đề | GDD nói gì | Chỗ còn trống (→ câu hỏi §7) |
|---|---|---|
| Số người | 2. Hai chế độ: 1 thiết bị (§2) và 2 thiết bị Photon PUN 2 (§2). Popup chọn chế độ ở Hub: 1 người / 2 người (1 hay 2 thiết bị) (§8). | – |
| Điều khiển | 1 máy: màn **ngang**, 2 vùng joystick ở 2 góc dưới (P1 trái, P2 phải, khác màu); mỗi vùng = kéo-thả để phóng như Solo (#4). Dậm xuống: chạm nhanh trong vùng (#40). | Slow-mo khi ngắm (Solo làm chậm *toàn bộ* thời gian) → Q3. |
| Dây (Rope) | Hai Poinpy nối **dây đàn hồi**: căng thì kéo người kia, có thể "quăng" bạn hoặc kéo bạn lên khi bạn rơi. ROADMAP: `DistanceJoint2D` (maxDistanceOnly) + lực lò xo khi căng, render LineRenderer nhiều đoạn / sprite `COOP_Rope` (`Art/Poinpy/Player_Animations/Coop_Rope`, `Extra_v1/Rope_Coop`), căng–chùng liền mạch, điểm neo dây chung mọi skin. | **Không có số nào** (độ dài, độ cứng, tốc độ kéo) → Q5. |
| Rope Trail | Tủ đồ "+ Rope Trail sau này" (§6); Phase 7 hoãn "Rope Trail theo skin" sang sau Phase 5. | Có làm ở Phase 5 không, mở bằng gì → Q18. |
| Cứu bạn | Người rơi được kéo lên nếu người kia bám platform; **chỉ thua khi cả hai cùng rơi** (ROADMAP P5). Số lần cứu tăng điểm đội (#3). | Định nghĩa "1 lần cứu"; kéo lên tự động hay thủ công → Q6, Q7. Chết do bẫy/quái của 1 người → Q4. |
| Điểm | Điểm riêng từng người + **Điểm đội = tổng 2 người × (1 + 0.1 × số lần cứu, tối đa ×1.5)**; hiển thị riêng từng người (#3). `GameBalance.teamRescueBonusPerSave` 0.1, `teamMultiplierCap` 1.5 đã có. | Điểm độ cao tính riêng mỗi người (mặc định). |
| Coin | Công thức #21/#22 (100 điểm = 1 coin, ×2 khi thắng, buff skin/roguelike). | Co-op: dùng điểm đội? ai nhận coin, buff skin của ai → Q9. |
| Hồi sinh | 1 lần quảng cáo **cho cả run** (#23), 5s đếm ngược, hồi ở checkpoint + 2s bất tử; mạng dự phòng (#11), khiên (#10/#52). | Co-op: lượt quảng cáo chung đội hay mỗi người; hồi cả hai; 2 máy thì ai xem → Q11. |
| Boss | Boss bất tử treo đỉnh khung camera, skill nhắm theo độ cao player (#45/#46). | Nhắm ai khi có 2 người; camera zoom đổi khung boss → Q12. |
| Buff RopeRange | Pool Co-op thêm "mở rộng phạm vi dây" **+20%/lần, cộng dồn** (#30, tạm, chỉnh ở Phase 5). Code đã có: `BuffEffect.RopeRange`, `BuffMode.Coop`, `RunBuffs.RopeRangeBonus`, `GameBalance.roguelikeRopeRangeBonus`. | Trần cộng dồn; ai chọn buff; buff áp cả đội → Q8. |
| Skin | Buff skin: Rare/Epic/Legendary (+coin, +5% `maxLaunchHeight`, +1 lượt, +1 khiên/ải). ROADMAP: biến thể màu P1/P2. | P2 trên 1 máy mặc skin gì, có được buff không → Q10. |
| Camera | Cinemachine TargetGroup, zoom-out theo khoảng cách (min/max), ở zoom xa nhất nhân vật + coin vẫn đọc được. | Màn ngang + lòng màn 12u → xem §3.4, Q2. |
| Mạng (P6) | Photon PUN 2, phòng **mã 4 số**, màn chờ, báo mất kết nối, icon ping; Master Client tính vật lý dây; Client đồng bộ bằng interpolation. | Có giữ PUN 2 không → Q1. |

---
## 2. Phương án mạng (cho Phase 6)

| | a) Netcode for GameObjects + Relay/Lobby (UGS) | b1) Photon PUN 2 | b2) Photon Fusion 2 | c) 1 máy (local) |
|---|---|---|---|---|
| GDD | Không nhắc | **Đã chọn** (§2, ROADMAP P6) | Không nhắc | **Có** – chính là Phase 5 |
| Unity 2022.3 + Android | Hỗ trợ (NGO 1.x). Multiplayer Play Mode **không** dùng được trên 2022.3 → vẫn phải ParrelSync | Hỗ trợ, rất phổ biến | Hỗ trợ | Không phụ thuộc gì |
| Mã phòng 4 số | Lobby/Relay sinh join code 6 ký tự; muốn 4 số phải tự query Lobby theo data field | **Tự nhiên**: tên phòng = 4 số, `JoinRoom("1234")` | Session name = 4 số, dễ | Không cần |
| Mô hình host tính vật lý | Host-mode có sẵn, `NetworkRigidbody2D`; tự viết gửi input | Không có sẵn: tự viết input RPC + snapshot qua `RaiseEvent` (đơn giản, đủ cho 2 người) | Host-mode tick-based, prediction/rollback; vật lý 2D cần addon Physics | – |
| Độ khó | Trung bình–cao (UGS project, Auth ẩn danh, Relay, Lobby, NGO) | **Thấp–trung bình** (API ít, tài liệu nhiều) | Cao (tư duy tick/rollback, đổi cấu trúc player) | Thấp |
| Chi phí | Free tier UGS (giới hạn theo dùng thực tế) | Free 20 CCU (đủ test + bản đầu) | Free 20 CCU | 0 |
| Nhược | Nhiều dịch vụ phải cấu hình; join code dài | **PUN 2 ở chế độ bảo trì** (Photon khuyến nghị Fusion cho dự án mới) – cần kiểm tra còn tải được trên Asset Store; không có prediction | Học lâu, refactor player nặng, khó vừa phiên ~80k token | Chỉ chơi cùng 1 máy, màn ngang chật |

*Giá/tình trạng gói là theo hiểu biết hiện có, **chưa kiểm tra lại trang chính thức** – người dùng xem lại khi import.*

**Đề xuất mặc định:**
1. **Phase 5 = local 1 máy** (GDD cho phép, rủi ro thấp nhất, dựng toàn bộ gameplay co-op: dây, cứu, camera, điểm đội, HUD). Không có dòng code mạng nào.
2. **Phase 6 = Photon PUN 2** (đúng GDD, mã 4 số dễ nhất, 2 người không cần prediction) nhưng **sau một lớp trừu tượng `ICoopTransport`** + bản `LoopbackTransport` (giả lập trong 1 process, có trễ/mất gói) để test không cần Photon. Nếu PUN 2 không còn tải được → thay adapter bằng Fusion 2 (Shared/Host) hoặc NGO mà không đụng gameplay.

---
## 3. Kiến trúc

### 3.1 Nguyên tắc
- **Solo không đổi hành vi, không phụ thuộc mạng/co-op.** Toàn bộ suite Solo hiện có (861 EditMode + 106 PlayMode) phải pass ở mọi phiên.
- Assembly mới: `Poinpy.Coop` (tham chiếu `Poinpy.Runtime`; Runtime **không** tham chiếu ngược) và `Poinpy.Coop.Net.Photon` (define constraint `POINPY_PHOTON`, mặc định tắt – giống `POINPY_ADMOB`). Runtime chỉ thêm **seam** (interface/roster), không thêm logic co-op.
- Logic thuần (luật dây, cứu, điểm đội, hồi sinh đội, chia coin, chọn mục tiêu boss, tin nhắn mạng) → class thuần + EditMode test. Số liệu → `GameBalance` nhóm `coop*` (đã có `teamRescueBonusPerSave`, `teamMultiplierCap`, `roguelikeRopeRangeBonus`).
- Scene: scene riêng `CoopGame` dựng bằng Editor script `Poinpy/Build/Coop Game Scene` (tái dùng `GameSceneBuilder`/`GameUiBuilder` theo tham số), không sửa tay YAML.

### 3.2 Seam cần thêm vào Runtime (phiên 5b – refactor không đổi hành vi)
Hiện có 6 chỗ giữ **một** player qua `[SerializeField]`: `FallDeathLine`, `GameFlowController`, `RunDirector`, `SpeedRushClock`, `StageSession`, `TutorialDirector` (+ `FeelDirector` dùng `FindObjectOfType<PlayerLauncher>`). `GameEvents` (`PlayerLaunched`, `ScoreChanged`, `ComboChanged`, `LaunchChargesChanged`…) không mang id người chơi.
- `PlayerRoster` (scene component, đăng ký trong Awake): danh sách `PlayerHandle` {index, Launcher, Life, Shield, Stomp, …}. Solo = roster 1 phần tử; các component trên đọc roster thay vì field đơn (Tutorial giữ nguyên, chỉ Solo).
- `PlayerLauncher.PlayerIndex` + event co-op song song có index (`CoopEvents.Launched(int)`, `ScoreChanged(int,int)`…). Event Solo cũ vẫn bắn như cũ (âm thanh/feel không phải sửa).
- `IPointerSource` đã có seam → thêm `ZonedPointerSource(rect)`: chạm **bắt đầu** trong vùng của P nào thì thuộc P đó tới khi nhả (theo `fingerId`), dùng chung một `LegacyPointerSource` đọc touch.
- `IDeathPolicy` / `ITeamOutcome`: Solo = chết là mở bảng hồi sinh (như cũ); Co-op = `CoopDeathPolicy` (xem 3.3).
- `ICameraTargetProvider`: Solo = follow Y như cũ; Co-op = TargetGroup.
- `TimeScaleService`: thêm cờ `SlowMoAllowed` (Co-op tắt – Q3).

### 3.3 Gameplay co-op 1 máy (Phase 5)
- **Dây `RopeLink`:** `DistanceJoint2D` maxDistanceOnly giữa 2 điểm neo chung (tâm collider thân) + lò xo phụ khi vượt `ropeSlackLength` (cảm giác đàn hồi, cho "quăng"). Độ dài hiệu dụng = `ropeMaxLength × (1 + RopeRangeBonus)`. Render: LineRenderer ~16 đoạn, độ võng theo đường cong khi chùng, thẳng khi căng; texture `COOP_Rope` tile. Mọi cập nhật vật lý ở `FixedUpdate`.
- **Neo & cứu:** người đang đáp trên đất (theo `LandingRules`) là **điểm neo**: tăng khối lượng tạm (`ropeAnchorMassRatio`) để không bị kéo tuột theo. Người kia treo dưới (dây căng, không đứng đất) → trạng thái *Treo*; sau `ropeReelDelay` dây tự cuộn (`ropeReelSpeed`) kéo lên tới mép platform (Q6). Người treo vẫn phóng được nếu còn lượt. **1 lần cứu** = người đó ở trạng thái Treo dưới mức rơi vực *của mình* (hoặc hết lượt và đang rơi) rồi được giữ lại và đáp an toàn (Q7) → `RescueTracker` cộng cho đội.
- **Chết & thua đội (`CoopDeathPolicy`):** rơi vực tính theo **vạch rơi của nhóm** (đáy khung camera nhóm − lề). Một người dưới vạch nhưng dây còn giữ bởi người kia đang neo → không chết. Đội thua khi **cả hai** cùng dưới vạch / cùng "gục". Chết do bẫy/quái/boss của 1 người → *gục* (`coopDownedSeconds`, ~3s, treo trên dây, người kia vẫn chơi) rồi hồi cạnh bạn + 2s bất tử (Q4). Khiên chặn trước (mỗi người khiên riêng theo skin).
- **Hồi sinh đội:** khi đội thua → bảng hồi sinh như Solo (1 lượt quảng cáo **chung đội cho cả run**), hồi **cả hai** tại checkpoint gần nhất, 2s bất tử, combo reset. Mạng dự phòng = 1 lượt chung đội (Q11).
- **Checkpoint/Portal:** ai chạm cũng kích hoạt cho đội. Portal: 1 người chạm → cả đội qua (người kia bị hút theo dây) (Q16).
- **Điểm (`TeamScore`):** quả/quái cộng cho người ăn, nhân combo **của người đó**; độ cao riêng (cao nhất mỗi người). Điểm đội theo #3. HUD hiện P1 · P2 · Đội ×hệ số.
- **Coin (`CoopRewards`):** áp công thức #21/#22 trên **điểm đội** + coin nhặt cả đội (Q9).
- **Buff:** buff roguelike áp **cả đội** (độ cao phóng, lượt, hút, coin, RopeRange); pool `BuffMode.Coop`. 1 máy: ai chạm thẻ trước là chọn (Q8).
- **Boss:** `BossController` nhận mục tiêu qua `IBossTargetSelector` (Solo = player duy nhất; Co-op = luân phiên P1/P2 mỗi skill, telegraph đổi màu theo người bị nhắm) (Q12). `KeepAbovePlayer` dùng người **cao nhất**.
- **Speed Rush:** đồng hồ chung; hết giờ = đội thua (+15s quảng cáo chung).
- **Va chạm 2 người:** không va chạm nhau (layer ignore), tránh kẹt chồng (Q16).

### 3.4 Màn ngang, camera, input
- Lòng màn vẫn **12u** (mọi chunk 10 ô giữ nguyên – không viết lại generator). Màn ngang: cột chơi ở **giữa**, hai dải hai bên = **vùng điều khiển P1/P2** (trùng ý "2 góc dưới" của GDD, nhưng cao cả màn để chạm thoải mái) + nền parallax/trang trí. Camera đóng khung theo **chiều cao** chứ không theo bề ngang.
- Zoom: `orthographicSize = clamp(f(khoảng cách dọc 2 người + lề), coopZoomMin, coopZoomMax)`; `coopZoomMax` phải ≥ độ dài dây tối đa (kể cả RopeRange cộng dồn tới trần) để người treo luôn trong khung → trần RopeRange là bắt buộc (Q8). Kiểm tra "đọc được ở zoom xa nhất": test bố cục đo cỡ player/coin theo pixel ở 3 tỉ lệ ngang (16:9, 19.5:9, 20:9).
- Hướng màn: `Screen.orientation` đổi khi vào/ra `CoopGame` (Hub/Solo giữ dọc). Mọi popup trong trận (Pause, Hồi sinh, Game Over, chọn buff, RunComplete, Cài đặt) cần **bố cục ngang** + test bố cục như các `*LayoutTests` hiện có.
- PC/Editor: P1 = chuột vùng trái; P2 = chuột vùng phải (không đồng thời) **hoặc** bot (`CoopBot`). Phím tắt debug P2 (tuỳ chọn) chỉ trong Editor.

### 3.5 Online (Phase 6) – host/authority & đồng bộ
- **Master Client = authority duy nhất**: chạy toàn bộ vật lý (2 player, dây, quái, bẫy di động, boss, item). Client chỉ gửi **input** và hiển thị **snapshot**. Không prediction (2 người, co-op, chấp nhận trễ phóng ~RTT); client vẽ đường ngắm cục bộ ngay khi kéo để không có cảm giác trễ khi ngắm.

| Dữ liệu | Hướng | Cách |
|---|---|---|
| Seed run, biome, skin 2 người, buff đã chọn | Host → Client | Room properties lúc bắt đầu run / mỗi ải. Client tự dựng ải bằng `StageBuilder` (đã tất định theo seed) + đối chiếu **chữ ký layout** (hash) – lệch thì báo lỗi, huỷ run. |
| Input: bắt đầu ngắm, vector kéo, thả (phóng), dậm | Client → Host | Event tin cậy, có số thứ tự; host áp vào player của client ở FixedUpdate kế tiếp. |
| Vị trí/vận tốc/trạng thái anim 2 player, điểm giữa dây | Host → Client | Snapshot ~20 Hz (không tin cậy), client **nội suy** trễ ~100ms; ngoại suy tối đa 1 snapshot khi thiếu. |
| Bẫy di động | – | Không gửi: `MovingHazardPath` thuần → chạy theo **thời gian mạng chung** (`PhotonNetwork.Time`). |
| Quái (vị trí) | Host → Client | Gộp vào snapshot, tần suất thấp (~10 Hz), id theo chỉ số spawn của layout. |
| Quả/coin đã ăn, quái chết, checkpoint, khiên vỡ, gục/hồi, rescue | Host → Client | Event tin cậy với id theo layout. |
| Boss: skill + mục tiêu + seed skill | Host → Client | Event lúc bắt đầu telegraph; client tự chạy hình; va chạm chỉ tính trên host. |
| Chọn buff, hồi sinh (quảng cáo), RunComplete/Game Over, chốt coin | Hai chiều | Event tin cậy; **mỗi máy tự chốt coin vào save của mình** khi nhận kết quả run từ host. |

- **Trễ:** icon ping 3 mức (xanh < 100ms, vàng < 200ms, đỏ). **Mất kết nối:** đối phương rớt → dừng trận, overlay "Đang chờ bạn kết nối lại…" `coopReconnectGraceSeconds` (10s) dùng `ReconnectAndRejoin`; quá hạn → kết thúc run như **thua** (#22) cho máy còn lại, về Hub kèm thông báo (Q13). Host rớt: không chuyển authority (client không có state) → client kết thúc run như trên.
- **Tạm dừng online:** menu Tạm dừng không dừng trận (Q17). Hit-stop/slow-mo/rung chỉ là hiệu ứng hiển thị cục bộ, **không** đổi `timeScale` trên host.

### 3.6 Tái dùng code Solo
| Tái dùng nguyên | Thêm seam nhỏ | Mới hoàn toàn (Poinpy.Coop) |
|---|---|---|
| `LaunchMath`/`LaunchRules`/`LandingRules`/`LaunchCharges`, `PlayerStomp`, `PlayerShield`, `PlayerWallBounce`, `PlayerDive`, `ComboTracker`, `ScoreCalculator`, sinh màn + `StageBuilder`, quái/bẫy, `RunState`/`RunBuffs`/`BuffPool`, `RunRewards`, UI kit, `AudioManager`, `FeelDirector` | `PlayerLauncher` (index, slow-mo cờ), `PlayerRoster`, `GameFlowController` (death policy), `FallDeathLine`/`GameCameraRig` (target provider), `BossController` (target selector), `SpeedRushClock`/`StageSession` (roster) | `RopeLink`/`RopeRenderer`/`RopeRules`, `RescueTracker`, `CoopDeathPolicy`, `TeamScore`, `CoopRewards`, `ZonedPointerSource`, `CoopCameraRig`, HUD 2 người, `CoopLobby` UI, `ICoopTransport` + Loopback + Photon adapter, `CoopBot` |

---
## 4. Cách test chỉ với 1 máy Windows

1. **EditMode (logic thuần, mọi phiên):** `RopeRules` (độ dài hiệu dụng, trần RopeRange), `RescueTracker`, `CoopDeathPolicy` (bảng trạng thái 2 người), `TeamScore`, `CoopRewards`, `ZonedPointerSource` (chia touch theo vùng/fingerId), `BossTargetSelector`, serialize/deserialize tin nhắn mạng, `SnapshotInterpolator` (bộ đệm, nội suy, ngoại suy).
2. **PlayMode không mạng (Phase 5):** scene `CoopGame` + `CoopBot` điều khiển P2 bằng `ScriptedPointerSource` (đã có từ Tutorial): rơi khỏi platform khi P1 đứng → được cứu, cả hai rơi → bảng hồi sinh, chạm Portal → sang ải, smoke Hub → CoopGame → RunComplete, 0 Error/Exception, Solo smoke vẫn pass.
3. **PlayMode "mạng giả" (Phase 6a):** host + client chạy **trong cùng một process** qua `LoopbackTransport` (2 world tách bằng 2 scene additive hoặc client chỉ là view nhận snapshot), cấu hình trễ 0/100/250ms + mất gói 5% → assert vị trí client hội tụ trong ngưỡng, event item/kill không trùng/không mất, chữ ký layout khớp.
4. **Thủ công với Photon (6b+):** (a) **ParrelSync** – 2 Editor (bản clone dùng symlink, người dùng tự cài package + tạo clone; đóng clone trước khi chạy batchmode test); (b) **Build Windows** `-screen-width 960 -screen-height 540 -popupwindow` chạy 2–3 cửa sổ song song + Editor; (c) giả lập mạng xấu bằng `PhotonNetwork.NetworkingClient.LoadBalancingPeer.IsSimulationEnabled` (PUN `NetworkSimulationGui`); (d) cuối 6d: 2 điện thoại Android thật.
5. **Bài học fps (CHANGELOG 2026-12-08):** bot và test **không chờ theo số frame hay đỉnh quỹ đạo theo frame**: điều kiện theo trạng thái (đã đáp, đang treo, vận tốc), mọi điều khiển bot chạy trong `FixedUpdate`/theo thời gian vật lý, ghim `Time.captureFramerate = 60` ở test PlayMode có bot, có timeout theo thời gian game + thông điệp chẩn đoán; chạy mỗi bộ test bot ít nhất ở 30 và 60 fps một lần trong phiên tạo bot. Trễ mạng giả lập tính bằng thời gian, không bằng frame.

---
## 5. Chia phiên (mỗi phiên ~1 chat Sonnet ~80k token)

### Phase 5 – Co-op 1 thiết bị
**5a – Dữ liệu & logic thuần (không scene).** Assembly `Poinpy.Coop` + `Poinpy.Tests.EditMode` tham chiếu; nhóm `coop*` trong `GameBalance` (+ menu `Poinpy/Build/Apply Coop Balance` chỉ ghi trường thiếu); `RopeRules`, `RescueTracker`, `CoopDeathPolicy`, `TeamScore`, `CoopRewards`, `BossTargetSelector`; `BuffPool` Coop có RopeRange + trần; chuỗi vi/en `coop.*`. *Test tay:* không có (chỉ chạy menu Apply Coop Balance, xem Inspector).

**5b – Seam đa người chơi trong Runtime (refactor, không đổi Solo).** `PlayerRoster`, `PlayerLauncher.PlayerIndex`, event có index, death policy/target provider/boss target seam, cờ slow-mo, `ZonedPointerSource`; sửa 6 component + `FeelDirector`. Chạy đủ suite Solo + Tutorial bot ở 30/60 fps. *Test tay:* chơi 1 run Solo + FTUE replay: phóng, dậm, ngắm slow-mo, chết/hồi sinh, boss – y như trước.

**5c – Dây + sandbox.** `RopeLink` (joint + lò xo + neo khối lượng + tự cuộn), `RopeRenderer` (sprite COOP_Rope, căng/chùng), menu `Poinpy/Debug/Coop Sandbox` (1 màn phẳng nhiều bục, 2 player, P1 chuột trái/P2 bot hoặc chuột phải vùng phải); PlayMode: treo/cứu/quăng. *Test tay:* dây căng–chùng mượt, không giật/nảy điên ở tường, phóng kéo bạn theo, quăng được, người neo không bị kéo tuột, kéo lên tự động đúng tốc độ, không kẹt trong platform một chiều.

**5d – Scene CoopGame ngang + camera + Hub.** `Poinpy/Build/Coop Game Scene` (tái dùng builder Solo), xoay màn ngang khi vào/ra, cột chơi giữa + 2 vùng điều khiển có màu P1/P2, `CoopCameraRig` (TargetGroup, zoom min/max), vạch rơi nhóm, Hub: bật "2 người – 1 máy" + chọn skin P2 (Q10), tint P1/P2. *Test tay:* trên điện thoại thật: 2 người chạm cùng lúc không lẫn ngón; zoom xa nhất vẫn thấy rõ mèo/coin; xoay ngang/dọc khi vào/ra không méo UI Hub.

**5e – Luật đội + HUD + run trọn vẹn.** `CoopDeathPolicy` vào `GameFlowController` (gục/hồi cạnh bạn, đội thua, hồi sinh cả hai), HUD 2 người + điểm đội ×hệ số + chữ nổi "Cứu bạn!", popup ngang (Pause/Hồi sinh/Game Over/Buff/RunComplete/Cài đặt) + `CoopLayoutTests` 3 tỉ lệ, buff Coop, boss luân phiên mục tiêu, Speed Rush chung, chốt coin co-op; smoke PlayMode Hub → CoopGame → RunComplete + bot cứu bạn. *Test tay:* chơi hết 1 run 4 ải 2 người: cứu bạn tăng hệ số, cả hai rơi → bảng hồi sinh, quảng cáo 1 lần/run, boss đổi mục tiêu, coin cộng đúng vào save.

**5f – Hoàn thiện + mục hoãn Phase 7.** VFX + SFX cứu bạn, dây sáng khi căng, Rope Trail theo skin (nếu Q18 = có), thẻ hướng dẫn co-op lần đầu (Q15), thành tựu/xếp hạng co-op (Q14), chỉnh số sau test tay. Đóng Phase 5 (tick ROADMAP, archive plan). *Test tay:* checklist "Xong khi" của ROADMAP P5 trên điện thoại thật.

### Phase 6 – Co-op 2 thiết bị
**6a – Lớp mạng trừu tượng + Loopback (không Photon).** `ICoopTransport`, tin nhắn (Input/Snapshot/Event, có seq), `HostSimulation` (áp input client), `ClientView` + `SnapshotInterpolator`, `LoopbackTransport` có trễ/mất gói; PlayMode 2 vai trong 1 process. *Test tay:* không (chỉ quan sát scene debug loopback trễ 250ms).

**6b – Photon adapter + Lobby.** Người dùng import PUN 2 + AppId; `PhotonCoopTransport` sau `POINPY_PHOTON`; Lobby: tạo phòng mã 4 số (trùng → sinh lại), nhập mã, màn chờ, huỷ, icon ping; Hub "2 người – 2 máy". Không bật define thì project vẫn compile + test xanh. *Test tay:* ParrelSync/2 build Windows: tạo – nhập mã – vào phòng – huỷ; mã sai; mất mạng ở màn chờ.

**6c – Đồng bộ thế giới & vòng run.** Seed + chữ ký layout, item/kill/checkpoint id, boss events, gục/cứu/hồi sinh, chọn buff, RunComplete/Game Over, chốt coin mỗi máy, mất kết nối + grace 10s. *Test tay:* 2 cửa sổ Windows chơi hết ải 1 với giả lập trễ 150ms + mất gói 3%; rút mạng 5s rồi cắm lại; tắt hẳn 1 máy.

**6d – Máy thật + sửa lỗi.** 2 Android thật, đo ping/độ mượt, chỉnh nội suy, tối ưu băng thông. Đóng Phase 6. *Test tay:* "Xong khi" ROADMAP P6 (2 máy, mã 4 số, hết 1 ải) + 1 run đủ 4 ải.

---
## 6. Rủi ro lớn & cách giảm

| Rủi ro | Giảm |
|---|---|
| Refactor 5b làm hỏng Solo/Tutorial (6 component giữ 1 player, event không có id) | Phiên riêng chỉ refactor, Solo = roster 1 phần tử, chạy đủ suite + bot 30/60 fps, giữ event Solo cũ. |
| Dây `DistanceJoint2D` giật/nảy khi kết hợp tường nảy, platform một chiều, dậm 25u/s, slow-mo | Lò xo có giảm chấn, kẹp vận tốc khi căng, `Rigidbody2D.interpolation`, test sandbox nhiều tình huống trước khi vào run thật; số trong `GameBalance` để chỉnh tay. |
| Màn ngang chỉ thấy ~6u chiều cao nếu khung theo bề ngang → không leo được | Khung theo chiều cao, cột 12u giữa, dải hai bên làm vùng điều khiển; zoom max ràng buộc theo độ dài dây + trần RopeRange. |
| Mọi popup hiện chỉ có bố cục dọc | `CoopLayoutTests` 3 tỉ lệ ngang cho mỗi popup ở 5e; builder dùng tham số orientation, không nhân đôi code. |
| Slow-mo/hit-stop toàn cục làm phiền người kia (1 máy) và phá đồng bộ (online) | Tắt slow-mo trong co-op (Q3); hit-stop online chỉ hình ảnh. |
| Đa chạm trên Android: ngón trượt qua vạch giữa, chạm thứ 3 | Gán theo `fingerId` lúc Began, bỏ qua chạm thứ 3 trong cùng vùng; test thuần + test tay máy thật. |
| PUN 2 bảo trì / không còn tải được | `ICoopTransport` + Loopback làm trước; adapter thay được bằng Fusion/NGO. Kiểm tra Asset Store ngay khi chốt Q1. |
| Lệch sinh màn giữa 2 máy (float, thứ tự RNG) | Client tự dựng + so chữ ký layout; lệch → huỷ run có thông báo, log seed để tái lập. |
| Test chập chờn do bot/fps/mạng giả | Bài học §4.5; timeout theo thời gian game; trễ tính theo thời gian. |
| Phiên quá lớn so với 80k token | Mỗi phiên ≤ ~10 file mới; 5e là phiên nặng nhất → có thể tách 5e-1 (luật đội + HUD) / 5e-2 (popup ngang + boss + coin). |
| Save/coin bị cộng sai hoặc 2 lần ở online | Mỗi máy chỉ chốt coin 1 lần khi nhận event kết quả (cờ run id), test EditMode cho `CoopRewards`; test PlayMode dùng `SavePaths` cô lập như hiện tại. |

---
## 7. Câu hỏi cần chốt (mặc định đề xuất in đậm)

| # | Câu hỏi | Mặc định đề xuất |
|---|---|---|
| Q1 | Công nghệ mạng Phase 6 | **Photon PUN 2 (theo GDD) sau lớp `ICoopTransport`**; nếu PUN 2 không tải được → Fusion 2. |
| Q2 | Bố cục co-op 1 máy | **Màn ngang, cột chơi 12u giữa, hai dải hai bên là vùng điều khiển P1 (trái)/P2 (phải); camera khung theo chiều cao, zoom theo khoảng cách dọc.** |
| Q3 | Slow-mo khi ngắm trong co-op | **Tắt** (cả 1 máy và online). |
| Q4 | Một người chết do bẫy/quái/boss | **"Gục" ~3s treo trên dây rồi hồi cạnh bạn + 2s bất tử; đội chỉ thua khi cả hai cùng gục/cùng rơi.** (Phương án khác: 1 người chết = cả đội mở bảng hồi sinh.) |
| Q5 | Số liệu dây khởi đầu (Claude đặt, chỉnh sau test tay) | **Dài tối đa 4u, bắt đầu căng ở 3.5u, lò xo + giảm chấn vừa phải, tự cuộn 3u/s sau 0.4s.** |
| Q6 | Kéo bạn lên | **Tự cuộn dây khi một người neo trên đất và người kia treo**; người treo vẫn có thể tự phóng. |
| Q7 | Thế nào là "1 lần cứu" | **Người treo đã xuống dưới vạch rơi của riêng mình (hoặc hết lượt phóng và đang rơi) rồi đáp an toàn nhờ dây; mỗi lần treo tính tối đa 1.** |
| Q8 | Buff co-op | **Buff áp cả đội; 1 máy: ai chạm thẻ trước chọn; online: luân phiên (ải 1 host, ải 2 khách, ải 3 host). RopeRange +20%/lần, trần 3 lần (+60%).** |
| Q9 | Coin co-op | **Tính #21/#22 trên điểm đội + coin nhặt cả đội. 1 máy: toàn bộ vào save máy đó, buff coin theo skin P1. Online: mỗi máy nhận đủ cùng số đó × (1 + buff skin của mình), không chia đôi.** Huy hiệu tương tự (mỗi máy +1). |
| Q10 | Skin P2 trên 1 máy | **P2 chọn trong skin máy đã sở hữu (được trùng P1), có buff skin; viền/tint màu P1 cam – P2 xanh để phân biệt.** |
| Q11 | Hồi sinh co-op | **1 lượt quảng cáo chung đội cho cả run, hồi cả hai ở checkpoint; online: ai bấm cũng được (xem trên máy người bấm). Mạng dự phòng: 1 lượt chung đội. Khiên: riêng từng người theo skin.** |
| Q12 | Boss nhắm ai | **Luân phiên P1/P2 mỗi skill, vùng cảnh báo tô màu người bị nhắm; `KeepAbovePlayer` theo người cao nhất.** |
| Q13 | Mất kết nối online | **Dừng trận, chờ 10s; quá hạn → kết thúc như thua (#22) cho máy còn lại, về Hub.** |
| Q14 | Xếp hạng & Thành tựu | **Run co-op không ghi bảng xếp hạng cục bộ (tab riêng để sau); thành tựu tích luỹ coin/run vẫn tính cho chủ máy.** |
| Q15 | Hướng dẫn co-op | **Không làm FTUE riêng; lần đầu vào co-op hiện 1 thẻ 2 dòng (vùng điều khiển + cứu bạn).** |
| Q16 | Va chạm & Portal | **Hai người đi xuyên nhau; quả thuộc người chạm trước; 1 người chạm Portal là cả đội qua ải.** |
| Q17 | Tạm dừng online | **Không dừng trận** (menu vẫn mở được, có dòng nhắc). |
| Q18 | Rope Trail theo skin + VFX cứu bạn (hoãn từ Phase 7) | **VFX cứu bạn làm ở 5f. Rope Trail: 5f chỉ màu dây theo độ hiếm skin P1; Rope Trail như món đồ riêng trong Tủ đồ để sau (cần thiết kế cách mở).** |
| Q19 | Thứ tự phase | **Làm hết Phase 5 → Phase 6 → Phase 8.** (Phương án khác: Phase 5 → Phase 8 build Android, Phase 6 sau.) |
| Q20 | Công cụ test online | **Người dùng tự cài ParrelSync (git URL) ở phiên 6b; Claude chỉ viết hướng dẫn + script build Windows.** |
