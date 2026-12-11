# CHANGELOG

## 2026-12-02 – Phase 0
- Thêm `docs/LEGACY_AUDIT.md`: đánh giá 33 script legacy (11 giữ logic / 17 viết lại / 5 bỏ), danh sách prefab/scene/asset cũ cần bỏ, 17 câu hỏi mở về GDD_v2.
- Chốt quyết định thiết kế vào `GDD_v2.md` §10 (#9–#30: chết 1 phát, khiên, combo/hồi phóng, điểm, Speed Rush 90s, boss, công thức coin, hồi sinh, gacha hoàn tiền, lưu trữ, random biome, Huy hiệu, buff) và thêm §11 đặc tả trường `GameBalance`.


## 2026-12-02 – Phase 0 (pipeline + khung project)
- Thêm `Assets/_Project/` + asmdef `Poinpy.Runtime` / `Poinpy.Editor` / `Poinpy.Tests.EditMode`; `GameBalance` SO đủ trường GDD_v2 §11 + §10; `SceneLoader`, `Bootstrap`, `GameEvents`; menu `Poinpy/Setup/{Create GameBalance Asset, Build Scenes}` (Boot → Hub → Game).
- Pipeline art: `PoinpyAssetPostprocessor` đọc `ArtImportRules.csv` + Strips/Tutorial manifest; menu `Poinpy/Art/{Reapply Import Settings, Slice Strips, Generate Animations, Build Contact Sheets}`, `Poinpy/Debug/Spawn Test Scene`; `_Manifests/sprite_roles.csv` mẫu (95 file, cột role để trống). 62 EditMode test pass.
- Thứ tự chạy menu: Reapply Import Settings → Generate Animations → Setup/Build Scenes → Debug/Spawn Test Scene → Build Contact Sheets.

## 2026-12-02 – Phase 0 (xác nhận)
- Người dùng xác nhận trong Unity: animation chạy đúng, không lệch pivot, Console 0 lỗi → Phase 0 xong. Commit `.meta` art + clip/controller/override, scene Boot/Hub/Game/AnimTest, `GameBalance.asset`.
- Thêm việc Phase 7: làm sạch viền pixel lẻ frame boss Bat_King, Lava_Golem.

## 2026-12-03 – Phase 1 (phiên 1: lõi gameplay Solo)
- Runtime: PlayerLauncher/GroundSensor/Life/Animator/Stomp, ComboTracker, ScoreCalculator, LaunchCharges, quả + Fruit Coin, Slime, KillZone, Checkpoint, StageSession, camera Cinemachine + parallax, dev overlay/auto-respawn tạm. Lực phóng theo độ cao đỉnh (`maxLaunchHeight` 7 / `minLaunchHeight` 1.5, v = sqrt(2gh)) và phóng đất không trừ lượt → GDD §10 #31, #32. Sửa folder 7 dòng `PORTAL_State_*` trong `sprite_roles.csv` (`Portals/States`).
- Editor: menu `Poinpy/Setup/Configure Layers`, `Poinpy/Build/Gameplay Prefabs`, `Poinpy/Build/Game Scene` (màn thử Khu Vườn ~60 units). 101 EditMode test pass, compile 0 lỗi.

## 2026-12-03 – Phase 1 (đổi thiết kế: tường + luật hồi lượt)
- GDD §10 #33 (tường hai bên layer Wall, nảy `wallBounceFactor` 0.6, friction 0) và #34 (chỉ đáp mặt trên đất/platform mới hồi đầy + reset combo; stomp +1 không reset; ăn quả không hồi). Thêm `landingNormalThreshold`, `wallBounceFactor`; bỏ `launchRefillOnFruit`. Game Scene thêm tường + 2 hàng platform cách xa. 113 test pass.
- Fix: player rơi xuyên đất – builder lưu scene trước khi TilemapCollider2D sinh shape nên CompositeCollider2D rỗng. Thêm bake collider + kiểm tra `shapeCount > 0` (log lỗi đỏ) trong `Poinpy/Build/Game Scene`.

## 2026-12-03 – Phase 1 (Ground một chiều, luật đáp, đặt item, collider player)
- GDD §10 #35–#38: gộp Platforms vào tilemap `Ground` một chiều; "đáp" cần đáy collider trên mặt platform (`landingMaxVerticalSpeed`, `landingSurfaceTolerance`); item cách Ground ≥ `itemClearance`; collider player Capsule tính từ pixel đặc sprite Idle, prefab cho 8 skin. Builder Game Scene tự kiểm tra và log lỗi đỏ. 129 test pass.

## 2026-12-03 – Phase 1 (phóng từ đất trừ lượt + Dậm xuống)
- GDD §10 #39: phóng từ đất trừ lượt, `maxLaunches` = 2 tổng (đổi tên từ `maxAirLaunches`), Legendary +1. #40: Dậm xuống (S / ↓ / chuột phải / chạm nhanh ≤ `tapMaxDuration`), vận tốc −`diveSpeed`, không tốn lượt, trúng quái = stomp, đáp = đáp thường; Animator state `Dive`. 145 test pass.

## 2026-12-03 – Phase 1 (phiên 2, phần 1/3)
- `SaveSystem` JSON (`Core/Save/`): version + migrate, ghi tmp → `File.Replace` + `.bak`, FTUE ghi cả PlayerPrefs, import PlayerPrefs game cũ; `Bootstrap` tạo service. Bảng chuỗi vi/en (`strings.csv`, `Localization`, `LocalizedText`); menu `Poinpy/Build/UI Font` (cần chép font vào `Assets/_Project/Fonts/`); menu `Poinpy/Play From Boot` (Editor). 178 EditMode test pass.
- Kế hoạch đã duyệt cho cụm 3 (HUD/Pause/Hồi sinh/Game Over), 4 (Hub), 6 (xoá legacy) ghi ở `docs/archive/PHASE1_PROGRESS.md` mục 0b.

## 2026-12-03 – Phase 1 (phiên 2, phần 2/3: cụm 3)
- HUD, Pause (Esc/Back), bảng hồi sinh (đếm ngược 5s thật, 1 lần xem quảng cáo/ải, nền alpha 0.6), Game Over, `FakeRewardedAd`, chữ nổi; `GameFlowController` + `RunRewards` (chốt coin #22 đúng 1 lần mọi lối thoát) + `ReviveRules`. Menu `Poinpy/Build/Game UI` (GameSceneBuilder cũng tự gọi). Xoá `DevAutoRespawn` và `devAutoRespawnDelay`. 188 test pass.

## 2026-12-03 – Phase 1 (phiên 2, phần 3/3: cụm 4)
- Hub tối thiểu (`Poinpy/Build/Hub Scene`): Fruit Coin từ `SaveSystem`, Poinpy đang mặc chạy Idle (`HubSkinPreview`, 8 override), nút Play → popup chọn chế độ (1 người → Game, 2 người khoá "Sắp ra mắt"), nút Cài đặt chưa có nội dung. Gỡ `DevSceneSwitcher` khỏi Game/Hub. 188 test pass.

## 2026-12-03 – Phase 1 (sửa sau test tay cụm 3/4)
- Camera Solo: X cố định giữa màn chơi, chỉ theo Y; `orthographicSize = ((levelWidth + cameraWidthMargin)/2)/aspect` (`CameraFraming`, `GameBalance.levelWidth` = 12, `cameraWidthMargin` = 0.4), tự cập nhật khi đổi kích thước màn hình. Popup Hub/Pause/Hồi sinh/Game Over dùng thẻ đục + VerticalLayoutGroup, nút cùng bề rộng, chữ nút tự co; `GameFlowController` chỉ hiện một panel mỗi trạng thái (kiểm tra ở Editor/dev build). 195 test pass.

## 2026-12-03 – Phase 1 hoàn thành (cụm 6: xoá legacy)
- Sửa UI nhỏ: chữ nút "Hồi sinh" dịch phải sau icon, nút Play ở Hub bỏ icon, nút Pause HUD bị khoá khi mở Pause/Hồi sinh/Game Over.
- Xoá legacy (kèm `.meta`) sau khi quét GUID: `Assets/Scripts/`, `Scenes/SampleScene`, `Terrain/`, `Biome/`, `Level/`, `Art/{Prefabs,Animators,Sprites}`, `Sprites/`, `TilePalette/`, `Physic2d/` (bản dùng nằm ở `Data/Physics/`); 248 GUID, 0 tham chiếu ngoài. Xoá `DevSceneSwitcher`, `DevStageOverlay`. Build Settings chỉ còn Boot/Hub/Game. Chạy lại builder Game/Hub: 0 missing script, 195 test pass.
- `PHASE1_PROGRESS.md` chuyển vào `docs/archive/`.

## 2026-12-04 – Phase 2 phiên 1 (dữ liệu & logic thuần)
- Sinh màn theo chunk (ChunkSequencer/SpawnResolver/StageLayoutValidator/StageGenerator), RunState, BiomeSelector/Progress, StageTimer, RoguelikeBuff/BuffPool/RunBuffs, RunRewards thắng + Huy hiệu, SO Stage/Biome/Boss/Buff qua menu `Poinpy/Build/Run Data`. Compile 0 lỗi, 318 test pass.

## 2026-12-04 – Phase 2 phiên 2a (chunk + dựng ải + Preview)
- 17 chunk khởi đầu (prefab chỉnh tay → Bake → `ChunkDefinition` + `ChunkPool`), `StageBuilder` dựng ải từ layout (Ground one-way, Walls, đối tượng, parallax theo biome), cửa sổ `Preview Stage…`, chữ ký layout theo seed. Chưa đụng scene Game/flow. 330 test pass.

## 2026-12-04 – Phase 2, phiên 2b (xong code, chờ test tay)
- `RunDirector` + `StageBuilder` thay màn thử 60u: `GameSceneBuilder` chỉ dựng hệ thống (camera, player, KillZone, StageBuilder, RunDirector, UI) và tự sinh thử 4 loại ải Khu Vườn để kiểm tra (validator, collider, item không chồng đất, mọi field đã gán). Sửa lỗi builder: `NewScene` huỷ ScriptableObject đã nạp → nạp lại sau khi tạo scene.
- UI Game: `RunCompletePanel`, `HeightProgressBar` (mốc checkpoint), nhãn "Khu Vườn – Ải n/4" (`hud.stage_label`), `ScreenFader`; key `runcomplete.*` trong `strings.csv`; font có dấu "–" (test `Charset_HasEnDashUsedByStageLabel`). 342 test pass.

## 2026-12-04 – Sửa lỗi 2b (NRE khi vào Game) + PlayMode tests
- Gốc lỗi: `PlayerLauncher` tạo `Charges`/đăng ký event trong `Start`, còn `RunDirector.Start` gọi `ResetForStage()` trước đó (thứ tự Start không đảm bảo) → NRE. Chuyển khởi tạo sang `Awake`; rà `PlayerLife`/`RespawnService`/`StageSession`/`GameCameraRig`: đã khởi tạo ở Awake, không cùng lỗi.
- Thêm `Poinpy.Tests.PlayMode` (smoke Boot→Hub→Game 3s + ép Portal 4 lần tới RunComplete, fail nếu có Error/Exception; sao lưu/khôi phục `save.json`). Đã xác nhận test fail khi hoàn nguyên fix. CLAUDE.md ghi lệnh chạy EditMode + PlayMode. 342 EditMode + 2 PlayMode pass.

## 2026-12-04 – Sửa lỗi kẹt cứng 2b (test tay) + UI HUD
- Sinh màn: `NarrowGapFinder` – cấm khe hở đúng 1 ô giữa tường–platform / platform–platform cùng hàng (khe phải 0 hoặc ≥ 2); vào `StageLayoutValidator` + `ChunkDefinition.Validate`; sửa 6 chunk khởi đầu (N_Wide, N_Islands, N_Narrow, N_Tall, Checkpoint_Split, Top_Wide), `StarterChunkBuilder` tự ghi đè prefab cũ không còn hợp lệ.
- Đáp khi nằm yên (`PlayerGroundSensor`: đứng yên + Ground dưới chân ≥ 0.1s, kể cả tiếp xúc góc) và cứu kẹt (`PlayerLauncher`: 0 lượt + không đáp + đứng yên ≥ 0.75s → +1 lượt); thông số trong `GameBalance`. PlayMode test khe V dốc đứng. Thanh độ cao: viền sáng + nền tối + phần đầy vàng, rộng 52px, lệch vào trong; HUD có nền đục (canvas order 100). 348 EditMode + 3 PlayMode pass.

## 2026-12-04 – Phase 2, phiên 3a (bẫy tĩnh + chướng ngại di động)
- `Hazard`/`MovingHazard` (+`MovingHazardPath` thuần), prefab bẫy cho 3 biome (role sprite Q8), gán vào `BiomeConfig`, 2 chunk có bẫy di động cố định (không dùng cho Speed Rush). Bảng hồi sinh dùng sẵn dòng `revive.hazard`. 354 EditMode + 5 PlayMode pass.

## 2026-12-04 – Phase 2, phiên 3b (Speed Rush, quái bay, rơi vực)
- `SpeedRushClock` + đồng hồ HUD (đỏ nhấp nháy ≤ 10s); hết giờ = `TimeUp` (xuyên bất tử), quảng cáo hồi sinh tại chỗ +15s, tính là lượt quảng cáo của ải. `EnemyBase` chung cho `PatrolEnemy`/`FlyingEnemy` (+`FlyerMotion`); prefab Snail/Bat/Ghost/Mushroom(tint đỏ)/Cactus, gán vào 3 biome (Q7).
- Camera Solo chỉ đi lên + `FallDeathLine` (đáy camera − `cameraFallMargin`, #41); KillZone thành lưới an toàn thấp hơn một lề. 360 EditMode + 8 PlayMode pass.

## 2026-12-04 – Sửa HUD
- Hàng trên cùng cố định [Xu]–[Điểm]–[Pause] (layout group, safe area), đồng hồ Speed Rush có khung nền tối, đỏ nhấp nháy ≤10s; thêm `SafeAreaFitter` + `HudLayoutTests`. 364 EditMode + 8 PlayMode pass.

## 2026-12-04 – Phase 2, phiên 4a (khởi động)
- Chỉ khảo sát + ghi thiết kế chi tiết vào PHASE2_PLAN (chưa có code boss); dừng vì ngữ cảnh.

## 2026-12-04 – Phase 2, phiên 4a (King_Slime)
- `BossHealth`/`BossBrain` (thuần, có EditMode test), `BossController` (neo mép trên camera, đổi bên mỗi chu kỳ), skill `JumpSlamShockwave` (dải cảnh báo khoá theo độ cao player, rồi `BossShockwave`) và `SpawnMinions` (trần 4 slime); Telegraph ≥ `telegraphSeconds`, Recover phát sáng 2s, `BossWeakPoint` ở đầu; `PlayerStomp` xử lý boss (3 lần dẫm = hạ, +500×combo qua `BossDefeated`). Thêm `BossBalance.attackSeconds` (Editor script `RunDataBuilder.MigrateBossBalance` ghi vào `GameBalance.asset`), `BossDefinition.minionPrefab`, prefab `Boss_King_Slime`, `portalBoss` cho ải Boss.
- Bat_King/Lava_Golem chưa có prefab → ải Boss chạy như Hybrid + `LogWarning` (4b). 377 EditMode + 12 PlayMode pass.

## 2026-12-04 – Đổi thiết kế boss bất tử
- Boss bất tử: bỏ điểm yếu/dẫm/máu/+500/hồi sức (xoá `BossHealth`, `BossWeakPoint`, event, `bossKill*`); boss treo đỉnh màn dưới HUD, rộng `bossWidthRatio`, đung đưa ngang, trên Portal ở đỉnh ải; camera đặt player thấp ở ải Boss. Skill: dậm tạo sóng quét ngang + slime con, dày dần theo độ cao.
- Ghi vào GDD §10 #20/#45/#46 + PHASE2_PLAN 4a/4b/Q5/Q6; thêm `BossLayout` + test. 375 EditMode + 11 PlayMode pass.

## 2026-12-04 – Cô lập save khi chạy test + boss bám camera + giảm độ khó boss + HUD coin
- Lỗi coin 9,7 triệu: test PlayMode gọi `AddCoins(9_700_000)` qua `SaveSystem` ghi thẳng `persistentDataPath/save.json` (save thật); thêm `SavePaths` (chạy test → `temporaryCachePath/PoinpyTestSave`, không bao giờ đụng save thật) + `TestRunSaveGuard` (Editor Test Runner) + test; hiển thị coin rút gọn bằng `CoinFormat` (12.5K, 1.2M).
- Boss: neo cứng theo camera, `KeepAbovePlayer` đẩy camera khi player leo nhanh (đáy boss ≥ `bossMinPlayerGap` trên đầu player, chặn ≤ nửa khung để player không rơi khỏi màn). Giảm khó: `bossWidthRatio` 0.42, `bossHudReserveRatio` 0.08, `bossPlayerScreenY` 0.3, `bossIntensityBonus` 0.25, tối đa 2 hàng sóng / 2 slime con, telegraph 1.4s, cooldown 3.5s.
- Menu `Poinpy/Debug/Reset Save` và `Set Coins…`. PlayMode test boss không dùng `WaitForEndOfFrame` (không chạy ở batch). 396 EditMode + 13 PlayMode pass; save thật không đổi (hash trước/sau).

## 2026-12-04 – Phiên 4b: Bat_King + Lava_Golem (boss bất tử, cùng controller)
- `BossController` (partial, `BossController.Strikes.cs`) thêm 4 skill telegraph 1.4s: Bat_King = `DiveStrike` (làn bám player rồi khoá ở 50% telegraph, lao xuống 14u/s) + `ProjectileRain` (làn đạn rơi); Lava_Golem = `MeteorRain` (đường xiên cảnh báo, thiên thạch bay theo đường đó) + `FireColumn` (cột lửa 1s). `BossLanes` (thuần: chia làn, luôn chừa ≥2 làn trống), `BossStrike` (vật sát thương chung, `DeathCause.BossProjectile`). Số mới trong `GameBalance`: `bossLaneWidth/MaxProjectiles/MaxColumns/DiveSpeed`; số liệu riêng boss sửa trong `bosses[]`.
- Prefab `Boss_Bat_King/Boss_Lava_Golem` (builder chung `BuildBoss`), `RunDataBuilder` gán prefab. Sửa test Save PlayMode: bỏ so mtime save thật (Editor có thể ghi lại đúng nội dung cũ), chỉ so nội dung. 402 EditMode + 17 PlayMode pass.

## 2026-12-04 – Phiên 5a: buff roguelike (Solo)
- Sau Portal ải 1–3: `BuffChoicePanel` (3 thẻ to xếp dọc, mô tả tiếng Việt, game đứng yên, chọn xong mới fade) rút bằng `BuffPool` (3 buff khác nhau, không RopeRange). `RunBuffApplier` áp +độ cao phóng (`maxLaunchHeight`+1u/lần), +lượt (trần +2), `FruitMagnet` (hút quả + Fruit Coin 2.5u, tốc độ `roguelikeFruitMagnetPullSpeed` mới); mạng dự phòng tự hồi ở checkpoint (hết giờ Speed Rush = tại chỗ +15s), không mở bảng, không tính lượt quảng cáo. Icon buff nhỏ trên HUD (trái dưới); buff mất khi run mới (RunState mới).
- Icon buff tạm dùng sprite có sẵn (Phase 7 thay). Phải chạy lại `Poinpy/Build/Run Data` rồi `Poinpy/Build/Game UI` (đã chạy batchmode). 408 EditMode + 20 PlayMode pass; save thật không đổi.

## 2026-12-04 – Đổi luật hồi sinh + Phase 2 phiên 5b (đóng Phase 2)
- Hồi sinh bằng quảng cáo 1 lần cho CẢ run (gồm +15s Speed Rush), không reset theo ải; đã dùng thì bảng không có nút quảng cáo. `adRevivesPerStage` → `adRevivesPerRun`; sửa GDD §7/#18/#23 + test.
- Biome Băng Tuyết/Dung Nham đổi màu tile + trời + nền rõ hơn, menu debug `Unlock All Biomes`/`Reset Biome Progress`, test biome khác nhau. 409 EditMode + 23 PlayMode pass. Tick Phase 2, chuyển PHASE2_PLAN vào `docs/archive/`.

## 2026-12-04 – Sửa lỗi test tay 5b
- Băng Tuyết: palette swap (thang xám -> gradient xanh-trắng băng) cho tile Ground/Walls + nền parallax qua `TileRecolor` (runtime, cache), thay vì nhân màu; Dung Nham sáng hơn chút. Test màu trung bình tile Ice không ưu thế xanh lá.
- Màn chọn buff vẽ trên cùng (SetAsLastSibling) + nền 0.96 che HUD; test boss `Boss_TouchingBody` hết chập chờn (đặt đè vào thân, thử lại 5 lần).

## 2026-12-04 – Phase 3 (lập kế hoạch, chưa code)
- Ghi nhận Phase 2 hoàn thành trong ROADMAP. Thêm `docs/PHASE3_PLAN.md`: kiến trúc Meta (SkinDefinition/SkinCatalog, GachaService có IRandom, ShopService, SkinLoadout, khiên Legendary), luồng Hub/Gacha/Shop/Tủ đồ, danh sách file, chia 8 phiên 1a–4b, 12 câu hỏi chờ chốt (Q1: pity 50 làm tỷ lệ Legendary thực ≈ 2.53%; Q2: art Card/Reveal/Kit có chữ vẽ sẵn).

## 2026-12-04 – Phase 3 Phiên 1a (dữ liệu skin + save)
- Chốt Q1–Q12 vào GDD_v2 §10 #49–#60. Thêm `IRandom`, `SkinDefinition`/`SkinCatalog`/`SkinLoadout`/`SkinInventory`, `RarityTheme`, `SaveSystem.Transact` (giao dịch trên bản sao), menu `Poinpy/Build/Skin Data` (8 skin + catalog + theme, gán catalog vào Boot/Game), key strings.csv vi/en.
- 4 bộ test mới (Loadout, Inventory, Transact, SkinDataAsset). 439 EditMode + 23 PlayMode pass.

## 2026-12-05 – Phase 3 Phiên 1b (Gacha + Shop logic) + ổn định PlayMode
- `GachaService` (IRandom, pity 50, hoàn 250/225, x10 trừ 4500), `ShopService`, helper `SaveSystem.TryGachaPull/TryBuySkin/TryEquipSkin`, `MetaDebugMenu`. 468 EditMode test pass.
- PlayMode hết chập chờn (5/5 lượt liên tiếp pass): chờ theo số frame (+ thời gian tối thiểu) thay vì 10s thật, quảng cáo giả rút còn 0.05s, gom setup `EnterGameReady`, bỏ `WaitForSeconds`. Nguyên nhân thật: `AdRevive…Stage2` chọn buff ngẫu nhiên có thể là ExtraLife (tự hồi sinh → không mở bảng) → `PickBuff` tránh ExtraLife; `Boss_TouchingBody` đặt player đúng tâm thân boss + SyncTransforms.

## 2026-12-05 – Phase 3 Phiên 2a (skin trong trận)
- `RunRequest.SkinId` + `RunState.Skin` (loadout chụp lúc `RunLauncher.Begin`), `PlayerSkinApplier` (đổi override controller + sprite), `PlayerLauncher.SkinLaunchHeightBonus` (#42), `RunBuffApplier` cộng `extraLaunches` skin, coin bonus lúc chốt đọc từ loadout run.
- 2 EditMode + 2 PlayMode test mới (Golden_King: controller, 3 lượt, 5 với 2 buff +lượt; Galaxy_Cat: đỉnh 7.35u). 470 EditMode + 25 PlayMode pass.

## 2026-12-05 – Phase 3, phiên 2b (khiên Legendary)
- `ShieldRules`/`ShieldCharges`/`IDeathGuard`/`PlayerShield`/`ShieldBubbleView`: khiên chặn chết do trúng đòn (quái, bẫy, skill boss), không cứu rơi vực/hết giờ; khiên −1 + bất tử 1s + nảy 6 + bong bóng vỡ; hồi mỗi ải, không hồi khi hồi sinh. Thứ tự khiên → mạng dự phòng → bảng hồi sinh.
- `GameBalance.shieldBreakInvulnerableSeconds/shieldBreakBounceVelocity`, `GameEvents.ShieldBroken/ShieldsChanged`, icon khiên HUD (`GameUiBuilder`, đã dựng lại Game.unity). 480 EditMode + 30 PlayMode pass.

## 2026-12-05 – Phase 3 (phiên 3a: Hub hoàn chỉnh + bộ UI chung; chỉnh hình khiên 2b)
- Khiên: bong bóng đặt ở tâm collider thân, cỡ ôm thân (lõi alpha 0.25, viền 0.8, nhịp đập nhẹ); icon khiên HUD chuyển sang ngay phải ô "Lượt phóng", cùng cao + có nền (đã dựng lại Game UI).
- Hub: router `HubController` (Home/Gacha/Shop/Wardrobe, Back/Esc đóng lớp trên trước), top bar Xu + Huy hiệu + Cài đặt, bottom bar 5 ô (Play to nhất giữa), `HubSkinInfo` (tên + `RarityFrame` + `SkinBuffPanel`), `HubSkinPreview` đọc `SkinCatalog`, `PopupAnimator`/`ConfirmPopup`/`Toast`, Cài đặt trống; Gacha/Shop/Tủ đồ là khung rỗng + Back. Viết lại `HubSceneBuilder` (+ `HubUiBuilder`).
- Test: `HubLayoutTests` (4 tỉ lệ màn + chip khiên), `HubFlowTests` (PlayMode); `RunSmokeTests.WaitForScene` chờ thêm `!SceneLoader.IsLoading`. 487 EditMode + 34 PlayMode pass.

## 2026-12-05 – Phase 3 (phiên 3b: Tủ đồ + Shop)
- `UiSpriteFlipbook` (preview Idle), `SkinCardView` (RarityFrame + pose + tên + độ hiếm, khoá/mờ, giá, nhãn), `WardrobeScreen` (preview + buff + Trang bị/Đang mặc/Chưa sở hữu, lưới 3 cột), `ShopScreen` (lưới 2 cột cuộn, giá theo độ hiếm, Đã sở hữu, giá đỏ + Toast khi thiếu xu, xác nhận trước khi mua, Toast "Đã mua!" + "Trang bị ngay"). Builder `HubCollectionUiBuilder`; `BuildBuffPanel` dùng chung với Home.
- Test: `UiSpriteFlipbookTests`, `HubCollectionLayoutTests` (4 tỉ lệ màn), 3 PlayMode trong `HubFlowTests` (mua Panda 2000 xu, thiếu xu, Tủ đồ trang bị). 505 EditMode + 37 PlayMode pass.

## 2026-12-05 – Phase 3 (phiên 4a: Gacha x1 + sửa UI nhỏ)
- Gacha x1: máy Idle/Shake/Spin, thẻ úp → lật Reveal 10 frame + tấm tên TMP, glow/rung theo độ hiếm, Legendary riêng (tia xoay, chớp trắng, rung màn, sao bay, chữ), thanh pity "x/50", bảng tỷ lệ, nút x1/x10 mờ khi thiếu xu, "+250 xu" khi trùng, "Trang bị ngay" cho skin mới, Bỏ qua; Back khoá khi đang quay. `strings.csv`: `gacha.tap_to_flip`, `gacha.rates_refund` có {0}%.
- Sửa UI: ô chưa sở hữu ở Tủ đồ = hình tối 35% + khoá nhỏ góc trên phải; preview Tủ đồ 380→460px; `ConfirmPopup` luôn có overlay tối (0.8) chặn bấm xuyên; `CoinFormat` in đủ có dấu chấm tới 99.999, rút gọn từ 100K; HUD dùng `CoinFormat`.

## 2026-12-05 – Phase 3 (phiên 4a sửa + 4b: Gacha x10, đóng Phase 3)
- Sửa Gacha x1 sau test tay: nút quay 2 dòng không chồng, pity không lộ trước khi lật, quầng sáng tròn (`RadialGlow`), máy 1.5×, nút Tỷ lệ dưới máy, pity full ngang.
- Gacha x10: lưới 10 ô lật theo thứ tự (Legendary cuối), nút Lật hết, nhãn MỚI!/+225, tổng hoàn, Trang bị ngay, hiệu ứng theo độ hiếm. `GachaLayoutTests` (4 tỉ lệ), 3 PlayMode x10. 535 EditMode + 44 PlayMode pass. Phase 3 hoàn thành; `PHASE3_PLAN.md` → `docs/archive/`.


## 2026-12-05 – Phase 4 (lập kế hoạch)
- Thêm `docs/PHASE4_PLAN.md`: scene `Tutorial` riêng + `TutorialFlow` thuần, Intro Stage ~52u từ chunk cố định, 13 bước có điều kiện hoàn thành, seam input `IPointerSource` + `InputGate`, Cài đặt tối thiểu + Tutorial Hub 5 bài, chia phiên 4a–4d, 13 câu hỏi Q1–Q13 chờ chốt. Chưa có code.

## 2026-12-05 – Phase 4 (phiên 4a: lõi logic, định tuyến FTUE, seam input)
- Chốt Q1–Q13 (GDD_v2 §10 #61–#66). `FtueRouter` (save mới → Tutorial; save có tiến trình → tự `ftueCompleted`), `SceneId.Tutorial` + scene tạm `TutorialPlaceholder` (menu `Poinpy/Build/Tutorial Scene`), `TutorialLauncher`, `HubLaunchIntent`, nhóm Tutorial trong `GameBalance`.
- `TutorialFlow` thuần + 13 `TutorialStepSpec`/5 bài (`TutorialSteps`), `InputGate` + `IPointerSource`/`LegacyPointerSource` trong `PlayerLauncher` (hành vi mặc định không đổi), `PlayerWallBounce.Bounced`, chuỗi `tut.*`/`settings.*`, menu `Poinpy/Debug/Reset FTUE` + `Skip FTUE`.
- 573 EditMode + 47 PlayMode pass (`FtueFlowTests`: Boot→Tutorial→Hub, boot 2→Hub, save cũ, bài luyện tập không ghi save).


## 2026-12-05 – Phase 4 (phiên 4b: Intro Stage + TutorialDirector)
- Intro Stage ~46u dựng từ chunk cố định mô tả bằng code (`TutorialChunkLibrary`, không RNG/prefab) + marker/zone mới `TutorialZone` (`MarkerKind/SpawnKind.TutorialZone`, `tag` = zoneId hoặc chỉ số prefab quái/bẫy), `TutorialStageLayout`; `TutorialDirector` nối tín hiệu gameplay vào `TutorialFlow`, áp `InputGate` theo bước, đặt lại tại điểm của bước khi chết (không bảng hồi sinh/Game Over, không coin), kết thúc → `ftueCompleted` → Hub. Scene Tutorial thật (`TutorialSceneBuilder`) thay placeholder; chữ tạm bằng `TutorialHud`.
- `TutorialLaunchPlanner` (mô phỏng đạn đạo thuần → hướng kéo mẫu `demoDrag` + dữ liệu cho bot), `ScriptedPointerSource` + `TutorialBot` (test) chơi hết FTUE bằng input giả lập. Đổi bước Bẫy sang `Landed Z9` (bục bẫy), Stomp giữ đếm `EnemyKilled` khi chết.

## 2026-12-06 – Phase 4 (sửa sau test tay 4b + phiên 4c: overlay hướng dẫn)
- Sửa 4b theo góp ý: Ngắm+Phóng gộp một bước (12 bước); Trái cây & Combo thành thẻ ghi chú tự qua ~2.5s/chạm (`isNote`); luật vượt bước khi đáp bục cao hơn đích (nguyên nhân gốc chữ kẹt: bước đòi nhặt/hạ thứ đã bỏ lại phía dưới) + mọi bước kết thúc đều tắt gợi ý; bước Dậm: chữ rõ, vòng Tap + slow-mo nhẹ (`tutorialDiveSlowMoScale`) chỉ khi đang bay; nhãn ải "Hướng dẫn"; bot Stomp tất định (mô hình quái dùng đúng `Direction × Speed` + khoảng quay đầu `EdgeTurnInset` của `PatrolEnemy` – trước đây lệch ≈0.15u mỗi lần quay đầu); trường `tutorial*` lưu trong `GameBalance.asset` (menu `Poinpy/Build/Apply Tutorial Balance`, chỉ ghi trường còn thiếu).
- 4c: `TutorialOverlay` (khung `UiFactory`+TMP đặt ở khe ngoài HUD, tự né player/highlight – `TutorialPanelPlacement`), `SpotlightMask` (chặn chạm ngoài vùng sáng), `HintGesture` (TUT_Tap / TUT_Drag), viền sáng mục tiêu, dòng nhắc "bay xuyên"/"chạm cạnh quái", nút Bỏ qua trong khung + `ConfirmPopup` (game tạm dừng) + Back/Esc. Thay `TutorialHud`. Hoãn: `TutorialWorldFx`.

## 2026-12-06 – Phase 4 (sửa sau test tay 4c + phiên 4d: Cài đặt, Tutorial Hub, đóng Phase 4)
- Đoạn kết FTUE (GDD #68): bỏ bước Buff riêng – màn chọn buff chỉ hiện khi **chạm Cổng đích** (bước Portal); chọn xong → màn kết phủ tối "Bạn đã sẵn sàng!" (~2s hoặc chạm, `tutorialReadySeconds`) → tự lưu `ftueCompleted` → Hub. Bỏ thẻ "Tuyệt vời!", nút "Vào sảnh" và nút Bỏ qua ở màn kết. 11 bước; bot + test + PHASE4_PLAN cập nhật.
- Dòng mục tiêu đầu ải (GDD #69): `StageGoalBanner` hiện sau fade vào (`GameEvents.StageRevealed`), ~2.5s rồi mờ, không chặn input; 4 chuỗi vi/en theo loại ải; tuỳ chọn "Hiện mục tiêu ải" (`settings.showStageGoal`, mặc định bật).
- Phiên 4d (GDD #70): `SettingsPopup` thật (Xem lại hướng dẫn, âm lượng Nhạc/Hiệu ứng lưu khi nhả tay/đóng, ngôn ngữ vi/en đổi ngay toàn UI + lưu), `HubScreen.Tutorial` + `TutorialHubScreen` (5 bài + Chơi toàn bộ, mode Lesson/Replay không ghi save, xong/thoát → Hub mở lại Tutorial Hub, dấu OK theo phiên), `SaveSystem.SetVolumes/SetLanguage/SetShowStageGoal`. Q12/Q13 để Phase 7.
- Tick toàn bộ Phase 4 trong ROADMAP, chuyển `PHASE4_PLAN.md` → `docs/archive/`. Menu `Poinpy/Build/Apply Tutorial Balance` ghi thêm `tutorialReadySeconds`, `stageGoal*` vào `GameBalance.asset`; dựng lại Hub/Game/Tutorial scene.
- Kiểm tra: 628 EditMode + 65 PlayMode pass (mới: `StageGoalTests`, `SettingsSaveTests`, `SettingsFlowTests`, banner + màn kết trong PlayMode).

## 2026-12-06 – Sửa sau test tay 4d (kẹt bước Né bẫy + UI Cài đặt)
- Tutorial: bước hoàn thành khi đáp bục CAO hơn bục đích (tín hiệu `HeightReached`, `TutorialStepSpec.passHeight` lấy từ `TutorialChunkLibrary.ZoneSurface`) – vùng cam chỉ là gợi ý; chạm Cổng khi đang ở bước thấp hơn thì các bước dưới tự qua, riêng bước Portal vẫn phải chạm cổng (rồi mới hiện chọn buff). Điểm hồi sinh cập nhật theo bục cao nhất đã đáp.
- Cài đặt: núm slider tròn 44px (ô chạm vẫn 70px); "Hiện mục tiêu ải" thành công tắc (Bật = xanh lá, Tắt = xám, chữ = trạng thái hiện tại, núm trượt); ngôn ngữ đang chọn = cam đậm + viền trắng, ô còn lại nhạt. Không thêm chuỗi mới (dùng `settings.on/off`). Đã dựng lại Hub scene.
- Test: 5 EditMode mới (`TutorialFlowTests`), PlayMode `Ftue_FlyPastHazardZone_StillReachesPortalBuffAndHub` (bot bay vượt khu bẫy).

## 2026-12-06 – Phase 7 (lập kế hoạch, chưa code)
- Người dùng xác nhận test tay Phase 4 OK. Thêm `docs/archive/PHASE7_PLAN.md`: kiểm kê UI (mọi màn vẫn là UI tạm `UiFactory`; art panel/popup trong gói đều có chữ vẽ sẵn → đề xuất sinh `UiSkin` 9-slice bằng code, icon/VFX lấy từ gói), mục hoãn (chất lượng đồ hoạ, Cài đặt trong Pause, `TutorialWorldFx`, khung dừng bẫy, viền boss), âm thanh (mixer + placeholder tự sinh), juice, Xếp hạng/Thành tựu, AdMob sau define `POINPY_ADMOB`; chia phiên 7a–7j, câu hỏi Q1–Q19.

## 2026-12-06 – Phase 7 (chốt câu hỏi + phiên 7a: UI kit nền)
- Chốt Q1–Q19 vào `PHASE7_PLAN.md` §7 + GDD_v2 §10 #71–#73: mặc định cho phần lớn; chất lượng đồ hoạ 3 mức **mặc định Vừa**; hit-stop có nhưng **dẫm liên tiếp trong combo chỉ hit-stop lần dẫm đầu**; Q10 (thành tựu + số thưởng) duyệt ở 7i.
- 7a: `UiSkin` + `Poinpy/Art/Build UI Skin` (43 PNG 9-slice vẽ bằng code, nút 3 trạng thái Sprite Swap), `UiSkinElement` (re-skin lúc chạy), `UiButtonFeedback`, `UiSwitch`, `UiProgressBar`; `UiFactory` thành cổng duy nhất tới kit (Popup/CardFrame/Pill/Button/IconButton/ProgressBar/Slider/Switch). Nút, popup, slider Cài đặt các màn hiện có đã dùng kit (chưa đổi bố cục); dựng lại Hub/Game/Tutorial scene.
- Debug: menu `Poinpy/Debug/UI Kit Preview` (scene xem toàn bộ thành phần kit) và `Poinpy/Build/Rebuild All UI`.
- Kiểm tra: 654 EditMode + 66 PlayMode pass, 0 `error CS`.

## 2026-12-06 – Phase 7 (chỉnh kit 7a + phiên 7b: áp UI kit cho Hub)
- Chỉnh kit sau test tay: lề popup 36px + chữ tự xuống dòng (`PopupText`), nút icon có khung dùng thẳng (`PackButton`) / icon trơn 60% (`IconButton`) – quy tắc ghi trong `UiFactory`, Pressed tối thêm ~15%; cập nhật UI Kit Preview.
- 7b: Hub top/bottom bar (icon gói), khung buff/giá/trạng thái/toast = Pill, pity bar + nút quay + bảng tỷ lệ, Cài đặt (ô ngôn ngữ cam/xám + `UiSwitch`), Tutorial Hub (thẻ Card, huy hiệu kit). Không đổi logic.
- Kiểm tra: 655 EditMode + 66 PlayMode pass, 0 `error CS`; scene dựng lại bằng `Poinpy/Build/Rebuild All UI`.

## 2026-12-06 – Phase 7 (chỉnh sau test tay 7b + phiên 7c: UI kit trong trận)
- Chỉnh 7b: quy tắc icon trên nút (`UiIconRules`: khung icon ≠ màu nút; một popup hoặc mọi nút có icon hoặc không nút nào → 4 popup trong trận bỏ icon vì gói không có ↻); icon UI import Bilinear (`ArtImportRules.IsUiSprite`, pixel-art thế giới giữ Point); nút Gacha x1/x10 bỏ Pill, giá nằm thẳng trên mặt nút.
- 7c: HUD (Pill + nút Pause PackButton), thẻ chọn buff (Card), banner mục tiêu (Pill), thẻ tutorial (Popup); `SettingsUiBuilder` dùng chung → Cài đặt trong menu Tạm dừng (ẩn "Xem lại hướng dẫn"), Back đóng Cài đặt trước; đổi ngôn ngữ trong trận cập nhật nhãn ải/combo ngay.
- Kiểm tra: 672 EditMode + 67 PlayMode pass, 0 `error CS`; scene dựng lại bằng `Poinpy/Build/Rebuild All UI`.

## 2026-12-07 – Phase 7 (chỉnh sau test tay 7c + phiên 7d: âm thanh lõi)
- Chỉnh 7c: `Gacha_Shop/` (máy, thẻ) trả về Point – quy tắc "Bilinear chỉ icon UI nhỏ" ghi ở ASSET_MAP; thẻ chọn buff căn giữa dọc; đồng hồ Speed Rush ≤ 10s đỏ + đập 1.3x mỗi giây + khung đỏ nhấp nháy (≤ 3s mạnh hơn), số liệu ở `FeelConfig`.
- 7d: `AudioManager` (crossfade nhạc, pool SFX, throttle, pitch ngẫu nhiên, Tạm dừng hạ nhạc/dừng SFX gameplay), `Poinpy.mixer` (Music/SFX nối 2 slider Cài đặt, áp ngay + áp từ save), `AudioLibrary` (kéo thả file thật, không sửa code), 32 SFX + 5 nhạc placeholder tự sinh (`Poinpy/Audio/Build All Audio`), `AudioEventBridge` + 4 event mới, import rule audio, `docs/AUDIO_CREDITS.md` + bảng tên file trong ASSET_MAP.
- Kiểm tra: 730 EditMode + 70 PlayMode pass, 0 `error CS`; scene dựng lại bằng `Poinpy/Build/Rebuild All UI`.


## 2026-12-07 – Phase 7 (phiên 7e: juice gameplay 1)
- Squash & stretch (`PlayerFeel`, chỉ child Visual), hạt/bụi (`VfxPool`: phóng, đáp, dậm + vòng sóng, dẫm quái, ăn quả theo màu quả, coin), coin bay về icon xu HUD (`CoinFlyLayer`), chữ nổi có pop; số liệu ở `FeelConfig`; chất lượng Thấp tắt hạt phụ.
- Hit-stop trong `TimeScaleService` (Tạm dừng > hit-stop > slow-mo): dẫm 60ms chỉ lần đầu của chuỗi chưa chạm đất, chết 120ms; không đụng đồng hồ Speed Rush. Rung camera `CameraShake` chỉ ở lớp render (không dùng CinemachineImpulse) nên vạch rơi vực/boss không bị lệch; công tắc "Rung màn hình" (Hub + Tạm dừng, lưu save, mặc định bật).
- Debug: `Poinpy/Debug/Set Stage Timer To 12s`. Dựng lại scene bằng `Poinpy/Build/Rebuild All UI`.
- Kiểm tra: 752 EditMode + 79 PlayMode pass, 0 `error CS`. Lưu ý test: batchmode không tự render camera → test rung gọi `Camera.Render()`.


## 2026-12-07 – Phase 7 (sửa lỗi 7e + phiên 7f: juice môi trường, chuyển cảnh, sảnh)
- Sửa lỗi "Script error: OnPreCull/OnPostRender – The message may not have any parameters": bỏ `OnPreCull/OnPostRender` + `Camera.onPreCull/onPostRender` khỏi `CameraShake`, chỉ dùng `RenderPipelineManager.begin/endCameraRendering` (URP). Thêm test reflection chữ ký message Unity + test PlayMode "vào Play không log lỗi, rung chạy qua URP".
- 7f: số xu HUD đếm chạy (`CoinRollup`); chuyển cảnh wipe thống nhất ~0.4s (`SceneTransition` cho `SceneLoader` + `ScreenFader`); chết = chớp trắng + vignette đỏ; khiên vỡ có mảnh; hồi sinh có vòng sáng; Portal xoáy hạt + hút player (chốt thắng run/chọn buff chờ ~0.4s); chọn buff: thẻ chọn sáng, 2 thẻ kia mờ; sảnh có props Khu Vườn, mây trôi, hạt lấp lánh, khung buff thu gọn khi không có buff; Chất lượng Thấp tắt hạt phụ/mây. Số liệu ở `FeelConfig`.
- Kiểm tra: 760 EditMode + 87 PlayMode pass, 0 `error CS`, 0 `Script error`. Dựng lại scene bằng `Poinpy/Build/Rebuild All UI`.

## 2026-12-08 – Phase 7 (phiên 7g: chất lượng đồ hoạ + Tutorial)
- Chất lượng đồ hoạ Thấp/Vừa/Cao trong Cài đặt (Hub + Tạm dừng): `GraphicsQuality` + `GraphicsQualityService` (Thấp 30 fps + tắt hạt phụ/mây/xoáy/vòng sóng/sao; Vừa 60 fps hạt 50%; Cao đủ), mặc định Vừa, đổi ngay, lưu save; save v1 → v2 đưa về Vừa. Popup Cài đặt chia vùng cuộn (`ScrollablePopupFitter`) nên vừa màn 9:16/9:19.5/9:20/3:4 cả vi/en.
- Tutorial: `TutorialWorldFx` (TUT_Hazard_Warning / Fruit_Collect / Stage_Clear) + khung dừng cảnh báo bẫy (timeScale 0.05 trong 1s thật, chạm bỏ qua; luôn có ở Ftue/Lesson/Replay – Q19). Menu debug `Unlock All Skins (test save)`, `Equip Legendary Skin (test shield break)` (save thật: xác nhận + sao lưu). Sửa `ScreenFxLayer` để alpha về 0 khi hết hiệu ứng.
- Kiểm tra: 773 EditMode + 92 PlayMode pass, 0 `error CS`. Dựng lại scene bằng `Poinpy/Build/Rebuild All UI`.

## 2026-12-08 – Phase 7h (+ sửa lỗi test tay 7g)
- Sửa: Cài đặt lần mở đầu vùng cuộn co 100px (đo layout lúc chưa chạy), khung "Không có buff" không thu gọn lần hiện đầu, mây Hub → pixel-art nhỏ/nhạt trên đầu nhân vật. Test PlayMode bắt đúng lỗi.
- 7h: Flower (đứng yên, Khu Vườn) + Bird (bay, Băng Tuyết) với luật sinh map `EnemyRules` + validator; dọn viền boss Bat_King/Lava_Golem (gốc ở `ArtSource~/BossOriginal/`, hitbox giữ nguyên); icon buff/khiên chọn qua `IconChoices.csv` + contact sheet ở `docs/contact_sheets/`. EditMode 796 + PlayMode 96 pass.

## 2026-12-08 – Phase 7h+ (Bird/Flower/outline quái)
- Bird tô băng, Flower màu nguy hiểm + nhún idle, hoa trang trí nhạt + validator, outline + idle mọi quái. 7i còn dở (wip trên nhánh).
- Kiểm tra: 845 EditMode + 103 PlayMode pass, 0 `error CS`.

## 2026-12-08 – Phase 7i (Xếp hạng + Thành tựu)
- Q10 duyệt: giữ bảng thưởng (tổng 7.700 xu). Game chỉ có 1 skin Legendary nên `collector` hạ 8 → 7 skin (thưởng giữ 2.000). Menu `Poinpy/Debug/Grant achievement progress (test save)`.
- Test thêm: `RankingLayoutTests` (4 tỉ lệ, chữ dài vi/en), `AchievementTableAssetTests`. Chấm đỏ Hub + nhận thưởng đúng 1 lần đã có PlayMode.

## 2026-12-08 – Phase 7j (lớp quảng cáo) + chỉnh Xếp hạng 7i · đóng Phase 7
- Xếp hạng: dòng vừa chơi = nền tối + viền vàng nhấp + pill "Vừa chơi"; độ cao `u` → `m`; tab chưa chọn tím; gợi ý khi bảng < 10 run.
- 7j: `IAdService` + `MockAdService` (5 chế độ, menu `Poinpy/Debug/Ad Mode`) + `AdMobAdService` sau `POINPY_ADMOB` (tắt, chưa biên dịch thật) + `AdConfig` (ID test Google). Hồi sinh: nút mờ "Chưa có quảng cáo" khi chưa sẵn sàng, lỗi/đóng giữa chừng không mất lượt, vòng đếm ngược. SDK/ID thật/UMP → checklist Phase 8 (ROADMAP).
- `PHASE7_PLAN.md` → `docs/archive/`. Kiểm tra: 854 EditMode + 106 PlayMode pass, 0 `error CS`.


## 2026-12-08 – Fix 7j: vòng đếm ngược Hồi sinh + thẻ co theo nút
- Lỗi ô vuông vàng: sprite vòng là sprite sinh lúc chạy (`VfxSprites.Ring`) nên không lưu được vào scene → null. Thêm `UiSkinSlot.Ring` (vành tròn vẽ bằng code vào UI kit, `Ring.png`); `CountdownRoot` chứa vòng nền + vòng Filled Radial360 + số (vẽ sau cùng, giữa vòng, cỡ 170 đậm).
- Hết lượt quảng cáo: ẩn vòng + số, `RevivePanel.RefreshLayout` co thẻ vừa các khối đang hiện (`ReviveRules.CardHeight`).
- Test mới `ReviveRingLayoutTests`: validator Image Filled phải có sprite asset ở 4 scene; thẻ Hồi sinh vừa nội dung ở 2 trạng thái. PlayMode ghim `MockAdMode.AlwaysSucceed` (EditorPrefs rò từ test tay làm 2 test quảng cáo fail). 861 EditMode + 106 PlayMode pass.

## 2026-12-08 – Hồi sinh hết lượt quảng cáo đứng yên + ổn định test Ftue
- `GameFlowController`: chỉ đếm ngược khi còn nút quảng cáo (`reviveCountdownRunning`); hết lượt → popup chờ người chơi bấm Chơi lại / Về sảnh, không tự sang Game Over. PlayMode `AssertPopupWaitsForPlayer` chờ quá thời gian đếm ngược mà state vẫn Reviving.
- Test Ftue: tái hiện được lỗi khi ép 30 fps (bot chờ đỉnh quỹ đạo / giữ ngắm theo frame) → `TutorialFlowPlayTests` + `SettingsFlowTests` ghim `Time.captureFramerate = 60`; Settings trả `targetFrameRate` về mặc định sau test; `EnterTutorial` chờ TutorialDirector thay vì assert ngay; assert `ftueCompleted` có chẩn đoán (scene/mode/instance/save). Chưa tái hiện được lần fail cuối ở 60 fps (1 trong 5 lượt đủ bộ), xem commit message.

## 2026-12-08 – Phase 5/6 (lập kế hoạch Co-op, chưa code)
- Thêm `docs/PHASE5_PLAN.md`: tóm tắt Co-op theo GDD, so sánh NGO+UGS / PUN 2 / Fusion / local (đề xuất: Phase 5 local, Phase 6 PUN 2 sau `ICoopTransport` + Loopback), kiến trúc host-authority + seam `PlayerRoster` (Solo không đổi), cách test 1 máy, chia phiên 5a–5f + 6a–6d, rủi ro, câu hỏi Q1–Q20 chờ chốt.

## 2026-12-09 – Phase 5a (Co-op: dữ liệu & logic thuần)
- Chốt Q1–Q20 theo mặc định → GDD §10 #75 (PUN 2 v2.55 còn trên Asset Store). Assembly `Poinpy.Coop` + nhóm `coop*` trong `GameBalance` (menu `Poinpy/Build/Apply Coop Balance` ghi 15 trường vào asset); `RopeRules`, `RescueTracker`, `CoopDeathPolicy`, `TeamScore`, `CoopRewards`, `BossTargetSelector`; RopeRange có trần 3 lần; chuỗi `coop.*` vi/en. Không đụng gameplay Solo.
- Test PlayMode có bot đọc `POINPY_BOT_FPS` (mặc định 60) để chạy lại ở 30 fps. Kiểm tra: 905 EditMode + 106 PlayMode (60 và 30 fps) pass, 0 `error CS`.

## 2026-12-09 – Phase 5b (Seam đa người chơi trong Runtime, Solo không đổi)
- `PlayerHandle`/`PlayerRoster` (Solo = roster 1 người, dựng trong `Awake` từ field cũ → scene không đổi); `FallDeathLine`, `SpeedRushClock`, `StageSession`, `RunDirector`, `GameFlowController` đọc roster; `IDeathPolicy`/`SoloDeathPolicy`; `PlayerLauncher.PlayerIndex` + `GameEvents.PlayerLaunchedIndexed/PlayerLandedIndexed`; `TimeScaleService.SlowMoAllowed`; `PointerZoneRouter`/`ZonedPointerSource`; `FeelDirector` qua roster. `TutorialDirector`, boss target, khiên/buff, camera provider để 5c–5e (xem PHASE5_PLAN). Runtime không tham chiếu `Poinpy.Coop`.
- Test: +8 EditMode (905 → 913); PlayMode `SoloRun_FixedSeed_BotSignatureUnchangedBySeamRefactor` (run seed 12345, bot phóng trong FixedUpdate) – chữ ký chụp trên code TRƯỚC refactor (stash) rồi so sau refactor, giống nhau ở 60 và 30 fps. Kết quả cuối: 913 EditMode + 107 PlayMode pass (60 và 30 fps), 0 `error CS`. Bản test đầu< tự treo khi game đóng băng lúc chết (WaitForFixedUpdate + timeScale 0): bot dùng máy trạng thái trong FixedUpdate.

## 2026-12-09 – Phase 5c (Dây Co-op + sandbox)
- `RopeLink`/`RopeRenderer`/`CoopSandbox` (Poinpy.Coop) + `RopeRules.SagDepth/SagOffset`; menu `Poinpy/Debug/Coop Sandbox` tạo scene `Debug/CoopSandbox.unity` để chơi thử 2 người (P1 nửa trái, P2 nửa phải màn hình; S/↓ dậm; B bot P2; R hồi). Runtime không tham chiếu Coop; Editor + test PlayMode tham chiếu thêm `Poinpy.Coop`.
- Bài học: Rigidbody2D đóng băng (constraints) nuốt vận tốc phóng → ghim neo bằng đặt lại vị trí mỗi tick. Cuộn dây phải "có chốt" (rút ngắn dây làm dây hết căng → cuộn tự dừng và lặp dao động). Sprite COOP_Rope không tile được.
- Kiểm tra: 915 EditMode + 112 PlayMode pass ở 60 và 30 fps, 0 `error CS`; chữ ký `SoloRun_FixedSeed` giữ nguyên.

## 2026-12-09 – Phase 5d (CoopGame ngang + camera + Hub)
- Scene `CoopGame` dựng bởi `Poinpy/Build/Coop Game Scene` (tái dùng builder Solo + `CoopGameBootstrap` sinh P2, dây, camera nhóm, vùng chạm P1/P2); Hub bật nút "2 người" + chọn skin P2; seam Runtime `ICameraFramingProvider`, `FallDeathLine.Exempt`, `CoopLaunchIntent`. Hub ép dọc, CoopGame ép ngang. Số dây giữ nguyên sau test tay 5c.
- Lỗi FTUE chập chờn ở 5c không tái hiện (3 lần PlayMode liên tiếp đạt) – chưa có gốc, theo dõi.
- Kiểm tra: 928 EditMode + 113 PlayMode pass ở 60 và 30 fps, 0 `error CS`; chữ ký `SoloRun_FixedSeed` giữ nguyên.

## 2026-12-09 – Phase 5e (phần 1)
- fix(coop): bot P2 làm P1 hết điều khiển – co-op dùng luật chết Solo nên P2 rơi = bảng Hồi sinh + timeScale 0. Thêm `CoopTeamDeathPolicy` (gục → hồi cạnh bạn; cả hai chết mới thua), test PlayMode bot P2 + P1 phóng nhiều lần. Dọn InitTestScene*.
- Chưa làm: HUD 2 người, popup ngang, hồi sinh chung đội, buff/boss/coin đội (xem PHASE5_PLAN). Chưa chạy lại full suite.

## 2026-12-10 – Phase 5e (phiên 2): vùng chạm + chẩn đoán FTUE
- Vùng chạm Co-op: bot P2 bật → `CoopLayout.Zones(.., botPlayer2: true)` cho P1 cả màn hình, P2 vùng rỗng; `CoopGameBootstrap.BotPlayer2` dựng lại router (phím B). Hai người thật: giữ chia nửa màn; `CoopZoneOverlay` thêm chấm màu tại điểm bắt đầu kéo (`PointerZoneRouter.IsActive`) + mũi tên ở mép vùng chỉ về nhân vật khi nhân vật ở nửa màn người kia. Test: +1 EditMode, PlayMode bot-bật nhấn ở nửa PHẢI vẫn phóng được (ghim seed 315184509 vì seed ngẫu nhiên có lần đội thua sớm hợp lệ → chập chờn ở 30 fps).
- FTUE chập chờn – **theo dõi tiếp**: `TutorialDirector.DiagLog` + log `[TutorialDiag]` mỗi lần `Skip()`/`Exit()` (kèm stack, `Flow.Index/IsFinished/Skipped`); assert `Ftue_FullRun_ByBot` in thêm các giá trị đó. Chạy riêng `TutorialFlowPlayTests` 5 lần: 14/14 pass cả 5 → không bắt được. Đọc code: `TutorialFlow.Finished` chỉ phát ở `Advance()` khi `Index>=last` (mọi bước trước đã `StartStep`, kể cả khi nhảy cóc) hoặc ở `Skip()` → "10/11 bước nhưng Finished" chỉ có thể do Skip (Esc/nút Bỏ qua) hoặc do `started` trong test đăng ký trễ sau khi thẻ Welcome tự qua trong lúc chờ `director.Ready`. Lần sau tái hiện, đọc `[TutorialDiag]` để phân biệt.

## 2026-12-11 – Phase 5e-2b: luật đội
- Điểm/combo riêng từng người: `GameEvents.{Fruit,Coin}CollectedIndexed/EnemyKilledIndexed/PlayerRespawnedIndexed` (event Solo cũ vẫn bắn trước, Solo = index 0); `StageSession` giữ combo + điểm mỗi người (`ConfigurePlayers`, `ComboOf/ScoreOf`, `StageScoreTotal`), người kia không mất combo khi bạn đáp/hồi. `ITeamScoring` (Runtime) ← `CoopTeamScoring` (bọc `TeamScore`: tổng 2 người × hệ số cứu; hệ số tính tại lúc chốt từng ải).
- Kết quả run: `IRunRewards` ← `CoopRunRewards` (`CoopRewards` chốt 1 lần/run id theo điểm đội, vào save máy, buff skin P1); `RescueTracker` nối trong `CoopGameBootstrap.TrackRescues` (+ `GameFlowController.RunRescues`); `RunSummary.Ranked=false` → Co-op không ghi Xếp hạng nhưng chỉ số/thành tựu vẫn tính (Q14).
- Buff: `RunBuffApplier` áp mọi người (buff skin chỉ P1), `RunDirector.BuffMode=Coop` (pool có RopeRange), `RopeLink.RangeBonus` theo `RunBuffs.RopeRangeBonus` khi chọn buff. Boss: `IBossAim` ← `CoopBossAim` (luân phiên P1/P2, vùng cảnh báo tô màu người bị nhắm); đòn boss chỉ trúng người đang bị nhắm.
- Test: +3 EditMode (929 → 932), +3 PlayMode `CoopRules_*`. Chưa làm: HUD, popup ngang, hồi sinh quảng cáo chung đội, Portal kéo cả đội.

## 2026-12-11 – Tutorial: thẻ hướng dẫn cố định + co theo nội dung
- Thẻ không còn đổi khe trên/dưới theo bước/nhân vật (gây mỏi mắt): đáy thẻ luôn ngay trên ô Lượt phóng (đo theo `LaunchBox` trong safe area nên đúng 9:16, 9:19.5, 9:20, 3:4), rộng 92% safe area. Bước Welcome/Complete cũng ở đúng chỗ đó (nút xác nhận nằm trong thẻ).
- Chiều cao co theo chữ (tiêu đề + mô tả + dòng nhắc + lề, `TutorialPanelPlacement.PanelHeight`; trước cố định 300 → thẻ 1–2 dòng ~190). Bỏ qua thu gọn 150×56 ở góc trên-phải, cùng hàng tiêu đề. Thẻ mờ xuống `tutorialPanelDimAlpha` (0.35, mượt) khi player/vùng highlight nằm sau thẻ; đổi bước thì khung đứng yên, chữ fade vào `tutorialTextFadeSeconds` (0.2s). Dùng chung FTUE / bài luyện tập / Replay (cùng `TutorialOverlay`).
- GameBalance: bỏ `tutorialPanelSwitchSeconds`, thêm `tutorialPanelDimAlpha`, `tutorialTextFadeSeconds`. Tutorial.unity dựng lại bằng `TutorialSceneBuilder.BuildBatch`. Test: bố cục EditMode viết lại; `Ftue_FullRun_ByBot` kiểm tra đáy/tâm thẻ không đổi qua mọi bước. Không đụng Co-op.
- Kiểm tra: 930 EditMode pass; PlayMode 30 fps 117/117; 60 fps lượt đầy đủ còn 1 test bot flaky mỗi lượt (lượt 1: `Ftue_FlyPastHazardZone`, lượt 2: `Ftue_FullRun_ByBot` kẹt ở bước Portal), cả hai pass khi chạy riêng (FullRun 6/6, FlyPast 2/2); chạy cả nhóm `TutorialFlowPlayTests` 60 fps: 1/3 pass. Bản gốc chỉ có 3 mẫu FullRun (3/3 pass) nên chưa kết luận được có liên quan thay đổi này hay không – theo dõi tiếp.

## 2026-12-11 – Tutorial: thẻ lên trên + đồng bộ bước theo độ cao
- Vị trí: bỏ vị trí đáy (ngón tay che, đè vùng kéo phóng). Thẻ Chào mừng to (×1.15) ở GIỮA màn; bấm Bắt đầu → trượt mượt `tutorialCardSlideSeconds` (0.3s) lên NGAY DƯỚI nhãn "Hướng dẫn" (đo `HUD/SafeArea/StageLabel` trong safe area nên đúng 9:16, 9:19.5, 9:20, 3:4) và cố định ở đó mọi bước sau. Màn kết giữ như cũ. Thẻ không raycast (nền + chữ `raycastTarget=false`, bỏ `Button` nền); chỉ Bỏ qua/Bắt đầu nhận chạm; thẻ ghi chú đóng bằng chạm đọc theo toạ độ nên không nuốt cú kéo phóng.
- Đồng bộ bước: `TutorialFlow.UpdateHeight` (gọi mỗi frame từ `TutorialDirector.Update`, cả khi đang bay): bay cao hơn mặt bục đích + `tutorialBandMargin` (2.5 = nửa khoảng cách bục) thì bước đó tự hoàn thành, lặp qua nhiều bước trong 1 frame. Portal vẫn phải chạm Cổng; bước cuối của bài luyện tập không tự qua khi đang bay (chỉ khi đáp).
- GameBalance: +`tutorialCardSlideSeconds`, +`tutorialBandMargin` (đã ghi vào asset bằng `TutorialBalanceSync`); Tutorial.unity dựng lại bằng `TutorialSceneBuilder.BuildBatch`.
- Test: +3 EditMode Flow (dải độ cao) +bố cục 4 tỉ lệ màn; +3 PlayMode (Welcome giữa→trượt→neo + không chặn input; 3 ca bay vượt 2–3 bước → thẻ nhảy đúng ≤0.2s; tiếng Anh vừa màn). Nhóm `TutorialFlowPlayTests` 17/17 pass 5/5 lượt ở 60 fps và 5/5 ở 30 fps (`POINPY_BOT_FPS`). Bot thêm log `[TutorialDiag] Bot Portal`. Không đụng Co-op.
