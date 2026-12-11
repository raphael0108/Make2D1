# ROADMAP – thay game hiện tại bằng GDD v2

Mỗi phase kết thúc bằng một bản **chơi được trong Unity**. Không sang phase mới khi phase trước chưa đạt "Xong khi".
Tick `[x]` khi xong. Ghi chú ngắn vào `docs/CHANGELOG.md`.

---
## Phase 0 – Dọn nền & đường ống asset
**Xong khi:** project compile 0 lỗi, toàn bộ art Poinpy đã import đúng PPU/pivot, có Animator cho Player 8 skin + 1 quái chạy được trong scene test.
- [x] Tạo branch `v2-rebuild`; thêm `.gitattributes` Git LFS; thêm `Logs/` vào `.gitignore`.
- [x] Audit `Assets/Scripts/` → `docs/LEGACY_AUDIT.md`: mỗi script ghi **Giữ logic / Viết lại / Bỏ** + lý do (đối chiếu GDD_v2).
- [x] Tạo cấu trúc `Assets/_Project/` theo CLAUDE.md, asmdef `Poinpy.Runtime`, `Poinpy.Editor`, `Poinpy.Tests.EditMode`.
- [x] `PoinpyAssetPostprocessor` (áp import settings theo ASSET_MAP + Strips_Manifest).
- [x] Editor `Poinpy/Art/Slice Strips` và `Poinpy/Art/Generate Animations` (clip + controller gốc + override mỗi skin/quái/boss).
- [x] Editor `Poinpy/Art/Build Contact Sheets` + file `sprite_roles.csv` mẫu.
- [x] `GameBalance` ScriptableObject chứa mọi hằng số trong GDD_v2.
- [x] Scene `Boot`, `Hub`, `Game` trống + `SceneLoader`; Build Settings đúng thứ tự.
- [x] **Người dùng xác nhận trong Unity** (chạy menu theo thứ tự trong CHANGELOG 2026-12-02, xem scene AnimTest) → mới tính Phase 0 "Xong khi".

## Phase 1 – Vòng chơi Solo cốt lõi (P0)
**Xong khi:** từ Hub bấm Play → chơi 1 ải Khu Vườn bằng hình thật → rơi vực → bảng hồi sinh (5s, quảng cáo giả, 2s bất tử ở checkpoint) hoặc Game Over → về Hub.
- [x] `PlayerLauncher`: chạm-kéo-thả, đường ngắm, slow-mo, 2 lần phóng trên không, hồi khi chạm đất; animation Idle/Aim/Launch/Fly/Fall/Land. *(đã test tay OK)*
- [x] `ComboTracker` + `ScoreCalculator` đúng công thức GDD §4 (có EditMode test).
- [x] Quả (≥4 loại), Fruit Coin xoay, 1 loại quái (Slime) có hurt/die, vực + KillZone, Checkpoint 2 trạng thái. *(đã test tay OK)*
- [x] Tilemap Khu Vườn (Tiles_32x32), nền parallax, camera Cinemachine theo người chơi đi lên. *(đã test tay OK; camera X cố định, vừa khít 2 tường)*
- [x] HUD (điểm, coin, combo, pause), thông báo nổi "+Coin", "Combo".
- [x] `IRewardedAdService` + `FakeRewardedAd` (AdMob thật ở Phase 7); Revive panel đúng GDD §7; Game Over.
- [x] Hub tối thiểu: Top bar coin, nút Play, popup chọn chế độ (2P disabled "Sắp ra mắt").
- [x] `SaveSystem` JSON (coin, skin sở hữu, skin đang mặc, biome mở, pity, FTUE, settings) + test.
- [x] Font TMP + bảng chuỗi vi/en *(Be Vietnam Pro Bold, TMP Dynamic)*; Play From Boot trong Editor.
- [x] Xoá `Assets/Scripts/` legacy và prefab/scene cũ không dùng (đã quét GUID, 0 tham chiếu còn lại; xem CHANGELOG).
- **Phase 1 hoàn thành 2026-12-03** (người dùng test tay luồng Hub → Game → hồi sinh/Game Over → Hub).

## Phase 2 – Run 4 ải, Biome, Boss, Buff
**Xong khi:** chơi trọn 1 run 4 ải Khu Vườn qua Portal, đánh boss, chọn buff giữa ải, nhận thưởng đúng (×2 + Huy hiệu khi thắng / giữ 100% khi thua); run sau random biome đã mở.
- [x] `StageConfig` (loại, độ cao 150/250/300/150, độ dày bẫy/quả, giới hạn thời gian Speed Rush) & `BiomeConfig` (tileset, nền, quái, boss).
- [x] Sinh màn theo đoạn (chunk) theo chiều cao; Portal cuối ải; chuyển ải room-to-room có fade (Phiên 2a/2b; đã test tay 2b).
- [x] Bẫy tĩnh + chướng ngại di động (Survival); Hybrid trộn 50/50 (Phiên 3a; chờ test tay).
- [x] Speed Rush: đồng hồ 90s + hết giờ/quảng cáo +15s; quái bay theo biome (Bat/Ghost…); rơi vực theo camera (Phiên 3b; chờ test tay).
- [x] Boss: King_Slime, Bat_King, Lava_Golem dùng chung `BossController` + data skill (4a+4b, test tay 4b ổn).
- [x] `RoguelikeBuff` ScriptableObject + màn chọn 1/3 sau ải 1–3 (Phiên 5a).
- [x] `RunRewards`: 100 điểm = 1 coin, buff coin của skin, ×2 khi thắng, Huy hiệu, giữ 100% khi thua (+ test).
- [x] Biome Băng Tuyết & Dung Nham (đổi màu tileset/nền trước), mở khoá tuần tự, random biome cho run sau (Phiên 5b).
- **Phase 2 hoàn thành 2026-12-04** (người dùng xác nhận; kế hoạch lưu ở `docs/archive/PHASE2_PLAN.md`).

## Phase 3 – Meta: Skin, Gacha, Shop, Tủ đồ, Sảnh đầy đủ
**Xong khi:** quay Gacha, mua Shop, trang bị skin và thấy skin + buff ở bệ sảnh và trong trận.
Kế hoạch chi tiết + chia phiên 1a–4b (đã lưu): `docs/archive/PHASE3_PLAN.md` (Q1–Q12 đã chốt: GDD_v2 §10 #49–#60).
- [x] `SkinDefinition` SO cho 8 skin + `SkinCatalog` + `RarityTheme` (độ hiếm, pose/reveal/idle, override controller; buff tra từ `GameBalance`) – Phiên 1a.
- [x] `GachaService` (Phiên 1b): tỷ lệ 70/20/9/1, pity 50, hoàn 50% khi trùng, x1/x10; RNG inject được để test. Test: phân bố 100k lượt, pity, hoàn tiền.
- [x] UI Gacha (Phiên 4a + 4b): máy (Idle/Shake/Spin), lật thẻ 1 lượt, lưới 10, thanh pity, bảng tỷ lệ, hiệu ứng sáng theo độ hiếm.
- [x] Shop + Tủ đồ (Phiên 3b) (giá theo độ hiếm, đã sở hữu, thiếu coin), Tủ đồ (preview, nhãn đang mặc, Trang bị, hiển thị buff).
- [x] Áp buff skin vào gameplay: lực phóng, số lần phóng, khiên, % coin.
- [x] Hub hoàn chỉnh (Phiên 3a): bệ Poinpy, khung buff, bottom bar đủ nút, nút 3 trạng thái bằng ColorTint, animation popup. (UI kit Sprite Swap + popup 9-slice dời sang Phase 7 – GDD §10 #58.)
- **Phase 3 hoàn thành 2026-12-05** (tự động: 535 EditMode + 44 PlayMode pass; checklist test tay 4b chờ người dùng xác nhận; kế hoạch lưu ở `docs/archive/PHASE3_PLAN.md`).

## Phase 4 – FTUE / Tutorial
**Xong khi:** cài mới → vào Intro Stage 11 bước (~2–3 phút) → hoàn thành lưu `FTUE_Completed` → lần sau vào thẳng Hub; Tutorial Hub mở lại từng bài.
Kế hoạch chi tiết + chia phiên 4a–4d: `docs/archive/PHASE4_PLAN.md` (11 bước sau test tay 4c – GDD_v2 §10 #68; Q1–Q13 đã chốt 2026-12-05, §10 #61–#66).
- [x] (4a: `TutorialFlow` + dữ liệu bước + định tuyến FTUE; 4b: Intro Stage ~46u từ chunk cố định + `TutorialDirector`, bot PlayMode chơi hết FTUE; sửa 2026-12-06: gộp Ngắm+Phóng, 2 thẻ ghi chú, buff gộp vào Portal, màn kết "Bạn đã sẵn sàng!") State machine 11 bước: 00 Welcome → 01 Launch (kéo-thả một lần, xong khi đáp bục) → 02 Lượt/hồi lượt → 03 Nảy tường → 04 Dậm → 05 Quả/Coin (ghi chú) → 06 Combo (ghi chú) → 07 Dẫm quái → 08 Bẫy → 09 Portal (chạm Cổng → chọn buff) → 10 Màn kết. Mục tiêu ~2′30″–3′.
- [x] (4c) Khung hướng dẫn UiFactory + TMP (né HUD/player), highlight + chặn chạm ngoài vùng sáng, gợi ý Tap/Drag, nút Bỏ qua có xác nhận (+ Back/Esc). `TutorialWorldFx` + khung dừng cảnh báo bẫy hoãn sang Phase 7.
- [x] (4d) Cài đặt Hub: Xem lại hướng dẫn, âm lượng Nhạc/Hiệu ứng (lưu save), ngôn ngữ vi/en đổi ngay toàn UI, "Hiện mục tiêu ải".
- [x] (4d) Tutorial Hub 5 bài + "Chơi toàn bộ" (mode Lesson/Replay không ghi save, xong/thoát về Tutorial Hub); nút "Xem lại hướng dẫn" trong Cài đặt.
- [x] Dòng mục tiêu đầu ải (banner ~2.5s, mờ dần, không chặn input) theo loại ải, vi/en, tắt được trong Cài đặt.
- [x] Thẻ hướng dẫn co theo nội dung, mờ 35% khi che player/highlight, chữ fade khi đổi bước; sửa sau test tay lần 2: Welcome ở giữa màn → trượt lên neo dưới nhãn "Hướng dẫn" (không ở đáy), không chặn input, bước đồng bộ theo dải độ cao khi bay (xem CHANGELOG 2026-12-11).
- **Phase 4 hoàn thành 2026-12-06** (tự động: 628 EditMode + 65 PlayMode pass; checklist test tay 4d chờ người dùng xác nhận; kế hoạch lưu ở `docs/archive/PHASE4_PLAN.md`).

## Phase 5 – Co-op 1 thiết bị
**Xong khi:** hai người thật chơi được trên một điện thoại ngang, dây hoạt động, camera zoom đúng, kéo bạn lên được.
Kế hoạch chi tiết + chia phiên 5a–5f (và 6a–6d): `docs/PHASE5_PLAN.md` (Q1–Q20 đã chốt 2026-12-09, GDD §10 #75; **5a–5d xong**, tiếp theo 5e).
- [x] Hỗ trợ đa chạm: 2 vùng joystick độc lập (P1 trái, P2 phải), multi-touch ID tracking.
- [ ] `RopeLink`: DistanceJoint2D (maxDistanceOnly) + lực lò xo khi căng; render bằng LineRenderer nhiều đoạn / sprite COOP_Rope, căng–chùng liền mạch; điểm neo dây chung mọi skin.
- [ ] Cứu bạn: người rơi được kéo lên nếu người kia bám platform; chỉ thua khi cả hai cùng rơi (mặc định).
- [x] Camera Cinemachine TargetGroup, zoom theo khoảng cách, giới hạn min/max; tăng viền/tương phản nếu cần.
- [ ] Biến thể màu P1/P2, điểm riêng + điểm đội (GDD §10 #3), HUD 2 người, layout landscape.

## Phase 6 – Co-op 2 thiết bị (Photon PUN 2)
**Xong khi:** hai máy thật vào cùng phòng bằng mã 4 số và chơi hết 1 ải.
- [ ] Người dùng tự import PUN 2 + nhập AppId (Claude Code KHÔNG tự tải package). Code nằm sau define `POINPY_PHOTON` để project vẫn compile khi chưa có PUN.
- [ ] Lobby: tạo phòng mã 4 số, nhập mã, chờ, huỷ; xử lý mất kết nối; icon ping.
- [ ] Master Client mô phỏng dây + vật lý cả 2; Client gửi input (aim/launch), nhận state, nội suy/ngoại suy.
- [ ] Đồng bộ seed sinh màn, quả/coin đã ăn, checkpoint, hồi sinh, kết thúc run.

## Phase 7 – Nội dung, VFX, âm thanh, dịch vụ
Kế hoạch chi tiết + chia phiên 7a–7j: `docs/archive/PHASE7_PLAN.md` (Q1–Q19 đã chốt). **Phase 7 đóng 2026-12-08** (7a–7j xong). Mục phụ thuộc Co-op (Rope Trail theo skin, VFX cứu bạn) hoãn tới sau Phase 5.
- [x] Đủ 8 quái phân theo biome; VFX thu thập, va chạm, rơi vực, hồi sinh, mở Gacha. (VFX cứu bạn → sau Phase 5.)
- [x] Chất lượng đồ hoạ (Thấp/Vừa/Cao) + Cài đặt trong menu Tạm dừng (âm lượng/ngôn ngữ vi/en đã có ở Hub từ Phase 4d); AudioManager + SFX đọc `musicVolume`/`sfxVolume`; `TutorialWorldFx` + khung dừng cảnh báo bẫy.
- [x] Bảng xếp hạng (cục bộ) & Thành tựu + popup nhận thưởng.
- [x] Lớp quảng cáo (7j): `IAdService` + `MockAdService` (5 chế độ, menu `Poinpy/Debug/Ad Mode`) + `AdMobAdService` sau `POINPY_ADMOB` (mặc định tắt) + `AdConfig` (ID test Google). **Cài SDK + ID thật + máy thật → Phase 8** (checklist bên dưới).
- [x] UI kit nút 3 trạng thái (Sprite Swap) + popup 9-slice (dời từ Phase 3, #58). **7a xong** (bộ kit + `UiFactory`, menu `Poinpy/Debug/UI Kit Preview`); 7b/7c áp vào từng màn.
- [x] Hạt ở sảnh theo độ hiếm, props trang trí. (Rope Trail theo skin → sau Phase 5.)
- [x] Làm sạch viền pixel lẻ của frame boss Bat_King, Lava_Golem (art tự động bị lem).

## Phase 8 – Cân bằng, tối ưu, build
- [ ] Bảng cân bằng (độ khó theo ải/biome, tốc độ kiếm coin vs giá Gacha).
- [ ] Profile trên máy Android tầm trung (60 fps), sprite atlas, pooling.
- [ ] Build Android (và iOS nếu cần), checklist test tay toàn bộ luồng.
- [ ] **AdMob thật (từ 7j; làm trên máy Android):**
  1. Tải **Google Mobile Ads Unity plugin** (.unitypackage từ developers.google.com/admob/unity) → Import; cho phép **External Dependency Manager** resolve (Android Resolver → Force Resolve) – cần Gradle/JDK của Unity Hub.
  2. Assets → Google Mobile Ads → Settings: nhập **App ID Android** (ID test: `ca-app-pub-3940256099942544~3347511713`; ID thật khi phát hành). Thiếu App ID là app crash lúc mở.
  3. Player Settings → Scripting Define Symbols (Android): thêm **`POINPY_ADMOB`**. Lần đầu `AdMobAdService.cs` được biên dịch thật: đối chiếu API với bản plugin đã cài (file chưa từng được biên dịch – xem ghi chú đầu file).
  4. Điền `Data/Resources/AdConfig.asset`: bỏ chọn `useTestIds`, nhập App ID / Rewarded / Interstitial **thật** (ô "ID thật"). Để trống = build không có quảng cáo (không tự rơi về ID test). **Không build phát hành bằng ID test.**
  5. Test trên máy thật: quảng cáo test hiện + thưởng đúng; tắt mạng → nút "Chưa có quảng cáo", đếm ngược vẫn chạy; đóng quảng cáo giữa chừng → không hồi sinh, không mất lượt; xoay/thoát app giữa quảng cáo; mạng chậm.
  6. **TODO Q11 – UMP/GDPR:** thêm `ConsentInformation` (UMP, có trong plugin) hỏi đồng ý TRƯỚC `MobileAds.Initialize` (chỗ đánh dấu TODO trong `AdMobAdService` constructor) + mục "Quyền riêng tư" trong Cài đặt; khai báo Data safety trên Play Console.
  7. Interstitial đã có API nhưng GDD chưa có vị trí nào dùng – chỉ nối nếu thiết kế thêm.
