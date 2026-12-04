# PHASE 2 – Kế hoạch: Run 4 ải, sinh màn theo chunk, Biome, Boss, Buff

> Lập ngày 2026-12-03, **chưa viết code**. Nguồn: GDD_v2 §3, §4, §5, §7, §10 (#9–#40), §11; ROADMAP Phase 2; code hiện có ở `Assets/_Project/` (commit `692d125`).
> Mục **9. Câu hỏi cần chốt** có giá trị mặc định – nếu người dùng không sửa, các phiên dưới dùng mặc định đó và ghi vào GDD §10 (#41 trở đi) ở phiên 1.

**Xong khi (ROADMAP):** chơi trọn 1 run 4 ải Khu Vườn qua Portal, đánh boss, chọn buff giữa ải, nhận thưởng đúng (×2 + Huy hiệu khi thắng / công thức #22 khi thua); run sau random biome đã mở.

---
## 1. Hiện trạng (điểm xuất phát)

| Có sẵn | Dùng lại thế nào |
|---|---|
| `GameBalance` có `stages[]` (`StageBalance`: độ cao + % quả/quái/bẫy), `speedRushTimeLimit`, `speedRushReviveBonusSeconds`, `checkpointSpacing`, `bossWeakPointHits`, `bossKillPoints`, buff roguelike, `noRepeatBiomeMinUnlocked` | Giữ, bổ sung trường (mục 5.1) |
| `StageType` enum (SpeedRush/Survival/Hybrid/Boss), `DeathCause` có `Hazard`, `BossProjectile`, `TimeUp` | Giữ |
| `StageSession` (combo + điểm 1 ải, độ cao tính từ `startY`) | Thêm `BeginStage(startY)` để reset theo ải; cộng dồn sang `RunState` |
| `GameFlowController` (Pause/Revive/GameOver, `adRevivesUsed`, chốt coin #22 qua `RunRewards`) | Tách phần "run" sang `RunDirector`; Flow nhận reset mỗi ải, mạng dự phòng, hết giờ |
| `RunRewards.WinCoins` (đã viết, chưa dùng), `LossCoins` | Thêm `TrySettleWin` + Huy hiệu |
| `RespawnService` (checkpoint gần nhất / start) | Thêm `ResetForStage(startPoint)` |
| `CellClearance` (thuần, có test) | `SpawnResolver` dùng chung |
| `GameSceneBuilder`: dựng **cứng** màn 60u bằng code editor (Ground một chiều, Walls, bake collider, tự kiểm tra) | Bỏ phần dựng màn tĩnh → scene chỉ chứa hệ thống + `StageBuilder` dựng màn lúc chạy. Các hàm kiểm tra chuyển thành `StageLayoutValidator` thuần |
| `PlayerLauncher.ForceMultiplier`, `LaunchCharges.SetMax` | Điểm móc để áp buff |
| `SaveData.unlockedBiomeCount`, `lastBiomeIndex`, `badges` | Đủ cho Phase 2, không cần đổi version save |
| Art: 3 boss đủ 6 clip (Idle/Move/Telegraph/Attack/Hurt/Die) + override controller; 8 quái; portal 3 màu + `Portal_Boss`; tile băng/dung nham một phần; prop "bụi gai / băng nhọn / lửa / khối dung nham" (role **chưa** gán) | Gán role trong `sprite_roles.csv` ở phiên 3 (xem câu hỏi Q8) |

---
## 2. Kiến trúc tổng

```
Hub ──Play──► RunLauncher.Begin(biome, seed)  (chọn biome theo #28, lưu lastBiomeIndex)
                     │ (static handoff, không singleton mới)
Game scene ──► RunDirector ── RunState (thuần: biome, seed, stageIndex, điểm/coin cộng dồn, buff, mạng dự phòng)
                 │
                 ├─ StageGenerator (thuần) : StageConfig + BiomeConfig + ChunkDefinition[] + seed ─► StageLayout
                 ├─ StageBuilder (MB)      : StageLayout ─► tilemap Ground/Walls + prefab (quả, coin, quái, bẫy, checkpoint, Portal, Boss)
                 ├─ StageSession (có sẵn)  : điểm/combo ải hiện tại
                 ├─ GameFlowController     : Pause / Revive / GameOver (+ hết giờ, mạng dự phòng, reset mỗi ải)
                 ├─ SpeedRushClock         : đồng hồ 90s (chỉ ải SpeedRush)
                 └─ ScreenFader + BuffChoicePanel + RunCompletePanel
```

**Vòng một run:**
1. `RunDirector.Start` → `StartStage(0)`: fade đen → `StageBuilder.Clear()` → sinh `StageLayout` với seed con `Hash(runSeed, stageIndex)` → dựng → đặt player ở start, hồi đầy lượt, reset combo, reset `adRevivesUsed`, reset checkpoint, cập nhật camera bounds/KillZone/parallax → fade sáng → `GameEvents.StageStarted`.
2. Player chạm `Portal` → `GameEvents.PortalReached` → khoá input, cộng điểm/coin ải vào `RunState`.
   - Ải 1–3: hiện `BuffChoicePanel` (game đóng băng qua `TimeScaleService`) → chọn 1/3 → `StartStage(i+1)` (fade).
   - Ải 4: `RunRewards.TrySettleWin` → lưu coin, +Huy hiệu, mở biome kế (nếu thắng biome mới nhất) → `RunCompletePanel` → Hub.
3. Chết: như Phase 1 (#23) nhưng ưu tiên **mạng dự phòng** (#11: tự hồi ở checkpoint, 2s bất tử, không mở bảng). Hết mạng → bảng hồi sinh (quảng cáo 1 lần cho cả run, #23 đã đổi; đã dùng thì bảng không có nút quảng cáo). Game Over / Về sảnh / Chơi lại → `RunRewards.TrySettleLoss` trên **tổng run** (#22).

**Room-to-room:** một scene `Game` duy nhất, mỗi ải dựng lại dưới object `StageRoot` (huỷ con cũ). Không load scene giữa ải → giữ `RunState`, player, UI; fade che việc dựng lại (≤ 1 frame dựng + bake collider).

**Seed:** `SeededRandom` tự viết (PCG32/xorshift, không dùng `UnityEngine.Random` hay `System.Random`) để cùng seed cho cùng màn trên mọi nền tảng – cần cho Co-op Photon (Phase 6 đồng bộ seed). Seed run mặc định = ngẫu nhiên; có ô `debugSeed` trên `RunDirector` + menu Preview để tái lập.

---
## 3. Sinh màn theo chunk

### 3.1 Dữ liệu chunk – chỉnh tay được
- **Người dùng vẽ tay** chunk bằng prefab `Assets/_Project/Prefabs/Chunks/<Id>.prefab`: một Grid + tilemap `Ground` (dùng tile Garden làm tile "logic") + các object đánh dấu `ChunkMarker` (component: loại `Item | Enemy | StaticHazard | MovingHazard | Coin`, tham số như điểm B của chướng ngại di động).
- Menu **`Poinpy/Chunks/Bake Chunks`** đọc mọi prefab chunk → ghi vào `ChunkDefinition` SO (`Assets/_Project/Data/Chunks/<Id>.asset`): danh sách ô Ground (x,y, loại top/fill/platform), marker, chiều cao, và **tự tính** `bottomGap`/`topGap` (khoảng trống từ mép chunk tới mặt platform đầu/cuối), `requiresWallBounce` (tự phát hiện hoặc tick tay).
- Runtime chỉ đọc `ChunkDefinition` (dữ liệu thuần) → sinh màn nhanh, test được bằng EditMode không cần scene.
- Bề rộng chunk cố định = lòng màn 10 ô (x −5..4); tường x = −6 và 5 do builder vẽ suốt chiều cao, **không** nằm trong chunk.
- Thẻ trên `ChunkDefinition`: `role` (`Start | Normal | Checkpoint | Top`), `stageMask` (ải nào được dùng), `difficulty` 1–3, `weight`, `requiresWallBounce`, `biomeMask` (để trống = mọi biome).
- Menu **`Poinpy/Build/Starter Chunks`** sinh sẵn bộ khởi đầu (~16 prefab + SO) bằng code, theo các mẫu hàng ở builder Phase 1 (hàng so le, hàng nảy tường có tấm chắn giữa, hàng checkpoint rộng, hàng đỉnh có Portal). Người dùng sửa tay rồi bấm Bake lại.

### 3.2 Ghép chunk (`ChunkSequencer`, thuần)
- Input: chiều cao tới Portal (`GameBalance.GetStage(type).heightToPortal`), pool chunk lọc theo `stageMask`/`biomeMask`, `SeededRandom`.
- Thứ tự: `Start` (sàn + điểm xuất phát, có vực nhỏ như Phase 1) → `Normal`… → `Checkpoint` mỗi khi vượt mốc `checkpointSpacing` (50u: ải 150u có checkpoint ở ~50, ~100) → `Top` (hàng đỉnh + Portal ở đúng độ cao ≥ `heightToPortal`).
- Ràng buộc: `prev.topGap + next.bottomGap ≤ maxPlatformGap` (khởi đầu 5u < `maxLaunchHeight` 7) → luôn leo được bằng 1 cú phóng; ít nhất 1 chunk `requiresWallBounce` mỗi `wallBounceEveryHeight` (khởi đầu 60u); không lặp cùng chunk 2 lần liền; độ khó tăng dần theo độ cao (trọng số `difficulty`).
- Output: `StageLayout` = tập ô Ground (toạ độ tuyệt đối), danh sách marker đã dời Y, vị trí checkpoint, Portal, start, tổng chiều cao.

### 3.3 Đặt nội dung (`SpawnResolver`, thuần)
- Mỗi marker được gán loại thật theo tỷ lệ của ải (`fruitRate/enemyRate/hazardRate` trong `StageBalance`, có sẵn) bằng seed; marker cứng (`Coin`, `MovingHazard` cố định) giữ nguyên.
- Bẫy chia **tĩnh / di động** theo `movingHazardShare` mới (Survival nhiều di động hơn). Hybrid: quả ≈ bẫy+quái (50/25/25 sẵn có).
- Quả/coin: `CellClearance.TryFindNearest` (#37), không chồng Ground/Wall. Quái đứng: ô thân trống. Bẫy tĩnh: chỉ đặt trên mặt platform, không đặt trên ô đáp duy nhất của hàng (luôn còn ≥ `safeLandingCells` ô trống để đáp).
- Quái và bẫy lấy prefab từ `BiomeConfig` (quái theo biome).

### 3.4 Kiểm tra (`StageLayoutValidator`, thuần)
Dùng ở 3 chỗ: EditMode test (mọi biome × 4 loại ải × 50 seed), menu Preview, và Editor/dev build lúc chạy (log lỗi đỏ). Luật: item không chồng Ground/Wall và đủ clearance; khoảng cách dọc giữa 2 mặt đáp liên tiếp ≤ `maxPlatformGap`; có Portal ở ≥ heightToPortal; số checkpoint = floor(heightToPortal / checkpointSpacing) (±1); có ≥1 đoạn nảy tường; mỗi hàng có bẫy còn ô đáp an toàn.

---
## 4. Các hệ thống theo yêu cầu

### 4.1 Ải
| Ải | Cao | Đặc trưng | Hệ thống |
|---|---|---|---|
| 1 Speed Rush | 150u | Quả dày, không quái/bẫy; giới hạn 90s; hết giờ → bảng hồi sinh, quảng cáo = +15s hồi tại chỗ (#18) | `StageTimer` (thuần) + `SpeedRushClock`; đồng hồ dừng khi Pause/Revive/Buff/fade |
| 2 Survival | 250u | Bẫy tĩnh + chướng ngại di động, ít quả | `Hazard`, `MovingHazard` (đi lại A↔B, tốc độ từ GameBalance) |
| 3 Hybrid | 300u | 50% quả / 50% nguy hiểm | Chỉ khác tỷ lệ |
| 4 Boss | 150u | Như Hybrid (tỷ lệ Boss 40/30/30) + boss góc trên; thắng = tới Portal; 3 lần dẫm điểm yếu = boss biến mất, +500 (nhân combo, #20) | `BossController` |

### 4.2 Portal, checkpoint, hồi sinh
- `Portal` (Gameplay/Portal): trigger, sprite Idle/Active theo biome (`Portal_Garden_Idle/Active`…), ải Boss dùng `Portal_Boss`. Chạm → `PortalReached` một lần.
- Checkpoint prefab có sẵn, đặt theo chunk `Checkpoint` (~50u).
- Hồi sinh quảng cáo **1 lần cho cả run** (`adRevivesPerRun`, đổi 2026-12-04) – KHÔNG reset khi sang ải, reset khi run mới (`StageStarted` index 0); +15s Speed Rush cũng tính. Mạng dự phòng (buff) dùng trước, không tính vào giới hạn quảng cáo (#11).
- KillZone: xem câu hỏi **Q1** (màn cao 300u, rơi từ trên xuống hiện chỉ đáp lại platform bên dưới).

### 4.3 Boss (`Gameplay/Boss/`)
- `BossDefinition` SO: id, prefab/override controller, danh sách skill (`BossSkillDefinition` SO: kiểu `Projectile | ColumnStrike | Dash | Shockwave`, prefab đạn/vùng cảnh báo). **Số liệu** (thời gian Telegraph, cooldown, tốc độ đạn, số đạn, thời gian lộ điểm yếu) nằm trong `GameBalance.bosses[]` theo id (quy tắc 5) – xem **Q6**.
- `BossBrain` (thuần, test được): vòng `Idle → Telegraph (anim Telegraph + vùng/đường cảnh báo) → Attack → Recover (lộ điểm yếu) → Idle`, chọn skill tuần tự/ngẫu nhiên bằng seed; `Hurt` khi trúng; `Die` sau `bossWeakPointHits`.
- `BossController` MB: neo vào góc trên khung camera (đổi trái/phải sau mỗi chu kỳ), chạy animator Boss_Base, sinh skill. Đạn/vùng tấn công = `DeathCause.BossProjectile`.
- ~~`BossWeakPoint`~~ **Bỏ (2026-12-04, đổi thiết kế):** boss bất tử – không điểm yếu, không dẫm boss, không máu, không +500; chạm thân = chết. Xem GDD §10 #45/#46 (thay Q5/Q6 cũ).
- ~~Hạ boss~~ **Bỏ:** không có cách giết boss; qua ải = né skill + leo tới Portal. Boss treo đỉnh khung camera dưới hàng HUD, rộng `bossWidthRatio` × bề ngang màn, đung đưa ngang; ở đỉnh ải treo trên Portal (`BossLayout`, `StageFraming.For(result, topAbovePortal)`).
- Skill đề xuất mặc định (**Q6**): King_Slime – *Mưa slime* (cảnh báo 3 cột → giọt rơi) + *Bắn 3 đạn toả*; Bat_King – *Lao chéo* (đường cảnh báo → lao qua màn) + *Sóng âm ngang 1 hàng*; Lava_Golem – *Mưa đá dung nham* theo cột + *Phun lửa ngang*. Cả ba dùng chung `BossController`, chỉ khác data.

### 4.4 Buff roguelike (`Run/Buffs/`)
- `RoguelikeBuff` SO: id, tên/mô tả (key localization), icon, `BuffEffect` (`LaunchPower | FruitMagnet | ExtraLife | ExtraLaunch | RopeRange | CoinBonus`), `modes` (Solo/Coop), `stackable`. **Độ lớn** lấy từ GameBalance theo `BuffEffect`.
- Pool Solo mặc định: `LaunchPower` (+10% v, #30 – xem **Q2**), `FruitMagnet` (2u), `ExtraLife` (+1), `ExtraLaunch` (+1 lượt – **mới, Q3**). `RopeRange` chỉ Co-op.
- `BuffPool.Draw(3, seed, owned)` (thuần): 3 buff khác nhau, theo trọng số; buff không cộng dồn đã có thì loại.
- `RunBuffs` (thuần): tổng hợp → `forceMultiplier`, `magnetRadius`, `extraLives`, `extraLaunches`, `coinBonus`. `RunBuffApplier` áp vào player đầu mỗi ải (`PlayerLauncher.ForceMultiplier`, `Charges.SetMax`, bật `FruitMagnet`).
- `BuffChoicePanel`: 3 thẻ, chạm chọn, không có nút bỏ qua; hiện sau ải 1–3.

### 4.5 Phần thưởng (`RunRewards`)
- Thắng: `floor((coinNhặt + điểm/100) × (1 + buffCoinSkin + buffCoinRoguelike) × 2)` (#21) + `badgesPerFullRun` (#29). Thua: #22 (đã có). Coin/điểm là **tổng cả run** (cộng dồn các ải đã qua + ải đang chơi).
- Chốt đúng một lần mọi lối thoát (giữ cơ chế `Settled`). Buff coin skin: đọc như Phase 1 (`EquippedSkinCoinBonus`).
- Sau khi thắng: `BiomeProgress.OnRunWon(biomeIndex)` → nếu `biomeIndex == unlockedBiomeCount − 1` và còn biome → `unlockedBiomeCount++`.

### 4.6 Biome
- `BiomeConfig` SO: id, key tên, `TileTheme` (tile GroundTop/Fill/PlatformTop/Wall + `tint` Color), màu trời, sprite parallax xa/gần + tint, Portal Idle/Active, danh sách quái prefab, bẫy tĩnh / di động prefab, `BossDefinition`.
- `BiomeCatalog` SO: thứ tự Khu Vườn → Băng Tuyết → Dung Nham.
- **Đổi màu trước:** Băng Tuyết/Dung Nham ban đầu dùng tile + nền Garden với `Tilemap.color`/`SpriteRenderer.color` tint; khi có tile riêng (ice/lava đã có một phần) chỉ cần gán vào `TileTheme`, không đổi code.
- Quái theo biome (mặc định – **Q7**): Khu Vườn = Slime, Snail; Băng Tuyết = Bat, Ghost; Dung Nham = Mushroom (tint đỏ), Cactus. Cần thêm `FlyingEnemy` (bay ngang lượn sin) cho Bat/Ghost.
- `BiomeSelector` (thuần, #28): run đầu = Khu Vườn; sau đó random trong biome đã mở, loại biome run trước nếu đã mở ≥ `noRepeatBiomeMinUnlocked`. Chọn lúc bấm Play ở Hub, ghi `lastBiomeIndex` ngay khi bắt đầu run.

### 4.7 HUD
- Thêm: nhãn "Khu Vườn · Ải 1/4 – Speed Rush" (localization), thanh tiến độ độ cao (độ cao cao nhất / `heightToPortal`, mốc checkpoint trên thanh), đồng hồ mm:ss chỉ ở Speed Rush (đỏ + nhấp nháy khi ≤ 10s). Điểm HUD = **tổng run** (**Q10**).
- Event mới trong `GameEvents`: `StageStarted(StageInfo)`, `PortalReached`, `StageCleared(int)`, `RunEnded(bool won)`, `HeightProgressChanged(float, float)`, `StageTimerChanged(float)`, `BossHit(int remaining)`, `BossDefeated(Vector3)`.

---
## 5. Dữ liệu ScriptableObject

### 5.1 Trường mới trong `GameBalance` (giá trị "khởi đầu – Claude đặt", cần duyệt)
| Nhóm | Trường | Khởi đầu |
|---|---|---|
| Sinh màn | `chunkWidthCells` | 10 (= levelWidth 12 − 2 tường) |
| | `maxPlatformGap` (u) | 5 |
| | `wallBounceEveryHeight` (u) | 60 |
| | `safeLandingCells` | 3 |
| | `StageBalance.movingHazardShare` (phần bẫy là di động) | SpeedRush 0 · Survival 0.5 · Hybrid 0.3 · Boss 0.3 |
| Bẫy | `movingHazardSpeed` (u/s) | 1.5 |
| Chuyển ải | `stageFadeSeconds` | 0.35 |
| Rơi (Q1 = có, #41) | `cameraFallMargin` (u, lề dưới khung camera; camera chỉ đi lên) | 1.5 |
| Quái bay | `flyerSpeed`, `flyerWaveAmplitude` | 1.2 / 0.5 |
| Boss (mảng `bosses[]` theo id) | `telegraphSeconds`, `attackCooldownSeconds`, `vulnerableSeconds`, `hitInvulnerableSeconds`, `projectileSpeed`, `projectileCount`, `columnCount` | 1.0 / 2.5 / 2.0 / 1.0 / 5 / 3 / 3 |
| Buff (#42–#44) | `roguelikeExtraLaunches` / `roguelikeExtraLaunchesCap` | 1 / 2 (Q3) |
| | `roguelikeLaunchHeightBonus` | +1u mỗi lần chọn |
| | `roguelikeFruitMagnetRadius` | 2.5u (Q4; hút quả + Fruit Coin, chọn trùng không tăng) |
| | `roguelikeCoinBonus` | 0.20 (+20% coin cuối run, chỉ khi thắng; có trong pool – Q4) |
| | `roguelikeRopeRangeBonus` | 0.20 (tạm; Buff_RopeRange chỉ trong pool Co-op – `RoguelikeBuff.soloAllowed/coopAllowed`, Solo không bao giờ rút được) |
| HUD | `speedRushWarningSeconds` | 10 |

### 5.2 Asset SO mới (menu `Poinpy/Build/Run Data` tạo/cập nhật)
```
Assets/_Project/Data/
  Stages/   Stage_SpeedRush, Stage_Survival, Stage_Hybrid, Stage_Boss   (StageConfig: type, key tên, stageMask chunk, hasTimer, hasBoss)
  Biomes/   BiomeCatalog, Biome_Garden, Biome_Ice, Biome_Lava            (BiomeConfig)
  Bosses/   Boss_KingSlime, Boss_BatKing, Boss_LavaGolem + Skill_*      (BossDefinition, BossSkillDefinition)
  Buffs/    Buff_LaunchHeight, Buff_FruitMagnet, Buff_ExtraLife, Buff_ExtraLaunch, Buff_CoinBonus (Solo+Co-op), Buff_RopeRange (chỉ Co-op) (RoguelikeBuff)
  Chunks/   Chunk_*.asset                                               (ChunkDefinition – bake từ Prefabs/Chunks)
```
`StageConfig` **không** chứa số (độ cao, tỷ lệ, thời gian đọc từ `GameBalance.GetStage(type)`) để không trùng nguồn.

---
## 6. Danh sách file

**Core** (`Poinpy.Core`)
- `Core/SeededRandom.cs` – mới
- `Core/GameBalance.cs`, `Core/StageBalance.cs` – sửa (mục 5.1)
- `Core/GameEvents.cs` – sửa (event mục 4.7)
- `Core/BossBalance.cs` – mới (struct số liệu boss)

**Run** (`Poinpy.Run`)
- `Run/RunState.cs`, `Run/RunLauncher.cs`, `Run/RunDirector.cs`, `Run/StageConfig.cs`, `Run/BiomeConfig.cs`, `Run/BiomeCatalog.cs`, `Run/TileTheme.cs`, `Run/BiomeSelector.cs`, `Run/BiomeProgress.cs`, `Run/StageTimer.cs`, `Run/SpeedRushClock.cs` – mới
- `Run/RunRewards.cs`, `Run/GameFlowController.cs`, `Run/StageSession.cs`, `Run/ReviveRules.cs` – sửa
- `Run/Generation/ChunkDefinition.cs`, `ChunkCell.cs`, `ChunkMarkerData.cs`, `ChunkSequencer.cs`, `StageLayout.cs`, `SpawnResolver.cs`, `StageLayoutValidator.cs`, `StageGenerator.cs`, `StageBuilder.cs` – mới
- `Run/Buffs/RoguelikeBuff.cs`, `BuffEffect.cs`, `BuffPool.cs`, `RunBuffs.cs`, `RunBuffApplier.cs` – mới

**Gameplay** (`Poinpy.Gameplay`)
- `Gameplay/Portal/Portal.cs` – mới
- `Gameplay/Hazard/Hazard.cs`, `MovingHazard.cs`, `FallDeathLine.cs` (nếu Q1 = có) – mới; `KillZone.cs` – giữ
- `Gameplay/Enemy/FlyingEnemy.cs` – mới
- `Gameplay/Fruit/FruitMagnet.cs` – mới
- `Gameplay/Checkpoint/ChunkMarker.cs` *(đặt ở Run/Generation nếu gọn hơn)*; `RespawnService.cs` – sửa (`ResetForStage`)
- `Gameplay/Player/PlayerStomp.cs` – sửa (nhận `BossWeakPoint`); `PlayerLauncher.cs` – sửa nhỏ (đặt lại max lượt khi đổi ải)
- `Gameplay/Boss/BossDefinition.cs`, `BossSkillDefinition.cs`, `BossBrain.cs`, `BossHealth.cs`, `BossController.cs`, `BossWeakPoint.cs`, `BossProjectile.cs`, `BossColumnStrike.cs`, `BossDash.cs`, `BossShockwave.cs` – mới
- `Gameplay/Camera/GameCameraRig.cs` – sửa (cập nhật bounds theo chiều cao ải, warp khi đổi ải)

**UI** (`Poinpy.UI`)
- `UI/Game/ScreenFader.cs`, `BuffChoicePanel.cs`, `BuffCard.cs`, `RunCompletePanel.cs`, `HeightProgressBar.cs` – mới
- `UI/Game/HudView.cs`, `GameOverPanel.cs` – sửa; `UI/Hub/HubController.cs` – sửa (Play → `RunLauncher`)
- `Assets/_Project/Data/Resources/Localization/strings.csv` – thêm key (tên biome, ải, buff, timer, victory)

**Editor** (`Poinpy.Editor`)
- `Editor/Build/StarterChunkBuilder.cs` (`Poinpy/Build/Starter Chunks`), `Editor/Build/ChunkBaker.cs` (`Poinpy/Chunks/Bake Chunks`), `Editor/Build/RunDataBuilder.cs` (`Poinpy/Build/Run Data`), `Editor/Debug/StagePreview.cs` (`Poinpy/Debug/Preview Stage…` – chọn biome/ải/seed, dựng vào scene tạm để xem) – mới
- `Editor/Build/GameSceneBuilder.cs` – viết lại phần level (giữ camera/UI/kiểm tra), `GameplayPrefabBuilder.cs` – thêm Portal, Hazard×biome, MovingHazard, quái mới, Boss×3, đạn/vùng cảnh báo; `GameUiBuilder.cs` – thêm Fader, BuffChoice, RunComplete, HUD mới

**Tests** (`Assets/Tests/EditMode/`)
- `SeededRandomTests`, `ChunkSequencerTests`, `SpawnResolverTests`, `StageLayoutValidatorTests` (quét asset chunk thật × biome × ải × 50 seed), `RunStateTests`, `BiomeSelectorTests`, `BiomeProgressTests`, `RunRewardsWinTests`, `BuffPoolTests`, `RunBuffsTests`, `StageTimerTests`, `BossBrainTests`, `BossHealthTests`

---
## 7. Chia phiên

Mỗi phiên: compile 0 lỗi + toàn bộ EditMode test pass (batchmode theo CLAUDE.md), tick ROADMAP, 1–3 dòng CHANGELOG, commit nhỏ.

### Phiên 1 – Dữ liệu & logic thuần (không đổi scene)
- Ghi các quyết định mục 9 vào GDD §10 (#41+) và §11.
- `SeededRandom`, trường mới `GameBalance`/`StageBalance`, `StageConfig`, `BiomeConfig`, `BiomeCatalog`, `TileTheme`, `ChunkDefinition` (+ cell/marker), `RoguelikeBuff`, `BuffEffect`.
- Thuần: `RunState`, `BiomeSelector`, `BiomeProgress`, `RunRewards.TrySettleWin` + Huy hiệu, `BuffPool`, `RunBuffs`, `StageTimer`, `ChunkSequencer`, `SpawnResolver`, `StageLayout`, `StageLayoutValidator`.
- Menu `Poinpy/Build/Run Data` (Stage×4, Biome×3 – Ice/Lava chỉ tint, Catalog, Buff×5).
- Test cho mọi lớp thuần ở trên (dùng chunk giả tạo trong test).

**Xong khi:** test mới pass (gồm: cùng seed → cùng layout; ràng buộc gap/checkpoint/nảy tường; #28; #21/#22 + Huy hiệu; 3 buff khác nhau; timer +15s); menu Run Data tạo đủ asset.
**Test tay:** chạy `Poinpy/Build/Run Data` → mở từng asset trong Inspector, field hợp lý, Console 0 lỗi; game cũ vẫn chơi như Phase 1.

#### Tiến độ phiên 1 (cập nhật 2026-12-04)

**Kết quả kiểm tra:** compile 0 `error CS`; EditMode 318/318 pass (sửa 1 test sai giả định: `Walls_SitOutsideThePlayArea` dùng `IsWall`). Còn lại bên dưới: bước 1–3 ĐÃ XONG; bước 4 bỏ (coverage đủ trong test hiện có); bước 5 chờ người dùng test tay; bước 6 đã tick ROADMAP + CHANGELOG. **Phiên 1 xong về mặt code, chờ duyệt số liệu GameBalance.**

**Đã viết (có file):**
- Quyết định #41–#48 trong GDD (commit 03a576a).
- Core: `SeededRandom`, `BossBalance`, `StageBalance`/`StageHazardSplit`, trường Phase 2 trong `GameBalance` (+ `GameBalance.asset` đã sửa).
- Run: `RunState`, `BiomeSelector`, `BiomeProgress`, `StageTimer`, `RunRewards` (win + Huy hiệu), `StageConfig`, `StageMask`, `BiomeConfig`, `BiomeCatalog`, `TileTheme`.
- Buffs: `RoguelikeBuff`, `BuffEffect`, `BuffMode`, `BuffRules`, `BuffPool`, `RunBuffs`.
- Generation: `ChunkDefinition/Cell/Marker/Role/Placement`, `MarkerAnchor/Kind`, `TileKind`, `SpawnKind`, `GenerationRules`, `ChunkSequencer`, `SpawnResolver`, `StageLayout`, `LayoutCell/Spawn`, `StageLayoutValidator`, `StageGenerator` (làm trước cả phiên 2).
- Boss: `BossDefinition`, `BossSkillKind` (thuộc phiên 4, viết sớm).
- Editor: `RunDataBuilder` (menu `Poinpy/Build/Run Data`) + asset đã sinh: Stage×4, Biome×3, BiomeCatalog, Boss×3, Buff×6 (plan nói 5; có thêm `Buff_RopeRange`).
- Test: `SeededRandomTests`, `RunStateTests`, `BiomeTests`, `StageTimerTests`, `RunRewardsTests`, `RunBuffsTests` (gồm BuffPool), `ChunkDefinitionTests`, `ChunkSequencerTests`, `StageGeneratorTests` (gồm SpawnResolver/Validator), `RunDataAssetTests`, `ChunkFactory` (helper).

**Còn lại (theo thứ tự):**
1. Đóng Unity, chạy compile + EditMode batchmode; đọc `Logs/unity.log` tìm `error CS`, sửa đến 0 lỗi (việc đầu tiên – 30 file chưa từng compile).
2. Chạy test; sửa test/logic fail.
3. Rà đối chiếu "Xong khi": cùng seed → cùng layout; gap/checkpoint/nảy tường; #28; #21/#22 + Huy hiệu; 3 buff khác nhau; timer +15s; đối chiếu `GameBalance` với plan mục 5.1.
4. Cân nhắc tách test riêng `BuffPoolTests`, `SpawnResolverTests`, `StageLayoutValidatorTests`, `BiomeSelector/ProgressTests` nếu coverage hiện tại mỏng.
5. Xác nhận menu `Run Data` tạo đủ asset (test tay) và game cũ vẫn chạy như Phase 1.
6. Tick ROADMAP, 1–3 dòng CHANGELOG, commit.

### Phiên 2a – Chunk, dựng ải, Preview (chưa có vòng run)
- `StarterChunkBuilder` (~16 chunk prefab) + `ChunkBaker` (prefab → `Chunk_*.asset`), `StageBuilder` (vẽ Ground/Walls một chiều như #35, collider, tường suốt chiều cao, checkpoint ~50u, parallax theo biome), `StagePreview` (chọn biome/ải/seed → dựng vào scene tạm).
- `StageGenerator` đã có từ phiên 1; thêm test quét **chunk thật** × biome × ải × 50 seed bằng `StageLayoutValidator`.
- Không đụng `GameSceneBuilder`/flow; game cũ vẫn chạy như Phase 1.

**Xong khi:** menu Starter Chunks + Bake tạo đủ ~16 chunk asset; test quét chunk thật pass; Preview Stage dựng được 4 ải × Khu Vườn, cùng seed → giống hệt.
**Test tay:** (1) Preview seed 123 hai lần → giống hệt; (2) leo được hết mỗi ải chỉ bằng phóng, có đoạn nảy tường; (3) quả/coin không kẹt trong đất; (4) checkpoint ~50u; (5) sửa tay 1 prefab chunk → Bake → thấy thay đổi trong Preview; (6) Console 0 lỗi, game cũ vẫn chơi.

#### Tiến độ phiên 2a (2026-12-04) – XONG code, chờ test tay
**Đã làm:** `ChunkAuthoring`/`ChunkMarkerAuthoring` (prefab chunk chỉnh tay, có Gizmo), `ChunkPool`, `StarterChunkLibrary` (17 chunk: 2 Start, 8 Normal, 3 nảy tường, 2 Checkpoint, 2 Top – không phải 16 như dự kiến), `StarterChunkBuilder` (menu `Poinpy/Build/Starter Chunks`, KHÔNG ghi đè prefab đã có), `ChunkBaker` (menu `Poinpy/Chunks/Bake Chunks`, chunk sai luật → log đỏ + bỏ qua), `StageBuilder` + `StagePrefabs` + `StageBuildResult` (Ground một chiều + Walls + đối tượng + parallax theo biome, dịch ải để start ở y=0, bake collider ngay), `StageSignature` (hash layout), `StagePreviewWindow` (menu `Poinpy/Debug/Preview Stage…`). Test mới: `StarterChunkTests` (hợp lệ, quét validator 4 ải × 3 biome × 50 seed trên cả thư viện lẫn asset đã bake, round-trip prefab), `StageBuilderTests`. 330 test pass, compile 0 lỗi.
**Chưa làm / để 2b:** Portal prefab thật (đang là placeholder sprite), KillZone/camera bounds theo chiều cao, hồ sơ bẫy/quái riêng biome (Phiên 3), chunk có MovingHazard (Phiên 3a).
**Lưu ý:** hình 3 chunk `W_*` (nảy tường) chỉ là mẫu khởi đầu, cần chơi thử để chỉnh tay; validator mới chỉ kiểm khoảng cách dọc giữa các mặt đáp, không kiểm "bắt buộc nảy tường" thật.

### Phiên 2b – Portal, chuyển ải, vòng run
- `Portal`, `RunDirector`, `RunLauncher`, `ScreenFader`; `GameFlowController` reset mỗi ải; `StageSession.BeginStage`; `RespawnService.ResetForStage`; `PlayerLauncher` đặt lại lượt khi đổi ải.
- Ải 4 tạm chạy như Hybrid (chưa boss), chưa có buff. Kết thúc ải 4 → `RunCompletePanel` (×2 + Huy hiệu) → Hub. Hub Play → `RunLauncher` (Khu Vườn).
- HUD: nhãn biome/ải + thanh tiến độ độ cao. `GameSceneBuilder` viết lại phần level, tự kiểm tra bằng validator.

**Xong khi:** từ Hub chơi liền 4 ải Khu Vườn sinh bằng chunk, qua Portal có fade, thắng nhận coin ×2 + 1 Huy hiệu (đúng số trong save).
**Test tay:** (1) Portal → fade → ải mới, player ở sàn, lượt đầy, combo 0; (2) chết sau checkpoint hồi đúng chỗ, quảng cáo hồi sinh dùng lại được ở ải sau; (3) thanh tiến độ & nhãn ải đúng; (4) Game Over ở ải 3 → coin theo #22 trên tổng điểm 3 ải; (5) thắng → coin Hub tăng đúng, Huy hiệu +1.

#### Tiến độ phiên 2b (2026-12-04) – XONG code (lần 3: mục 4–6 đã làm, xem cuối mục), chờ test tay. Lịch sử lần 2:, dừng vì ngữ cảnh chat ~80k; 341 test pass, compile 0 lỗi
**Nhận xét test tay 2a:** ổn (Preview 4 ải, cùng seed cùng chữ ký, item không kẹt, game cũ chơi được).
**Đã xong (cụm A, đã push):** `GameEvents.StageStarted/PortalReached`; `SaveSystem.RecordRunWon/SetLastBiome`; `PlayerLife.ResetForStage`, `RespawnService.ResetForStage`, `PlayerLauncher.ResetForStage`, `StageSession.BeginStage`, `GameCameraRig.Warp`; `RunLauncher` (+`RunLauncherTests`); `Portal` (MB trigger); `ScreenFader` (MB, fade thời gian thật).
**Đã xong lần 2 (đã push, mỗi mục 1 commit):**
1. `Portal.prefab` (`GameplayPrefabBuilder.BuildPortal`, layer Pickup, trigger, đáy sprite chạm mặt) + `GameplayPrefabBuilder.LoadStagePrefabs()` dùng chung; `StageBuilder` gọi `Portal.Configure(biome.portalIdle/Active)`; Preview dùng prefab thật. **Sửa nhỏ:** Preview gặp scene Untitled → hộp thoại "Mở scene Game / Lưu scene… / Huỷ", không ném lỗi; dựng qua `EditorApplication.delayCall`.
2. `RunDirector` (MB; field: builder, chunkPool, catalog, life, launcher, respawn, session, cameraRig, confiner, cameraBounds (PolygonCollider2D), killZone (Transform), fader, debugSeed) + `StageFraming` (thuần, `StageFramingTests`). Portal → `PlayerLife.Freeze`, `RunState.CompleteStage`, `session.BeginStage(tổng run)` → ải kế (fade) hoặc event `RunWon`. Thử tối đa 5 seed con nếu sinh ải lỗi. Event mới: `GameEvents.StageHeightsConfigured(target, checkpointHeights[])`, `HeightProgressChanged(best, target)`.
3. `GameFlowController`: trạng thái `RunComplete`, field `director` + `runCompletePanel` (null-safe khi scene cũ); chốt qua `RunSettlement` (thuần, `RunSettlementTests`) trên tổng run; thắng → `SaveSystem.RecordRunWon` + `BiomeProgress.OnRunWon`; `adRevivesUsed = 0` mỗi `StageStarted`; không Pause khi `director.Transitioning`. Chơi lại: thua → `RunLauncher.Begin(biomeIndex: cùng biome)` (Q11), thắng → chọn theo #28. Hub Solo gọi `RunLauncher.Begin(Bootstrap.Balance)`. `StageSession.RunDisplayScore/RunCoins` (HUD = tổng run, Q10). Script `RunCompletePanel` đã có (dùng key `runcomplete.score/coins/badges` – **chưa thêm vào strings.csv**).
**Còn lại (theo thứ tự):**
4. UI (`GameUiBuilder`): dựng `RunCompletePanel` (tiêu đề, điểm, coin, Huy hiệu, Chơi lại/Về sảnh) + gán vào `GameFlowController.runCompletePanel`; `HeightProgressBar` (nghe `StageHeightsConfigured`/`HeightProgressChanged`, mốc checkpoint); nhãn "Khu Vườn – Ải n/4" trong `HudView` (nghe `StageStarted`, cần `BiomeCatalog` để lấy `nameKey`; thêm key kiểu `hud.stage_label,{0} – Ải {1}/{2},{0} – Stage {1}/{2}`); `ScreenFader` (Image đen + CanvasGroup, phủ toàn màn, trên cùng). Key mới: `runcomplete.title/score/coins/badges/restart/home` → chạy `UiFontCharsetTests` (kiểm dấu "–").
5. `GameSceneBuilder`: bỏ màn thử 60u (BuildLevel/KillZone/Checkpoint/Portal/Pickups/Parallax/PlatformRow cũ), thêm `StageBuilder` (`LoadStagePrefabs()` + Wall material) + `RunDirector` (gán đủ field mục 2, camera bounds/KillZone/StartPoint) + `GameFlowController.director`; giữ camera/UI/kiểm tra (`ValidatePlayerCollider`, `ValidateLevelWidth`; kiểm tra tilemap thay bằng dựng thử 1 ải bằng `StageLayoutValidator`). Chạy lại menu Game Scene (batchmode `-executeMethod` nếu cần).
6. Tick ROADMAP (các mục "Sinh màn theo chunk…", "Portal…"), CHANGELOG, commit + push.

**Lần 3 (mục 4–6 xong, đã push):** UI (`GameUiBuilder`: RunCompletePanel, HeightProgressBar, nhãn ải, ScreenFader; `HudView.stageLabelText/catalog`), `GameSceneBuilder` viết lại (RunDirector + StageBuilder, kiểm tra sinh thử 4 ải), đã chạy batchmode Gameplay Prefabs → Game UI → Game Scene → Hub Scene: không lỗi, không field missing; 342 test pass. Việc còn lại của 2b: **test tay** (checklist ở cuối câu trả lời phiên).

**Test tay 2b (người dùng xác nhận 2026-12-04):** vòng 4 ải, Portal + fade, thưởng thắng/thua, mở biome, lỗi kẹt đã sửa – đều ổn. Phiên 2b ĐÓNG.

### Phiên 3a – Bẫy tĩnh + chướng ngại di động
- Gán role sprite bẫy trong `sprite_roles.csv` (Q8), prefab `Hazard` + `MovingHazard` cho 3 biome; chunk có marker bẫy di động; `movingHazardShare`/`hazardSplits`; bất tử 2s sau hồi sinh.

**Xong khi:** Survival/Hybrid có bẫy tĩnh + di động, chạm = chết (`Hazard`, bảng hồi sinh ghi lý do bẫy); test validator vẫn pass với bẫy (luôn còn chỗ đáp).
#### Tiến độ phiên 3a (2026-12-04) – XONG code, chờ test tay
**Đã làm:** role sprite `Hazard_Garden/Ice/Lava` (Prop_13/09/22) + `HazardMoving_Lava` (Platforms_Prop_01) trong `sprite_roles.csv` (UNSURE, Q8); `Hazard` (trigger, `DeathCause.Hazard`, OnTriggerStay nên bất tử hết hạn mà còn trong bẫy vẫn chết), `MovingHazard` (kinematic, trigger → không đẩy player) + `MovingHazardPath` (thuần); prefab `Hazard_*`/`MovingHazard_*` × 3 biome (`GameplayPrefabBuilder.BuildHazards`, nằm trong `AllExist`); `RunDataBuilder` gán bẫy vào `BiomeConfig` (chỉ khi mảng còn trống); `StageBuilder` cấu hình biên độ + lệch pha cho bẫy di động; 2 chunk mới `N_Patrol`, `N_Sweep` (marker MovingHazard cố định, stageMask không gồm Speed Rush) → thư viện 19 chunk. Bất tử 2s sau hồi sinh đã có sẵn (`reviveInvulnerableSeconds`). `movingHazardShare`/`hazardSplits` đã có từ phiên 1.
**Kiểm tra:** compile 0 lỗi; 354 EditMode + 5 PlayMode pass (PlayMode mới: bẫy giết đúng lý do / bất tử xuyên được rồi chết khi hết hạn; bẫy di động đi đúng quãng và giết khi chạm).
**Thứ tự menu:** `Poinpy/Build/Gameplay Prefabs` → `Poinpy/Build/Starter Chunks` → `Poinpy/Chunks/Bake Chunks` → `Poinpy/Build/Run Data` (đã chạy batchmode, asset đã sinh; không cần chạy lại Game Scene).

**Test tay:** (1) bẫy tĩnh: chạm cạnh/trên đều chết; (2) chướng ngại di động mượt, đúng tốc độ, không đẩy player xuyên tường; (3) bất tử 2s sau hồi sinh đi xuyên bẫy được.

### Phiên 3b – Speed Rush, quái bay, rơi vực
- `SpeedRushClock` + HUD đồng hồ; hết giờ → bảng hồi sinh dòng "Hết giờ!", quảng cáo = +15s tại chỗ, tính là lượt quảng cáo của ải (#18).
- `FlyingEnemy`, prefab quái theo biome (Q7); `BiomeConfig` gán quái/bẫy; rơi vực theo camera (#41, `cameraFallMargin`).

**Xong khi:** Speed Rush có đồng hồ 90s và luồng hết giờ đúng #18; quái bay theo biome; rơi quá mép dưới camera + lề = rơi vực.
**Test tay:** (1) đồng hồ dừng khi Pause/hồi sinh/fade, ≤10s đổi màu, hết giờ → bảng → quảng cáo +15s ở chỗ cũ; lần hết giờ thứ 2 → Game Over; (2) Speed Rush không có quái/bẫy; (3) quái bay lượn đúng, dẫm từ trên diệt được; (4) rơi vực đúng lề 1.5u.

#### Tiến độ phiên 3b (2026-12-04) – XONG code, chờ test tay
**Đã làm:** `SpeedRushClock` (dừng khi Pause/Revive/fade/chết, dùng thời gian thật), event `StageTimerChanged`, HUD `timerText`; `GameFlowController.speedRushClock` (hết giờ + quảng cáo → +15s, hồi sinh tại chỗ); `PlayerLife.Die` cho `TimeUp` xuyên bất tử (như Fall). `EnemyBase` (Kill/anim chung) ← `PatrolEnemy`, `FlyingEnemy` (kinematic, bay ngang quay đầu ở tường, lượn sin `flyerWaveAmplitude`, bay cao hơn điểm spawn 1u); `PlayerStomp` nhận `EnemyBase`. Prefab Snail/Bat/Ghost/Mushroom/Cactus (`GameplayPrefabBuilder.Enemies`), `RunDataBuilder` gán theo biome (chỉ thay danh sách trống/placeholder Slime). `GameCameraRig` chỉ đi lên (reset khi hồi sinh/sang ải), `FallDeathLine` (+ grace 3 frame sau dịch chuyển), `FallRules` thuần.
**Kiểm tra:** compile 0 lỗi; 360 EditMode + 8 PlayMode pass (PlayMode mới: rơi vực theo lề + camera chỉ lên; hết giờ → quảng cáo +15s tại chỗ → lần 2 không có quảng cáo; quái bay đi/lượn và giết khi chạm). Builder đã chạy batchmode: Gameplay Prefabs → Run Data → Game Scene.
**Lưu ý:** Mushroom dùng tint đỏ trên art có sẵn; hướng mặc định sprite (`spriteFacesRight`) của Snail/Cactus chưa kiểm tay.
**Test tay 3a + 3b (người dùng xác nhận 2026-12-04):** bẫy, bẫy di động, đồng hồ Speed Rush, hết giờ +15s, quái theo biome, dẫm quái, rơi khỏi đáy camera – đều ổn. Còn 2 lỗi HUD (sửa ngay sau đây, xem mục dưới).
**Sửa HUD (2026-12-04):** hàng trên cùng dựng bằng `HorizontalLayoutGroup` + 2 spacer: [Xu 260] – [Điểm 380] – [Pause 130], cao 130, khe đều, trong `SafeAreaFitter`; đồng hồ Speed Rush có khung tối bo góc (`TimerPlate`) dưới nhãn ải, đỏ nhấp nháy ≤10s; nhãn ải/đồng hồ/combo xếp dọc dưới hàng trên. `HudLayoutTests` kiểm không chồng + khe đều ở 1080x1920/2340/2400/1600. 364 EditMode + 8 PlayMode pass.

### Phiên 4a – Lõi boss bất tử + King_Slime
- `BossBrain` (Idle→Telegraph→Attack→Idle), `BossLayout` (thuần), `BossController` (bất tử), skill telegraph→attack, `BossDefinition` + số liệu `GameBalance.bosses[]` và `GameBalance.boss*`; prefab King_Slime; ải 4 dùng `Portal_Boss`. **Đổi thiết kế 2026-12-04:** bỏ `BossHealth`/`BossWeakPoint`/+500.
- Test `BossBrainTests`, `BossLayoutTests` (thay `BossHealthTests`).

#### Tiến độ phiên 4a (2026-12-04) – XONG code, chờ test tay (377 EditMode + 12 PlayMode pass). Bên dưới là khảo sát/thiết kế gốc
**Kết quả thực tế (khác thiết kế gốc):** boss neo theo camera (không dùng Cinemachine target); sau mỗi cú trúng boss về Idle (một cú mỗi chu kỳ); đầu boss = collider riêng, thân = collider không chồng với đầu; `Collider2D.bounds` không tin cậy ngay sau Instantiate → builder ghi `bodyExtents`; thân chạm = `DeathCause.Enemy`, sóng = `BossProjectile`. HUD 3 chấm điểm yếu để 4b. **Chưa kiểm tay:** điểm yếu có với tới được (boss neo ở mép trên camera, player phải bay vượt đầu boss rồi dậm xuống).
**Cập nhật 2026-12-04 (test tay 4a):** boss neo cứng theo camera + `KeepAbovePlayer`; giảm khó: width 0.42, hudReserve 0.08, playerScreenY 0.3, intensityBonus 0.25, tối đa 2 hàng sóng/2 slime, telegraph 1.4s, cooldown 3.5s, `bossMinPlayerGap`=6, `bossWallMargin`=0.5. Test PlayMode cô lập save (`SavePaths`).

**Đã khảo sát (không cần đọc lại):** `BossDefinition` (SO: bossId, nameKey, prefab, `BossSkillKind[] skills`) và `BossBalance` (telegraphSeconds, skillCooldownSeconds, vulnerableSeconds, hitInvulnerableSeconds, projectileSpeed/Count, columnCount, minionCount, shockwaveSpeed) đã có từ phiên 1; `GameBalance.bosses[]`, `bossWeakPointHits=3`, `bossKillPoints=500`, `ScoreCalculator.AddBossKill(combo)` đã có. `BossSkillKind` hiện là 6 giá trị theo GDD #46 (KHÁC plan 4.3): King_Slime = `JumpSlamShockwave` + `SpawnMinions` → **4a làm đúng hai skill này** (GDD là nguồn sự thật). Boss_Base controller có state Idle/Move/Telegraph/Attack/Hurt/Die (không có trigger, dùng `animator.Play(hash)` như `EnemyBase`); override `Boss_King_Slime` đã có; strip ở `Animation_Strips/Bosses/King_Slime/BOSS_King_Slime_<Clip>_Strip_*.png`. `PlayerStomp.Resolve` hiện chỉ biết `EnemyBase`; `StageSession` nghe `EnemyKilled` → thêm `BossDefeated`; `FloatingTextSpawner` nghe `EnemyKilled` → thêm `BossDefeated`. `RunDirector.BuildCurrentStage` là chỗ gọi dựng boss (`Run.CurrentStageType == Boss`); `StageBuilder.Build` dựng Portal qua `biome.portalIdle/Active` – ải Boss phải dùng `biome.portalBoss` (chưa làm).
**Thiết kế đã chốt cho phiên sau:**
1. Thuần + test: `BossHealth` (hitsRequired, `TryHit(time)` có bất tử `hitInvulnerableSeconds`, `Remaining`, `IsDefeated`), `BossBrain` (Idle→Telegraph→Attack→Recover→Idle, skill luân phiên theo `skills[]`, `Tick(dt)`, event đổi pha, điểm yếu chỉ lộ ở Recover, `ResetCycle()` khi player hồi sinh nhưng giữ số lần trúng – Q5). Thêm `attackSeconds` vào `BossBalance` (sửa tay `GameBalance.asset`: struct không có ctor mặc định nên field mới không tự có giá trị).
2. MB: `BossController` (kinematic, neo góc trên khung camera, đổi trái/phải mỗi chu kỳ, `animator.Play`, phát sáng khi Recover), `BossWeakPoint` (collider đầu), `BossShockwave` (dải ngang 1.2u quét qua màn ở `shockwaveSpeed`, vị trí y = y người chơi, khoá sau 50% telegraph; vẽ cảnh báo bằng sprite trắng `Sprite.Create(Texture2D.whiteTexture…)`, chạm = `DeathCause.BossProjectile`), skill `SpawnMinions`: thả `minionCount` Slime (prefab `BossDefinition.minionPrefab`, field mới) rơi từ boss, trần 4 con. Xoá đạn/dải khi `PlayerRespawned`.
3. `PlayerStomp`: nhánh trước `EnemyBase`: chạm `BossWeakPoint` từ trên + đang lộ → `BossController.Hit()` (nảy, `ApplyRefill(Stomp)`); từ trên khi không lộ / từ cạnh / thân boss → chết `DeathCause.Enemy`… ngoại trừ khoảng bất tử sau hit (không chết). Thêm `GameEvents.BossHit(int remaining)`/`BossDefeated(Vector3)`; `StageSession` cộng `AddBossKill(combo)`.
4. Builder: `GameplayPrefabBuilder.BuildBosses` (King_Slime: collider từ pixel đặc frame Idle, `BossController`, child Head + `BossWeakPoint`, Animator = override có sẵn); `RunDataBuilder` gán `BossDefinition.prefab/minionPrefab` (chỉ khi trống); `RunDirector` dựng boss dưới root ải khi `Boss` và `biome.boss.prefab != null` (Bat_King/Lava_Golem chưa có prefab → ải chạy như Hybrid + log cảnh báo, 4b); `StageBuilder` dùng `portalBoss` cho ải Boss; chunk tag Boss: `HazardStages` đã gồm Boss, `StageMask.Boss` chung với các chunk `All`.
5. Test: `BossHealthTests`, `BossBrainTests` (pha, cooldown, chỉ lộ ở Recover, giữ hit khi reset) + PlayMode (dẫm lúc lộ → -1 hit, 3 lần → +500×combo, dẫm lúc không lộ → chết, hồi sinh giữ số hit). Chạy Gameplay Prefabs → Run Data → Game Scene (batchmode).

**Xong khi:** ải 4 Khu Vườn có King_Slime bất tử treo đỉnh màn tung skill Telegraph → Attack liên tục; tới Portal = thắng.
**Test tay:** (1) Telegraph luôn hiện đủ lâu trước Attack để né; (2) trúng đạn/vùng = chết lý do boss; (3) dẫm điểm yếu lúc lộ: boss Hurt, player nảy, +1 lượt; dẫm lúc không lộ/từ cạnh → theo Q5; (4) 3 lần → Die, +500×combo hiện chữ nổi; (5) hồi sinh ở ải boss: boss giữ số lần đã trúng (Q5).

### Phiên 4b – Đủ 3 boss, skill còn lại, HUD
- Bat_King, Lava_Golem **cùng mô hình boss bất tử** (cùng `BossController`/`BossLayout`, chỉ khác data + skill): `DiveStrike`+`ProjectileRain`, `MeteorRain`+`FireColumn`; mỗi skill Telegraph ≥1s, độ dày tăng nhẹ theo độ cao (`bossIntensityBonus`). Không HUD điểm yếu.

**Xong khi:** Bat_King, Lava_Golem chạy được bằng cùng controller (thử qua Preview / debug biome); đủ 4 kiểu skill.
**Test tay:** (1) mỗi skill có telegraph ≥1s, né được; (2) boss không che Portal/HUD, không kẹt ngoài khung khi xoay màn hình; (3) boss to ~55% bề ngang, không chạm tường; (4) không bao giờ với tới thân boss.

#### Tiến độ phiên 4b (2026-12-04) – XONG code, chờ test tay (402 EditMode + 17 PlayMode pass)
Bat_King/Lava_Golem dùng chung `BossController` (+ partial `Strikes`), skill theo GDD #46, telegraph 1.4s, ≥2 làn trống mỗi đợt, số làn tăng nhẹ theo `bossIntensityBonus`. Số riêng: Bat_King projectileCount 3 / speed 5; Lava_Golem projectileCount 3 (thiên thạch) / speed 8 / columnCount 2. Art đạn/thiên thạch/cột lửa tạm là khối màu (Phase 7). Chưa kiểm tay: độ khó tương đương King_Slime, Lava_Golem cao hơn có làm đẩy Portal quá xa không.

### Phiên 5a – Buff roguelike
- `BuffChoicePanel` + `BuffCard` sau ải 1–3, `RunBuffApplier`, `FruitMagnet`, mạng dự phòng trong `GameFlowController` (#11).

**Xong khi:** sau ải 1–3 hiện 3 buff khác nhau (Solo không bao giờ có RopeRange), game đứng yên, chọn xong mới fade; buff áp đúng và mất khi về Hub / run mới.
**Test tay:** (1) 3 buff khác nhau, game đứng yên; (2) +lực phóng: đỉnh phóng cao hơn rõ, cộng dồn; (3) hút quả + Fruit Coin trong 2.5u (Q4); (4) mạng dự phòng: chết → tự hồi ở checkpoint, 2s bất tử, không mở bảng, lần sau mới mở bảng; (5) +lượt: HUD lượt 3/3 (trần 2 buff); (6) +coin áp khi thắng.

### Phiên 5b – Biome Băng Tuyết/Dung Nham + random biome
- Biome Ice/Lava: tint tile + nền, Portal màu riêng, quái/bẫy/boss riêng; mở khoá tuần tự; `BiomeSelector` khi bấm Play; nhãn biome ở Hub (Q9); menu debug `Poinpy/Debug/Unlock All Biomes` / `Reset Biome Progress`.

**Xong khi:** đạt toàn bộ "Xong khi" của ROADMAP Phase 2 → tick ROADMAP.
**Test tay:** (1) thắng Khu Vườn → Băng Tuyết mở; run sau không trùng biome liền trước; Băng Tuyết có màu, quái, boss Bat_King riêng; (2) thắng Băng Tuyết → mở Dung Nham; (3) thắng lại biome cũ không mở thêm nhưng vẫn +Huy hiệu; (4) menu debug hoạt động.

---
## 8. Rủi ro
- **Bake collider lúc chạy:** dựng tilemap 300u (≈ 3.000 ô) + `CompositeCollider2D.GenerateGeometry()` có thể giật > 1 frame trên máy yếu → che bằng fade; nếu chậm, chia composite theo chunk (mỗi chunk 1 tilemap con) – đo ở phiên 2.
- **Chunk vẽ tay sai luật** (gap quá cao, item kẹt): Bake + validator log đỏ ngay, test quét mọi chunk.
- **Boss ở góc trên khung camera** khi camera chỉ theo Y: điểm yếu phải với tới được bằng 1–2 cú phóng (khung nhìn dọc ≈ 22u) – chỉnh `vulnerableSeconds`/vị trí neo sau test tay.
- **Thiếu art bẫy/đạn boss:** tạm dùng prop + VFX có sẵn tint màu; ghi việc thay art vào Phase 7.

---
## 9. Câu hỏi cần chốt (mặc định dùng nếu không trả lời)

| # | Câu hỏi | Mặc định đề xuất |
|---|---|---|
| Q1 | Ải cao 150–300u, mọi mặt đất một chiều → rơi từ trên chỉ đáp lại tầng dưới, "rơi vực" gần như chỉ xảy ra ở sàn xuất phát. Có thêm **vạch chết đuổi theo** không? | **Có:** rơi thấp hơn `fallDeathDistance` (12u ≈ hơn nửa màn hình) dưới checkpoint/độ cao sàn an toàn gần nhất = chết (`Fall`). Nếu không → giữ như Phase 1 |
| Q2 | Buff "tăng maxLaunchHeight" (yêu cầu phiên này) vs GDD #30 "+10% lực phóng" (nhân vào v → đỉnh +21%) | Giữ **#30** (+10% v, dùng `ForceMultiplier` có sẵn). Nếu muốn cộng thẳng độ cao: +1u `maxLaunchHeight`/lần |
| Q3 | Buff "+lượt phóng" (mới, chưa có trong GDD): +1 `maxLaunches`/lần, cộng dồn tối đa? | +1 / lần, tối đa +2 trong run |
| Q4 | #21 có `buffCoinRoguelike` nhưng pool không có buff coin. Thêm buff "+% coin" vào pool? Trường hút có hút Fruit Coin không? | Không thêm (= 0). Trường hút hút **cả quả và Fruit Coin** |
| Q5 | ~~Boss: điểm yếu/3 lần dẫm~~ **Thay (2026-12-04):** boss BẤT TỬ, chạm thân = chết, không điểm yếu/+500/hồi sức phát sáng. | Xem GDD #45 |
| Q6 | Skill boss: giữ 2 skill/boss, telegraph ≥1s; King_Slime = dậm tạo sóng quét ngang + đẻ slime con (dẫm được); độ dày tăng nhẹ theo độ cao; số liệu trong `GameBalance` (`bosses[]` + `boss*`). | Xem GDD #46 |
| Q7 | Quái theo biome cho Phase 2 (8 quái đủ ở Phase 7) | Vườn: Slime, Snail · Băng: Bat, Ghost · Dung Nham: Mushroom, Cactus |
| Q8 | Art bẫy: dùng `ENV_Environment_Prop_13` (bụi gai – Vườn), `_09` (băng nhọn – Băng), `_22..24` lửa / `ENV_Platforms_Prop_01` (Dung Nham)? Chướng ngại di động dùng gì? | Dùng các prop đó; chướng ngại di động = cùng sprite bẫy của biome gắn trên khối platform trôi |
| Q9 | Biome của run sau: chọn lúc bấm Play hay chọn trước và hiện ở Hub? Sau khi vừa mở biome mới có ép run kế là biome mới? | Chọn lúc bấm Play, hiện tên biome trên màn fade đầu ải 1; không ép (đúng #28) |
| Q10 | HUD hiện điểm ải hay tổng run? Combo/lượt có giữ qua Portal? | Điểm **tổng run**; combo reset, lượt hồi đầy khi sang ải |
| Q11 | Nút "Chơi lại" (Pause/Game Over) giữa run: chơi lại cả run cùng biome (seed mới) hay chỉ ải hiện tại? | Chốt coin thua (#22) rồi chơi lại **cả run, cùng biome, seed mới** |
| Q12 | Seed: mỗi run ngẫu nhiên, hay có chế độ seed cố định theo ngày? | Ngẫu nhiên; seed cố định chỉ dùng debug |
| Q13 | Các số "khởi đầu – Claude đặt" ở mục 5.1 | Dùng tạm, chỉnh sau test tay |

#### Đổi thiết kế boss (2026-12-04) – XONG
Boss bất tử (xem GDD #45/#46). Đã xoá `BossHealth`, `BossWeakPoint`, `GameEvents.BossHit/BossDefeated`, `bossKillPoints`, `bossKillAppliesCombo`, `bossWeakPointHits`, `vulnerableSeconds`, `hitInvulnerableSeconds`, `ScoreCalculator.AddBossKill`. Thêm `BossLayout`, `GameBalance.boss*`, `BossBalance.shockwaveCount`, `GameCameraRig.SetPlayerScreenY`. Ải Boss: camera đặt player thấp (`bossPlayerScreenY`), `StageFraming` thêm khoảng trên Portal cho HUD+boss+clearance. 375 EditMode + 11 PlayMode pass. **Chú ý:** hàng HUD thật cao bao nhiêu → chỉnh `bossHudReserveRatio` sau test tay.

**Test tay 4b (người dùng xác nhận 2026-12-04):** Bat_King, Lava_Golem ổn. Test Runner trong Editor: EditMode 402/402, PlayMode 17/17, save thật không đổi. Phiên 4b ĐÓNG.

#### Tiến độ phiên 5a (2026-12-04) – XONG code, chờ test tay (408 EditMode + 20 PlayMode pass)
**Đã làm:** `BuffChoicePanel` (3 thẻ 880×400 xếp dọc, cả thẻ là nút, mô tả từ `BuffText` = số trong GameBalance); `RunDirector` (`AdvanceRoutine`: Portal → rút `BuffPool` seed `SubSeed(runSeed, 1000+stage)` → panel + `TimeScaleService.SetPaused` → chọn → fade → ải kế; `TryUseExtraLife`; event `GameEvents.BuffsChanged(BuffChip[])`); `RunBuffApplier` (gọi trước `launcher.ResetForStage`): `PlayerLauncher.MaxLaunchHeightBonus` (+1u/lần vào `maxLaunchHeight`, #42 – không dùng ForceMultiplier), `Charges.SetMax` (trần +2), `FruitMagnet` (tự thêm vào player; `MagnetRegistry` + `IMagnetic` trên `FruitPickup`/`CoinPickup`, `MagnetMath`; `GameBalance.roguelikeFruitMagnetPullSpeed` = 10). `GameFlowController`: mạng dự phòng tự hồi ở checkpoint sau 1 khung (hết giờ Speed Rush → tại chỗ +15s), không mở bảng, không tính lượt quảng cáo. HUD: `BuffRow` trái dưới, trên ô lượt phóng (icon + "xN"; mạng đã dùng thì mờ). Buff coin vẫn áp ở `RunSettlement` (chỉ khi thắng).
**Lưu ý:** icon buff tạm dùng sprite có sẵn (Star/Grape/Strawberry/Play/Coin) – thay ở Phase 7. `RunBuffs` tạo mới mỗi `RunDirector.Awake` nên buff mất khi về Hub/chơi lại. 2 test PlayMode cũ (4 Portal) phải chọn buff mỗi lần qua Portal. **Sửa kèm:** `docs/ROADMAP.md` bị commit `2a0e027` làm rỗng → khôi phục từ `15ee29a` rồi tick.

#### Đổi luật hồi sinh (2026-12-04) – XONG
Quảng cáo hồi sinh **1 lần cho cả run** (`GameBalance.adRevivesPerRun`, trước là `adRevivesPerStage`, giữ giá trị cũ bằng `FormerlySerializedAs`): không reset khi sang ải, chỉ reset ở `StageStarted` index 0; +15s Speed Rush cũng tính; đã dùng thì bảng hồi sinh ẩn nút quảng cáo (vẫn đếm ngược → Game Over); mạng dự phòng không tính. GDD §7, #11, #18, #23 đã sửa. Test: `ReviveRulesTests.AdRevive_OncePerRun`, PlayMode `AdRevive_UsedInStage1_NotOfferedAgainInStage2OfSameRun`.

#### Tiến độ phiên 5b (2026-12-04) – XONG code, chờ test tay (409 EditMode + 23 PlayMode pass). PHASE 2 ĐÓNG
Phần lớn hạ tầng biome đã có từ phiên 1–4 (`BiomeSelector`, `BiomeProgress`, `RunLauncher.Begin` ghi `lastBiomeIndex`, `StageBuilder` áp sky/tint tile/tint nền/Portal, quái + bẫy + boss riêng theo biome). Phiên này: tint Băng (xanh lam) / Dung Nham (đỏ cam) + màu trời đậm hơn (`RunDataBuilder` luôn áp lại preset cho Ice/Lava, không đè Khu Vườn), menu `Poinpy/Debug/Unlock All Biomes` + `Reset Biome Progress`, test `Biomes_AreVisuallyDistinct_…` (EditMode) và `IceAndLavaRuns_BuildBiomeColorsEnemiesAndBoss` (PlayMode). **Chưa làm:** nhãn biome ở Hub (Q9 mặc định = tên biome nằm ở nhãn ải trong HUD; không đổi); tile/nền riêng Băng/Dung Nham (Phase 7 – hiện là tint trên art Khu Vườn).
