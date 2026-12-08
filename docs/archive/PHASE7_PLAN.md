# PHASE 7 – Làm đẹp (UI kit, âm thanh, juice, dịch vụ)

> Trạng thái: **✅ ĐÓNG 2026-12-08** (đã chuyển vào `docs/archive/`). Phase 4 đã test tay OK. Q1–Q19 đã chốt (Q10 duyệt ở 7i) – xem §7 và GDD_v2 §10 #71–#73.
> **Tiến độ:** 7a ✅ (+ chỉnh kit sau test tay: lề popup, nút icon, Pressed tối hơn) · 7b ✅ (test tay OK + chỉnh icon/Gacha 2026-12-06) · 7c ✅ (test tay 2026-12-07 → 3 chỉnh: Point cho pixel-art lớn, căn giữa thẻ buff, cảnh báo đồng hồ) · 7d ✅ (test tay OK 2026-12-07) · 7e ✅ (test tay 2026-12-07 → sửa lỗi rung URP, xem 7f) · 7f ✅ (test tay OK 2026-12-08) · 7g ✅ (test tay 2026-12-08 → 3 lỗi, sửa ở đầu 7h) · 7h ✅ code + test tự động xong 2026-12-08 – **chờ người dùng test tay 7h + duyệt contact sheet** · 7h+ (sửa Bird/Flower/outline quái, 2026-12-08) ✅ code + test tự động xong, chờ test tay · 7i ✅ (test tay OK 2026-12-08 → 4 chỉnh màn Xếp hạng, xem cuối 7i) · 7j ✅ code + test tự động xong 2026-12-08, chờ test tay.
> Phase 5/6 (Co-op) **chưa làm** → mọi mục Phase 7 phụ thuộc dây/Co-op (Rope Trail theo skin, VFX cứu bạn, buff mở rộng dây) hoãn tới sau Phase 5 (Q14).

## 0. Hiện trạng (khảo sát code + art)
- **Toàn bộ UI dựng bằng `UiFactory`** (Editor): 1 sprite trắng bo góc 64px (`Rounded()`, 9-slice border 24) tô màu bằng `Image.color`; nút = Rounded + ColorTint; popup = thẻ đục + `PopupAnimator`. Palette cố định trong `UiFactory` (Card tím đậm, Orange, Blue, Purple, Dim). Không có viền, bóng đổ, gradient → nhìn "phẳng/tạm".
- **Âm thanh: chưa có gì.** `Assets/_Project/Audio/` rỗng, 0 `AudioSource`/`AudioMixer` trong code. `SaveSettings` đã có `musicVolume`, `sfxVolume` (0..1), slider Cài đặt Hub lưu khi nhả tay.
- `SaveSettings.graphicsQuality = 2` đã có trường, chưa có UI/áp dụng.
- Juice hiện có: chữ nổi (`FloatingTextSpawner`), bong bóng khiên vỡ, nhấp nháy bất tử (`PlayerLife`), rung + chớp ở Gacha Legendary (`LegendaryFx`), `ScreenFader` (fade đen), `PopupAnimator`. Chưa có: bụi/hạt gameplay, rung camera trong trận, hit-stop, squash/stretch, âm thanh.
- `GameEvents` đã đủ móc cho SFX/VFX: `PlayerLaunched(bool)`, `PlayerLanded`, `PlayerDied(cause)`, `PlayerRespawned`, `ShieldBroken(pos)`, `FruitCollected(type,pos)`, `CoinCollected(pos)`, `EnemyKilled(pos)`, `CheckpointActivated(pos)`, `ComboChanged`, `StageStarted`, `StageRevealed`, `PortalReached`, `StageTimerChanged`. Thiếu: `DiveStarted`, `WallBounced` (có `PlayerWallBounce.Bounced` cục bộ), boss telegraph/impact, UI click.
- Quái: 6/8 đang dùng (Slime, Snail, Bat, Ghost, Mushroom, Cactus); **Flower, Bird chưa dùng** (có art + clip).
- Tutorial: `tutorialPromptTimeScale` (0.05), `tutorialHazardWarnSeconds` (1.0) đã có trong `GameBalance` nhưng khung dừng cảnh báo bẫy chưa làm; `TutorialWorldFx` chưa làm.

### Đánh giá art UI trong gói (`Assets/Art/Poinpy/`)
| Nhóm | Nội dung thật | Dùng được? |
|---|---|---|
| `Popups/` (Atlas_01/02, State_01/02) | Mockup popup **có chữ vẽ sẵn** ("Reward!", "Confirm?", nút Cancel/OK), ~150–190px, viền lem | ✗ trực tiếp. Tham chiếu phong cách (khung trắng/hồng, viền tím, bóng). |
| `Panels/Settings*`, `InGame/` (Game Over), `Leaderboard*`, `Achievement`, `InGame_States/` (Quest, Achievement…) | Mockup màn hình **có chữ vẽ sẵn**, 100–270px | ✗ trực tiếp. Một số mảnh nhỏ (`PANEL_State_06..08,11,12,14`, `PANEL_LeaderboardState_02..06` ~20–50px) có thể là icon/huy chương – **xem contact sheet** trước khi dùng. |
| `Menus/` (HUB_01, Mode_01, HUB_Btn_01) | Mockup Hub/chọn chế độ có chữ | ✗. `MENU_HUB_Btn_03..07` (~50px) có thể là icon nút – xem contact sheet. |
| `UI_Buttons/States/BTN_01..06_{Normal,Hover,Pressed,Disabled}` | BTN_01 = nút "Play" có chữ ✗; **BTN_02..06 = nút icon vuông ~50px** (home, cài đặt…) đủ 4 trạng thái | ✓ nút icon nhỏ (Sprite Swap thật). Phóng to bằng Point filter, tối đa ~2× (≈100px trên canvas 1080). |
| `UI_Buttons/Kit/UI_Button_01..25` | Nút/icon lẻ; đã gán role: Play, Pause, Home, Video (quảng cáo), Settings | ✓ icon (đang dùng một phần). |
| `Icons/ICON_01..11` (~50px) | Icon đồ vật (vương miện…) | ✓ icon Thành tựu/Xếp hạng/top bar. |
| `HUD/` | Coin xoay, sao, tim (không dùng – #9), đồng hồ tick, thanh Combo (có chữ ✗) | ✓ coin/sao/đồng hồ. |
| `Tutorial/UI/*` | `Tutorial_Instruction_Panel` 640×270 **chữ tiếng Việt vẽ sẵn**, `Tutorial_Hub_Panel`, `Reference_*` | ✗ (đã chốt #62). |
| `Tutorial/Animations/` | Strip `TUT_Hazard_Warning` 4f, `TUT_Fruit_Collect` 6f, `TUT_Stage_Clear` 6f (+ Tap/Drag đang dùng) | ✓ cho `TutorialWorldFx` và juice. |
| `VFX/InGame_Effects` 15, `VFX/Particles` 25, `VFX/UI_VFX` 16, `VFX/Rope_Jump_FX` 6 | Nổ sáng, sao, lấp lánh nhiều màu, khói tím (quái chết), `VFX_InGame_15` = chữ "LEVEL UP" ✗ | ✓ nguồn chính cho juice. |
| `Extra_v1/Effects/<4 skin>` (9 FX/skin), `More_Effects` (burst_gold, crescent, arc, burst_orange, heart_swirl, portal_ring), `Items` (diamond, star, potion, mystery_box…) | FX theo skin, vòng cổng, vật phẩm | ✓ hiệu ứng skin/hạt sảnh, icon buff, art khiên (#55). |
| `Gacha_Shop/Shop_UI` (3 mảnh nhỏ), `Kit/Draw_*` (có chữ ✗ – #50) | | Shop_UI: xem contact sheet. |

**Kết luận:** gói **không có** khung popup/panel/nút chữ nhật sạch chữ ở độ phân giải đủ dùng → không thể "thay" trực tiếp. Đề xuất (Q1): Editor script **sinh bộ UI skin bằng code** (9-slice độ phân giải cao, có viền 2 lớp + bóng đáy + highlight, 3 trạng thái nút) theo **palette lấy mẫu từ mockup**, còn **icon/VFX lấy từ gói**.

## 1. Kiểm kê UI theo màn
Ký hiệu: **T** = UI tạm vẽ bằng code (Rounded + màu); **A** = đã dùng art gói. Cột "Thay bằng" dùng bộ `UiSkin` (§1.1) + icon gói.

| Màn | Script / builder | Hiện trạng | Thay bằng (7a–7c) |
|---|---|---|---|---|
| Hub – Home (top bar Xu/Huy hiệu/Cài đặt, bệ Poinpy, khung buff, bottom bar 5 ô + Play) | `HubController`, `HubTopBar`, `HubSkinInfo`, `HubUiBuilder` | T (nút ColorTint, ô bottom bar phẳng); A: icon Settings/coin, Large_Poses, RarityFrame | Thanh top/bottom = `Bar` 9-slice; Play = `ButtonLarge` cam; 4 ô = `ButtonIcon` + icon gói (Gacha=mystery_box, Shop=coin/túi, Tủ đồ=head_classic, Xếp hạng=ICON vương miện); bệ = prop gói + hạt theo độ hiếm (7f). |
| Popup chọn chế độ | `HubUiBuilder` | T | `Popup` 9-slice + 2 `ButtonLarge`; nút 2P giữ khoá "Sắp ra mắt". |
| Shop | `ShopScreen`, `HubCollectionUiBuilder` | T thẻ + A pose/RarityFrame | Thẻ = `Card` 9-slice + RarityFrame (giữ), nhãn giá dùng icon coin gói. |
| Tủ đồ | `WardrobeScreen` | T + A | Như Shop; nút Trang bị = `ButtonLarge` xanh lá, Đang mặc = trạng thái Disabled. |
| Gacha | `GachaScreen`, `HubGachaUiBuilder` | A máy/thẻ/Reveal; T nút x1/x10, pity bar, bảng tỷ lệ | Nút x1/x10 = `ButtonLarge` + icon coin; pity = `ProgressBar` 9-slice; bảng tỷ lệ = `Popup`. |
| Cài đặt (Hub) | `SettingsPopup` | T (slider núm tròn, công tắc, nút ngôn ngữ đã chỉnh 4d) | `Popup` + `Slider` skin (rãnh 9-slice, núm sprite) + icon nhạc/loa (vẽ code hoặc gói); thêm Chất lượng (Q3) + Rung (Q5). Dùng chung cho Pause (Q4). |
| Tutorial Hub | `TutorialHubScreen`, `HubTutorialUiBuilder` | T | 5 thẻ bài = `Card` + icon gói; dấu OK = sprite tick. |
| Toast / ConfirmPopup | `Toast`, `ConfirmPopup` | T | `Popup`/`Pill` 9-slice. |
| HUD | `HudView`, `GameUiBuilder` | T nền tối hàng trên, ô lượt phóng, chip khiên, chip buff (icon tạm); A coin/pause | `Pill` 9-slice cho xu/điểm/đồng hồ; icon đồng hồ `HUD_Timer_Tick`; Pause = BTN icon Sprite Swap; icon buff thật (7h). |
| Tạm dừng | `PausePanel` | T | `Popup` + 3–4 `ButtonLarge` + nút Cài đặt (Q4). |
| Hồi sinh | `RevivePanel` | T + A icon Video | `Popup` + vòng đếm ngược (sprite vòng fill) + trạng thái "quảng cáo chưa sẵn sàng" (7j). |
| Chọn buff | `BuffChoicePanel` | T (3 thẻ dọc), icon tạm | `Card` 9-slice + icon buff mới + viền sáng khi chạm. |
| Game Over | `GameOverPanel` | T | `Popup` + dòng "Kỷ lục mới!" (7i). |
| Kết quả run | `RunCompletePanel` | T | `Popup` + coin bay đếm số + Huy hiệu + "Kỷ lục mới!". |
| Banner mục tiêu, nhãn ải, thanh độ cao | `StageGoalBanner`, `HeightProgressBar` | T | `Pill`/`Bar` skin; mốc checkpoint = icon cờ. |
| Tutorial overlay (khung hướng dẫn, nút Bỏ qua, màn kết) | `TutorialOverlay` | T + A Tap/Drag | `Popup` skin; màn kết thêm `TUT_Stage_Clear`. |
| Xếp hạng & Thành tựu | chưa có (Toast "Sắp ra mắt") | – | Màn mới 2 tab (7i). |

### 1.1 `UiSkin` – bộ UI kit sinh bằng code (đề xuất Q1-a)
- Editor `Poinpy/Art/Build UI Skin` sinh PNG vào `Assets/_Project/Art/UI/` (Point/Bilinear tuỳ Q2, 9-slice border đặt sẵn) + asset `UiSkin` (ScriptableObject, `Assets/_Project/Data/UiSkin.asset`):
  - `Popup` (thẻ lớn: viền sáng 2 lớp + bóng đáy + highlight trên), `Card`, `Pill`, `Bar`/`ProgressBar` (rãnh + phần đầy), `Slider` (rãnh + núm), `Toggle`.
  - `ButtonLarge` × màu (cam/xanh dương/xanh lá/tím/xám) × 3 trạng thái **Normal / Pressed (lún 4px, tối hơn) / Disabled (xám)** – dùng `Selectable.Transition.SpriteSwap` (#58). Hover bỏ (mobile).
  - `ButtonIcon` tròn/vuông 3 trạng thái (hoặc dùng BTN_02..06 của gói nếu đủ icon).
- `UiFactory` đọc `UiSkin` thay `Rounded()` → mọi builder đổi một chỗ; giữ API cũ để layout test hiện có không vỡ. `UiButtonFeedback` (scale 0.95 khi nhấn + SFX click, 7d nối âm).
- Palette lấy mẫu từ mockup (tím `#5B3FA0`/hồng nhạt/cam `#FF9A1F`/viền kem `#FFE7A8`) – chốt ở Q2.

## 2. Các mục hoãn từ trước
| Mục | Kế hoạch | Phiên |
|---|---|---|
| **Q12 cũ – Chất lượng đồ hoạ** (Thấp/Vừa/Cao) | `GraphicsQualityService` (Core, áp ở Boot + khi đổi): `QualitySettings` level, `Application.targetFrameRate` (Thấp 30 / Vừa 60 / Cao 60), hệ số mật độ hạt (`VfxPool` đọc: 0 phụ / 0.5 / 1), bật/tắt trail + parallax lớp xa + hạt sảnh. Hằng số trong `FeelConfig` (Q18). `SaveSettings.graphicsQuality` đã có trường; **mặc định chốt = Vừa (1)** (Q3) – đổi mặc định + save cũ chưa chỉnh về Vừa. Logic map thuần + EditMode test. | 7g |
| **Q13 cũ – Cài đặt trong menu Tạm dừng** | Tách `SettingsPopup` thành prefab/builder dùng chung (`SettingsUiBuilder`) cho Hub, Game, Tutorial. Trong trận: game vẫn dừng, đổi ngôn ngữ cập nhật ngay, Back/Esc đóng Cài đặt trước rồi mới tới Pause. Mục "Xem lại hướng dẫn" ẩn trong trận (Q4). | 7c |
| **`TutorialWorldFx`** | Component trong scene Tutorial: `TUT_Hazard_Warning` nhấp trên từng bẫy ở bước Bẫy; `TUT_Fruit_Collect` khi ăn quả; `TUT_Stage_Clear` khi chạm Cổng. Nghe `TutorialFlow`/`GameEvents`. | 7g |
| **Khung dừng cảnh báo bẫy** | Đầu bước Bẫy: `TimeScaleService` → `tutorialPromptTimeScale` (0.05) trong `tutorialHazardWarnSeconds` (1.0, thời gian thật), đồng thời viền sáng + Hazard Warning; chạm để bỏ qua; có/không ở Replay/Lesson theo Q19. Bot PlayMode vẫn phải qua. | 7g |
| **Dọn viền boss** Bat_King, Lava_Golem | Editor `Poinpy/Art/Clean Boss Edges`: alpha < ngưỡng → 0; xoá cụm pixel rời < N px (connected components); giữ tên file + `.meta` (GUID không đổi), bản gốc sao lưu ở `ArtSource~/BossOriginal/`; contact sheet trước/sau để duyệt. Ghi đè PNG gốc theo Q16. | 7h |
| Đủ 8 quái | Thêm Flower, Bird (prefab qua `GameplayPrefabBuilder`, gán biome theo Q13). | 7h |
| Art khiên (#55), icon buff tạm (5a) | Chọn sprite trong gói (`Extra_v1/More_Effects`, `Items`, `VFX_Particle`) qua contact sheet; người dùng duyệt (Q15). | 7h |
| UI kit Sprite Swap + popup 9-slice (#58) | §1.1 | 7a |
| Rope Trail theo skin, VFX cứu | Hoãn sau Phase 5 (Q14). | – |

## 3. Âm thanh
### 3.1 Kiến trúc
- `Assets/_Project/Audio/Poinpy.mixer`: nhóm **Master → Music, SFX (→ UI)**; tham số expose `MusicVol`, `SfxVol`. Snapshot `Paused` (nhạc −8 dB + low-pass) khi mở Pause/Hồi sinh.
- `AudioManager` (singleton, `DontDestroyOnLoad` ở Boot – CLAUDE.md cho phép): 1 nguồn nhạc ×2 (crossfade), pool ~12 `AudioSource` SFX, API `Play(SfxId, pos?)`, `PlayMusic(MusicId)`. Khởi tạo ở `Awake`.
- `SfxLibrary` (SO): mỗi `SfxId` → danh sách clip (chọn ngẫu nhiên), volume, pitch ngẫu nhiên ±, cooldown chống dồn (vd coin 0.03s), giới hạn số tiếng cùng lúc. `MusicLibrary` tương tự.
- `AudioEventBridge` nghe `GameEvents` → gọi `AudioManager` (gameplay không tự gọi âm thanh). Thêm event còn thiếu: `DiveStarted`, `WallBounced`, `BossTelegraph`, `BossStrike`, `UiClick` (do `UiButtonFeedback` phát).
- **Nối 2 slider đã có:** `VolumeMath.ToDecibels(v) = 20·log10(max(v, 0.0001))` (thuần, EditMode test: 1→0 dB, 0→−80 dB, 0.5≈−6 dB). Kéo slider → `AudioManager.SetVolumes` **cập nhật mixer ngay** (nghe được khi đang kéo); vẫn lưu save khi nhả tay/đóng như 4d. Nhả slider SFX → phát 1 tiếng mẫu. Boot đọc save → áp mixer trước khi phát nhạc.
- Combo: tiếng ăn quả tăng pitch theo combo (bậc nửa cung, trần ở ×2.0).
- Slow-mo khi ngắm: SFX không đổi pitch; nhạc giữ nguyên (đơn giản, chốt sau test tay).
- Import: `ArtImportRules` mở rộng cho audio – SFX: mono, Decompress On Load, Vorbis; Music: Streaming, Vorbis q≈0.6 (`PoinpyAssetPostprocessor`).

### 3.2 Danh sách cần
**Nhạc (loop)**: Hub · Tutorial (có thể dùng lại Hub) · Khu Vườn · Băng Tuyết · Dung Nham · Boss · **jingle** Thắng run · Thua/Game Over · Qua ải (ngắn). Tối thiểu (Q7): Hub, Gameplay chung, Boss, 2 jingle.

**SFX gameplay**: phóng (đất) · phóng trên không · đáp nhẹ / đáp mạnh · dậm (bắt đầu) + va đất sau dậm · nảy tường · ăn quả (pitch theo combo) · nhặt Fruit Coin · combo lên mốc ×1.5/×2.0 · dẫm quái · quái chết · khiên vỡ · checkpoint kích hoạt · chết do trúng đòn · rơi vực (whoosh xuống) · hồi sinh · bất tử hết · đồng hồ tick ≤10s · hết giờ · Portal vào · chọn buff · boss telegraph · sóng/đạn/thiên thạch/cột lửa trúng · slime con rơi.
**SFX UI**: click · back · popup mở/đóng · toast · không đủ xu (lỗi) · mua thành công · gacha máy lắc / quay / lật thẻ / reveal theo 4 độ hiếm (Legendary riêng) · coin đếm số · thành tựu mở · slider mẫu.

### 3.3 Nguồn (miễn phí)
- **Placeholder ngay, không chờ ai:** Editor `Poinpy/Audio/Generate Placeholder Sfx` tự tổng hợp WAV kiểu sfxr (sóng vuông/nhiễu + envelope, có seed) cho toàn bộ `SfxId` → game có tiếng ngay; nhạc placeholder = vòng arpeggio ngắn sinh code (hoặc để trống).
- **Thay dần bằng file thật (người dùng tải, Claude không tự tải):** Kenney.nl (CC0: *Interface Sounds, Impact Sounds, Digital Audio, Casino Audio, Music Jingles*), OpenGameArt lọc CC0, Freesound lọc CC0, jsfxr/ChipTone (tự tạo, không bản quyền). Nhạc loop: OpenGameArt CC0 chiptune, Pixabay Music (giấy phép Pixabay, dùng thương mại không cần ghi công – lưu link). Đặt vào `Assets/_Project/Audio/{Music,Sfx}/`, ghi nguồn + giấy phép vào `docs/AUDIO_CREDITS.md`. `SfxLibrary` builder tự gán file theo tên `SFX_<Id>*.wav` (thật thắng placeholder).

## 4. Juice
Nguyên tắc: hiệu ứng nằm ở **lớp hình (child sprite) / camera output / UI**, không đổi collider, vận tốc, logic chết. Thông số trong `FeelConfig` (Q18). Spawn qua `VfxPool` (pool đơn giản, Phase 8 tối ưu tiếp). Mật độ hạt theo Chất lượng.

| Sự kiện | Hình | Camera / thời gian | Ghi chú |
|---|---|---|---|---|
| Phóng (đất / không) | Squash rồi stretch theo hướng phóng (child sprite), bụi chân (đất) / vòng nhỏ `VFX_InGame_01` (không), trail ngắn | – | Trail tắt ở Thấp. |
| Đáp | Squash theo vận tốc va chạm, bụi 2 bên (to hơn khi rơi nhanh) | Rung rất nhẹ chỉ khi va mạnh | |
| Dậm | Trail dọc + vệt tốc độ; va đất: vòng bụi lớn | Rung nhỏ khi chạm | |
| Dẫm quái | Khói `VFX_InGame_06` + sao, quái nảy + Die | **Hit-stop** ~60ms, rung nhỏ | Hit-stop qua `TimeScaleService` (ưu tiên: Pause > hit-stop > slow-mo ngắm). **Chỉ lần dẫm đầu của chuỗi dẫm liên tiếp** (chưa chạm đất giữa các lần) – Q8. |
| Ăn quả | Quả pop scale + lấp lánh theo màu quả, chữ +điểm (đã có) | – | Pitch theo combo (§3). |
| Nhặt coin | Coin bay về icon xu HUD (UI fly-to, Bezier ~0.4s), icon HUD nảy, số đếm lên | – | Coin nhặt nhiều liền → gộp. |
| Combo lên mốc | Nhãn combo nảy + đổi màu (×1.5 cam, ×2 đỏ), chớp viền nhẹ | – | |
| Nảy tường | Tia nhỏ ở điểm chạm | – | |
| Checkpoint | Cờ bật + burst | – | |
| Khiên vỡ | (đã có) + mảnh | Rung vừa | |
| Chết (trúng đòn) | Sprite chớp trắng, Hurt/Die | Hit-stop ~120ms + rung vừa, vignette đỏ ngắn | Rơi vực: không rung, whoosh. |
| Hồi sinh | Vòng sáng `06_portal_ring` + cột sáng, nhấp nháy bất tử (đã có) | – | |
| Portal | Xoáy hút player + `TUT_Stage_Clear`/`burst_gold` | Zoom nhẹ vào trước fade | |
| Boss | Đòn đánh trúng đất: bụi + rung nhỏ | Rung theo đòn | Boss neo camera → rung chung, không lệch hitbox. |
| Hub | Hạt quanh bệ theo độ hiếm skin (Common không / Rare xanh / Epic tím / Legendary vàng + tia), Poinpy nhún khi đổi skin, props trang trí | – | Từ roadmap "Hạt ở sảnh, props". |
| UI chung | Nút scale 0.95 khi nhấn, popup bật (đã có), coin đếm số ở kết quả | – | |

- **Rung camera:** Cinemachine 2.10 `CinemachineImpulseSource` + `CinemachineImpulseListener` trên vcam. **Rủi ro:** `FallDeathLine`/KillZone/boss đang đọc vị trí camera – phải đọc vị trí **trước rung** (state của `GameCameraRig`, không đọc `Camera.main.transform`) → PlayMode test: rung không gây chết oan. Tuỳ chọn tắt rung trong Cài đặt (Q5).
- **Chuyển cảnh:** nâng `ScreenFader` thành **iris wipe** (vòng tròn thu về vị trí player, shader UI đơn giản hoặc sprite mask) cho chuyển ải; Boot→Hub→Game giữ fade nhưng thêm logo/nhân vật chạy nhỏ ở màn tối khi load > 0.3s.

## 5. Thành tựu, Bảng xếp hạng, AdMob
### 5.1 Bảng xếp hạng (cục bộ – GDD #6)
- `LocalLeaderboard` thuần: top 10 run theo **tổng điểm run**, mỗi dòng: điểm, biome, thắng/thua, skin, ngày. Lưu trong `SaveData` (migrate version). Ghi khi chốt run (mọi lối thoát – cùng chỗ `RunRewards` chốt coin, đúng 1 lần).
- "Kỷ lục mới!" ở Game Over / Kết quả run. Thêm "Độ cao cao nhất", "Combo cao nhất" làm chỉ số cá nhân.
- EditMode test: chèn/sắp xếp/cắt 10, hoà điểm (mới hơn xếp sau), không ghi ở Tutorial/Lesson.
- Online (UGS/Play Games) **ngoài phạm vi** Phase 7.

### 5.2 Thành tựu
- `AchievementDefinition` (SO: id, chỉ số, ngưỡng, thưởng xu, icon, key chuỗi) + `PlayerStats` (bộ đếm trong save: quả, coin nhặt, quái dẫm, run chơi/thắng, combo max, độ cao max, lượt gacha, skin sở hữu, biome mở, Legendary ra) + `AchievementTracker` thuần (tính tiến độ, mở khoá, nhận thưởng qua `SaveSystem.Transact`, chống nhận 2 lần). EditMode test đủ.
- UI: màn "Xếp hạng & Thành tựu" (ô gộp bottom bar #53) 2 tab; danh sách có thanh tiến độ + nút Nhận; chấm đỏ ở Hub khi có thưởng chưa nhận; popup "Thành tựu!" nhỏ trượt từ trên trong trận (hàng đợi, không chặn input, không đè HUD).
- **Danh sách + số thưởng chưa có trong GDD → cần duyệt (Q10).** Bản nháp đề xuất:

| id | Điều kiện | Thưởng (đề xuất) |
|---|---|---|
| first_run | Chơi run đầu tiên | 100 |
| first_win | Thắng trọn 1 run | 500 |
| fruit_100 / fruit_1000 | Ăn 100 / 1.000 quả | 200 / 800 |
| stomp_50 / stomp_500 | Dẫm 50 / 500 quái | 200 / 800 |
| combo_10 | Đạt combo 10 (×2.0) | 300 |
| height_300 | Leo 300u trong một ải | 300 |
| biome_ice / biome_lava | Mở Băng Tuyết / Dung Nham | 300 / 500 |
| boss_all | Vượt ải Boss của cả 3 biome | 1.000 |
| gacha_10 | Quay Gacha 10 lượt | 200 |
| legendary | Sở hữu 1 skin Legendary | 500 |
| collector | Sở hữu đủ 8 skin | 2.000 |

### 5.3 AdMob Rewarded thật
- Người dùng tự import **Google Mobile Ads Unity plugin** (kèm External Dependency Manager); Claude không tải package. Code AdMob sau define **`POINPY_ADMOB`** (giống `POINPY_PHOTON`) → project compile khi chưa có plugin.
- Mở rộng `IRewardedAdService`: `IsReady`, `Load()`, sự kiện tải xong/lỗi, timeout hiển thị; `AdMobRewardedAd` (preload khi vào trận + sau mỗi lần xem), `FakeRewardedAd` giữ cho Editor/test, `AdServiceFactory` chọn theo define + build.
- Bảng hồi sinh + hết giờ Speed Rush: quảng cáo **chưa sẵn sàng / không mạng** → nút mờ "Chưa có quảng cáo", không tốn lượt quảng cáo của run, đếm ngược vẫn chạy (Q12). Xem bị huỷ giữa chừng → không thưởng, quay lại bảng.
- **Làm được khi chưa có máy Android:** toàn bộ interface + trạng thái UI + `FakeRewardedAd` có chế độ giả lập (sẵn sàng / chưa tải / lỗi / huỷ) chọn qua menu `Poinpy/Debug/Fake Ad Mode` + PlayMode test từng chế độ; adapter AdMob compile được trong Editor (plugin có quảng cáo placeholder ở Editor); dùng **ID test của Google** (rewarded Android `ca-app-pub-3940256099942544/5224354917`, App ID test Android `ca-app-pub-3940256099942544~3347511713` – kiểm lại với tài liệu Google lúc làm). ID thật đặt trong SO `AdConfig` (không hard-code), người dùng điền.
- **Cần máy thật (Phase 8):** hiện quảng cáo thật, mạng chậm, xoay/thoát app giữa quảng cáo, UMP consent (Q11).

## 6. Chia phiên
Mỗi phiên: plan ngắn → code → batchmode EditMode + PlayMode (0 lỗi) → CHANGELOG + tick PHASE7_PLAN → commit. Đánh số theo thứ tự đề xuất; 7d có thể làm sớm hơn nếu muốn nghe tiếng sớm.

### 7a – UI kit nền
- `UiSkin` SO + `Poinpy/Art/Build UI Skin` (sinh 9-slice + nút 3 trạng thái), `UiFactory` dùng skin + SpriteSwap, `UiButtonFeedback`. Dựng lại Hub/Game/Tutorial scene (chưa đổi bố cục).
- Test: `UiSkinAssetTests` (đủ sprite, border > 0, nút có 3 trạng thái), layout test cũ vẫn pass.
- **Test tay:** nút lún khi nhấn, Disabled rõ ràng; popup không mờ viền ở 4 tỉ lệ màn; chữ TMP không tràn.
- **Đã làm (2026-12-06):** `UiSkin` SO (`Data/Resources/UiSkin.asset`) + `Poinpy/Art/Build UI Skin` (vẽ bằng `UiSkinPainter`, 43 PNG trong `Art/UI/Kit/`: Popup, Card, Pill, Bar/BarFill, Slider (rãnh/phần đầy/núm), Switch On/Off/núm, tick/cross, nút Large + Icon × 5 màu (cam/xanh dương/xanh lá/tím/xám) × 3 trạng thái Sprite Swap; Pressed lún 4px + tối hơn, Disabled xám). Runtime: `UiSkinElement` (đọc kit lúc chạy → đổi sprite trong `UiSkin` là mọi màn đổi theo, không dựng lại scene), `UiButtonFeedback` (scale 0.95 + chữ lún 4px, event tĩnh `Clicked` cho 7d), `UiSwitch`, `UiProgressBar`.
- **Một chỗ chung:** mọi builder chỉ gọi `UiFactory` (`Popup`, `CardFrame`, `Pill`, `Button`, `IconButton`, `ProgressBar`, `Slider`, `Switch`, `Skinned`; `Panel`/`Rounded()` = ô nền phẳng tô màu lấy từ kit). `Button(…, Color)` chọn kiểu kit gần màu nhất nên các nút cũ tự thành nút kit. Test `UiKitCentralizationTests` cấm builder khác đọc kit trực tiếp.
- **Đã áp trong 7a (không đổi bố cục):** toàn bộ nút chữ nhật, 8 popup/khung thẻ (Chế độ, Cài đặt, Xác nhận, Tạm dừng, Hồi sinh, Game Over, Kết quả run, Bảng tỷ lệ), slider Cài đặt. Ô chọn ngôn ngữ + công tắc "Hiện mục tiêu ải" tạm dùng `FlatButton` (đổi màu lúc chạy) → thành `UiSwitch`/nút chọn ở 7b. HUD/thẻ Shop/Gacha/pity bar vẫn ô phẳng cũ → 7b/7c.
- **Công cụ:** `Poinpy/Debug/UI Kit Preview` (dựng + mở `Scenes/Debug/UiKitPreview.unity`: popup, nút Large/Icon 3 trạng thái × 5 màu, công tắc, slider, thẻ, pill, ô phẳng, thanh, icon); `Poinpy/Build/Rebuild All UI` (kit + Hub + Game UI + Tutorial + Preview; batch `-executeMethod Poinpy.Editor.Build.UiRebuild.RebuildBatch`).
- Test mới: `UiSkinAssetTests`, `UiSkinPainterTests`, `UiKitComponentTests`, `UiKitCentralizationTests` (+26). Layout test cũ + 66 PlayMode vẫn pass.
- **Chỉnh kit sau test tay 7a (2026-12-06):**
  1. Popup: `UiFactory.PopupInset` = viền kem 9px + lề trong 36px; `UiFactory.PopupText(...)` = chữ nội dung tự xuống dòng, chừa lề hai bên.
  2. Nút icon – **quy tắc ghi trong `UiFactory`**: icon của gói có khung sẵn (`UI_Icon_Play/Pause/Home/Video/Settings` = `UI_Button_xx`) → `UiFactory.PackButton` dùng thẳng làm nút (Normal = màu gốc, Pressed = tối 15% + scale 0.95, Disabled = tint xám), **không bọc khung kit**; icon trơn (Coin/Star/tick…) → `UiFactory.IconButton` = nút kit + icon cỡ `IconFill` = 60%.
  3. `UiSkinPainter.PressedDarken` 0.88 → 0.75 (Pressed tối thêm ~15%, giữ lún 4px); test `PressedButton_IsAtLeast15PercentDarkerThanNormal_ForEveryStyle`.
  - Màn `UI Kit Preview` cập nhật: popup có chữ dài tự xuống dòng, 2 mục nút icon (có khung / trơn).

### 7b – Áp UI kit: Hub, Shop, Tủ đồ, Gacha, Cài đặt, Tutorial Hub, Toast/Confirm
- Icon bottom bar/top bar từ gói, thẻ Shop/Tủ đồ, nút Gacha + pity bar, slider/toggle skin.
- **Đã làm (2026-12-06), không đổi logic:**
  - Top bar Hub: xu/huy hiệu = `Pill`; nút Cài đặt = `PackButton` (icon gói đã có khung). Bottom bar: Gacha/Shop/Tủ đồ/Xếp hạng = nút kit + icon trơn ~74px trên, nhãn dưới (role mới trong `sprite_roles.csv`: `UI_Icon_Gacha` = mystery_box, `UI_Icon_Shop` = coin, `UI_Icon_Wardrobe` = head_classic, `UI_Icon_Ranking` = crown); Play vẫn nút cam chữ lớn.
  - Khung buff (Home/Tủ đồ), nhãn giá Shop, ô trạng thái Tủ đồ, toast, hàng bảng tỷ lệ = `Pill`; pity bar = `Bar` + `BarFill` (ẩn phần đầy khi 0 lượt); nút x1/x10 = nút kit (nội dung trong một con `Content`, hàng giá = `Pill`); bảng tỷ lệ chừa lề ≥ 45px.
  - Cài đặt: ô ngôn ngữ = nút kit, **ô đang chọn = cam + viền trắng + chữ trắng, ô còn lại = xám + chữ nhạt** (đổi kiểu lúc chạy qua `UiSkinElement`); "Hiện mục tiêu ải" = `UiSwitch` (+ `Button` để bấm; `autoToggle` tắt, `SettingsPopup` lái trạng thái). Bỏ chữ Bật/Tắt cạnh công tắc.
  - Tutorial Hub: thẻ bài = `Card` (+ phản hồi nhấn), ô số = mặt nút kit tím (`UiFactory.Badge`), dấu hoàn thành = huy hiệu xanh lá + tick kit.
  - Shop/Tủ đồ: ô skin vẫn `RarityFrame` + vòng chọn trắng 8px (đã nổi rõ); giữ nguyên bố cục.
  - Hàm mới trong `UiFactory`: `PackButton`, `ButtonBase`, `Badge`, `PopupText`; `EditorSerialized.SetBool`; `UiSwitch.autoToggle`.
  - Test: EditMode 655 + PlayMode 66 pass (gồm `SettingsFlowTests`, `GachaLayoutTests`, `HubLayoutTests`); `UiKitCentralizationTests` thêm các hàm mới.
- **Test tay:** mọi màn Hub đúng thẩm mỹ ở 9:16 / 9:19.5 / 9:20 / 3:4; tiếng Anh không tràn; Back/Esc như cũ; mua/quay/trang bị vẫn chạy.
- **Chỉnh sau test tay 7b (2026-12-06):**
  1. **Quy tắc icon trên nút chữ** (ghi trong `UiFactory`, code ở `UiIconRules`): khung icon phải KHÁC màu nút – trùng (vd. icon Play khung cam trên nút cam) → bỏ icon, nút chữ trơn, có `LogWarning`; icon trơn không khung không bao giờ trùng. Bảng màu khung icon gói: Play/Pause = cam, Home = xanh dương, Video/Cài đặt = tím.
  2. "Chơi lại" **không có icon ↻ trong gói** (đã xem UI_Button_01..25) → nút không icon. Quy tắc 2: trong một popup **hoặc mọi nút có icon hoặc không nút nào** → Tạm dừng / Hồi sinh / Game Over / Kết quả run hiện **không nút nào có icon** (muốn có icon thì phải có đủ icon ↻ cho cả nhóm). Test `UiIconRulesTests` giữ quy tắc.
  3. Icon UI import **Bilinear**: `ArtImportRules.IsUiSprite` = thư mục UI (`UI_Buttons`, `HUD`, `Joystick`, `Gacha_Shop`, `Popups`, `Menus`, `Panels`, `Icons`, `Extra_v1/UI_Icons`) hoặc file có role `UI_Icon_*` (vương miện, hộp bí ẩn, xu Shop trong thư mục vật phẩm). Pixel-art thế giới (quái, quả, tile, skin, VFX) giữ Point. Postprocessor `Version` 2 → Unity tự reimport.
  4. Gacha: bỏ Pill ở nút x1/x10 – giá (icon xu + số) nằm thẳng trên mặt nút, dưới dòng "Quay x1/x10", căn giữa, lề trên 22px; thiếu xu vẫn mờ + giá đỏ.

### 7c – Áp UI kit trong trận + Cài đặt trong Tạm dừng (Q13 cũ)
- HUD, Pause (+Cài đặt), Hồi sinh (vòng đếm ngược), Chọn buff, Game Over, Kết quả run, banner, thanh độ cao, Tutorial overlay. `SettingsUiBuilder` dùng chung.
- Test: PlayMode mở Pause → Cài đặt → đổi ngôn ngữ → đóng → Tiếp tục (timeScale đúng); Back thứ tự đúng.
- **Test tay:** HUD đọc rõ khi bay nhanh; Pause/Cài đặt/Back không kẹt; đổi ngôn ngữ trong trận cập nhật HUD ngay.

### 7d – Âm thanh lõi
- Mixer, `AudioManager`, `SfxLibrary`/`MusicLibrary`, `VolumeMath`, `AudioEventBridge`, event mới, nhạc theo scene/biome/boss, snapshot Paused, placeholder generator, import rules, `AUDIO_CREDITS.md`.
- Test: `VolumeMathTests`, cooldown/giới hạn tiếng, library đủ mọi `SfxId`; PlayMode: Boot có 1 AudioManager, đổi scene không nhân đôi, volume 0 → mixer −80 dB.
- **Test tay:** kéo slider nghe đổi ngay, khởi động lại vẫn giữ; nhạc không đứt khi chuyển ải; tiếng coin dồn không chói; Pause nhạc nhỏ lại.

### 7e – Juice gameplay 1 (người chơi)
- `FeelConfig`, `VfxPool`, squash/stretch, bụi phóng/đáp/dậm, VFX quả/coin/dẫm, coin bay về HUD, combo nảy, hit-stop (`TimeScaleService` ưu tiên), Cinemachine Impulse + toggle Rung; sửa logic camera đọc vị trí trước rung.
- Test: `TimeScaleService` ưu tiên (thuần); PlayMode rung không làm chết oan / không lệch FallDeathLine; bot tutorial vẫn qua.
- **Test tay:** cảm giác phóng/đáp "đã" nhưng không rối; hit-stop không làm mất cú kéo; rung tắt được.
- **Đã làm (2026-12-07):**
  - `FeelConfig` mở rộng (squash, hit-stop, rung, hạt, chữ nổi, coin bay) – mọi số liệu ở một chỗ, chỉnh trong `Data/Resources/FeelConfig.asset` không cần build.
  - **Squash & stretch** (`PlayerFeel`, lò xo `SquashSpring`): nén dần theo lực kéo, kéo dài khi phóng (trục theo hướng phóng ngang/dọc) và dậm, bẹp rồi bật lại khi đáp (độ bẹp theo tốc độ rơi `FallSpeedTracker`). Chỉ đổi `localScale` của child `Visual` (chân là gốc nên không trượt); collider/rigidbody/scale root nguyên vẹn (test chứng minh).
  - **Hạt** (`VfxPool` + `FeelDirector`, sprite vẽ bằng code `VfxSprites`, không phụ thuộc art): bụi phóng đất / vòng nhỏ phóng không / bụi đáp (nhiều theo tốc độ rơi) / dậm (bụi lớn + vòng sóng) / dẫm quái (khói tím + sao + vòng) / ăn quả (hạt theo màu quả `FruitColors`) / nhặt coin. Chất lượng Thấp: tắt sao + vòng, giảm nửa hạt (`VfxQuality`; map đủ 3 mức ở 7g).
  - **Coin bay** (`CoinFlyLayer`): Bezier ~0.4s từ chỗ nhặt tới icon xu HUD, tới nơi icon nảy (`HudView.PunchCoinIcon`); tối đa `coinFlyMax` coin bay cùng lúc, coin thừa gộp (chỉ nảy icon). Số xu HUD vẫn cộng ngay (chưa làm đếm số chạy).
  - **Hit-stop** trong `TimeScaleService` (`TimeScaleRules`: Tạm dừng > hit-stop > slow-mo; `HitStopTimer` đo thời gian thật, driver ẩn sống qua scene): dẫm 60ms **chỉ lần đầu của chuỗi chưa chạm đất** (`StompChain`, reset khi `PlayerImpact`/hồi sinh/sang ải), chết trúng đòn 120ms; rơi vực / hết giờ không hit-stop. Đồng hồ Speed Rush dùng `unscaledDeltaTime` nên không bị ảnh hưởng (test).
  - **Rung camera**: KHÔNG dùng CinemachineImpulse (Impulse ghi vào transform camera → `FallDeathLine`/boss đọc `Camera.main` sẽ thấy vị trí rung). `CameraShake` cộng offset vào camera **chỉ trong khoảng render** (`beginCameraRendering`…`endCameraRendering`) rồi trả đúng vị trí đã lưu → mọi logic (Update/LateUpdate) luôn đọc vị trí không rung. Kiểu "trauma" (`ShakeTrauma`): dẫm nhẹ 0.25 < dậm 0.5 < chết 0.8; boss tung chiêu 0.3; đáp rất mạnh 0.15. Chết do rơi vực/hết giờ: không rung. Công tắc **"Rung màn hình"** (Hub + Tạm dừng, dùng chung `SettingsUiBuilder`), mặc định bật, lưu `SaveSettings.screenShake`.
  - Chữ nổi điểm/combo đã có từ trước → thêm hiệu ứng bật to (pop) rồi bay; điểm quả tô theo màu quả; số liệu lấy từ `FeelConfig`.
  - Sự kiện mới: `GameEvents.PlayerImpact(feet, fallSpeed, fromDive)`, `GameEvents.BossSkillFired`; `PlayerDive.Impacted`; `PlayerLauncher.AimStrength` / `LastLaunchVelocity`.
  - Debug: menu `Poinpy/Debug/Set Stage Timer To 12s` (đang Play ở ải Speed Rush → đồng hồ còn 12s để xem cảnh báo ≤ 10s).
  - Scene: `FeelDirector` (gốc scene "Feel", tự tạo VfxPool + gắn CameraShake vào camera + PlayerFeel vào player) và `CoinFlyLayer` thêm bởi `GameUiBuilder` (cả Game lẫn Tutorial) → chạy `Poinpy/Build/Rebuild All UI`.
  - Test: `FeelLogicTests` (EditMode, 20+ ca thuần) + PlayMode `RunSmokeTests.Feel.cs` (rung chỉ ở render / không chết oan ở vạch rơi vực / boss không lệch / công tắc tắt; hit-stop không đụng đồng hồ Speed Rush + thứ tự ưu tiên; chuỗi dẫm; chết hit-stop, rơi vực không; chất lượng Thấp; squash chỉ đổi Visual; ngắm nén theo lực; coin bay + gộp) + `Settings_ScreenShakeToggle_Persists`.

### 7f – Juice 2: thế giới, chuyển cảnh, Hub
- Checkpoint, khiên, chết/hồi sinh, Portal + iris wipe, boss impact, vignette; Hub hạt theo độ hiếm + props + nhún skin.
- **Test tay:** chuyển ải mượt, không thấy màn được dựng; hạt sảnh đổi theo skin; FPS Editor ổn.
- **Sửa lỗi 7e (test tay 2026-12-07):** Console báo `Script error: OnPreCull/OnPostRender – The message may not have any parameters`. Nguyên nhân: `CameraShake` có method tên `OnPreCull(Camera)`/`OnPostRender(Camera)` (đăng ký vào `Camera.onPreCull/onPostRender`) – Unity coi tên đó là message MonoBehaviour và cấm tham số; URP cũng không gọi các message này. Đã **bỏ hẳn** hai method + hai đăng ký; rung chỉ đi qua `RenderPipelineManager.beginCameraRendering` (cộng offset) / `endCameraRendering` (trả đúng vị trí đã lưu); logic vẫn đọc vị trí camera không rung. Test: EditMode `Juice7fTests` (reflection: không MonoBehaviour nào có message Unity sai chữ ký / dùng OnPreCull/OnPreRender/OnPostRender; `CameraShake` chỉ có `OnBeginSrp/OnEndSrp`), PlayMode `EnterPlay_NoErrorLogs_ShakeRunsThroughUrp` (pipeline URP thật, rung ra hình qua `Camera.Render()` công khai, 0 log lỗi) + test rung cũ.
- **Đã làm (2026-12-07):** mọi số liệu mới ở `FeelConfig` (nhóm Chuyển cảnh / Chết / Khiên-Hồi sinh / Portal / Chọn buff / Sảnh / Roll-up xu).
  - **Số xu HUD đếm chạy** (`CoinRollup` thuần + `HudView`): tăng → chờ `coinRollDelaySeconds` (≈ coin bay) rồi đếm lên trong `coinRollSeconds`; giảm/không có icon đích → nhảy thẳng. Số thật (save/điểm) vẫn cộng ngay.
  - **Chuyển cảnh thống nhất** (`SceneTransition`): hai tấm màn tím có viền kem trượt từ hai bên vào giữa rồi mở ra, mỗi chiều `wipeSeconds` = 0.2s (~0.4s/lần), chặn chạm chỉ lúc còn che. `SceneLoader.Load` (Hub ↔ Game ↔ Tutorial) đóng màn → load → mở; `ScreenFader` (giữa các ải, hồi sinh Tutorial) uỷ quyền vào đây nên cùng một kiểu (tham số giây cũ bị bỏ qua, dùng `wipeSeconds`). Bàn giao: sau khi load, 2 frame cho Director của scene "nhận" màn (`SetBlack` ở `RunDirector`/`TutorialDirector`) – không ai nhận thì tự mở → không thấy ải dựng dở. Sống qua scene, tự tạo lúc chạy (không cần dựng scene).
  - **Chết**: chớp trắng `deathFlashSeconds` + vignette đỏ `deathVignetteSeconds` (`ScreenFxLayer`, Canvas Overlay tự tạo bởi `FeelDirector`, thời gian thật); rơi vực/hết giờ chỉ vignette (không chớp, không rung, không hit-stop – như 7e).
  - **Khiên vỡ**: mảnh vỡ xanh + vòng sóng (Thấp: bớt hạt, bỏ vòng) + rung nhẹ; tiếng `ShieldBreak` đã có từ 7d (`AudioEventBridge`). **Hồi sinh**: vòng sáng nở + cột sao bay lên; nhấp nháy bất tử giữ nguyên (`PlayerLife`).
  - **Portal**: `PortalSwirl` (8 chấm xoáy xoắn ốc vào tâm, nhanh gấp 2.5 khi đã chạm; Thấp: không tạo) gắn mỗi ải; chạm → nổ sao + vòng sáng, hình player (`PlayerFeel.SetPull`, chỉ child Visual) bị hút vào tâm + xoay + thu nhỏ trong `portalPullSeconds`; `RunDirector` chờ đúng thời gian đó (thời gian thật) rồi mới mở chọn buff / chốt thắng run (**hệ quả: chốt thắng run trễ ~0.4s** – test `Save_DuringTests…` đổi sang chờ chốt).
  - **Chọn buff**: thẻ chọn phóng `buffPickScale` + sáng lên, 2 thẻ kia mờ về `buffDimAlpha`; `RunDirector` nhận lựa chọn sau `buffPickSeconds` (0.25s).
  - **Sảnh**: `HubSceneBuilder` đặt props Khu Vườn cố định (cây hồng/cây xanh sau bệ, 2 bụi, 3 cụm hoa từ `Tiles_Environment/Props`, nhóm `HubProps`) + `HubAmbience` (mây trôi chậm + hạt lấp lánh vẽ bằng code); nhân vật giữa sảnh dùng Animator idle sẵn có (test kiểm sprite đổi theo thời gian). Khung buff Home thu gọn theo số dòng (`SkinBuffPanel.collapseToContent`, giữ mép trên sát bảng tên): "Không có buff" chỉ cao 1 dòng; Tủ đồ giữ nguyên.
  - **Chất lượng Thấp** tắt mây + hạt sảnh + xoáy Portal + vòng sóng/sao; map đủ 3 mức ở 7g.
  - **Chưa làm** (không có trong yêu cầu phiên này, để dành): Checkpoint cờ bật + burst, boss impact bụi, hạt sảnh theo độ hiếm skin, Poinpy nhún khi đổi skin, zoom nhẹ trước fade Portal.
  - Test: EditMode 760 (+8 `Juice7fTests`) · PlayMode 87 (+8: URP/không lỗi, wipe, chết, khiên/hồi sinh, Portal, roll-up xu, chọn buff, Hub props/mây/idle/khung buff/Thấp) pass, 0 `error CS`, 0 `Script error`. Dựng lại scene: `Poinpy/Build/Rebuild All UI` (Hub thêm props + `HubAmbience` + `collapseToContent`).

### 7g – Chất lượng đồ hoạ + Tutorial (TutorialWorldFx, khung dừng cảnh báo bẫy)
- `GraphicsQualityService` + mục Cài đặt; `TutorialWorldFx`; khung dừng bước Bẫy.
- Test: map chất lượng (thuần), bot FTUE qua cả khung dừng, chuyển chất lượng không lỗi.
- **Test tay:** Thấp/Vừa/Cao khác nhau thấy được; khung dừng bẫy rõ mà không phiền; Replay hành vi đúng Q19.
- **Đã làm (2026-12-08):**
  - **Chất lượng đồ hoạ (Q3)**: `GraphicsQuality` (logic thuần: Thấp 30 fps / Vừa 60 / Cao 60; hạt chính 25% / 50% / 100%; hạt phụ tắt ở Thấp) + `GraphicsQualityService` (áp `Application.targetFrameRate`, `vSyncCount = 0`; gọi ở `Bootstrap` và khi đổi trong Cài đặt; event `Changed`). Số liệu ở `FeelConfig` (nhóm "Chất lượng đồ hoạ"). **Mặc định Vừa**; save v1 → v2 (`SaveMigrator`) đưa `graphicsQuality` của mọi save cũ về Vừa (trước đó mặc định 2 và chưa có UI chọn); giá trị lạ trong save → Vừa. Không đổi `QualitySettings` level (6 mức của project không khác gì với 2D/URP). Đổi giữa trận có hiệu lực ngay: `VfxQuality`/`FeelDirector`/`HubAmbience` đọc mức mỗi lần dùng, `PortalSwirl` tự ẩn/hiện, `FeelDirector` gắn xoáy khi nâng từ Thấp.
  - **Cài đặt**: hàng "Đồ hoạ" 3 nút Thấp/Vừa/Cao (nút chọn cam + viền trắng như ngôn ngữ), dùng chung Hub + Tạm dừng. Popup giờ gồm tiêu đề cố định + vùng cuộn + nút Đóng cố định; `ScrollablePopupFitter` (+ `PopupFit` thuần) cho thẻ ≤ 92% chiều cao canvas, nội dung dài hơn thì cuộn. Đã kiểm 9:16, 9:19.5, 9:20, 3:4 × vi/en bằng test.
  - **Khung dừng cảnh báo bẫy (Q19)**: đầu bước Bẫy, mọi chế độ (Ftue/Lesson/Replay), `TimeScaleService.BeginPrompt` đặt timeScale = `tutorialPromptTimeScale` (0.05) trong `tutorialHazardWarnSeconds` (1.0 s thật). Ưu tiên: Tạm dừng > hit-stop > khung dừng > slow-mo ngắm (`TimeScaleRules`). Chạm màn hình để bỏ qua; hết bước / chết / thoát cũng trả tốc độ.
  - **`TutorialWorldFx`**: `TUT_Hazard_Warning` nhấp trên từng bẫy suốt bước Bẫy (bám bẫy di động), `TUT_Fruit_Collect` khi ăn quả, `TUT_Stage_Clear` khi chạm Cổng; chạy theo thời gian thật (vẫn nhấp khi game gần đứng). Là hiệu ứng hướng dẫn nên KHÔNG tắt theo chất lượng. Dựng bởi `TutorialSceneBuilder` (strip nạp bằng code, `Rebuild All UI`).
  - **Debug**: `Poinpy/Debug/Unlock All Skins (test save)` và `Poinpy/Debug/Equip Legendary Skin (test shield break)` – chỉ tự chạy khi đang Play với save test; save thật thì hỏi xác nhận + sao lưu `save.json.debug.bak` trước.
  - **Sửa lỗi gốc phát hiện khi chạy lại test**: `ScreenFxLayer.Fade` tắt ảnh nhưng để lại alpha của frame cuối (≈0.002) → alpha về 0 hẳn. Test `FallLine_…` chờ camera dừng hẳn rồi mới đo (damping theo thời gian thật; giờ có giới hạn 60 fps nên 10 frame dài hơn trước).
  - **Chưa làm (không có trong yêu cầu 7g):** tắt trail + parallax lớp xa ở Thấp (kế hoạch Q12 cũ có nhắc; hiện chưa có trail nào, parallax chưa tách mức).
  - Test: EditMode 773 (+13 `GraphicsQualityTests`) · PlayMode 92 (+5: khung dừng bẫy Ftue, `TutorialWorldFx`, Lesson+Replay giữ khung dừng, đổi chất lượng/persist, Cài đặt vừa màn mọi tỉ lệ) pass, 0 `error CS`. Dựng lại scene: `Poinpy/Build/Rebuild All UI`.

### 7h – Nội dung & art: Flower/Bird, dọn viền boss, art khiên, icon buff
- Prefab + gán biome; `Clean Boss Edges` + contact sheet; sprite khiên/buff theo duyệt.
- **Test tay:** 2 quái mới dẫm/chết đúng; boss không còn viền lem; icon buff dễ hiểu.
- **Sửa lỗi test tay 7g (2026-12-08):**
  1. Cài đặt lần mở ĐẦU vùng cuộn co ~100px (Hub + Tạm dừng): `ScrollablePopupFitter` hỏi layout system lúc `OnEnable` – lúc đó nó chưa chạy nên nội dung còn 100px mặc định (test cũ gọi `Fit()` bằng tay nên không thấy). Nay tính chiều cao từ các hàng (đệm + hàng + khe), gán thẳng `content.sizeDelta`, và tự tính lại mỗi frame khi canvas/nội dung/vùng nhìn lệch. Test: `Settings_FirstOpenRightAfterHubLoad_HasRealViewport`, kiểm lần mở đầu trong test Pause (`SettingsLayoutAssert`); cả hai fail đúng 100px trước khi sửa.
  2. Khung "Không có buff" vẫn 280px: `SkinBuffPanel` hỏi layout lúc khung còn tắt → 0 → bỏ qua. Nay tự tính (đệm + dòng + khe). Test kiểm ngay lúc load Hub (< 150px).
  3. Mây: sprite mây pixel-art vẽ bằng code (`VfxSprites.PixelCloud`, Point, 2 kiểu; gói không có sprite mây), ~3.5×1.25u, alpha 0.5, dải cao theo camera (`FeelConfig.hubCloudScale/Alpha/Band`) – trên đầu nhân vật, dưới thanh trên cùng.
- **Đã làm 7h (2026-12-08):**
  - **Quái mới (Q13):** `EnemyBehavior {Patrol, Flyer, Stationary}`; **Flower** = `StationaryEnemy` (kinematic, đứng yên, Idle, dẫm được) ở Khu Vườn (Slime/Snail/Flower); **Bird** = `FlyingEnemy` + `useBirdStats` ở Băng Tuyết (Bat/Ghost/Bird). `GameBalance`: `birdSpeed` 1.8, `birdWaveAmplitude` 0.35 (Bat 1.2/0.5), `stationaryExtraLandingCells` 1 – số khởi đầu, chỉnh sau test tay.
  - **Sinh map:** `EnemyRules.Assign` (lượt 3 của `SpawnResolver`) gán `Tag`/`Behavior` cho mọi quái bằng đúng công thức của `StageBuilder.Pick`; Flower ở đoạn platform sau khi đặt còn < `safeLandingCells` + 1 ô trống → đổi sang quái khác của biome (không có thì bỏ). `StageLayoutValidator` thêm kiểm "quái đứng yên chặn platform". `RunDirector`/preview/`GameSceneBuilder` nạp `BiomeConfig.EnemyBehaviors()`. `EnemyBehaviors` rỗng (Tutorial, test cũ) = hành vi cũ.
  - **Dọn viền boss (Q16):** `Poinpy/Art/Clean Boss Edges` (`EdgeCleanup` thuần): alpha < 48 → 0, cụm rời < 16px xoá, TRỪ cụm quyết định hình chữ nhật đặc (nên hitbox y nguyên). 12 PNG Bat_King + Lava_Golem ghi đè (giữ `.meta`), gốc ở `ArtSource~/BossOriginal/` (chạy lại luôn từ bản gốc). Test so bounds từng frame với bản gốc + collider frame Idle đầu.
  - **Icon buff + khiên (Q15):** 43 ứng viên đánh số (`IconCandidates`); lựa chọn MẶC ĐỊNH ở MỘT chỗ `Assets/_Project/Scripts/Editor/Art/IconChoices.csv` (cột `candidate`): LaunchHeight 12 cánh · FruitMagnet 5 nam châm · ExtraLife 20 tim · ExtraLaunch 13 sao bứt tốc · CoinBonus 8 xu · RopeRange 15 phao · Shield 14 (giữ ITM_R2_C7). Đổi số rồi chạy `Poinpy/Art/Apply Icon Choices` (gán 6 buff + dựng lại chip khiên HUD). Sheet: `docs/contact_sheets/7h_icon_candidates.png`, `7h_icon_choices.png`, `7h_boss_edges_before_after.png` (`Poinpy/Art/Build Icon Choice Sheets`). Bong bóng khiên trong trận vẫn vẽ bằng code.
  - Test: EditMode 796 (+23: `EnemyBehaviorTests`, `ArtCleanupAndChoicesTests`) · PlayMode 96 (+4: Flower/Bird/biome, lần mở đầu Cài đặt) pass, 0 `error CS`. Thứ tự dựng: Gameplay Prefabs → Run Data → Clean Boss Edges → Apply Icon Choices → Rebuild All UI.

### 7i – Bảng xếp hạng + Thành tựu
- `LocalLeaderboard`, `PlayerStats`, `AchievementTracker`, SO thành tựu (theo Q10), màn 2 tab, chấm đỏ Hub, popup trong trận, "Kỷ lục mới!".
- Test: EditMode đủ logic + migrate save; PlayMode chơi run → có dòng xếp hạng, thành tựu first_run mở, nhận thưởng cộng xu đúng 1 lần.
- **Test tay:** popup thành tựu không che HUD/không chặn thao tác; danh sách cuộn mượt; tiếng Anh đủ.

### 7h+ – Sửa Bird/Flower/outline quái (2026-12-08)
- (a) Bird tô màu băng, (b) Flower màu nguy hiểm + idle nhún (`StationaryEnemy.BobScale`), hoa trang trí nhạt đi (`DecorTone`/`ColorDominance`/`TileRecolor.DecorSprite`) + quy tắc/validator (`DecorEnemyValidator`), (c) outline + idle cho mọi quái (`EnemyArtPainter`, `EnemyVariantBuilder`, override controller `EnemyVar_*`).
- 2 PlayMode fail ở lần chạy trước (`Ftue_FlyPastHazardZone_StillReachesPortalBuffAndHub`, `Ftue_FullRun_ByBot` báo không có TutorialDirector) **không tái hiện**: chạy riêng 14/14 pass, chạy đủ bộ 103/103 pass. Tutorial dùng chunk cố định, không đi qua `EnemyRules`/`DecorTone`; nhiều khả năng lần đó chạy trên scene/prefab đang dựng dở khi phiên bị ngắt. Chưa tìm được nguyên nhân gốc khác – nếu còn fail ngẫu nhiên, nghi bot phụ thuộc thời gian (`TutorialBot`).
- Test: EditMode 845 · PlayMode 103 pass, 0 `error CS`.

### 7i – ✅ (2026-12-08, test tay OK)
- Code: `PlayerStats`, `LeaderboardEntry`, `LocalLeaderboard`, `AchievementService/Tracker/Table/RunRecorder`, `Achievements.csv`, `RankingScreen` + row view, `AchievementPopupLayer`, `HubRankingUiBuilder`, save migrate, nối vào `GameFlowController.Settle`, "Kỷ lục mới!" ở Game Over/Run Complete.
- **Q10 đã duyệt:** bảng thưởng trong `Achievements.csv` giữ nguyên, tổng 7.700 xu / 14 mục. Kiểm tra skin: game có đúng 8 skin nhưng chỉ 1 Legendary (Golden_King) → "sở hữu 8" bắt buộc Legendary, nên **hạ threshold `collector` 8 → 7** (thưởng 2.000 giữ nguyên; mô tả "Sở hữu 7 skin" / "Own 7 skins").
- Chấm đỏ Hub (`HubController.RefreshRankingDot`, nghe `SaveSystem.Changed`): PlayMode `Achievements_ListAll14_...` kiểm hiện khi có thưởng chưa nhận, tắt sau khi nhận. Popup `AchievementPopupLayer` (canvas riêng, không raycast) không chặn chơi.
- Thêm: menu `Poinpy/Debug/Grant achievement progress (test save)` (`AchievementDebugMenu`, dùng chung bảo vệ save thật), EditMode `RankingLayoutTests` (4 tỉ lệ 9:16/9:19.5/9:20/3:4, dòng thành tựu chữ dài vi + en) và `AchievementTableAssetTests` (tổng 7.700, collector không cần Legendary).

#### Chỉnh sau test tay 7i (2026-12-08)
1. Dòng run vừa chơi: bỏ nền vàng (chữ vàng/xanh trên vàng không đọc được) → nền tối như dòng khác + **viền vàng nhấp nhẹ** (ô vàng bo góc + Pill tối thụt 5px) + nhãn "Vừa chơi" là **pill vàng đặc, chữ tím đậm**.
2. Đơn vị độ cao `u` → **`m`** (chân màn Xếp hạng vi/en, mô tả thành tựu `height_300`, cửa sổ Stage Preview).
3. Tab chưa chọn = **tím** của kit (xám chỉ cho Disabled thật).
4. Bảng 1–9 run: dòng gợi ý nhạt "Chơi thêm để lấp đầy bảng!" cuối danh sách (`rank.more`).

### 7j – AdMob (mock + adapter) ✅ (2026-12-08, chờ test tay)
- **Chưa import SDK** (chưa có máy Android; tránh EDM/Gradle) → cài SDK dời sang Phase 8 (checklist ở ROADMAP).
- `IAdService` (Rewarded + Interstitial; `IsRewardedReady`, `LoadRewarded`, `ShowRewarded(onRewarded,onFailed)`) thay `IRewardedAdService`; `MockAdService` (đổi tên từ `FakeRewardedAd`, giữ GUID) 5 chế độ qua `Poinpy/Debug/Ad Mode/*` (lưu EditorPrefs, có dấu tick): Luôn thành công · Luôn thất bại · Chưa sẵn sàng · Đóng giữa chừng (không thưởng) · Trễ 3s. `AdMobAdService` trong `#if POINPY_ADMOB` (mặc định TẮT; **chưa từng biên dịch** – dựa API plugin v8/9, đối chiếu khi bật). `AdServiceFactory`: thiết bị + define → AdMob, còn lại → Mock. `AdConfig` SO (`Data/Resources/AdConfig.asset`, menu `Poinpy/Build/Ad Config`): ID test Google (Rewarded `…/5224354917`, Interstitial `…/1033173712`, App ID `…~3347511713`), ID thật để trống; `useTestIds` tắt + ID thật trống → không có quảng cáo (không rơi về ID test).
- Chỗ dùng quảng cáo theo GDD: chỉ **bảng Hồi sinh** (rơi/chết) và **hết giờ Speed Rush** (cùng bảng) – #23/#18. Interstitial: GDD chưa có vị trí → API có sẵn, chưa nối.
- Q12: chưa sẵn sàng → nút Hồi sinh mờ + "Chưa có quảng cáo" (`revive.noad`), tự sáng lại khi sẵn sàng, đếm ngược vẫn chạy; lỗi/đóng giữa chừng → về bảng, `adRevivesUsed` chỉ tăng khi xem đủ. Đang xem: đếm ngược tạm dừng (như cũ).
- **Vòng đếm ngược** (hoãn từ 7c): vòng vàng `RevivePanel.countdownRing` (Image Filled Radial360, sprite `VfxSprites.Ring`) rút dần quanh số.
- Q11 UMP/GDPR: để Phase 8 (TODO trong `AdMobAdService` + ROADMAP).
- Test: EditMode `AdConfigTests` (asset ID test, ID thật trống không rơi về test, mock NotReady/Fail); PlayMode `RunSmokeTests.Ads7j` (NotReady: nút mờ + đếm ngược chạy + sáng lại; Fail/CloseEarly: không thưởng, không mất lượt, sau đó thành công vẫn hồi sinh; Delay3s) + 3 khẳng định mới ở `HubFlowTests`. EditMode 854 · PlayMode 106 pass, 0 `error CS`.
- **Test tay (Editor):** từng chế độ qua menu debug; (sau khi import plugin) quảng cáo placeholder Editor chạy, không lỗi compile khi bỏ define.

**Xong Phase 7 khi:** mọi màn dùng UI kit mới, có nhạc + SFX theo 2 slider, juice §4 hoạt động và tắt rung được, 3 mức chất lượng, Cài đặt trong Pause, 8 quái, boss sạch viền, Xếp hạng + Thành tựu chạy, AdMob compile được sau define với test ID; test tự động pass; người dùng xác nhận checklist test tay.

## 7. Câu hỏi cần quyết định
| # | Câu hỏi | Lựa chọn | Mặc định đề xuất | **Chốt 2026-12-06** |
|---|---|---|---|---|
| Q1 | Nguồn khung popup/nút (gói không có bản sạch chữ) | (a) Editor sinh 9-slice bằng code theo palette mockup; (b) cắt từ mockup (mờ, phải tẩy chữ); (c) bạn cung cấp/mua UI kit | **(a)** | ✔ (a) dùng mặc định |
| Q2 | Phong cách UI kit | (a) giữ tông tím đậm + cam hiện tại, thêm viền kem + bóng đáy; (b) pastel hồng-tím như mockup; nét pixel (Point) hay mượt (Bilinear) | **(a), mượt** (chữ TMP mượt, đỡ lệch với nhân vật pixel) | ✔ (a), mượt – dùng mặc định |
| Q3 | Chất lượng đồ hoạ làm gì | Thấp = 30fps, tắt hạt phụ/trail/parallax xa · Vừa = 60fps, hạt 50% · Cao = 60fps đủ | **Như bên trái, mặc định Cao** (đã có trong save) | ✔ 3 mức như đề xuất, **mặc định = Vừa** (không phải Cao). Save cũ chưa từng chỉnh → đưa về Vừa (7g) |
| Q4 | Cài đặt trong Tạm dừng có những mục nào | Âm lượng, ngôn ngữ, chất lượng, rung, hiện mục tiêu ải; "Xem lại hướng dẫn" ẩn hay có (bỏ run) | **Ẩn "Xem lại hướng dẫn"** | ✔ dùng mặc định |
| Q5 | Rung | (a) toggle "Rung màn hình" trong Cài đặt, mặc định bật, không làm rung máy; (b) thêm rung máy (haptic) | **(a)**; haptic để Phase 8 khi có máy | ✔ dùng mặc định |
| Q6 | Nguồn âm thanh | (a) placeholder tự sinh + bạn tải Kenney/OpenGameArt CC0 thay dần; (b) chỉ placeholder tới Phase 8 | **(a)** | ✔ dùng mặc định |
| Q7 | Số bản nhạc | (a) Hub, Gameplay chung, Boss, jingle Thắng/Thua; (b) mỗi biome 1 bản riêng | **(a)**, (b) khi có file | ✔ dùng mặc định |
| Q8 | Hit-stop | Dẫm quái ~60ms, chết ~120ms; hay không dùng | **Dùng**, chỉnh sau test tay | ✔ Có hit-stop. **Dẫm liên tiếp trong combo (không chạm đất giữa các lần dẫm) chỉ hit-stop lần dẫm đầu tiên**; chết vẫn ~120ms |
| Q9 | Bảng xếp hạng cục bộ | (a) 1 bảng top 10 điểm run (ghi biome/skin/ngày) + chỉ số cá nhân; (b) tách theo biome | **(a)** | ✔ dùng mặc định |
| Q10 | Danh sách thành tựu + thưởng xu | Bảng nháp §5.2 (14 mục, 100–2.000 xu) | **Bảng nháp** – xin duyệt số | ✔ **Duyệt 2026-12-08:** giữ nguyên số (tổng 7.700 xu); chỉ hạ `collector` 8 → 7 skin vì chỉ có 1 Legendary |
| Q11 | UMP consent (GDPR) cho AdMob | (a) Phase 8 cùng build; (b) làm khung ở 7j | **(a)** | ✔ dùng mặc định |
| Q12 | Quảng cáo chưa sẵn sàng | Nút mờ "Chưa có quảng cáo", không mất lượt, đếm ngược tiếp | **Như bên trái** | ✔ dùng mặc định |
| Q13 | Gán Flower, Bird | Flower = Khu Vườn (đứng yên trên platform, dẫm được); Bird = Băng Tuyết (bay ngang như Bat) | **Như bên trái** | ✔ dùng mặc định |
| Q14 | Thứ tự Phase | Làm Phase 7 trước Co-op (5/6); hoãn Rope Trail/VFX cứu/buff dây tới sau Phase 5 | **Đồng ý hoãn** | ✔ dùng mặc định |
| Q15 | Art khiên + icon buff | (a) chọn sprite trong gói qua contact sheet, bạn duyệt; (b) giữ tạm | **(a)** | ✔ dùng mặc định |
| Q16 | Dọn viền boss | Ghi đè PNG gốc (giữ `.meta`/GUID, gốc sao lưu `ArtSource~/`) hay tạo bản mới | **Ghi đè + sao lưu** | ✔ dùng mặc định |
| Q17 | Props trang trí sảnh | Vài prop Khu Vườn quanh bệ + mây trôi chậm; hay đổi theo biome mới mở gần nhất | **Prop Khu Vườn cố định** | ✔ dùng mặc định |
| Q18 | Nơi đặt số liệu juice/âm thanh/chất lượng | (a) SO riêng `FeelConfig` (không phải số gameplay); (b) nhóm `feel*` trong `GameBalance` | **(a)** | ✔ dùng mặc định |
| Q19 | Khung dừng cảnh báo bẫy ở Replay/Lesson | Luôn có / chỉ lần FTUE đầu | **Luôn có** (bài Bẫy là để học) | ✔ dùng mặc định |

### 7c – Áp UI kit trong trận + Cài đặt trong Tạm dừng (✅ 2026-12-06)
- **HUD:** xu / điểm / nhãn ải / đồng hồ / combo / lượt phóng / chip buff + khiên = `Pill` (kích thước + vị trí giữ nguyên → không che thêm vùng chơi, vẫn trong `SafeAreaFitter`); nút Tạm dừng = `PackButton` (icon Pause của gói có khung sẵn: Pressed tối + thu 0.95, Disabled xám khi có popup). Khung đồng hồ cảnh báo ngả đỏ nhấp nháy bằng cách nhân màu lên sprite Pill (hằng trong `HudView`, bỏ 2 field màu cũ). Thanh độ cao giữ như cũ (mảnh 22px, không nằm trong danh sách 7c).
- **Chọn buff:** thẻ = `Card` (+ `UiButtonFeedback`), ô icon = `Pill` tối cho icon màu nổi; bỏ 3 màu tím/xanh/cam của thẻ cũ. **Banner mục tiêu ải** = `Pill` (alpha 0.85 để thấy cảnh phía sau). **Thẻ tutorial** (`InstructionPanel`) = `Popup`.
- **Cài đặt trong Tạm dừng (Q13/Q4):** `SettingsUiBuilder` (mới, dùng chung Hub + Game; tham số `includeReplayTutorial` – trong trận **ẩn "Xem lại hướng dẫn"**). Tạm dừng có thêm nút Cài đặt (xanh lá) → popup Cài đặt vẽ trên bảng Tạm dừng, game vẫn dừng. `PausePanel.CloseSettings()`: Back/Esc đóng Cài đặt trước, lần sau mới Tiếp tục; ẩn Tạm dừng thì Cài đặt tự đóng. `GameFlowController` gọi theo thứ tự đó.
- **Đổi ngôn ngữ trong trận:** `HudView` nhớ ải/combo và dựng lại nhãn "Khu Vườn – Ải n/4" + chữ combo khi `Localization.LanguageChanged` (trước đây chỉ cập nhật khi vào ải mới). Các chữ còn lại đã là `LocalizedText`.
- **Chưa làm (không thuộc danh sách 7c):** vòng đếm ngược Hồi sinh (7j cùng trạng thái quảng cáo), thanh độ cao thành `Bar`.
- Test: EditMode 672 (`UiIconRulesTests`, `ArtImportRulesTests` filter) + PlayMode 67 (`Pause_Settings_LanguageChangeUpdatesHud_BackClosesSettingsFirst_ResumeRestoresTime`) pass, 0 `error CS`.
- **Test tay 7c:** xem cuối câu trả lời phiên (HUD đọc rõ khi bay nhanh; Pause → Cài đặt → Back/Esc; đổi ngôn ngữ cập nhật HUD; thẻ buff, banner, thẻ tutorial; 4 tỉ lệ màn).

### Chỉnh sau test tay 7c (2026-12-07)
1. **Point vs Bilinear (quy tắc ghi ở `docs/ASSET_MAP.md` + `ArtImportRules.UiFolders`):** bỏ `Gacha_Shop` khỏi danh sách Bilinear → máy Gacha, thẻ skin / thẻ gacha / mặt sau thẻ / reveal / Shop_UI đều **Point**. Bilinear chỉ còn cho icon UI nhỏ (nút, coin, vương miện, hộp bí ẩn… = thư mục UI + role `UI_Icon_*`). Postprocessor `Version` 2 → 3 (Unity tự reimport); test `ArtImportRulesTests` thêm 5 ca Gacha_Shop.
2. **Thẻ chọn buff:** tên + mô tả nằm trong `TextBlock` (VerticalLayoutGroup cao bằng thẻ, `MiddleLeft`) → căn GIỮA theo chiều dọc, thẳng hàng với ô icon; mô tả 1 hay 2 dòng đều ở giữa (mô tả cỡ cố định 44, bỏ autosize vì làm sai preferredHeight).
3. **Đồng hồ Speed Rush ≤ 10s** (số liệu ở `FeelConfig`, logic thuần `TimerWarningRules` + test): chữ số **đỏ** (`timerWarnTextColor`); mỗi giây (mỗi lần `StageTimerChanged`) **đập** phóng 1.3x (`timerPulseScale`) rồi thu về trong 0.3s; khung = lớp nền **đỏ đậm** (ô trắng bo góc tô màu – không nhân màu lên Pill tối nữa vì nên mờ) + **viền đỏ** (`Outline`) nhấp nháy 2Hz; **≤ 3s** (`timerUrgentSeconds`): đập 1.45x trong 0.2s, nhấp nháy 4Hz. SFX tích tắc mỗi giây (`TimerTick`, ≤ 3s dùng `TimerTickUrgent`) qua `AudioEventBridge`. PlayMode `SpeedRush_LastSeconds_RedDigitsPulseFrameBlinksAndTicks`.

### 7d – Âm thanh lõi (✅ 2026-12-07)
- **Runtime (`Core/Audio/`):** `AudioManager` (singleton gắn lên GameObject Bootstrap, DontDestroyOnLoad, khởi tạo ở Awake, tạo bằng `AudioManager.Create` trong `Bootstrap.Awake` sau khi có save → áp âm lượng trước khi phát nhạc): 2 kênh nhạc crossfade (cùng bản = không phát lại → nhạc không đứt khi chuyển ải), pool 12 `AudioSource` SFX (cướp nguồn cũ nhất khi hết), `SfxThrottle` (cooldown + giới hạn tiếng cùng id), pitch ngẫu nhiên ±; `VolumeMath.ToDecibels` (1→0 dB, 0.5→−6 dB, 0→−80 dB); `AudioEventBridge` nghe `GameEvents` + `UiButtonFeedback.Clicked` (gameplay không tự gọi âm thanh); `AudioLibrary` SO (tên âm → clip + mixer); `SfxId` (32) / `MusicId` (5) / `SfxCatalog` (nhóm Ui / Gameplay / Stinger, gacha theo độ hiếm, chết theo `DeathCause`) / `MusicRules` / `ComboPitch` (pitch ăn quả +1 bán cung mỗi bậc combo, trần ×2.0).
- **Event mới:** `AimStarted`, `DiveStarted`, `WallBounced`, `RunEnded(won)`, `TimeScaleService.PausedChanged`. Gọi trực tiếp `AudioManager.Play` (null-safe) ở UI: popup mở/đóng (`PopupAnimator`, bỏ qua 0.3s đầu scene + lúc chuyển scene), chọn buff, mua thành công / thiếu xu (Shop, Gacha), máy Gacha lắc/quay, lật thẻ theo độ hiếm.
- **Mixer:** `Audio/Poinpy.mixer` (Master → Music, SFX; expose `MusicVol`, `SfxVol`) do `AudioMixerBuilder` dựng bằng reflection lên API nội bộ `UnityEditor.Audio.AudioMixerController` (Unity không có API công khai; đã chạy trên 2022.3.62f3). Slider Cài đặt → `AudioManager.SetVolumes` **áp mixer ngay khi kéo**, save ghi khi nhả tay/đóng như 4d; nhả slider SFX phát `SliderSample`; Boot áp từ save; `SetFloat` áp lại ở `Start` (tránh bị snapshot ghi đè).
- **Tạm dừng:** nhạc nhân `pausedMusicFactor` (0.35, mượt 0.25s); SFX Gameplay bị cắt + không phát; SFX Ui (cả màn chọn buff/Gacha/nút Pause) và Stinger (chết, hết giờ – game đóng băng ngay sau tiếng này) vẫn phát. Không dùng snapshot mixer (đơn giản hơn, cùng kết quả nghe).
- **Nhạc:** Hub (cả Tutorial), Gameplay chung, Boss (`StageStarted` loại Boss), jingle thắng/thua (`RunEnded`). Thắng/thua = jingle (không thêm SFX riêng để khỏi chồng tiếng).
- **Placeholder (Q6):** `Poinpy/Audio/Build All Audio` sinh WAV chiptune (`PlaceholderSynth`: vuông/răng cưa/sin/tam giác/nhiễu + envelope, có seed) vào `Audio/Placeholder/`, dựng mixer, dựng `AudioLibrary` + `FeelConfig`. Thay file thật: kéo thả vào `AudioLibrary` hoặc đặt `SFX_<Id>*` vào `Audio/Sfx/` (xem `docs/ASSET_MAP.md` – có bảng tên file). Import rule SFX mono/Decompress, nhạc Streaming q0.6 (`AudioImportRules`). Credits: `docs/AUDIO_CREDITS.md`.
- Test: EditMode 730 (`AudioLogicTests`, `TimerWarningRulesTests`, `AudioAssetTests`: dB, cooldown/voices, nhóm SFX, library đủ mọi `SfxId`/`MusicId` có clip, mixer đủ nhóm + tham số, import rule) + PlayMode 70 pass (1 AudioManager qua scene, nhạc Hub/Gameplay đúng + không phát lại khi chuyển ải, slider → mixer −80 dB / −6 dB ngay + áp lại khi Boot, Pause hạ nhạc + dừng SFX gameplay, đồng hồ cảnh báo).
- **Test tay 7d:** xem cuối câu trả lời phiên.
