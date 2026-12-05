# PHASE 3 – Kế hoạch: Skin, Gacha, Shop, Tủ đồ, Sảnh đầy đủ

> Lập ngày 2026-12-04, **chưa viết code**. Nguồn: GDD_v2 §5, §6, §8, §10 (#1, #2, #5, #8, #10, #11, #21, #22, #25, #26, #39, #42, #43), §11; ROADMAP Phase 3; code ở commit `252eaad`; art `Assets/Art/Poinpy/{Gacha_Shop, Player_Animations/{Cards,Portraits,Large_Poses}, Extra_v1/Rarity_Cards}`.
> Mục **9. Câu hỏi cần chốt** có giá trị mặc định – nếu người dùng không sửa, các phiên dùng mặc định đó và ghi vào GDD §10 (#49 trở đi) ở phiên 1a.
> Giao diện: dùng style UI hiện tại (`UiFactory`: thẻ bo góc, nút màu, TMP Be Vietnam Pro); làm đẹp ở phase sau.

**Xong khi (ROADMAP):** quay Gacha, mua Shop, trang bị skin và thấy skin + buff ở bệ sảnh và trong trận.

---
## 1. Hiện trạng (điểm xuất phát)

| Có sẵn | Dùng lại thế nào |
|---|---|
| `Rarity` enum, `RarityValues` (tỷ lệ, giá shop), `SkinRarityBuff` (coinBonus / launchHeightBonus / extraLaunches / shieldsPerStage), `SkinRarityEntry`; `GameBalance.skinBuffs`, `skinRarities`, `gachaRates`, `pityPulls`, `duplicateRefundRatio`, `singlePullCost`/`tenPullCost`, `shopPrices`, `defaultSkinId`, `shieldBlocksFall`, `MaxLaunchesFor`, `GetSkinBuff`, `TryGetSkinRarity` | Giữ nguyên. `GameBalance` vẫn là **nguồn sự thật** cho số liệu và độ hiếm (quy tắc 5); `SkinDefinition` chỉ chứa art + id |
| `SaveData`: `coins`, `badges`, `ownedSkins`, `equippedSkin`, `gachaPity`; `SaveSystem.TrySpendCoins/AddCoins/Commit/Changed`; ghi tmp → `File.Replace` + `.bak` | Đủ trường, **không tăng version**. Thêm API giao dịch nguyên tử (mục 4.4) + làm sạch khi load |
| `SeededRandom` (PCG32: `Value`, `Range`, `PickWeighted`) | Thêm interface `IRandom` cho Gacha để test inject được |
| `RunBuffs.EffectiveMaxLaunchHeight(base, roguelike, skin)` (#42) – `PlayerLauncher` đang truyền skin = **0** | Truyền buff skin thật |
| `RunBuffApplier.Apply`: `Charges.SetMax(buffs.MaxLaunches(balance.maxLaunches))` | Cộng `extraLaunches` của skin vào base |
| `RunRewards.Win/LossCoins(..., skinCoinBonus, ...)` đúng #21/#22; `GameFlowController.EquippedSkinCoinBonus()` đọc save **lúc chốt** | Đổi sang đọc loadout chụp lúc bắt đầu run |
| `PlayerLife.Die(cause)`; `GameFlowController.OnPlayerDied` → mạng dự phòng (#11) → bảng hồi sinh | Chèn khiên **trước** khi chết |
| Prefab player `Player_ClassicCat` dùng trong `Game.unity` (collider chung 8 skin #38); 8 override `Player_<Skin>.overrideController`; 8 prefab `Player_<Skin>` | Trong trận: giữ 1 prefab, đổi `runtimeAnimatorController` + sprite theo skin đang mặc |
| `HubController` (coin, Play → popup chế độ), `HubSkinPreview` (bệ world-space, 8 `Entry` controller/idleSprite/footOffset), `HubSceneBuilder` | Viết lại thành Hub có nhiều màn; preview lấy dữ liệu từ `SkinCatalog` |
| `UiFactory` (Canvas 1080×1920, Panel, Text, Button, Stack, Rounded), `LocalizedText`, `strings.csv` vi/en, `CoinFormat` | Dùng lại cho mọi màn mới |
| Clip `Animations/Gacha_Shop/GACHA_<Skin>_Reveal.anim` (điều khiển `Image`, 12 fps, once) | Dùng **frame** (sprite) của dải Reveal qua flipbook UI (giờ không scale) thay vì Animator |

### Art – kiểm kê & vấn đề
| Thư mục | Nội dung | Dùng cho | Vấn đề |
|---|---|---|---|
| `Gacha_Shop/Machine/` | `GACHA_Machine_Idle` 122×147, `_Shake` 154×153, `_Spin` 156×153 – **3 sprite đơn**, không phải strip | Máy gacha: đổi sprite + tween (lắc/nảy) bằng code | Khác kích thước → đặt trong khung cố định, `preserveAspect`, căn đáy |
| `Gacha_Shop/Card_Back/` | 3 frame 162–168×192–198 | Mặt sau thẻ (loop lấp lánh) ở lượt 1 và lưới 10 | – |
| `Gacha_Shop/Reveal/<Skin>/` | 10 frame 208×208/skin (lật thẻ) | Lật thẻ 1 lượt + ô lưới 10 | Frame cuối có **chữ vẽ sẵn** "4. Golden King (Legendary)" ở dải đáy (~25% cao) |
| `Gacha_Shop/Kit/` | `Draw_1x`, `Draw_10x` (chữ + giá vẽ sẵn), `Kit_Machine` | – | Chữ vẽ sẵn → **không dùng**; nút tự dựng bằng TMP |
| `Player_Animations/Cards/` | 8 thẻ 143×221 | – | Chữ vẽ sẵn tên + độ hiếm |
| `Player_Animations/Large_Poses/` | 8 pose 129×148, **không chữ** | Ảnh skin trong thẻ Shop / Tủ đồ / lưới kết quả | – |
| `Player_Animations/Portraits/` | **chỉ 4/8** skin | Không dùng ở Phase 3 | Thiếu 4 skin |
| `Extra_v1/Rarity_Cards/` | 4 thẻ (1/độ hiếm, có chữ?) | Không dùng | Chỉ 4 |
| Dải Idle player (`Animation_Strips/Player/<Skin>/`) | Idle mỗi skin | Preview chạy Idle trong Tủ đồ (flipbook UI) | – |
| `Items_Fruits/ITM_R2_C7` ("blue badge / shield?") | | Icon khiên HUD + bong bóng khiên (tạm) | Chưa chắc là khiên – xem Q7 |

---
## 2. Kiến trúc tổng

```
             ┌────────────── GameBalance (số liệu, độ hiếm, buff) ──────────────┐
             │                                                                    │
SkinCatalog (SO: 8 SkinDefinition – art/id) ──► SkinLoadout (thuần: buff của skin đang mặc)
             │                                       │
   Meta (thuần, test EditMode)                       │ chụp lúc RunLauncher.Begin → RunState.Skin
   ├─ SkinInventory  (sở hữu / trang bị / làm sạch)  │
   ├─ GachaService   (IRandom, rate, pity, hoàn tiền)│
   └─ ShopService    (giá, đã sở hữu, thiếu coin)    ▼
             │                              Game: PlayerSkinApplier (override + sprite)
             ▼                                    PlayerLauncher (độ cao + lượt)
   SaveSystem.Transact(...) – 1 lần ghi           PlayerShield (khiên/ải) → PlayerLife
             │ Changed                            RunRewards (coin % skin)
             ▼
Hub scene: HubController (router) ── Home | Gacha | Shop | Wardrobe   (+ ConfirmPopup, Toast, ModePopup, RateTable)
```

- **Không singleton mới.** Meta service là class thuần, Hub tạo khi Awake với `Bootstrap.Balance` + `SkinCatalog` + `SaveSystem.Instance`.
- **SkinCatalog đến từ đâu:** `Bootstrap` giữ tham chiếu (như `Balance`), scene Hub/Game có fallback gán bởi builder (giống `GameContext`) để Play thẳng scene vẫn chạy.
- **Một nguồn độ hiếm:** `GameBalance.skinRarities`. `SkinDefinition.rarity` là **bản chép** do menu Build ghi, EditMode test bắt buộc khớp (lệch = fail). Buff luôn tra `balance.GetSkinBuff(rarity)`, không lưu số trong SkinDefinition.
- **Giao dịch nguyên tử:** mọi thao tác Meta sửa `SaveData` trong bộ nhớ trên bản sao/kiểm tra trước, rồi **một** `Commit()`. Gacha ghi save **trước** khi chạy animation (tắt app giữa animation không mất/nhân đôi kết quả).

---
## 3. Dữ liệu (ScriptableObject)

### 3.1 `SkinDefinition` – `Assets/_Project/Data/Skins/<SkinId>.asset` (×8)
| Trường | Kiểu | Nguồn (menu Build tự điền) |
|---|---|---|
| `skinId` | string | `Classic_Cat`… (khớp `GameBalance.skinRarities`, override, thư mục art) |
| `nameKey` | string | `skin.<id>.name` trong `strings.csv` |
| `rarity` | Rarity | chép từ `GameBalance.skinRarities` (test đồng bộ) |
| `order` | int | thứ tự hiển thị (Common → Legendary, rồi theo GDD §1) |
| `overrideController` | RuntimeAnimatorController | `Animations/Controllers/Overrides/Player_<id>.overrideController` |
| `idleFrames` / `idleFps` | Sprite[] / float | dải Idle (fps theo Strips_Manifest) – preview UI + Hub |
| `footOffset` | float | như `HubSkinPreview.Entry` hiện tại (pixel đặc Idle) |
| `poseSprite` | Sprite | `Large_Poses/Pose_0N_<id>` (thẻ Shop/Tủ đồ/lưới) |
| `revealFrames` / `revealFps` | Sprite[] / float | `Gacha_Shop/Reveal/<id>/F00..F09`, 12 fps |
| `cardSprite` | Sprite | `Cards/Card_0N_<id>` – lưu sẵn, **chưa dùng** (chữ vẽ sẵn, Q2) |

Hàm: `SkinRarityBuff Buff(GameBalance b) => b.GetSkinBuff(rarity)`.

### 3.2 `SkinCatalog` – `Data/Skins/SkinCatalog.asset`
`SkinDefinition[] skins` (đúng 8, sắp theo `order`), `Find(id)`, `ByRarity(r)`, `Default` (= `balance.defaultSkinId`). Validate: id không trùng, đủ mọi skin trong `skinRarities`, mọi ref ≠ null.

### 3.3 `RarityTheme` – `Data/UI/RarityTheme.asset` (không phải số gameplay)
Mỗi độ hiếm: `frameColor`, `glowColor`, `glowAlpha`, `glowScale`, `glowPulseSpeed`, `nameKey` (`rarity.common`…). Mặc định: Common xám `#9AA3AD` (glow 0.15) · Rare xanh `#3FA2FF` (0.35) · Epic tím `#A25BFF` (0.6) · Legendary vàng `#FFC531` (1.0 + tia xoay + chớp màn). Kèm thời lượng animation Gacha (`machineShakeSeconds` 0.6, `machineSpinSeconds` 0.8, `glowBuildSeconds` 0.5/0.7/0.9/1.4 theo độ hiếm, `gridFlipInterval` 0.12). Dùng chung **một** `RarityFrame` component ở Tủ đồ, Shop, Gacha, khung buff Hub.

### 3.4 `GameBalance` – trường mới (khởi đầu – Claude đặt, chỉnh sau test tay)
| Trường | Giá trị | Ghi chú |
|---|---|---|
| `shieldBreakInvulnerableSeconds` | 1.0 | bất tử sau khi khiên vỡ để thoát khỏi bẫy/quái đang chạm |
| `shieldBreakBounceVelocity` | 6 | nảy lên khi khiên vỡ (= `stompBounceVelocity`) |

Không thêm trường cho gacha/shop – đã đủ ở §11.

### 3.5 Chuỗi (`strings.csv`, vi/en)
`skin.<id>.name` ×8 · `rarity.*` ×4 · `buff.skin.coin` ("+{0}% Fruit Coin"), `buff.skin.height` ("+{0}% độ cao phóng"), `buff.skin.launch` ("+{0} lượt phóng"), `buff.skin.shield` ("+{0} khiên mỗi ải"), `buff.skin.none` ("Không có buff") · `hub.gacha/shop/wardrobe/ranking/coming_soon/badges` · `gacha.pull1/pull10/pity/rates/new/dup_refund/skip/flip_all/guaranteed` · `shop.owned/buy/not_enough/confirm` ("Mua {0} với {1} xu?") · `wardrobe.equip/equipped/locked` · `common.yes/no/ok/back`.

---
## 4. Logic thuần (EditMode test bắt buộc)

### 4.1 `IRandom` (Core)
`float Value {get;}` (∈[0,1)), `int Range(int min, int maxExclusive)`. `SeededRandom : IRandom`. Gacha thật: `new SeededRandom(Environment.TickCount ^ Guid…)`; test: `FakeRandom(params float[])` + `SeededRandom(seed)` cho thống kê.

### 4.2 `GachaService` (Meta/Gacha)
```
GachaConfig  (readonly, từ GameBalance): singleCost 500, tenCost 4500, rates[4], pityPulls 50, refundRatio 0.5
GachaPull    : skinId, rarity, isNew, refund, byPity
GachaReport  : kind(Single|Ten), cost, pulls[], totalRefund, pityBefore, pityAfter, coinsBefore, coinsAfter
GachaService(GachaConfig, SkinCatalog/ids theo rarity, IRandom)
  bool CanAfford(SaveData, kind)
  bool TryPull(SaveData, kind, out GachaReport)   // false = không đủ coin → SaveData KHÔNG đổi
```
Luật:
1. Trừ trọn giá (`500` hoặc `4500`) **trước**; không đủ → trả false, không đổi gì (không bao giờ âm coin).
2. Giá thực mỗi lượt = `cost / n` (500 hoặc 450). Mỗi lượt:
   - `gachaPity + 1 >= pityPulls` → **ép Legendary** (`byPity = true`); ngược lại roll trọng số `rates` (70/20/9/1).
   - Chọn skin **đều** trong độ hiếm đó (Q3).
   - Ra Legendary (tự nhiên hay ép, mới hay trùng) → `gachaPity = 0`; khác → `gachaPity++`.
   - Chưa sở hữu → thêm vào `ownedSkins`, `isNew`; đã sở hữu (kể cả vừa ra ở lượt trước **trong cùng gói x10**) → `refund = floor(giá thực × refundRatio)` = 250 / 225 (#26).
3. Cộng tổng hoàn tiền vào coin cuối cùng. Trả `GachaReport`. `SaveSystem.Transact` commit 1 lần.

Pity hiển thị: `gachaPity / pityPulls` ("37/50"); `gachaPity == pityPulls − 1` → nhãn "Lượt sau chắc chắn Huyền thoại".

**Lưu ý thiết kế (Q1):** với 1% gốc + pity 50, tỷ lệ Legendary **thực tế** ≈ 1 / Σ₀⁴⁹ 0.99ᵏ ≈ 1/39.5 ≈ **2.53%** (~60% Legendary đến từ pity). Bảng tỷ lệ hiển thị 1% gốc + dòng "Bảo đảm ở lượt 50".

Test (`GachaServiceTests`):
- Phân bố **roll gốc** (không pity) 100k lượt, seed cố định: mỗi độ hiếm lệch ≤ ±0.5 điểm % so với 70/20/9/1.
- Toàn hệ thống 100k lượt: tỷ lệ Legendary ≈ 2.53% ±0.3; không có chuỗi > 50 lượt không Legendary.
- Pity: FakeRandom luôn ra Common → lượt 50 là Legendary, `byPity`; lượt 1–49 không; sau đó reset 0; Legendary tự nhiên ở lượt 10 → pity 0, lượt ép tiếp theo là lượt 60.
- Pity vượt qua ranh giới gói x10 (pity 45 + x10 → lượt thứ 5 trong gói là Legendary).
- Hoàn tiền: x1 trùng = +250; x10 trùng = +225 mỗi lượt trùng; trùng trong cùng gói tính trùng; Legendary trùng vẫn hoàn và vẫn reset pity (#25, #26).
- x10 trừ đúng 4500 (không phải 5000); coin 4499 → x10 false, save không đổi; coin 499 → x1 false; coin không bao giờ âm; sở hữu đủ 8 → mọi lượt đều hoàn tiền.
- `gachaRates` tổng ≠ 100 → chuẩn hoá theo tổng (không crash).

### 4.3 `ShopService` (Meta/Shop)
`ShopResult TryBuy(SaveData, SkinDefinition)` → `Ok | AlreadyOwned | NotEnoughCoins | Unknown`; giá = `(int)balance.shopPrices[rarity]`. Test: mua đủ tiền trừ đúng, đã sở hữu không trừ, thiếu 1 coin không đổi save, mua xong có trong `ownedSkins`, không tự trang bị (Q8).

### 4.4 `SkinInventory` + `SaveSystem`
- `SkinInventory` (thuần): `Owns`, `Grant`, `TryEquip(id)` (chỉ khi sở hữu + có trong catalog), `Sanitize(data, catalog, defaultId)`: luôn sở hữu skin mặc định; `equippedSkin` rỗng/không sở hữu/không có trong catalog → mặc định; bỏ id trùng. Gọi trong `SaveMigrator`/khi load.
- `SaveSystem`: thêm `bool Transact(Func<SaveData,bool> change)` – chạy trên **bản sao sâu** (JsonUtility round-trip), true thì thay `Data` + `Commit()` + `Changed`; false thì bỏ. Helper: `TryEquipSkin`, `TryBuySkin`, `TryGachaPull`.
- Test: sanitize các ca hỏng, Transact false không đổi `Data`, save → load giữ owned/equipped/pity.

### 4.5 `SkinLoadout` (Meta/Skins, thuần)
`SkinLoadout.From(balance, skinId)` → `coinBonus, launchHeightBonus, extraLaunches, shieldsPerStage, rarity`. Skin lạ → loadout của skin mặc định. `BuffLines()` → danh sách (key, giá trị) cho UI khung buff.
Test: 4 độ hiếm ra đúng số; kết hợp với roguelike:
- `MaxLaunches = maxLaunches(2) + skin.extraLaunches(0|1) + roguelike(≤2)` → Legendary + 2 buff = 5.
- `EffectiveMaxLaunchHeight = (7 + 1×n) × (1 + 0.05)` cho Epic (#42).
- Coin thắng: `floor((coin + điểm/100) × (1 + skin + roguelike) × 2)`; thua: không roguelike, không ×2 (#21/#22) – thêm ca Legendary (0.10) và Epic (0.05) vào `RunRewardsTests`.

### 4.6 `ShieldRules` (Gameplay, thuần)
`CanBlock(cause, shieldBlocksFall)`: Enemy/Hazard/BossProjectile = true; Fall = `shieldBlocksFall` (mặc định false, #10); TimeUp = false. `ShieldCharges` (giống `LaunchCharges`): `Reset(n)`, `TryConsume()`, `Changed`. Test đủ 5 `DeathCause`.

---
## 5. Skin trong trận

| Việc | Ở đâu |
|---|---|
| Chụp loadout lúc bấm Play | `RunLauncher.Begin` đọc `equippedSkin` → `RunState.SkinId` + `SkinLoadout`. Play thẳng scene Game: lấy từ save (hoặc mặc định). Đổi skin giữa run là không thể (chỉ đổi ở Hub). |
| Đổi hình | `PlayerSkinApplier` (MB trên prefab player, **Awake**): tìm `SkinDefinition` → `animator.runtimeAnimatorController = overrideController`, `spriteRenderer.sprite = idleFrames[0]`. Collider giữ nguyên (#38). |
| Độ cao phóng | `PlayerLauncher.SkinLaunchHeightBonus` (đặt bởi `RunDirector` đầu run) → `EffectiveMaxLaunchHeight(base, roguelike, skin)` thay hằng 0f. Đường ngắm dùng cùng giá trị. |
| Số lượt | `RunBuffApplier.Apply(buffs, loadout)`: `Charges.SetMax(buffs.MaxLaunches(balance.maxLaunches + loadout.extraLaunches))`. HUD lượt phóng đã nghe `LaunchChargesChanged`. |
| Coin | `GameFlowController` / `RunSettlement` dùng `RunState.Skin.coinBonus` thay `EquippedSkinCoinBonus()` đọc save lúc chốt. |
| Khiên | `PlayerShield` (MB, Awake tạo `ShieldCharges`): `RunDirector.StartStage` → `Reset(loadout.shieldsPerStage)` (hồi khi sang ải, #10; **không** hồi khi hồi sinh trong cùng ải). `PlayerLife.Die` hỏi `IDeathGuard` (PlayerShield) **trước** khi chết: chặn được → không chết, khiên −1, bất tử `shieldBreakInvulnerableSeconds`, nảy `shieldBreakBounceVelocity`, VFX vỡ, `GameEvents.ShieldBroken`. Thứ tự: **khiên → mạng dự phòng (#11) → bảng hồi sinh**. Quái chạm vào không chết (Q4). |
| Hiển thị khiên | Bong bóng mờ quanh player (SpriteRenderer, nhấp nháy nhẹ) khi còn khiên; vỡ = scale-out + flash; icon khiên + số trên HUD (cạnh icon buff roguelike). |

---
## 6. Luồng màn hình (Hub, portrait)

Một scene `Hub`, một Canvas; `HubController` là router: `Home | Gacha | Shop | Wardrobe` (một màn hiện một lúc, bottom bar ẩn khi ở màn con, nút Back + Esc/Back Android về Home). Popup chung: `ConfirmPopup`, `Toast` ("Sắp ra mắt", "Không đủ xu"), `ModePopup` (có sẵn), `RateTablePopup`, `SettingsPopup` (khung trống – Phase 7). Popup mở bằng `PopupAnimator` (scale 0.85→1 + fade 0.15s, giờ không scale).

```
Home ─┬─ [Gacha]  ─► GachaScreen ──x1──► máy Shake→Spin ► thẻ úp ► sáng dần theo độ hiếm ► chạm lật (Reveal 10f) ► "MỚI!" / "Trùng +250 xu" ► OK
      │                         └─x10─► máy Shake→Spin ► lưới 10 thẻ úp ► lật lần lượt (hoặc "Lật hết") ► tổng hoàn tiền ► OK
      ├─ [Shop]   ─► ShopScreen  ── chạm thẻ ► (đã sở hữu: nhãn, không làm gì) / (thiếu: Toast "Thiếu N xu") / (đủ: Confirm "Mua X với N xu?") ► mua ► nút "Trang bị ngay"
      ├─ [PLAY]   ─► ModePopup (1 người → Game; 2 người khoá "Sắp ra mắt") – giữ nguyên tên nút cho PlayMode smoke test
      ├─ [Tủ đồ]  ─► WardrobeScreen ── chọn ô ► preview Idle + tên + độ hiếm + buff ► [Trang bị] / nhãn "Đang mặc" / "Chưa sở hữu" (+ lối tắt Shop)
      └─ [Xếp hạng & Thành tựu] ─► Toast "Sắp ra mắt"
```

### 6.1 Home
- **Top bar** (safe area): [icon xu + số `CoinFormat`] [icon Huy hiệu + số] … [⚙ Cài đặt]. Nghe `SaveSystem.Changed`.
- **Giữa:** bệ + Poinpy đang mặc chạy Idle (`HubSkinPreview` world-space hiện có, đổi sang đọc `SkinCatalog`), tên skin + `RarityFrame` nhỏ, **khung buff** bên dưới: từng dòng từ `SkinLoadout.BuffLines()` ("+10% Fruit Coin", "+1 lượt phóng", "+1 khiên mỗi ải"); Common: "Không có buff".
- **Bottom bar:** `Gacha · Shop · [PLAY to nhất, giữa] · Tủ đồ · Xếp hạng` (5 ô, Q5).

### 6.2 Gacha
- Trên: coin, thanh pity "37/50" (fill + nhãn khi 49/50), nút "Tỷ lệ" → `RateTablePopup` (4 dòng: khung màu, tên độ hiếm, %, danh sách skin; dòng "Bảo đảm Huyền thoại ở lượt 50"; "Trùng hoàn 50% giá lượt").
- Giữa: `GachaMachineView` – Idle (nảy nhẹ loop) / Shake (lắc ±8°, 0.6s) / Spin (nảy + xoay nhẹ, 0.8s); đổi sprite trong khung cố định.
- Dưới: nút **x1 (500)** và **x10 (4.500)**: không đủ coin → `interactable=false` + giá đỏ (mờ).
- Bấm → khoá nút + Back, `TryGachaPull` (save đã ghi) → `GachaPresenter` chạy chuỗi. Nút **Bỏ qua** nhảy thẳng kết quả.
- Hiệu ứng sáng: glow sau thẻ, alpha/scale/tốc độ pulse tăng theo độ hiếm (`RarityTheme`); thẻ úp rung nhẹ trước khi lật với Epic+. **Legendary riêng:** chớp trắng toàn màn, tia sáng xoay sau thẻ, rung khung, sao vàng bay (UI image tween), chữ "HUYỀN THOẠI!".
- Lưới x10 (2×5): ô = `GachaCardView` (Card_Back loop → Reveal) + `RarityFrame`; lật theo thứ tự lượt, riêng ô Legendary (nếu có) lật **cuối cùng** (Q6). Mỗi ô có nhãn "MỚI" hoặc "+225".

### 6.3 Shop
Lưới 2 cột × 4 hàng (8 skin, cuộn dọc nếu thiếu chỗ), mỗi `SkinCardView`: `RarityFrame`, pose, tên, độ hiếm, giá (icon xu) / "Đã sở hữu" (thẻ mờ nhẹ, nút ẩn) / giá đỏ khi thiếu. Mua → Confirm → `TryBuySkin` → Toast "Đã mua!" + nút "Trang bị ngay".

### 6.4 Tủ đồ
Trên: preview lớn (`UiSpriteFlipbook` chạy `idleFrames` của skin đang chọn), tên, độ hiếm, khung buff (cùng component Home). Dưới: lưới 4×2 `SkinCardView`; chưa sở hữu = pose tô đen 60% + icon khoá; nhãn "Đang mặc" trên ô đang mặc. Nút **Trang bị** (ẩn nếu chưa sở hữu, thành nhãn "Đang mặc" nếu đã mặc). Rope Trail: để chỗ trống (Phase 7).

---
## 7. Danh sách file

**Runtime – mới**
```
Core/IRandom.cs
Meta/Skins/        SkinDefinition.cs, SkinCatalog.cs, SkinLoadout.cs, SkinBuffLine.cs, SkinInventory.cs
Meta/Gacha/        GachaConfig.cs, GachaPull.cs, GachaReport.cs, GachaKind.cs, GachaService.cs
Meta/Shop/         ShopResult.cs, ShopService.cs
Gameplay/Player/   PlayerSkinApplier.cs, PlayerShield.cs, ShieldCharges.cs, ShieldRules.cs, IDeathGuard.cs, ShieldBubbleView.cs
UI/Common/         RarityTheme.cs, RarityStyle.cs, RarityFrame.cs, UiSpriteFlipbook.cs, PopupAnimator.cs, ConfirmPopup.cs, Toast.cs, CoinBadgeView.cs, SkinBuffPanel.cs, SkinCardView.cs
UI/Hub/            HubScreen.cs (enum), HubTopBar.cs, HubBottomBar.cs, SettingsPopup.cs
UI/Gacha/          GachaScreen.cs, GachaMachineView.cs, GachaCardView.cs, GachaPresenter.cs, GachaResultGrid.cs, PityBar.cs, RateTablePopup.cs, LegendaryFx.cs
UI/Shop/           ShopScreen.cs
UI/Wardrobe/       WardrobeScreen.cs
```
**Runtime – sửa:** `SeededRandom` (: IRandom), `Bootstrap` (giữ `SkinCatalog`), `GameContext` (fallback catalog), `SaveSystem` (`Transact`, helper), `SaveMigrator` (sanitize), `RunLauncher`/`RunState` (skin + loadout), `RunDirector` (áp skin, reset khiên mỗi ải), `RunBuffApplier` (extraLaunches skin), `PlayerLauncher` (`SkinLaunchHeightBonus`), `PlayerLife` (`IDeathGuard`), `GameFlowController` (coin bonus từ RunState), `GameEvents` (`ShieldBroken`, `ShieldsChanged`), `HudView` (icon khiên), `HubController` (router), `HubSkinPreview` (đọc catalog), `GameBalance` (2 trường khiên), `strings.csv`.

**Editor**
```
Editor/Build/SkinDataBuilder.cs     menu Poinpy/Build/Skin Data  → 8 SkinDefinition + SkinCatalog + RarityTheme (ghi đè, giữ GUID)
Editor/Build/HubSceneBuilder.cs     viết lại: Home + 3 màn + popup (tách HubScreensBuilder.cs, GachaUiBuilder.cs nếu file > ~400 dòng)
Editor/Build/GameplayPrefabBuilder  thêm PlayerSkinApplier + PlayerShield + ShieldBubble vào prefab player
Editor/Build/GameUiBuilder          icon khiên HUD
Editor/Debug/MetaDebugMenu.cs       Poinpy/Debug/{Equip Skin…, Grant All Skins, Reset Skins, Set Pity 49, Gacha x10 (log)}
```
**Data:** `Data/Skins/<8>.asset`, `Data/Skins/SkinCatalog.asset`, `Data/UI/RarityTheme.asset` (đều do menu tạo).
**Tests EditMode:** `GachaServiceTests`, `ShopServiceTests`, `SkinInventoryTests`, `SkinLoadoutTests`, `ShieldRulesTests`, `SkinDataAssetTests` (8 SO, rarity khớp balance, mọi ref ≠ null, revealFrames = 10, idleFrames > 0), `SaveTransactTests`, bổ sung `RunRewardsTests`, `RunBuffsTests`, `LocalizationTableTests` (đủ key mới vi/en).
**Tests PlayMode:** `SkinInGameTests` (Golden_King: controller override đúng, `Charges.Max` = 3, khiên chặn 1 lần chạm bẫy rồi lần 2 chết, ải sau khiên về 1, rơi vực không chặn), `HubFlowTests` (mở/đóng 3 màn không lỗi; set coin 500 → x1 chạy hết chuỗi bằng Skip, coin = 0 hoặc 250, pity +1; equip → preview đổi controller). Smoke Boot→Hub→Game hiện có phải vẫn pass.

---
## 8. Chia phiên (mỗi phiên vừa một hạn mức)

Mỗi phiên: kết thúc bằng chạy EditMode + PlayMode (CLAUDE.md), tick ROADMAP nếu đủ mục, 1–3 dòng CHANGELOG, commit nhỏ.

### Phiên 1a – Dữ liệu skin + save
- `IRandom`; `SkinDefinition`, `SkinCatalog`, `SkinLoadout`, `SkinInventory`; `SaveSystem.Transact` + sanitize; `RarityTheme` (chỉ dữ liệu); menu `Poinpy/Build/Skin Data`; `Bootstrap`/`GameContext` giữ catalog; key `strings.csv`; ghi các câu trả lời Q1–Q12 vào GDD §10.
- **Xong khi:** chạy menu (batchmode) tạo đủ 8 SO + catalog + theme, `SkinDataAssetTests`/`SkinInventoryTests`/`SkinLoadoutTests`/`SaveTransactTests` pass, compile 0 lỗi.
- Test tay: mở 8 asset trong Inspector – pose/reveal/idle đúng skin, độ hiếm đúng GDD §6.

### Phiên 1b – Gacha + Shop (logic)
- `GachaConfig/Pull/Report/Service`, `ShopService`, helper `SaveSystem.TryGachaPull/TryBuySkin/TryEquipSkin`, `MetaDebugMenu`.
- **Xong khi:** toàn bộ test 4.2/4.3 pass (phân bố 100k ±0.5%, pity, hoàn 250/225, x10 trừ 4500, không âm coin); menu Debug `Gacha x10 (log)` in kết quả và lưu đúng.
- Test tay: `Set Coins… 5000` → `Gacha x10 (log)` → Console liệt kê 10 skin, coin = 500 + hoàn; `Set Pity 49` → x1 ra Golden_King.

### Phiên 2a – Skin trong trận (hình + lượt + độ cao + coin)
- `RunState` giữ loadout; `PlayerSkinApplier`; `PlayerLauncher.SkinLaunchHeightBonus`; `RunBuffApplier` cộng extraLaunches; coin bonus từ RunState; cập nhật prefab player bằng builder; `Debug/Equip Skin…`.
- **Xong khi:** PlayMode: equip Golden_King → controller override đúng, `Charges.Max` 3 (5 với 2 buff +lượt); Galaxy_Cat → đỉnh phóng thẳng ≈ 7.35u; test coin Epic/Legendary pass.
- Test tay: equip từng skin bằng menu debug → vào trận thấy đúng hình, mọi animation (Aim/Launch/Fly/Fall/Land/Dive) không lệch chân; Golden_King có 3 lượt; cảm giác phóng Galaxy cao hơn chút.

### Phiên 2b – Khiên Legendary
- `ShieldRules`, `ShieldCharges`, `IDeathGuard`, `PlayerShield`, `ShieldBubbleView`, icon HUD, `GameEvents.ShieldBroken`, 2 trường `GameBalance` (Editor script migrate asset như `MigrateBossBalance`).
- **Xong khi:** `ShieldRulesTests` + PlayMode khiên (chặn 1 lần bẫy/quái/đạn boss, không chặn rơi vực/hết giờ, hồi ở ải sau, không hồi khi hồi sinh, thứ tự khiên → mạng dự phòng → bảng hồi sinh) pass.
- Test tay: Golden_King chạm bẫy → bong bóng vỡ, nảy lên, nhấp nháy 1s, không mở bảng hồi sinh; chạm lần 2 → chết; qua Portal → bong bóng xuất hiện lại; boss ải 4 bắn trúng → khiên vỡ; HUD hiện/ẩn icon khiên đúng.

### Phiên 3a – Hub hoàn chỉnh + bộ UI chung
- Router `HubController`, top bar (xu + Huy hiệu + ⚙), bottom bar 5 ô (Play to nhất giữa), khung buff, `RarityFrame`, `PopupAnimator`, `ConfirmPopup`, `Toast`, `SettingsPopup` trống, `HubSkinPreview` đọc catalog. Màn Gacha/Shop/Tủ đồ là **khung rỗng** có nút Back. Viết lại `HubSceneBuilder`.
- **Xong khi:** `Poinpy/Build/Hub Scene` chạy 0 lỗi, smoke Boot→Hub→Game pass, `HubFlowTests` (mở/đóng 3 màn rỗng) pass.
- Test tay: Hub hiện đúng xu/Huy hiệu; bệ hiện skin đang mặc + khung buff đúng độ hiếm (equip bằng menu debug để thử 4 độ hiếm); Play to nhất ở giữa; Xếp hạng → Toast "Sắp ra mắt"; Back/Esc đóng popup trước rồi mới về Home; layout không bị tai thỏ che (Device Simulator).

### Phiên 3b – Tủ đồ + Shop
- `UiSpriteFlipbook`, `SkinCardView`, `SkinBuffPanel`, `WardrobeScreen`, `ShopScreen`; builder dựng 2 màn.
- **Xong khi:** PlayMode: Shop mua Panda với 2000 xu → sở hữu, coin 0; Tủ đồ trang bị → Hub preview đổi; thiếu xu không trừ.
- Test tay: Tủ đồ – ô chưa sở hữu tối + khoá, preview chạy Idle mượt, buff đúng, "Đang mặc" đúng ô, Trang bị đổi ngay bệ Hub; Shop – Classic "Đã sở hữu", giá đỏ khi thiếu + Toast, Confirm trước khi mua, mua xong "Trang bị ngay" hoạt động; khung màu độ hiếm giống nhau ở 2 màn; thoát app và mở lại vẫn giữ.

### Phiên 4a – Gacha x1
- `GachaMachineView`, `GachaCardView` (Card_Back loop → Reveal 10f), glow theo độ hiếm, `LegendaryFx`, `PityBar`, `RateTablePopup`, nút x1/x10 mờ khi thiếu, Skip; `GachaPresenter` cho x1.
- **Xong khi:** PlayMode x1 (Skip) pass; không lỗi khi bấm liên tục / bấm Back giữa animation (Back bị khoá tới khi xong).
- Test tay: máy Idle→Shake→Spin trơn, không giật vì khác kích thước sprite; độ sáng tăng rõ Common→Rare→Epic→Legendary (dùng `Set Pity 49` để ép Legendary); Legendary có chớp + tia + chữ riêng; trùng hiện "+250 xu" và coin tăng đúng; pity bar tăng/reset; bảng tỷ lệ đúng; nút mờ khi < 500 / < 4500.

### Phiên 4b – Gacha x10 + đóng Phase 3
- `GachaResultGrid` 2×5, lật lần lượt / "Lật hết", nhãn MỚI/+225, tổng hoàn tiền; Legendary trong lưới có hiệu ứng ô riêng; tick ROADMAP Phase 3, chuyển PHASE3_PLAN vào `docs/archive/`.
- **Xong khi:** PlayMode x10 (Skip) pass: coin = trước − 4500 + hoàn; toàn bộ "Xong khi" của ROADMAP Phase 3 đạt.
- Test tay (đóng phase): coin 10.000 → x10 → lưới lật đúng thứ tự, nhãn MỚI/+225 đúng, tổng khớp chênh lệch coin; skin mới xuất hiện sở hữu trong Tủ đồ; trang bị → bệ Hub + vào trận đúng skin + buff (Golden_King: 3 lượt, khiên; Rare: coin cuối run +5%); tắt app giữa animation → mở lại kết quả vẫn được lưu đúng một lần.

---
## 9. Câu hỏi đã chốt (2026-12-04 – ghi vào GDD_v2 §10 #49–#60)

| # | Quyết định |
|---|---|
| Q1 | **Giữ** pity 50 + 1%. Bảng tỷ lệ ghi: "**Legendary 1% – Bảo đảm ở lượt 50**" (70/20/9/1) |
| Q2 | Như mặc định: `Large_Poses` + `RarityFrame` + TMP; Reveal đè tấm tên TMP; không dùng `Cards/`, `Kit/` |
| Q3 | Đều nhau |
| Q4 | Quái không chết, nảy 6, bất tử 1s. **Bổ sung:** khiên chỉ chặn chết do trúng đòn (quái, bẫy, skill boss); **KHÔNG** cứu khi rơi vực (`Fall`) hay hết giờ (`TimeUp`). Thứ tự khiên → mạng dự phòng → hồi sinh QC |
| Q5 | Gộp 1 ô "Xếp hạng" |
| Q6 | Lật theo thứ tự lượt, **nhưng nếu có Legendary thì Legendary lật cuối cùng**; có "Lật hết" |
| Q7 | Có (`ITM_R2_C7` + bong bóng bằng code) |
| Q8 | Không tự trang bị; **màn kết quả có nút "Trang bị ngay"** cho skin mới |
| Q9 | Tên qua `strings.csv`: vi = Mèo Cổ Điển, Mèo Anh Đào, Mèo Thiên Hà, Vua Vàng, Gấu Trúc, Khủng Long, Mèo Quỷ, Mèo Thiên Thần; en = tên gốc |
| Q10 | Dời sang Phase 7 |
| Q11 | Shop mờ + bấm được → Toast; Gacha mờ + không bấm được |
| Q12 | Xám / Xanh dương / Tím / Vàng |

Lưu ý thêm (không cần trả lời ngay): giá Gacha/Shop so với tốc độ kiếm coin để Phase 8 cân bằng; Portraits chỉ có 4/8 skin nên không dùng ở Phase 3; Huy hiệu chỉ hiển thị số (#7).

---
## Tiến độ
- [x] **Phiên 1a** (2026-12-04): `IRandom`, Skin{Definition,Catalog,Loadout,Inventory,BuffLine}, `RarityTheme`/`RarityStyle`, `SaveSystem.Transact`, `Bootstrap`/`GameContext` giữ catalog, `SkinDataBuilder` (menu `Poinpy/Build/Skin Data`), strings.csv. 439 EditMode + 23 PlayMode pass.
  - Ghi chú: sanitize skin chạy ở `Bootstrap.Awake` (cần catalog) chứ không ở `SaveMigrator`; `PlayerLauncher`/`RunState` chưa đổi (Phiên 2a).
- [x] **Phiên 1b** (2026-12-05): `GachaConfig/Pull/Report/Kind/Service`, `ShopService/Result`, `SaveSystem.TryGachaPull/TryBuySkin/TryEquipSkin`, `MetaDebugMenu` (`Poinpy/Debug/{Equip Skin/<id>, Grant All Skins, Reset Skins, Set Pity 49, Gacha x1/x10 (log)}`). 29 EditMode test mới (Gacha, Shop, SaveMetaHelpers).
  - Ghi chú: pity ép Legendary nếu `pity+1 >= pityPulls`; `pityPulls <= 0` tắt pity; tỷ lệ không cần tổng 100 (chuẩn hoá); độ hiếm không có skin bị bỏ qua khi roll.
- [x] **Phiên 2a** (2026-12-05): `RunRequest.SkinId`, `RunState.Skin`, `PlayerSkinApplier` (static, gọi ở `RunDirector.Awake` – không cần sửa scene/prefab), `PlayerLauncher.SkinLaunchHeightBonus`, `RunBuffApplier(…, skin)`, coin bonus từ `run.Skin`. 470 EditMode + 25 PlayMode pass.
  - Ghi chú: mở thẳng scene Game (không qua Hub) → director đọc `equippedSkin` từ save; `MetaDebugMenu` Equip Skin đã có từ 1b nên không đổi. Sprite hiển thị do Animator điều khiển (test so tên sprite chứ không so Idle[0]). Phiên 2b tiếp theo: khiên Legendary.
- [x] **Phiên 2b** (2026-12-05): `ShieldRules/ShieldCharges/IDeathGuard/PlayerShield/ShieldBubbleView`, `PlayerLife.DeathGuard`, `RunDirector.Shield` (reset mỗi ải), 2 trường `GameBalance` (+ `MigrateShieldBalance`), `GameEvents.ShieldBroken/ShieldsChanged`, `ShieldChip` HUD (icon `ITM_R2_C7`). 480 EditMode + 30 PlayMode pass.
  - Ghi chú: `PlayerShield` được `RunDirector.Awake` thêm vào player lúc chạy (không sửa prefab, như `PlayerSkinApplier`); bong bóng vẽ bằng code. Khiên chặn ở `PlayerLife.Die` sau kiểm tra bất tử → thứ tự khiên → mạng dự phòng → bảng hồi sinh tự đúng. Phiên tiếp theo: 3a (Hub hoàn chỉnh).
- [x] **Phiên 3a** (2026-12-05): `HubController` (router + Back theo lớp), `HubTopBar`, `HubSkinInfo`, `HubSkinPreview` (đọc catalog), `PopupAnimator`, `ConfirmPopup`, `Toast`, `RarityFrame`, `SkinBuffPanel`, `HubUiBuilder` + `HubSceneBuilder` viết lại. Cũng chỉnh 2b: bong bóng khiên ở tâm thân; HUD khiên = mục đầu `BuffRow` (icon + xN như buff, ẩn hẳn khi x0). 487 EditMode + 34 PlayMode pass.
  - Ghi chú: bottom bar ẩn ở màn con, top bar giữ; nút Play giữ tên `PlayButton`. Phiên 3b: `UiSpriteFlipbook`, `SkinCardView`, Tủ đồ + Shop (3 màn con hiện chỉ có khung + Back; `ConfirmPopup`/`Toast`/`RarityFrame` đã sẵn dùng qua `HubController.Confirm/Toast`).
- [x] **Phiên 3b** (2026-12-05): `UiSpriteFlipbook`, `SkinCardView`, `WardrobeScreen`, `ShopScreen`, `HubCollectionUiBuilder` (Hub scene dựng lại). 505 EditMode + 37 PlayMode pass.
  - Ghi chú: Tủ đồ lưới 3 cột (270×330), Shop 2 cột (400×470), cả hai cuộn dọc; bệ Hub ẩn khi ở Tủ đồ nên đổi skin hiện khi về Home; chưa làm lối tắt Shop ở ô chưa sở hữu. Phiên tiếp theo: 4a (Gacha x1).
- [x] **Phiên 4a** (2026-12-05): UI Gacha x1 – `GachaMachineView` (Idle/Shake/Spin, cùng tỉ lệ pixel, neo đáy), `GachaCardView` (Card_Back lặp → Reveal 10f + tấm tên TMP), `LegendaryFx`, `PityBar`, `RateTablePopup`, `GachaPullButton`, `GachaScreen`, `GachaPityInfo`, `HubGachaUiBuilder`. Kèm 4 sửa UI nhỏ (khoá Tủ đồ, preview lớn hơn, nền tối ConfirmPopup, `CoinFormat` đầy đủ tới 99.999).
  - Ghi chú: nút x10 hiện nhưng bấm = Toast "Sắp ra mắt" (Phiên 4b). Top bar đóng băng số xu tới lúc lật (không lộ kết quả qua tiền hoàn); Back/Esc/đổi màn bị khoá khi đang quay (`HubController.BackLocked`). Glow/độ rung theo `RarityStyle`; thời lượng máy từ `RarityTheme`. Phiên tiếp theo: 4b (x10 + đóng Phase 3).
- [x] **Phiên 4a – sửa sau test tay** (2026-12-05): nút quay xếp 2 dòng bằng VerticalLayoutGroup (tên trên, tấm giá [icon xu][giá] dưới, mờ 0.6 vẫn đọc được; lỗi cũ do `Place()` đặt pivot ở đáy nên giá đè nhãn); pity chỉ cập nhật sau khi lật (cờ `committing` chặn `SaveSystem.Changed` bắn trong lúc ghi, kể cả Bỏ qua); quầng sáng thẻ = texture radial vẽ bằng code (`RadialGlow`) thay ô vuông bo góc, giữ tia; máy 600→900 (1.5×), cụm [máy + nút Tỷ lệ] căn giữa pity ↔ hàng nút; nút Tỷ lệ 340×100 ngay dưới máy, pity chiếm hết ngang.
- [x] **Phiên 4b** (2026-12-05): `GachaResultGrid` (lưới 2 cột × 5 hàng, neo theo tỉ lệ), `GachaGridCell` (thẻ úp → Reveal → tấm tên + độ hiếm + nhãn MỚI!/+hoàn, quầng sáng + nảy theo độ hiếm), `GachaScreen.RunTen`, nút "Lật hết", chân lưới "Skin mới: n · Tổng hoàn: x xu", "Trang bị ngay" mặc skin MỚI hiếm nhất. 535 EditMode + 44 PlayMode pass. **Phase 3 xong.**
  - Ghi chú: chạm ô nào cũng lật ô kế tiếp theo thứ tự (ô kế tiếp nhấp nháy); thứ tự = thứ tự lượt, Legendary dồn cuối (`FlipOrder`); Bỏ qua = lật tức thì không hiệu ứng; Legendary trong lưới: chớp + rung + sao + chữ rồi tự tắt (không bật tia sáng để khỏi che lưới). PlayMode batchmode chạy hàng nghìn frame/giây nên test x10 chờ theo giờ thật, không đếm frame.
