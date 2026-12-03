# PHASE 1 – Tiến độ (phiên 2/3)

## 0. Nhật ký phiên tiếp theo (cập nhật mỗi commit)
- [x] Compile code wip: 0 `error CS`, 73/73 test pass (batchmode, trước khi thêm runtime còn thiếu).
- [x] **Lực phóng** (GDD §10 #31): bỏ `launchForce`; thêm `maxLaunchHeight`=7, `minLaunchHeight`=1.5; `LaunchMath` (v = sqrt(2·g·h), g = |Physics2D.gravity.y|×gravityScale) + `LaunchMathTests`; `PlayerLauncher` đặt `rb.velocity` thẳng.
- [x] **Việc còn lại #1 (runtime)**: PlayerAnimator, PlayerStomp, FruitPickup/CoinPickup/SpriteFlipbook, PatrolEnemy, KillZone, Checkpoint/RespawnService, StageSession, ParallaxLayer/GameCameraRig, DevAutoRespawn/DevStageOverlay. Compile 0 `error CS`.
- [x] **Việc còn lại #2 (test)**: ComboTrackerTests, ScoreCalculatorTests, LaunchChargesTests. 101/101 pass.
- [x] **Việc còn lại #3 (editor)**: LayerSetup, SpriteRoles, EditorSerialized, GameplayPrefabBuilder, GameSceneBuilder. Đã chạy thử cả hai builder bằng batchmode (`-executeMethod`): không lỗi, sinh prefab/tile/Game.unity. Sửa `sprite_roles.csv`: 7 dòng `PORTAL_State_*` folder `Portals` → `Portals/States`.
- [x] **Việc còn lại #4–#6**: compile 0 `error CS`, 101/101 test pass; ROADMAP + CHANGELOG cập nhật.
- [ ] **Chưa làm / cần người dùng**: test tay trong Unity (xem checklist trong báo cáo cuối phiên); phiên 2: HUD, Revive, Game Over, Hub, SaveSystem, xoá legacy.
- [x] **Đổi thiết kế lần 2 (GDD §10 #33, #34; #13 bị thay thế)**:
  - Tường hai bên: tilemap `Walls` layer `Wall`, sprite `Tile_Garden_Wall`, cao tới y=65; `PhysicsMaterial2D` friction 0 (`Data/Physics/Wall.physicsMaterial2D`). `PlayerWallBounce` + `WallBounce.TryReflect`: vx = −vx_cũ × `wallBounceFactor` (0.6), giữ vy; không hồi lượt, không reset combo.
  - Luật hồi lượt tập trung ở `LaunchRefillRules` (Landing = hồi đầy + reset combo; Stomp = +`launchRefillOnKill` không vượt max, không reset; Fruit/Wall = không gì). `LandingRules.IsLanding`: vy ≤ 0 (+sai số 0.05) và `normal.y >= landingNormalThreshold`; `PlayerGroundSensor` dùng nó. Bỏ `launchRefillOnFruit`; `FruitPickup` chỉ cộng điểm.
  - Game Scene: tường Wall + 2 hàng "cách xa" (y=19, 35): hai platform 2 ô ở hai mép (x −5..−4 và 3..4) + tấm đá Ground x −3..2 ở y+3 chắn giữa. LƯU Ý: không chứng minh được "bắt buộc" nảy tường (phóng 3 lần, tầm ngang ~14 > bề rộng màn 10) – đây là lối tự nhiên/ngắn, cần test tay.
  - Test mới: `LaunchRefillRulesTests`, `WallBounceTests`; 113/113 pass, compile 0 `error CS`, đã chạy cả hai builder trên project thật (batchmode, không lỗi).
  - CLAUDE.md: thêm quy tắc không tạo bản sao project khi Unity đang khoá.
- [x] **Sửa lỗi rơi xuyên đất** (người dùng báo: Composite Ground Shape Count = 0). Nguyên nhân gốc: `TilemapCollider2D` chỉ xử lý thay đổi ô ở lượt update sau (`hasTilemapChanges`), còn `GameSceneBuilder` lưu scene ngay trong cùng lời gọi → `CompositeCollider2D` được serialize với `m_Paths: []` và Unity giữ nguyên rỗng khi mở scene. Tile asset KHÔNG có lỗi (`colliderType` = Grid, cờ Grid có trong từng ô); Grid không dùng physics shape của sprite nên import settings không liên quan. Sửa: `BakeColliders` (`ProcessTilemapChanges()` + `GenerateGeometry()`) cho Ground/Platforms/Walls trước khi lưu; `ValidateTilemapColliders` log lỗi đỏ nếu `shapeCount = 0`. Kết quả builder: Ground 36 ô/4 shape, Platforms 63/16, Walls 138/2. 113/113 test pass.
- [x] **Đổi thiết kế lần 3 (GDD §10 #35–#38)**:
  - Lỗi Shape Count = 0: đã sửa ở commit trước (bake `ProcessTilemapChanges` + `GenerateGeometry` trước khi lưu scene). Tile `colliderType` = Grid đúng từ đầu, không phụ thuộc physics shape sprite.
  - Gộp Platforms vào tilemap `Ground` (layer Ground) một chiều toàn bộ; `Walls` cứng riêng. Bỏ hằng/layer `OneWayPlatform` khỏi code (layer cũ vẫn còn tên trong TagManager, không dùng). Mask player = Ground; mask Slime = Ground + Wall.
  - `LandingRules.IsLanding(vy, normalY, colliderBottomY, surfaceY, ...)` + `PlayerGroundSensor` dùng đáy collider (`bounds.min.y`). Sensor vẫn theo contact (không dùng overlap box dưới chân) vì overlap sẽ bắt cả platform đang bay xuyên.
  - `CellClearance` (runtime, dùng lại cho spawner Phase 2) + builder đặt quả/coin theo `itemClearance`; quái chỉ đặt khi ô thân trống.
  - `OpaqueBounds` (Editor): collider Capsule từ pixel đặc Idle Classic_Cat → size (1.04, 1.18), offset (0.06, 1.00), đáy 0.408. Prefab cho cả 8 skin (`Player_<SkinId>.prefab`).
  - Kiểm tra tự động trong builder Game Scene (log đỏ nếu sai): shapeCount Ground/Walls > 0, Ground có effector one-way, không còn object `Platforms`, 32 item/quái/checkpoint không chồng Ground/Walls, collider player không trigger + đáy khớp chân. Lần chạy cuối: tất cả OK.
  - Test mới: `LandingRulesTests`, `CellClearanceTests`, `OpaqueBoundsTests`. 129/129 pass, compile 0 lỗi.
  - Cần lưu ý khi test tay: tâm collider lệch +0.06 unit theo x, còn `flipX` chỉ lật hình, nên khi quay trái thân lệch ~0.12 unit so với collider.
- [x] **Đổi thiết kế lần 4 (GDD §10 #39, #40; thay #32, #12)**:
  - Phóng từ đất trừ lượt: `groundLaunchConsumesCharge` = true; `maxAirLaunches` → `maxLaunches` = 2 (gồm cú từ đất), `SkinRarityBuff.extraAirLaunches` → `extraLaunches` (có `FormerlySerializedAs`); `GameBalance.MaxLaunchesFor(rarity)` (Legendary = 3). Chi phí ở `LaunchRules` (thuần).
  - Dậm xuống: `PointerGesture` (thuần) phân loại tap/launch/none; `DiveState` (thuần) + `PlayerDive` giữ vận tốc (0, −`diveSpeed`) mỗi FixedUpdate, kết thúc khi Landed (cùng sensor/`LandingRules`), stomp (`PlayerStomp` gọi `EndDive` trước khi nảy), phóng, chết/hồi sinh. `PlayerLauncher` viết lại: nhấn → chỉ hiện đường ngắm khi `ShouldShowAim`; thả → Classify; phím S/↓/chuột phải → dậm.
  - Animator: state `Dive` (clip Fall) thêm vào `AnimationGenerator`; override bỏ trùng clip. Đã chạy lại Generate Animations + 2 builder (Enemy/Boss controller sinh lại chỉ đổi ID nội bộ → đã trả về bản cũ, không commit).
  - Test mới: `LaunchRulesTests`, `DiveTests`. 145/145 pass, compile 0 lỗi; builder Game Scene: kiểm tra tự động tất cả OK.
  - Áp buff skin (Legendary +1) vào trận vẫn để Phase 3 (`Charges.SetMax(MaxLaunchesFor(...))`).
- [x] **Đồng bộ lần cuối (phiên 2, 2026-12-03)** – các thay đổi sau lần cập nhật trước, **đã test tay OK** trong Unity:
  - Ground/Platforms gộp thành một tilemap `Ground` một chiều (#35); luật đáp khi rơi chặt (#36: vy ≤ 0.05, normal.y ≥ 0.5, đáy collider ≥ mặt − 0.05); item không kẹt trong Ground (#37, `itemClearance` = 1); collider player Capsule theo chân (#38); phóng từ đất trừ lượt, `maxLaunches` = 2 (#39); dậm xuống S/↓/chuột phải/chạm nhanh (#40).
  - Tinh chỉnh sau test tay: `GameBalance.asset` đặt `diveSpeed` = 15 (mặc định code/GDD gốc 25; `GameBalanceTests` kiểm mặc định code nên vẫn 25). Asset cũng được Unity sắp lại thứ tự field và thêm các field mới (`playerGravityScale`, `trajectoryPoints`...).
  - GDD_v2 §10/§11 đã đối chiếu: #35–#40 đủ; sửa câu #34 còn ghi "phóng đất không trừ lượt", ghi `diveSpeed` asset = 15, đổi chữ "phóng trên không" → `extraLaunches`.
- [x] ~~**Phóng đất không trừ lượt** (§10 #32)~~ – bị #39 thay thế.
- [x] **Phiên 2 – đã làm (2026-12-03)**, 178/178 test pass, compile 0 `error CS`:
  - **Cụm 1 SaveSystem** (`Core/Save/`): `SaveData` (version, coins, badges, ownedSkins, equippedSkin, unlockedBiomeCount, lastBiomeIndex, gachaPity, ftueCompleted, settings), `SaveStore` (ghi `save.json.tmp` → `File.Replace` giữ `.bak`; đọc hỏng → `.bak` → mặc định), `SaveMigrator` (v0→v1 + vá bất biến), `IPrefs`/`UnityPrefs`, `SaveSystem` (singleton do `Bootstrap` tạo; `AddCoins`, `TrySpendCoins`, `SetFtueCompleted`, `Commit`, event `Changed`). `FTUE_Completed` ghi cả JSON lẫn PlayerPrefs; lần chạy đầu import `FruitCoins`/`Biome_UnlockedCount`/`TutorialDone` của game cũ. `SaveStoreTests` 15 test.
  - **Cụm 2 Font + chuỗi**: `Core/Localization/{LocalizationTable,Localization}`, `UI/LocalizedText`, bảng `Data/Resources/Localization/strings.csv` (vi/en, đã có sẵn key cho HUD/pause/revive/game over/hub/mode), `Bootstrap` đặt ngôn ngữ từ Save. Menu `Poinpy/Build/UI Font` (`UiFontBuilder`) – **CHƯA chạy được: `Assets/_Project/Fonts/` không có file font** (người dùng nói đã chép Be Vietnam Pro Bold nhưng thư mục không tồn tại ở bản làm việc; có thể chưa lưu/commit). Chép font vào rồi bấm menu; log đỏ nếu font thiếu ký tự Việt. Asmdef Runtime/Editor thêm `Unity.TextMeshPro`.
  - **Cụm 5 Play From Boot**: `Editor/Setup/PlayFromBoot` (`playModeStartScene` = Boot, lưu scene đang mở vào `SessionState`), `Bootstrap` nạp lại scene đó (`#if UNITY_EDITOR`, scene ngoài Build Settings dùng `LoadSceneAsyncInPlayMode`), menu bật/tắt `Poinpy/Play From Boot`. `SceneLoader.TryGetSceneId` + test.

- [x] **Cụm 3 xong (2026-12-03)**, 188/188 test pass, compile 0 `error CS`; đã chạy `GameUiBuilder.ApplyToGameScene` bằng batchmode (không lỗi, 0 missing script, 0 reference null trong `Game.unity`). **Chưa test tay trong Unity.**
  - Runtime: `Core/Ads/{IRewardedAdService,FakeRewardedAd}`, `Run/{GameFlowController,ReviveRules,RunRewards}`, `UI/Game/{HudView,PausePanel,RevivePanel,GameOverPanel,FloatingTextSpawner}`; `GameEvents.LaunchChargesChanged` (qua `LaunchCharges.Changed`); `GameBalance.reviveOverlayAlpha` = 0.6; `StageSession.PlayerTransform`.
  - Editor: `UiFactory` (canvas 1080×1920, nút bo góc sinh `Assets/_Project/Art/UI/Rounded.png` tô màu, không dùng ảnh có chữ vẽ sẵn), `GameUiBuilder`. Role sprite mới trong `sprite_roles.csv`: `UI_Icon_{Coin,Star,Play,Pause,Home,Video,Settings}`.
  - `DevStageOverlay` bị gỡ khỏi scene (HUD thay thế); file script còn, xoá ở cụm 6/dọn dẹp.
  - `FakeRewardedAd` nằm trên object `GameFlow` (không nằm trên panel vì coroutine cần object active).
  - Game đóng băng bằng `TimeScaleService.SetPaused` ở Pause/Hồi sinh/Game Over; đếm ngược hồi sinh dùng thời gian thật và tạm dừng khi quảng cáo chạy.
  - Khi Play thẳng scene Game (không qua Boot) không có `SaveSystem` → coin không được lưu; dùng `Poinpy/Play From Boot`.

- [x] **Cụm 4 xong (2026-12-03)**: `UI/Hub/{HubController,HubSkinPreview}`, `Editor/Build/HubSceneBuilder` (menu `Poinpy/Build/Hub Scene`). Đã chạy builder bằng batchmode: 0 lỗi, 0 missing script, 0 reference null trong `Hub.unity`/`Game.unity`; 188/188 test pass. **Chưa test tay.** `DevSceneSwitcher` gỡ khỏi scene Game/Hub (script còn). Nút Cài đặt chưa làm gì. Chưa làm cụm 6 – chờ người dùng test tay luồng Hub → Game → chết → hồi sinh/Game Over → Hub.

- [x] **Sửa sau test tay (2026-12-03)**: camera cố định X (target phụ `CameraFollowY`, confiner chỉ kẹp Y), cỡ ortho theo công thức ở `GameBalance.cameraWidthMargin`; builder Game Scene log lỗi đỏ nếu `levelWidth` ≠ bề rộng 2 tường. Popup: thẻ alpha 1, lớp tối toàn màn hình chặn bấm, `UiFactory.Stack`; "Sắp ra mắt" là dòng riêng dưới nút 2 người chơi. Bảng hồi sinh vẫn giữ nền đen mờ 0.6 theo GDD §7 nhưng nội dung nằm trên thẻ đục. Panel Pause/Hồi sinh/Game Over tắt sẵn trong scene. 195/195 test pass.

## 0b. Việc còn lại phiên 2 (kế hoạch ĐÃ DUYỆT – làm ở phiên sau)

### Quyết định của người dùng
- **A. Font:** Be Vietnam Pro (Bold) ở `Assets/_Project/Fonts/` – dùng font này (xem ghi chú "chưa có file" ở trên).
- **B. Chốt coin:** mọi cách kết thúc ải (chết → Game Over, hết giờ hồi sinh, Chơi lại / Về sảnh từ Pause hoặc từ bảng hồi sinh) đều chốt coin **đúng một lần** theo công thức #22: `floor((coin nhặt + điểm/100) × (1 + buffCoinSkin))`, không ×2, không buff roguelike.

### Cụm 3 – Quảng cáo, HUD, Pause, Hồi sinh, Game Over (menu `Poinpy/Build/Game UI`, ghép vào `Game.unity`)
- **Quảng cáo:** `IRewardedAdService` (callback thành công + thất bại/huỷ) + `FakeRewardedAd` hiện panel "Đang xem video" 1.5s thời gian thật.
- **HUD:** Canvas Scale With Screen Size 1080×1920 (portrait). Điểm, coin trong trận, combo (chỉ hiện "x1.5", "x2.0"… khi hệ số > 1), số lượt phóng còn lại (thêm event `LaunchChargesChanged`), nút tạm dừng. `FloatingTextSpawner` (pool) hiện "+10", "+Coin", "Combo x1.5" tại vị trí thế giới. Sprite từ `HUD/Kit`, `UI_Buttons`, `Popups`, `Icons`, `Panels`; xem ảnh rồi điền vai trò vào `sprite_roles.csv` (dòng không chắc đánh `UNSURE:`).
- **`GameFlowController`:** trạng thái Playing / Paused / Reviving / GameOver, dùng `TimeScaleService`.
- **Pause:** Tiếp tục, Chơi lại, Về sảnh; Esc / Back Android mở được.
- **Bảng hồi sinh (GDD §7):** nền đen alpha 0.6 (thêm `reviveOverlayAlpha` vào GameBalance, trong khoảng 0.5–0.7); dòng thông báo theo `DeathCause` ("Bạn đã rơi xuống vực!"…); đếm ngược 5s thời gian thật, hết giờ → Game Over; 3 nút Hồi sinh (Xem video, icon quảng cáo) / Chơi lại từ đầu / Về sảnh. Tối đa 1 lần hồi sinh bằng quảng cáo mỗi ải (`adRevivesPerStage`), lần sau ẩn nút. Hồi sinh tại `RespawnService.Point` (checkpoint gần nhất, chưa có thì điểm bắt đầu ải) + `reviveInvulnerableSeconds` (2s) nhấp nháy. Quy tắc nằm trong `ReviveRules` (thuần, có test).
- **Game Over:** tổng điểm, coin nhận được, Chơi lại, Về sảnh. `RunRewards` (thuần, có test): thua dùng #22; có cờ chặn để cộng vào `SaveSystem` đúng 1 lần; buff coin lấy theo độ hiếm skin đang mặc (`GameBalance.GetSkinBuff`). Công thức thắng (#21) chỉ viết sẵn, Phase 2 mới dùng.
- Xoá `Gameplay/Debug/DevAutoRespawn` (+ `.meta`) và trường `devAutoRespawnDelay`; ROADMAP: tick HUD, Revive, Game Over.

### Cụm 4 – Hub tối thiểu (menu `Poinpy/Build/Hub Scene`)
- Top bar: Fruit Coin lấy từ `SaveSystem` (nghe `Changed`), nút Cài đặt (chưa có nội dung).
- Giữa màn hình: Poinpy đang mặc (`SaveData.equippedSkin`) chạy Idle – SpriteRenderer + Animator với override của skin (builder gán sẵn 8 override).
- Nút Play lớn → popup chọn chế độ: "1 Người chơi" → Game; "2 Người chơi" khoá, ghi "Sắp ra mắt". Mọi chữ qua TMP + `LocalizedText` (key đã có trong `strings.csv`); builder dùng `UiFontBuilder.LoadDefaultFont()`.

### Cụm 6 – Xoá legacy (cuối phiên, theo LEGACY_AUDIT §4)
- **Chỉ làm khi người dùng xác nhận đã test tay luồng Hub → Game → chết → hồi sinh/Game Over → Hub.**
- Xoá (kèm `.meta`): `Assets/Scripts/`, `Assets/Scenes/SampleScene*`, `Terrain/`, `Biome/`, `Level/`, `Art/Prefabs`, `Art/Animators`, `Art/Sprites`, `Sprites/`, `TilePalette/`; `Physic2d/` chỉ xoá nếu không còn GUID nào tham chiếu (đã có bản trong `Data/Physics/`).
- Trước khi xoá: quét GUID của từng file bị xoá trong `Assets/_Project`, `Assets/Tests`, `ProjectSettings`, `Packages`; sau khi xoá: compile 0 `error CS`, test pass, không còn "Missing script". Cập nhật `EditorBuildSettings` nếu còn `SampleScene`.

### Mỗi cụm: compile + test (đóng Unity trước batchmode), commit `feat(...)`, cập nhật file này + ROADMAP + CHANGELOG; cuối phiên push `v2-rebuild`, báo thứ tự menu và checklist test tay.


> Bàn giao giữa các phiên Claude Code. Phiên 1 (2026-12-02 → 12-03) **dừng giữa chừng**: code đã viết **CHƯA compile thử lần nào**, chưa có test, chưa có Editor builder. Commit `wip(phase1): player core (chưa compile)`.
> Phiên 1 đã hoàn tất phần code (xem mục 0). Phiên sau: đọc file này + CLAUDE.md, rồi làm tiếp mục "Việc còn lại" theo đúng thứ tự.

## 1. Phạm vi phiên 1 (người dùng giao)
1. Xem contact sheet, điền cột `role` trong `sprite_roles.csv` cho quả (≥4), Fruit Coin, tile/platform Khu Vườn, vực/bẫy, checkpoint, portal; đánh dấu dòng không chắc.
2. PlayerLauncher (kéo-thả, đường ngắm, slow-mo, 2 lần phóng trên không, hồi khi chạm đất, ăn quả/diệt quái hồi 1 lần), ComboTracker, ScoreCalculator, quả, Fruit Coin, Slime (đáp từ trên = diệt), KillZone, Checkpoint, tilemap Khu Vườn + nền parallax, camera đi lên theo người chơi.
3. Tái dùng logic theo `docs/LEGACY_AUDIT.md` nhưng viết mới vào `_Project`, không phụ thuộc script legacy.
4. Test EditMode cho combo + công thức điểm GDD §4 + §10.
5. Menu `Poinpy/Build/Game Scene` dựng màn thử Khu Vườn cao ~60 units.
6. Kết thúc: compile 0 lỗi, test pass, thứ tự menu cần bấm, checklist test tay cảm giác phóng (lực, slow-mo, đường ngắm) kèm tên thông số GameBalance.

HUD, Revive panel, Game Over, Hub, SaveSystem, xoá legacy = phiên 2–3 (không làm ở phiên 1).

## 2. Kế hoạch đã duyệt ("ok" của người dùng, không sửa gì)

### A. sprite_roles.csv — ĐÃ XONG
Dòng không chắc có `notes` bắt đầu bằng `UNSURE:` → người dùng cần xem lại.
| Role | File | Chắc? |
|---|---|---|
| Fruit_Strawberry / Grape / Orange / Watermelon | ITM_R1_C1 / C2 / C3 / C4 | Watermelon UNSURE (vệt xanh đậm góc trái trên) |
| FruitCoin_Static | ITM_R2_C1 | chắc; coin **xoay** dùng strip `Animation_Strips/HUD/Coin/HUD_Coin_Spin_Strip_5f_48px.png` (PPU 100 → scale ~1.8 để ≈0.86 unit) |
| Tile_Garden_GroundTop | ENV_Platforms_Tile_01 | chắc |
| Tile_Garden_GroundFill | ENV_Platforms_Tile_03 | chắc |
| Tile_Garden_PlatformTop (one-way) | ENV_Platforms_Tile_07 | chắc |
| Tile_Garden_Wall | ENV_Environment_Tile_09 | UNSURE |
| Tile_Garden_Alt1..4 | ENV_Environment_Tile_03, ENV_Platforms_Tile_02/06/08 | UNSURE |
| Checkpoint_Inactive / Checkpoint_Active | PORTAL_State_07 / PORTAL_State_05 | UNSURE |
| Portal_Garden_Idle / Active | PORTAL_Atlas_01 / PORTAL_State_03 (vàng) | UNSURE |
| Portal_Ice_Idle / Active | PORTAL_Atlas_02 / PORTAL_State_01 | chắc |
| Portal_Lava_Idle / Active | PORTAL_Atlas_03 / PORTAL_State_02 (tím) | UNSURE |
| Portal_Boss | PORTAL_State_04 | UNSURE |
| BG_Garden_Far1..4 | ENV_Environment_Prop_01, _02, ENV_Platforms_Prop_06, _07 | UNSURE (không có ảnh nền thật) |
| BG_Garden_Near1..4 | ENV_Environment_Prop_11, _12, _16, ENV_Platforms_Prop_09 | UNSURE |
- **Không có sprite bẫy/gai Khu Vườn** → vực dùng KillZone vô hình.
- Đã thêm các dòng `Tiles_Environment/Props` vào CSV và thêm `"Tiles_Environment/Props"` vào `ContactSheetBuilder.Folders` (để chạy lại menu Build Contact Sheets không xoá các dòng Props).

### B. Code runtime (`Assets/_Project/Scripts`, namespace `Poinpy.Core` / `Poinpy.Gameplay` / `Poinpy.Run`)
- Core: `GameEvents` (thêm event gameplay), `TimeScaleService` (slow-mo), `GameBalance` (trường mới), `GameContext`, `DeathCause`, `FruitType`.
- Logic thuần + test: `ComboRules`/`ComboTracker`, `ScoreRules`/`ScoreCalculator`, `LaunchCharges`.
- MonoBehaviour: `PlayerLauncher`, `PlayerGroundSensor`, `AimTrajectoryView`, `PlayerAnimator`, `PlayerLife`, `PlayerStomp`, `FruitPickup`, `CoinPickup`, `SpriteFlipbook`, `PatrolEnemy` (prefab Slime), `KillZone`, `Checkpoint`, `RespawnService`, `StageSession`, `ParallaxLayer`, `GameCameraRig`, `DevAutoRespawn`, `DevStageOverlay`.

### C. Editor script
- `Poinpy/Setup/Configure Layers` (TagManager qua SerializedObject; layer Player, Enemy, Pickup, Hazard, OneWayPlatform; Ground đã có ở index 6) + ma trận va chạm.
- `SpriteRoles` helper đọc `sprite_roles.csv` theo role.
- `Poinpy/Build/Gameplay Prefabs` (Player Classic_Cat, Fruit_×4, FruitCoin, Slime, Checkpoint + Tile asset ở `Data/Tiles/Garden/`).
- `Poinpy/Build/Game Scene` (ghi đè `Game.unity`, hỏi xác nhận).

### D. Trường mới GameBalance — ĐÃ THÊM
`groundLaunchConsumesCharge=false`, `minDragDistance=0.3`*, `playerGravityScale=1`, `playerMass=1`, ~~`playerColliderRadius`~~ (bỏ, #38), `trajectoryPoints=15`, `trajectoryTimeStep=0.05`, `slimeMoveSpeed=1`*, `cameraOrthoSize=9`*, `devAutoRespawnDelay=1`* (* = Claude tự đặt, không có trong GDD; số không dấu * lấy từ legacy). Asset `GameBalance.asset` cũ sẽ nhận giá trị mặc định của field mới khi Unity load.

### E. Test EditMode (chưa viết)
`ComboTrackerTests`, `ScoreCalculatorTests`, `LaunchChargesTests` (chi tiết ở mục 4).

## 3. File đã viết / sửa (phiên 1)
| File | Trạng thái |
|---|---|
| `Assets/Art/Poinpy/_Manifests/sprite_roles.csv` | xong |
| `Assets/_Project/Scripts/Editor/Art/ContactSheetBuilder.cs` | thêm folder Props |
| `Assets/_Project/Scripts/Poinpy.Runtime.asmdef` | thêm reference `Cinemachine`, `UnityEngine.UI` (đã bỏ BOM) |
| `Assets/_Project/Scripts/Editor/Poinpy.Editor.asmdef` | thêm reference `Cinemachine` |
| `Core/GameBalance.cs` | thêm field mục D |
| `Core/GameEvents.cs` | thêm PlayerLaunched(bool fromGround), PlayerLanded, PlayerDied(DeathCause), PlayerRespawned, FruitCollected(FruitType, Vector3), CoinCollected, EnemyKilled, CheckpointActivated(Vector3 respawnPoint), ScoreChanged(int), ComboChanged(int, float), StageCoinsChanged(int) + các hàm `internal Raise*` |
| `Core/DeathCause.cs` | Fall, Enemy, Hazard, BossProjectile, TimeUp |
| `Core/FruitType.cs` | Strawberry, Grape, Orange, Watermelon (đặt ở Core vì GameEvents dùng) |
| `Core/TimeScaleService.cs` | static; SetSlowMo / ClearSlowMo / SetPaused; fixedDeltaTime scale theo slow-mo |
| `Core/GameContext.cs` | `[DefaultExecutionOrder(-1000)]`, `GameContext.Balance` = Bootstrap.Balance ?? bản gán trong scene |
| `Gameplay/Combo/ComboRules.cs`, `ComboTracker.cs` | xong (chưa compile) |
| `Gameplay/Scoring/ScoreRules.cs`, `ScoreCalculator.cs` | xong (chưa compile) |
| `Gameplay/Player/LaunchCharges.cs` | xong (chưa compile) |
| `Gameplay/Player/PlayerGroundSensor.cs` | xong (chưa compile) |
| `Gameplay/Player/PlayerLife.cs` | xong (chưa compile) |
| `Gameplay/Player/PlayerLauncher.cs` | xong (chưa compile) |
| `Gameplay/Player/AimTrajectoryView.cs` | xong (chưa compile) |

API đã có (để file sau dùng đúng):
- `PlayerLauncher`: `Charges`, `IsAiming`, `ForceMultiplier`, `InputEnabled`, `CanLaunch`, `ApplyRefill(RefillSource)`, `CancelAim()`, `AimDirection`, event `Launched(bool)`, `AimStarted`. Serialized: `aimView`, `bodyCollider`. Tự đọc `GameContext.Balance` ở `Start`, đặt `rb.gravityScale/mass`. Landed → `Charges.RefillAll()` + `GameEvents.RaisePlayerLanded()`.
- `PlayerGroundSensor`: `IsGrounded`, `GroundMask`, `SuppressAfterLaunch()`, `ResetState()`, event `Landed`. Serialized: `groundMask` (phải gồm Ground + OneWayPlatform), `bodyCollider`, `graceAfterLaunch=0.1`.
- `PlayerLife`: `IsDead`, `IsInvulnerable`, `LastCause`, `Die(DeathCause)` (bất tử không chặn `Fall`), `RespawnAt(Vector3, float invulSeconds)`, `SetInvulnerable(float)`, event `Died`, `Respawned`. Serialized: `spriteRenderer` (nhấp nháy).
- `AimTrajectoryView.Show(origin, velocity, gravity, touchWorld, dragWorld, maxDrag, valid, pointCount, timeStep)` / `Hide()`. Serialized: `trajectory`, `rangeCircle`, `dragLine` (LineRenderer).

## 4. Việc còn lại (đúng thứ tự)
1. **Runtime còn thiếu** (namespace `Poinpy.Gameplay` trừ khi ghi khác):
   1. `Player/PlayerAnimator` – `Animator.Play` state của `Player_Base`: Idle, Aim, Launch(→Fly tự động), Fly, Fall, Land(→Idle tự động), Die. Chạm đất từ trên không → Land rồi để controller tự sang Idle (không Play Idle đè). vy>0.1 → Fly, ngược lại Fall. `flipX` theo vx / hướng ngắm.
   2. `Player/PlayerStomp` – `OnCollisionEnter2D` với `PatrolEnemy`: có contact `normal.y > stompNormalThreshold` → `enemy.Kill()`, `rb.velocity.y = stompBounceVelocity`, `RefillCharges(launchRefillOnKill)`, `GameEvents.RaiseEnemyKilled`; ngược lại `life.Die(DeathCause.Enemy)`. Bỏ qua nếu dead.
   3. `Fruit/FruitPickup` (trigger; `GetComponentInParent<PlayerLauncher>()` → `RefillCharges(launchRefillOnFruit)`, `RaiseFruitCollected`, nhấp nhô nhẹ, huỷ), `Fruit/CoinPickup` (`RaiseCoinCollected`), `Fruit/SpriteFlipbook` (sprites[], fps 10 theo Strips_Manifest).
   4. `Enemy/PatrolEnemy` – Rigidbody2D Dynamic freezeRotation, mass ~5; đi tuần `slimeMoveSpeed`, raycast xuống trước mép + ra trước gặp tường → quay đầu; `Kill()`: tắt collider, `simulated=false`, Play Hurt → Die (độ dài lấy từ `animationClips` chứa `_Hurt`/`_Die`) → Destroy. Mask đất serialized.
   5. `Hazard/KillZone` – trigger → `PlayerLife.Die(DeathCause.Fall)`.
   6. `Checkpoint/Checkpoint` – trigger, sprite inactive/active, kích hoạt 1 lần, `RaiseCheckpointActivated(respawnPoint)`. `Checkpoint/RespawnService` – startPoint; điểm = checkpoint kích hoạt gần nhất (mới nhất), chưa có → startPoint (#23).
   7. `Run/StageSession` (namespace `Poinpy.Run`) – tạo ComboTracker/ScoreCalculator từ GameBalance; nghe PlayerLaunched→RegisterLaunch, PlayerLanded/PlayerRespawned→Reset, FruitCollected→AddFruit(combo.Multiplier), EnemyKilled→AddEnemyKill, CoinCollected→coins++ (AddFruitCoin), Update→UpdateHeight(player.y − startY); raise ScoreChanged/ComboChanged/StageCoinsChanged. Hủy đăng ký ở OnDisable.
   8. `Camera/ParallaxLayer` – `pos = start + (cam − camStart) × factor` (far 0.8, near 0.4). `Camera/GameCameraRig` – đặt `m_Lens.OrthographicSize = cameraOrthoSize`, nghe PlayerRespawned → `vcam.OnTargetObjectWarped`.
   9. `Debug/DevAutoRespawn` (tạm, thay bằng RevivePanel phiên 2): PlayerDied → chờ `devAutoRespawnDelay` (realtime) → `RespawnAt(RespawnService point, reviveInvulnerableSeconds)`. `Debug/DevStageOverlay` (OnGUI, `#if UNITY_EDITOR || DEVELOPMENT_BUILD`): điểm, combo ×, coin, số lần phóng còn.
2. **Test EditMode** (`Assets/Tests/EditMode/`):
   - `ComboTrackerTests`: mốc 0,4→1.0; 5→1.5; 7→1.7; 10→2.0; 15→2.0; lần phóng đầu tính (#14); Reset.
   - `ScoreCalculatorTests`: quả 10, quái 25 × combo tại thời điểm; tăng combo sau không đổi điểm đã cộng; 25×1.5=37.5 giữ số thực, DisplayScore floor; 10×1.9 = 19 (không 18); Fruit Coin = 0; độ cao max không tính lại, floor; boss 500 × combo khi `bossKillAppliesCombo`; tổng §4.
   - `LaunchChargesTests`: Refill không vượt Max (#13), RefillAll, TryConsume hết, SetMax.
   - Test kiểm tra default GameBalance khớp GDD (có sẵn `GameBalanceTests.cs` – bổ sung nếu cần).
3. **Editor**: `Setup/LayerSetup` (Configure Layers + `Physics2D.IgnoreLayerCollision`: Pickup chỉ va Player, Enemy–Enemy bỏ), `Art/SpriteRoles`, `Build/GameplayPrefabBuilder`, `Build/GameSceneBuilder`.
   - Player prefab: root layer Player, Rigidbody2D (interpolate, continuous, freezeRotation), CircleCollider2D radius từ balance offset (0, r) → transform ở chân; child `Visual` (SpriteRenderer frame 0 của `Animation_Strips/Player/Classic_Cat/PLR_Classic_Cat_Idle_Strip_4f_144px.png` + Animator override `Player_Classic_Cat`); child `Aim` với 3 LineRenderer (material Sprites-Default, sortingOrder cao).
   - Slime: `Animation_Strips/Enemies/Slime/ENM_Slime_Idle_Strip_4f_64px.png`, override `Enemy_Slime`, CapsuleCollider2D ngang ~(1.0, 0.7) offset (0, 0.35).
   - Fruit scale ~0.7; Checkpoint scale ~0.6 (sprite cao 129px@38).
   - Tile asset `colliderType = Grid`.
   - Scene: camera nền trời (0.62, 0.85, 0.98) + CinemachineBrain; vcam FramingTransposer (ScreenY ~0.62, dead zone nhỏ) + Confiner2D (PolygonCollider2D x[-6,6], y[-6,66]); Grid: tilemap Ground (layer Ground, TilemapCollider2D + Composite + Rigidbody2D Static) và Platforms (layer OneWayPlatform, Composite usedByEffector + PlatformEffector2D one-way); lòng màn x −5..4 (10 ô), tường ô x=−6 và x=5; sàn hàng y=−1 (top), −2,−3 (fill), vực ô x=0..1 + KillZone (y≈−6, rộng 14); platform hàng ô y=3,7,11,…,43, 55 xoay vòng các đoạn x [(-5,-2),(1,4),(-2,1),(-5,-3),(2,4),(-1,2)], bỏ hàng cách checkpoint ≤2; hàng checkpoint ô y=49 rộng x −4..3 (mặt trên = 50 = `checkpointSpacing`); hàng đỉnh ô y=59 rộng + Portal_Garden_Idle trang trí (chưa có logic). ~20 quả xoay vòng loại, ~6 coin, 3 Slime trên platform dài ≥4. Player tại (−3, 0). GameContext (gán balance), StageSession, RespawnService, DevAutoRespawn, DevStageOverlay, DevSceneSwitcher. Parallax far (factor 0.8, sortingOrder −100, scale 2, tint nhạt, y −10..22) và near (0.4, −50, y −10..46).
4. **Kiểm tra**: người dùng đóng Unity → chạy batchmode trong CLAUDE.md → sửa đến 0 `error CS`, test pass. (Chưa chạy lần nào.)
5. **Docs**: ROADMAP – tick `[x]` mục ComboTracker/ScoreCalculator; các mục Player / Quả-Slime-Checkpoint / Tilemap ghi "code xong – chờ test tay". CHANGELOG 1–3 dòng. Xoá hoặc cập nhật file này.
6. **Commit** nhỏ theo module, không push.
7. **Báo người dùng**: thứ tự menu (Configure Layers → Generate Animations nếu cần → Build Gameplay Prefabs → Build Game Scene → Play Game.unity) + checklist test tay kèm tên trường GameBalance (`maxLaunchHeight`, `minLaunchHeight`, `maxDragDistance`, `minDragDistance`, `aimSlowMoScale`, `playerGravityScale`, `trajectoryPoints`, `trajectoryTimeStep`, `maxLaunches`, `groundLaunchConsumesCharge`, `tapMaxDuration`, `diveSpeed`, `stompBounceVelocity`, `stompNormalThreshold`, `slimeMoveSpeed`, `cameraOrthoSize`).

## 5. Quyết định / giả định trong phiên 1
1. **Phóng từ mặt đất không trừ lượt** (`groundLaunchConsumesCharge=false`) → đất + 2 lần trên không, hiểu theo chữ GDD §2. Legacy thì trừ (= đất + 1). Người dùng không phản đối khi duyệt plan.
2. ~~Lực phóng giữ số legacy~~ **Đã thay** bằng `maxLaunchHeight`/`minLaunchHeight` (GDD §10 #31, xem mục 0).
3. **Tổng điểm là số thực** (double); mỗi lần cộng làm tròn 2 chữ số để bỏ sai số float; HUD hiện `DisplayScore` = floor. Lý do: công thức coin #21 dùng `điểm/100` không làm tròn riêng.
4. **Điểm độ cao** = floor(độ cao max so với điểm bắt đầu ải × `heightPointsPerUnit`).
5. **Độ kéo đo theo pixel màn hình**, quy ra unit bằng `Screen.height / (2 × orthoSize)`, nên camera trôi khi slow-mo không làm lệch hướng ngắm.
6. **Kéo dưới `minDragDistance` (0.3) khi thả = huỷ**, không phóng và không trừ lượt.
7. **Bắt đầu ngắm chỉ khi `CanLaunch`** (đang đứng đất với phóng đất miễn phí, hoặc còn lượt). Chạm lên UI (EventSystem) thì bỏ qua. Hỗ trợ cả touch (theo fingerId) lẫn chuột.
8. **Bỏ qua mặt đất 0.1s sau khi phóng** để lần phóng ngang không bị reset combo/lượt ngay.
9. **Bất tử không chặn rơi vực** (giống giả định khiên #10). Bất tử nhấp nháy alpha 0.35 mỗi 0.1s.
10. **Diệt quái** chỉ dùng pháp tuyến contact (`normal.y > 0.5`, như legacy). Đáp lên quái không tính là chạm đất, nên combo không reset.
11. **Không có sprite bẫy/nền** → vực dùng KillZone vô hình; parallax ghép từ props.
12. Đặt `FruitType`/`DeathCause` trong `Poinpy.Core`, vì `GameEvents` (Core) dùng. Code gameplay chung namespace `Poinpy.Gameplay` (không tách theo thư mục) để tránh trùng tên namespace/class (vd. `Checkpoint`).
13. Thêm reference `Cinemachine` vào Runtime asmdef, để `GameCameraRig` gọi `OnTargetObjectWarped` khi hồi sinh.
14. Checkpoint chỉ đặt theo `checkpointSpacing` (50), nên màn thử 60 unit có đúng 1 checkpoint ở y=50. Hồi sinh trước đó dùng điểm đầu ải.
15. `DevAutoRespawn` là tạm, thay cho bảng hồi sinh tới khi phiên 2 làm RevivePanel.
16. Công thức coin #21/#22 để `RunRewards` ở Phase 2, không làm ở Phase 1.
