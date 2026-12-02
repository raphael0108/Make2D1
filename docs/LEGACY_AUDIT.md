# LEGACY AUDIT – `Assets/Scripts/` và asset cũ

> Phase 0, mục 2 của ROADMAP. Đối chiếu từng script legacy với `docs/GDD_v2.md`.
> Trạng thái: **Giữ logic** = port gần như nguyên thuật toán sang `Assets/_Project/` (đổi namespace, bỏ singleton chéo, đưa hằng số vào `GameBalance`) · **Viết lại** = chỉ tham khảo ý tưởng, cấu trúc mới hoàn toàn · **Bỏ** = không có trong GDD_v2.
> Không script nào được giữ nguyên tại chỗ: tất cả `Assets/Scripts/` sẽ bị xoá cuối Phase 1 (ROADMAP). Ngày audit: 2026-12-02.

## 1. Nhận xét chung về code cũ
- Kiến trúc cũ: 1 scene `SampleScene` chứa mọi thứ (menu + gameplay + UI), 5 singleton (`GameManager`, `RunManager`, `ScoreManager`, `CurrencyManager`, `FruitChallengeManager`, `TutorialManager`) gọi chéo trực tiếp nhau. GDD_v2/CLAUDE.md yêu cầu Boot/Hub/Game + `GameEvents` → phải tách lại.
- Nhiều `FindObjectOfType` lúc runtime (kể cả trong `Update` của `DebugCheats`, `RunManager.UpdateStageTimer`, `RollingBoulder`) → vi phạm quy ước.
- Hằng số gameplay nằm rải rác trong `[SerializeField]` và asset `LevelConfig` → chuyển hết vào `GameBalance` / `StageConfig`.
- Save bằng `PlayerPrefs` rải rác (`FruitCoins`, `Biome_UnlockedCount`, `TutorialDone`) → thay bằng `SaveSystem` JSON.
- Input chỉ dùng chuột (`Input.GetMouseButton`) → cần chuyển sang touch (và multi-touch cho Co-op).
- Có hệ **máu 3 tim** và **giẫm quái**, **Ground Slam** – GDD_v2 không nhắc tới (xem mục 5).

## 2. Bảng audit script

### 2.1 Core / trạng thái game
| Script | Dòng | Quyết định | Lý do | Mục GDD_v2 | Đích mới |
|---|---|---|---|---|---|
| `GameManager.cs` | 145 | **Viết lại** | State machine (Menu/Playing/Paused/Dead/GameOver/Victory) + quản lý `timeScale` kết hợp slow-mo là ý tốt, nhưng trộn menu vào scene game và là singleton DontDestroyOnLoad không thuộc nhóm "service toàn cục". Giữ ý: timeScale = trạng thái × slow-mo, `fixedDeltaTime` scale theo. Enum `GameMode` (Single/TwoPlayer) cần mở rộng thành Solo / Coop1Device / Coop2Device. | §2, §7, §8 | `Core/GameEvents`, `Gameplay/GameStateController` (per-scene Game), `Core/SceneLoader` |
| `RunManager.cs` | 431 | **Viết lại** (giữ một số thuật toán) | God-class: run, stage, timer, tutorial, checkpoint, terrain, phần thưởng, mở khoá biome, teleport + Cinemachine warp. Giữ logic: `UnlockNextBiome` (chỉ mở khi thắng biome mới nhất – đúng §3), `TeleportPlayerToStart` + `vcam.OnTargetObjectWarped`, tính `TargetY`. `RollNextBiome` loại trừ biome vừa chơi khi có ≥ 2 biome – **đúng** #28, giữ. **Sai so với GDD**: `AwardRunCoins` dùng `TotalScore/100` (làm tròn sớm, không có coin nhặt, không buff, không Huy hiệu – phải theo #21/#22/#29); timeLimit lấy từ asset (=0) thay vì 90s (#18) – cơ chế +15s khi hồi sinh sau hết giờ **giữ** (#18); key `TutorialDone` → `FTUE_Completed` (#27). | §3, §5, §7, §10 #18, #21–#23, #27–#29 | `Run/RunManager`, `Run/RunRewards`, `Run/BiomeProgress`, `Gameplay/Checkpoint/RespawnService` |
| `StageTerrainLoader.cs` | 119 | **Giữ logic** (phần nhỏ) | Quy ước child `StartPoint`/`PortalPoint`/`CameraBounds`, rebuild `CompositeCollider2D`, cập nhật `CinemachineConfiner2D` khi đổi ải – dùng lại được cho chuyển ải room-to-room. Phần "Grid mặc định trong scene" bỏ. Lưu ý ROADMAP Phase 2 chuyển sang sinh màn theo chunk, nên loader sẽ thành loader chunk. | §3 (Portal, room-to-room) | `Run/StageLoader` |
| `ScoreManager.cs` | 118 | **Giữ logic** (combo) / **Viết lại** (điểm) | `GetComboMultiplier`: 0–4 → ×1.0, 5 → ×1.5, lerp tới 10 → ×2.0, >10 giữ ×2.0 – **đúng §4**, port thành hàm thuần + EditMode test. Cách nhân combo tại thời điểm cộng điểm và độ cao tính theo max – **đúng** #16, #17. Sai: `heightPointsPerUnit = 10` (phải 1); quy đổi coin `TotalScore / 100` làm tròn sớm và không có coin nhặt (#21). | §4, §5, §10 #14, #16, #17 | `Gameplay/Combo/ComboTracker`, `Gameplay/Scoring/ScoreCalculator` (thuần C#) |
| `CurrencyManager.cs` | 62 | **Giữ logic** | `AddCoins` / `TrySpend` (từ chối số âm, thiếu tiền) + event `OnBalanceChanged` – đúng nhu cầu Gacha/Shop. Đổi lưu trữ sang `SaveSystem`, thêm Huy hiệu. | §5, §6 | `Meta/Economy/EconomyService` (singleton hợp lệ) |
| `BiomeData.cs` | 29 | **Viết lại** | Chỉ có tên + màu nền + 4 LevelConfig. GDD/ROADMAP cần tileset, nền parallax, danh sách quái, boss theo biome. Giữ ràng buộc "đúng 4 ải" (`OnValidate`). | §3 | `Run/BiomeConfig` SO |
| `LevelConfig.cs` | 70 | **Viết lại** | `StageType` (SpeedRush/Survival/Hybrid/Boss) và `targetHeight` khớp §3 → giữ enum. Bỏ khối Fruit Challenge (xem 2.2), `terrainPrefab`/`overrideSpawnX` thay bằng cấu hình chunk. `FixedTrapSpawn` có thể giữ dạng dữ liệu. | §3 | `Run/StageConfig` SO |
| `DebugCheats.cs` | 83 | **Viết lại** | Phím tắt debug (next stage, tới Portal, chết, hồi sinh, +coin, xoá save) rất hữu ích; viết lại gọn, chỉ `#if UNITY_EDITOR || DEVELOPMENT_BUILD`, không `FindObjectOfType` mỗi frame. Bỏ phím trừ máu (H) vì đã bỏ hệ máu (GDD §10 #9); thêm phím bật/tắt khiên, +15s Speed Rush. | – (công cụ dev) | `Core/Debug/DebugCheats` |

### 2.2 Gameplay
| Script | Dòng | Quyết định | Lý do | Mục GDD_v2 | Đích mới |
|---|---|---|---|---|---|
| `PlayerController.cs` | 324 | **Giữ logic** (lõi phóng) / **Viết lại** (input, cấu trúc) | Giữ: kéo ngược → phóng, clamp `maxDragDistance`, `velocity = 0` rồi `AddForce(Impulse)`, slow-mo khi ngắm, `maxJumps = 2`, ground check bằng `GetContacts` + normal, vẽ quỹ đạo parabol bằng LineRenderer, chặn input khi chạm UI. Viết lại: input touch (và 2 vùng cho Co-op), tách `PlayerLauncher` khỏi animation, nhận lực phóng/số lần phóng từ `GameBalance` + buff skin/roguelike. **Bỏ**: Ground Slam (GDD §10 #12), coroutine "unstuck" (hack chống kẹt; nên sửa bằng collider/one-way platform đúng cách). `AddExtraJump` cap ở tối đa là **đúng** với #13 (ăn quả/diệt quái hồi 1 lần phóng, không vượt tối đa); thêm gọi khi ăn quả. `ResetJumps()` reset combo cả khi hồi sinh/teleport – giữ (#23 reset combo khi hồi sinh). | §2 Solo, §6, §10 #12–#14 | `Gameplay/Player/PlayerLauncher`, `PlayerGroundSensor`, `AimTrajectoryView` |
| `PlayerCollision.cs` | 324 | **Viết lại** | Trộn: máu, giẫm quái, knockback, bất tử nhấp nháy, hồi sinh, tìm chỗ hồi sinh an toàn, reload scene. Giữ logic: bất tử N giây + nhấp nháy alpha (GDD: 2s), `FindSafeRevivePosition` (dò lên đến khi không chồng collider) làm fallback khi checkpoint bị chặn. Giữ: phân biệt giẫm từ trên (`normal.y > 0.5` → quái chết, nảy lên) – đúng #15; giới hạn 1 lần hồi sinh quảng cáo/ải – đúng #23. Sai GDD: hồi sinh tại chỗ chết + 1.5 unit (phải là checkpoint/điểm đầu ải, #23); hệ 3 máu + knockback (**bỏ**, chết ngay – #9); thiếu khiên (#10) và mạng dự phòng (#11); điểm quái 100 (phải 25, #16). | §7, §10 #9–#11, #15, #23 | `Gameplay/Player/PlayerLife`, `Gameplay/Player/Invulnerability` |
| `ObjectSpawner.cs` | 329 | **Giữ logic** (thuật toán đặt vật) | Các hàm `TryFindFreePosition`, `TryGetAirPosition` (khoảng trống trên/dưới), `SpawnGroundEnemy` (raycast xuống, kiểm 2 mép đỡ), `GetColliderBox` – tái dùng được cho sinh màn theo chunk. Viết lại phần chọn loại vật (tỉ lệ lấy từ `GameBalance` theo loại ải – GDD §11), thêm Fruit Coin và checkpoint mỗi 50 units (#24), pooling, không phụ thuộc `FruitChallengeManager`. Lỗi chính tả `SqawnCoin`. | §3 (mật độ quả/bẫy theo loại ải) | `Run/Generation/ChunkSpawner`, `SpawnPlacement` (static helper) |
| `FruitChallengeManager.cs` | 180 | **Bỏ** (đã chốt #19) | Cơ chế "vòng yêu cầu ăn đủ loại quả trong X giây, hết giờ trừ máu" bị bỏ hẳn. Speed Rush = giới hạn 90s, quả rải dọc đường (#18, #19). Enum `FruitType` giữ (đổi theo 4+ quả thật từ `sprite_roles.csv`). | §3 ải 1 (thay thế) | `Gameplay/Fruit/FruitType` |
| `coin.cs` | 29 | **Viết lại** | Tên class viết thường, gộp quả và coin. GDD tách: **quả** → điểm gameplay; **Fruit Coin** → coin nhặt trực tiếp. Quả 10 điểm, Fruit Coin không cộng điểm (#16). Giữ ý event static `OnCollected` (dùng cho tutorial) → chuyển vào `GameEvents`. | §4, §5, §10 #16 | `Gameplay/Fruit/FruitPickup`, `Gameplay/Fruit/CoinPickup` |
| `Checkpoint.cs` | 26 | **Viết lại** | Logic trigger → set điểm hồi sinh đúng, nhưng thiếu trạng thái chưa/đã kích hoạt (GDD yêu cầu 2 trạng thái + animation). Script hiện **không gắn vào prefab/scene nào**. Đặt mỗi 50 units (#24). | §3, §7, §10 #24 | `Gameplay/Checkpoint/Checkpoint` |
| `KillZone.cs` | 18 | **Giữ logic** | Trigger vực → giết player; đơn giản, đúng. Đổi sang gọi `PlayerLife.Die(DeathCause.Fall)` để bảng hồi sinh hiện dòng "Bạn đã rơi xuống vực!". | §7 | `Gameplay/Hazard/KillZone` |
| `Trap.cs` | 56 | **Giữ logic** | Bẫy (bỏ damage/cooldown → gọi chết ngay hoặc tiêu khiên, #9–#10), tuỳ chọn di chuyển sin ngang – khớp "bẫy tĩnh + chướng ngại di động" Survival. Tham số di chuyển → data. | §3 ải 2/3 | `Gameplay/Hazard/Hazard`, `HazardMover` |
| `RollingBoulder.cs` | 61 | **Giữ logic** | Chướng ngại di động kích hoạt theo khoảng cách – hợp Survival. Bỏ `FindObjectOfType` (nhận player qua service/event). | §3 ải 2 | `Gameplay/Hazard/RollingBoulder` |
| `Portal.cs` | 64 | **Viết lại** | Ý đúng (trigger → ải kế, đặt ở `TargetY`). Viết lại để Portal được sinh cuối chunk cuối, có fade room-to-room và animation PORTAL_*. | §3 | `Gameplay/Portal/Portal` |
| `BossController.cs` | 94 | **Viết lại** | Neo boss ở góc trên theo viewport (`ViewportToWorldPoint` + lerp) và 2 skill (bắn ngắm 3 phát, mưa đạn) xoay vòng – giữ làm skill mẫu. Thiếu: Telegraph → Attack → Idle (ASSET_MAP), animation, điểm yếu nhận 3 lần đáp → biến mất +500 điểm (#20), hurt/die, data skill theo boss. Đạn boss = chết ngay (#9). ROADMAP Phase 2 yêu cầu `BossController` + data skill. | §3 ải 4, §10 #20 | `Gameplay/Boss/BossController`, `BossSkill` SO |
| `Projectile.cs` | 106 | **Giữ logic** | Pool theo prefab (`Dictionary<Projectile, Stack>`), tự thu hồi khi hết `lifeTime` hoặc ra khỏi viewport sau khi đã vào màn – tốt, port gần nguyên. | §3 ải 4 | `Gameplay/Boss/Projectile` |

### 2.3 UI
| Script | Dòng | Quyết định | Lý do | Mục GDD_v2 | Đích mới |
|---|---|---|---|---|---|
| `IRewardedAd.cs` | 6 | **Giữ logic** | Interface `Show(Action onCompleted)` đúng hướng; mở rộng thêm callback thất bại/huỷ. ROADMAP đã đặt tên `IRewardedAdService`. | §7 | `Core/Ads/IRewardedAdService` |
| `FakeRewardedAd.cs` | 48 | **Giữ logic** | Panel giả "video" đếm ngược bằng `unscaledDeltaTime` – dùng tới Phase 7. | §7 | `Core/Ads/FakeRewardedAd` |
| `DeathUI.cs` | 80 | **Viết lại** | Cần thêm biến thể "Hết giờ!" cho Speed Rush (+15s, #18). Thiếu theo GDD: nền đen 50–70%, dòng "Bạn đã rơi xuống vực!", đếm ngược **5s** → Game Over, 3 nút (Hồi sinh có icon quảng cáo / Chơi lại từ đầu / Về sảnh). Giữ luồng: hiện khi state Dead, nút revive → ad → callback. | §7 | `UI/Revive/RevivePanel` |
| `VictoryUI.cs` | 77 | **Viết lại** | GDD có màn Game Over (tổng điểm, coin, Chơi lại, Về sảnh) và thưởng theo công thức #21/#22 + Huy hiệu mỗi lần thắng (#29); dùng chung 1 màn kết quả run. Chữ hard-code tiếng Anh/Việt → localization. | §5, §7 | `UI/GameOver/RunResultPanel` |
| `GameHUD.cs` | 159 | **Viết lại** | HUD GDD: điểm, coin trong trận, combo, pause, thời gian Speed Rush, thông báo nổi "+Coin"/"Combo x1.5". Giữ ý banner "Biome – Ải N" fade. Bỏ phần Fruit Challenge. Hiện đang hiện **ví tổng** thay vì coin trong trận. | §8 HUD | `UI/HUD/GameHud`, `UI/HUD/FloatingText` |
| `HeartsUI.cs` | 61 | **Bỏ** (đã chốt #9) | Hệ 3 máu bị bỏ. Icon khiên Legendary sẽ là phần tử mới của HUD (`ShieldIndicator`), không port từ đây. | – | – |
| `RoundTimerUI.cs` | 70 | **Bỏ** | Chỉ phục vụ Fruit Challenge (đã bỏ, #19). Ý đồng hồ radial có thể tái dùng cho timer Speed Rush hoặc đếm ngược hồi sinh (5s). | (§7 đếm ngược – tham khảo) | – |
| `PauseUI.cs` | 56 | **Viết lại** | GDD: Tiếp tục, Chơi lại, Về sảnh, Cài đặt (hiện chỉ có 2 nút). Giữ phím Esc/Back Android. | §8 | `UI/Popups/PausePopup` |
| `MainMenuUI.cs` | 75 | **Viết lại** | Thành Hub riêng scene + popup chọn chế độ (1 người / 2 người → 1 hay 2 thiết bị), nút 2P disabled "Sắp ra mắt" (ROADMAP P1). Giữ logic: Solo lần đầu → vào FTUE nếu chưa xong. | §8, §3 FTUE | `UI/Hub/HubScreen`, `UI/Hub/ModeSelectPopup` |

### 2.4 Tutorial
| Script | Dòng | Quyết định | Lý do | Mục GDD_v2 | Đích mới |
|---|---|---|---|---|---|
| `TutorialManager.cs` | 206 | **Viết lại** | Mô hình cũ: các vùng trigger trong map, hiện gợi ý theo action. ROADMAP Phase 4: state machine 9 bước (Welcome → … → Complete), tay Tap/Drag, highlight, khoá input ngoài vùng, Tutorial Hub 5 bài. Giữ ý: lắng nghe event player (launch/land/fruit/damaged) để hoàn thành bước. | §3 FTUE | `UI/Tutorial/TutorialFlow` |
| `TutorialStep.cs` | 84 | **Viết lại** | Enum `TutorialAction` có `GroundSlam` (đã bỏ, #12) – xoá; `EnemyStomped` giữ (#15). Message hard-code tiếng Anh ("Hold left mouse…") → localization + art Tutorial pack. | §3 FTUE | `UI/Tutorial/TutorialStepDefinition` SO |
| `TutorialDemoUI.cs` | 218 | **Bỏ** | Hoạt hoạ demo vẽ bằng Image + texture sinh runtime; đã có sprite tay Tap/Drag và strip trong Tutorial pack. | §3 FTUE | (thay bằng art) |
| `TutorialWorldMarker.cs` | 34 | **Bỏ** | Mũi tên sinh runtime; **không gắn ở đâu** trong scene/prefab. | – | – |

### 2.5 Tóm tắt
- **Giữ logic (11):** `CurrencyManager`, `StageTerrainLoader` (phần), `ScoreManager` (combo), `PlayerController` (lõi phóng), `ObjectSpawner` (đặt vật), `KillZone`, `Trap`, `RollingBoulder`, `Projectile`, `IRewardedAd`, `FakeRewardedAd`.
- **Viết lại (17):** `GameManager`, `RunManager`, `BiomeData`, `LevelConfig`, `DebugCheats`, `PlayerCollision`, `coin`, `Checkpoint`, `Portal`, `BossController`, `DeathUI`, `VictoryUI`, `GameHUD`, `PauseUI`, `MainMenuUI`, `TutorialManager`, `TutorialStep`.
- **Bỏ (5):** `FruitChallengeManager` (giữ enum `FruitType`), `HeartsUI`, `RoundTimerUI`, `TutorialDemoUI`, `TutorialWorldMarker`.

Tổng 33 script. `ScoreManager`, `PlayerController`, `ObjectSpawner` được xếp vào "Giữ logic" theo phần lõi, nhưng phần còn lại của chúng sẽ viết lại (chi tiết ở bảng trên).

## 3. Prefab / scene / asset cũ

| Đường dẫn | Nội dung | Quyết định | Ghi chú |
|---|---|---|---|
| `Assets/Scenes/SampleScene.unity` | Scene duy nhất, chứa menu + gameplay + toàn bộ UI cũ; là scene duy nhất trong Build Settings | **Bỏ** (cuối Phase 1) | Thay bằng `_Project/Scenes/Boot, Hub, Game`. Giữ tới khi Game scene mới chơi được để so cảm giác điều khiển. |
| `Assets/Art/Prefabs/*.prefab` (17 file: Player_P1/P2, Enemy, GroundEnemy, AirEnemy, Boss, Bullet, Checkpoint, FruitCoin, Fruit_Apple/Banana/Cherry/Grape/Orange, Hazard, Trap, `Trap_ permanent`) | Prefab placeholder dùng sprite `PH_*` | **Bỏ** | Tạo lại bằng Editor script với art Poinpy. Trước khi xoá: ghi lại kích thước collider, Rigidbody2D (mass, gravityScale, drag) của `Player_P1` để làm giá trị khởi đầu trong `GameBalance`. |
| `Assets/Art/Animators/PH_*` (4 controller, 18 clip) | Animator placeholder Player/Enemy/Fruit/Checkpoint | **Bỏ** | Thay bằng controller gốc + override sinh từ manifest (ROADMAP Phase 0). Danh sách state PH_Player (Aim, Fly, Fall, Land, Win, Lose, Pulled, Rescued, Shoot, Collect) là tham khảo hữu ích cho state Co-op. |
| `Assets/Art/Sprites/PH_*.png` (13 file) | Sprite placeholder | **Bỏ** | |
| `Assets/Sprites/` (`Coin.png`, `Enemy.png`, `Player_Idle.png`) | Sprite cũ hơn nữa | **Bỏ** | Kiểm tra không còn reference trước khi xoá. |
| `Assets/TilePalette/` (`Map.png`, `map.prefab`, 127 `Map_*.asset`) | Tileset/palette cũ | **Bỏ** | Thay bằng `Tiles_32x32` (Khu Vườn) theo ROADMAP Phase 1. |
| `Assets/Terrain/Stage 0–4.prefab` | Địa hình vẽ tay từng ải (có `ObjectSpawner`, `TutorialStep` bên trong) | **Bỏ** | ROADMAP Phase 2 chuyển sang sinh màn theo chunk. Có thể mở để tham khảo bố cục/độ rộng màn trước khi xoá. |
| `Assets/Biome/Biome_*.asset` (3) | `BiomeData` – cả 3 biome dùng **chung 4 LevelConfig** | **Bỏ** | Tên "Băng Giá" ≠ GDD "Băng Tuyết". |
| `Assets/Level/Stage0–4_*.asset` (5) | `LevelConfig` | **Bỏ** | Lệch GDD: Stage4_Boss `targetHeight = 300` (GDD 150); Tutorial 60. Tỉ lệ spawn (SpeedRush 100/0/0; Survival 10/50/40; Hybrid 50/25/25; Boss 40/30/30) đã chép vào GDD §11 làm giá trị khởi đầu của `GameBalance`. |
| `Assets/Physic2d/*.physicsMaterial2D` (Ground, Player, Wall) | Vật liệu vật lý | **Giữ tạm → di chuyển** | Chuyển vào `_Project/Data/Physics/` (giữ `.meta` khi move trong Unity). |
| `Assets/Settings/` (URP 2D Renderer, Global Settings, scene template) | Cấu hình URP | **Giữ** | Không đụng. |
| `Assets/TextMesh Pro/` | Tài nguyên TMP | **Giữ** | Sẽ cần font có dấu tiếng Việt (TMP mặc định LiberationSans thiếu glyph tiếng Việt). |
| `ProjectSettings/TagManager.asset` | Tags `Wall, Enemy, Coin, coin, Ground`; Layers `Ground, Wall` | **Dọn** | Bỏ tag trùng `coin`/`Coin`; thêm layer Player, Hazard, Pickup, OneWayPlatform khi cần. |
| `ProjectSettings/EditorBuildSettings.asset` | Chỉ `SampleScene` | **Cập nhật** | Boot → Hub → Game (ROADMAP Phase 0, mục cuối). |
| Package `com.unity.visualscripting` | Không dùng | **Có thể gỡ** | Giảm thời gian compile; hỏi trước khi gỡ. |

## 4. Thứ tự xoá đề xuất (cuối Phase 1)
1. Port xong các script "Giữ logic" sang `_Project/` + test pass.
2. Ghi số liệu cần giữ (collider/Rigidbody2D của Player, physics material) vào `GameBalance`.
3. Xoá `SampleScene`, `Terrain/`, `Biome/`, `Level/`, `Art/Prefabs`, `Art/Animators`, `Art/Sprites`, `Sprites/`, `TilePalette/` (kèm `.meta`), rồi `Assets/Scripts/` (kèm `.meta`).
4. Chạy batchmode compile + test, kiểm tra 0 "Missing script".

## 5. Câu hỏi đã được trả lời (2026-12-02)
Toàn bộ 17 câu hỏi ở bản đầu của file này đã được người dùng chốt và ghi vào **GDD_v2 §10 (#9–#30)**; mọi con số tương ứng nằm trong đặc tả `GameBalance` ở **GDD_v2 §11**.

| Câu hỏi cũ | Quyết định | GDD §10 |
|---|---|---|
| 1. Máu | Chết ngay; khiên Legendary chặn 1 đòn/ải; "+1 mạng" = tự hồi sinh tại checkpoint | #9–#11 |
| 2. Combo ≥ 5 | Ăn quả/diệt quái hồi 1 lần phóng; lần phóng đầu tính combo; chạm đất reset | #13, #14 |
| 3. Diệt quái, điểm | Đáp từ trên = quái chết, cạnh/dưới = người chết; quả 10, quái 25 | #15, #16 |
| 4. Khi nào nhân combo | Tại thời điểm ăn/diệt | #16 |
| 5. Speed Rush | 90s; hết giờ → bảng hồi sinh (+15s) hoặc Game Over; bỏ Fruit Challenge | #18, #19 |
| 6. Boss | Chỉ cần tới Portal; đáp điểm yếu 3 lần → +500, boss biến mất | #20 |
| 7. Coin khi thắng/thua | Công thức floor(...) | #21, #22 |
| 8. Hồi sinh | 1 lần quảng cáo/ải; checkpoint hoặc điểm đầu ải; checkpoint mỗi 50 units | #23, #24 |
| 9. Mật độ spawn | Trong `GameBalance`, khởi đầu từ LevelConfig cũ | #30, §11 |
| 10. Ground Slam | Bỏ | #12 |
| 11. Random biome | Không trùng run liền trước nếu ≥ 2 biome | #28 |
| 12–13. Buff roguelike / lực phóng | +10% lực, hút 2 units, dây +20%, cộng dồn; nhân vào hệ số lực | #30 |
| 14. Lưu trữ | JSON; `FTUE_Completed` ghi cả PlayerPrefs | #27 |
| 15. Gacha trùng/pity | Chấp nhận Legendary trùng; hoàn 50% giá thực trả (250 / 225); pity reset khi ra Legendary | #25, #26 |
| 16. Huy hiệu | +1 mỗi lần thắng run, kể cả biome cũ | #29 |
| 17. Điểm độ cao | Theo độ cao max trong ải, 1/unit | #17 |

Các điểm Claude tự giả định khi áp dụng (đánh dấu *giả định* trong GDD §10, cần xác nhận khi test): khiên không chặn rơi vực; hồi sinh khi hết giờ Speed Rush là hồi tại chỗ; +500 điểm boss có nhân combo.
