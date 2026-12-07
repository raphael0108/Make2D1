# ASSET MAP – các gói art và cách đưa vào Unity

## Ba gói art
| Gói | Vai trò | Đưa vào |
|---|---|---|
| `Unity_Ready_Sprites.zip` (53 MB, ~1.870 file) | **Gói chính, v3**: 8 skin Poinpy, 8 quái, 3 boss, quả, tile, props, portal, VFX, HUD, joystick, menu, popup, gacha/shop, strips + manifest | `Assets/Art/Poinpy/` |
| `Poinpy_Unity_Assets_fixed.zip` | Bản cũ hơn của skin. **Chỉ lấy** nội dung `Asset_Pack_v1/` (232 PNG: Animation_Set 168, Effects 36, Items 9, More_Effects 6, Portraits 4, Rarity_Cards 4, UI_Icons 4, Rope_Coop 1) | `Assets/Art/Poinpy/Extra_v1/` – các thư mục con nằm thẳng dưới `Extra_v1/`, **không** lồng thêm cấp `Asset_Pack_v1/` |
| `Poinpy_Tutorial_Asset_Pack.zip` | Panel tutorial, tutorial hub, hand tap/drag, effect fruit/hazard/stage clear, `TutorialProgress.cs` mẫu | `Assets/Art/Poinpy/Tutorial/` (bỏ `Unity/TutorialProgress.cs`, sẽ viết lại trong `_Project`) |

**Không đưa vào Assets** (Unity sẽ import vô ích): `_QA_Previews/`, `_Metadata/`, `_Scripts/`, `_Legacy_Make2D1_Bunny/`, các `Preview_*.gif`. Đặt chúng ở `ArtSource~/` ở gốc repo (thư mục có `~` bị Unity bỏ qua) để vẫn tra cứu được. Riêng `Animation_Strips/Strips_Manifest.csv` và `_Metadata/Animation_Clip_Manifest.csv` copy vào `Assets/Art/Poinpy/_Manifests/` để Editor script đọc.

Nên bật **Git LFS** cho `*.png *.gif *.wav *.ogg *.mp3` trước khi commit art.

## Import settings (Editor script `PoinpyAssetPostprocessor` tự áp theo thư mục)
Chung: Sprite (2D and UI), Filter Point, Compression None, Mipmaps Off, Wrap Clamp.

| Thư mục | PPU | Pivot | Sprite Mode |
|---|---|---|---|
| `Player_Animations/Skins` (frame lẻ PLR_*) | 76 | Bottom Center | Single |
| `Animation_Strips/**` | theo cột `ppu` trong Strips_Manifest.csv | theo cột `pivot` | Multiple, slice theo `cell_w × cell_h` |
| `Enemies/`, `Bosses/`, `Portals/`, `Tiles_Environment/Props` | 38 | Bottom Center | Single |
| `Items_Fruits/`, `VFX/`, `Tiles_Environment/Tiles_Original` | 38 | Center | Single |
| `Tiles_Environment/Tiles_32x32` | 32 | Center | Single (dùng cho Tilemap) |
| `Player_Animations/Coop_Rope` | 92 | Center | Single |
| UI: `UI_Buttons, HUD, Joystick, Gacha_Shop, Popups, Menus, Panels, Icons`, Tutorial UI | 100 | Center | Single (Canvas) – **filter: xem quy tắc Point/Bilinear bên dưới** |
| Tutorial strips | theo `Tutorial_Animation_Manifest.csv` | Center | Multiple |
| `Extra_v1/Rarity_Cards` | 100 | Center | Single (UI) |
| `Extra_v1/Rope_Coop` | 92 | Center | Single |
| `Player_Animations/{Cards,Portraits,Large_Poses}`, `Extra_v1/{Portraits,UI_Icons}` *(mặc định Phase 0)* | 100 | Center | Single (UI) |
| `Extra_v1/**` còn lại (Animation_Set, Effects, Items, More_Effects) *(mặc định Phase 0)* | 38 | Center | Single |

Bảng trên được chép thành dữ liệu ở `Assets/_Project/Scripts/Editor/Art/ArtImportRules.csv` (rule thư mục dài nhất thắng). **Sửa CSV đó** khi đổi PPU/pivot rồi chạy `Poinpy/Art/Reapply Import Settings`. Tất cả texture: Max Size 4096 (dải Gacha Reveal rộng 2080px), Mesh Type Full Rect.
- FPS/loop của clip lấy từ manifest (manifest thắng ASSET_MAP khi lệch, ví dụ Player Idle = 6 fps theo manifest).
- Dải có `fps = -` (trạng thái nút) chỉ được cắt frame, không tạo clip.
- `_Manifests/Animation_Clip_Manifest.csv` dùng tên skin cũ (`Common_White`…) → không dùng để sinh clip.

## Animation
- Player (mỗi skin, cùng 1 ô vuông 144px để đổi clip không lệch): Idle 8fps loop · Run · Crouch (= ngắm/kéo) · Jump · Fly · Land · Slide · Dizzy · Win · JumpFull · Fall · Shoot · ShootFX · Hook (ô 288px, dùng cho Co-op) · Hurt · Die.
- Quái (Slime, Mushroom, Flower, Cactus, Snail, Bat, Bird, Ghost): Idle 4 · Move 4 · Attack 6 · Hurt 5 · Die 5.
- Boss (King_Slime, Bat_King, Lava_Golem): Idle 6 · Move 4 · Telegraph 4 · Attack 6 · Hurt 5 · Die 6. Thứ tự: Telegraph → Attack → Idle.
- Gacha Reveal: 10 frame lật thẻ mỗi skin.
- Clip sinh ra ở `Assets/_Project/Animations/<Player|Enemies|Bosses|HUD|Gacha_Shop|Tutorial>/...`; controller ở `Animations/Controllers/` (`Player_Base`, `Enemy_Base`, `Boss_Base`) và `Controllers/Overrides/<Group>_<Tên>.overrideController`. Map state Player: Aim = Crouch, Launch = Jump (→ Fly), Land → Idle. Clip UI (HUD, Gacha, Tutorial) điều khiển `Image`, còn lại `SpriteRenderer`.
- Cách làm: 1 **Animator Controller gốc** cho Player (state: Idle, Aim, Launch, Fly, Fall, Land, Hurt, Die, Win, Hook) + **AnimatorOverrideController** cho từng skin, do Editor script `Poinpy/Art/Generate Animations` sinh từ manifest. Tương tự cho quái và boss.

## Mapping cần nhìn mắt (chưa có tên rõ)
`Items_Fruits/ITM_R{hàng}_C{cột}` (lưới 7×4), `HUD/Kit/HUD_Element_##`, `Popups/POPUP_Atlas_##`, `Portals/PORTAL_*`, `VFX/InGame_Effects/VFX_InGame_##`, `Tiles_32x32/ENV_*`. Editor script tạo trang **contact sheet** (`Poinpy/Art/Build Contact Sheets`) để người dùng xem và điền bảng `Assets/Art/Poinpy/_Manifests/sprite_roles.csv` (tên file → vai trò, ví dụ `ITM_R1_C1 → Apple`).

## Lưu ý art
- Panda/Dino/Devil/Angel được dựng bằng đổi màu từ Classic_Cat – thay bằng art vẽ riêng khi có.
- Frame bổ sung của quái/boss dựng bằng biến hình từ sprite gốc.
- Một số menu có chữ vẽ sẵn ("Make2D1", tên trên bảng xếp hạng) → đè TextMeshPro, đừng dùng chữ trong ảnh.

## Quy tắc filter Point / Bilinear (chốt 2026-12-07, code ở `ArtImportRules.IsUiSprite`)
- **Bilinear chỉ cho icon UI nhỏ**: nút, coin, vương miện, hộp bí ẩn… = thư mục `UI_Buttons, HUD, Joystick, Popups, Menus, Panels, Icons, Extra_v1/UI_Icons` + file có role `UI_Icon_*` trong `sprite_roles.csv`.
- **Mọi pixel-art lớn luôn Point (không mờ)**: máy Gacha, thẻ skin / thẻ gacha / mặt sau thẻ / reveal – tức **toàn bộ `Gacha_Shop/`** – cùng pose, quái, quả, tile, skin, VFX.
- Thêm thư mục art mới: mặc định Point; chỉ thêm vào `UiFolders` nếu thư mục chứa toàn icon nhỏ. Test `ArtImportRulesTests.FilterMode_...` giữ quy tắc. Đổi quy tắc → tăng `Version` ở `PoinpyAssetPostprocessor` để Unity reimport.

## Âm thanh (Phase 7d)
- **Thay âm thanh placeholder bằng file thật, không sửa code** – hai cách:
  1. Kéo file vào dòng tương ứng trong `Assets/_Project/Data/Resources/AudioLibrary.asset` (ô `Clips` của SFX / `Clip` của nhạc; nhiều clip = chọn ngẫu nhiên). Clip bạn gán **được giữ nguyên** khi chạy lại menu build.
  2. Hoặc đặt file vào `Assets/_Project/Audio/Sfx/` (tên bắt đầu `SFX_<Id>`, ví dụ `SFX_UiClick_01.wav`) / `Assets/_Project/Audio/Music/` (`MUSIC_<Id>.ogg`) rồi chạy menu `Poinpy/Audio/Build Audio Library`: file thật **thắng** placeholder (nhiều file cùng tiền tố = nhiều biến thể).
- Âm lượng / pitch ngẫu nhiên / cooldown / số tiếng đồng thời chỉnh ngay trên từng dòng của `AudioLibrary`. Số liệu chung (pool, crossfade, mức nhạc khi Tạm dừng, pitch combo) ở `Data/Resources/FeelConfig.asset`.
- Menu: `Poinpy/Audio/Build All Audio` (placeholder + mixer + bảng + FeelConfig), `Generate Placeholder Audio`, `Build Audio Library`. Placeholder sinh vào `Audio/Placeholder/` (đừng sửa tay – sẽ bị ghi đè).
- Import tự áp (`AudioImportRules`): SFX = mono, Decompress On Load, Vorbis q0.7; nhạc = Streaming, Vorbis q0.6 (thư mục `Audio/Music/` hoặc tên `MUSIC_*`).
- Mixer `Audio/Poinpy.mixer`: Master → Music, SFX; tham số expose `MusicVol`, `SfxVol` (dB, nối với 2 slider Cài đặt qua `VolumeMath`).
- Nguồn gợi ý (CC0, tự tải – ghi nguồn + giấy phép vào `docs/AUDIO_CREDITS.md`): Kenney.nl (*Interface Sounds, Impact Sounds, Digital Audio, Casino Audio, Music Jingles*), OpenGameArt lọc CC0, Freesound lọc CC0, jsfxr / ChipTone (tự tạo), Pixabay Music (giấy phép Pixabay).

### Danh sách tên file cần tìm – SFX (`SFX_<Id>*.wav|ogg|mp3`)
| Id (tên file bắt đầu) | Âm thanh | Gợi ý tìm (Kenney) |
|---|---|---|
| `SFX_UiClick` | bấm nút UI (click ngắn) | Interface Sounds: click_00x / tap |
| `SFX_PopupOpen` | mở popup | Interface Sounds: open_00x |
| `SFX_PopupClose` | đóng popup | Interface Sounds: close_00x |
| `SFX_AimStart` | bắt đầu kéo ngắm | Interface Sounds: drop / select |
| `SFX_Launch` | phóng từ mặt đất | Digital Audio: phaseJump / lowUp |
| `SFX_LaunchAir` | phóng trên không | Digital Audio: phaserUp |
| `SFX_Land` | đáp đất | Impact Sounds: impactSoft / footstep |
| `SFX_DiveStart` | bắt đầu dậm xuống | Digital Audio: phaseDown / lowDown |
| `SFX_WallBounce` | nảy tường | Impact Sounds: impactPlate / tick |
| `SFX_Stomp` | dẫm quái | Impact Sounds: impactPunch / squish |
| `SFX_FruitCollect` | ăn quả (pitch tăng theo combo) | Digital Audio: pepSound / powerUp |
| `SFX_CoinPickup` | nhặt Fruit Coin | Casino Audio: chipsHandle / coin |
| `SFX_ComboUp` | combo lên mốc x1.5 / x2.0 | Digital Audio: threeTone / powerUp |
| `SFX_ShieldBreak` | khiên vỡ | Impact Sounds: impactGlass / explosion |
| `SFX_Checkpoint` | kích hoạt checkpoint | Digital Audio: zap / highUp |
| `SFX_PlayerHit` | chết do trúng quái/bẫy/đạn | Digital Audio: lowDown / explosion |
| `SFX_PlayerFall` | chết do rơi vực | Digital Audio: phaseDown3 |
| `SFX_TimeUp` | hết giờ Speed Rush | Digital Audio: twoTone / lowThreeTone |
| `SFX_Revive` | hồi sinh | Digital Audio: powerUp / highUp |
| `SFX_BuffPick` | chọn buff | Interface Sounds: confirmation_00x |
| `SFX_Portal` | qua cổng | Digital Audio: spaceTrash / phaserUp |
| `SFX_GachaShake` | máy Gacha lắc | Casino Audio: dieThrow / cardShuffle |
| `SFX_GachaSpin` | máy Gacha quay | Casino Audio: chipsStack / diceShake |
| `SFX_GachaFlipCommon` | lật thẻ Common | Casino Audio: cardFlip / cardSlide |
| `SFX_GachaFlipRare` | lật thẻ Rare | Interface Sounds: confirmation + chime |
| `SFX_GachaFlipEpic` | lật thẻ Epic | Music Jingles: ngắn, 1–2 giây |
| `SFX_GachaFlipLegendary` | lật thẻ Legendary (riêng, hoành tráng) | Music Jingles: fanfare ngắn |
| `SFX_PurchaseSuccess` | mua thành công | Casino Audio: chipsCollide / cash register |
| `SFX_NotEnoughCoins` | thiếu xu / lỗi | Interface Sounds: error_00x |
| `SFX_TimerTick` | tích tắc mỗi giây trong 10s cuối | Interface Sounds: tick_00x |
| `SFX_TimerTickUrgent` | tích tắc ≤ 3s (gắt/cao hơn) | Interface Sounds: tick_00x (pitch cao) |
| `SFX_SliderSample` | tiếng mẫu khi nhả slider SFX | Interface Sounds: select_00x |

### Danh sách tên file cần tìm – Nhạc (`MUSIC_<Id>*.ogg|wav|mp3`)
| Id | Bản nhạc | Gợi ý nguồn |
|---|---|---|
| `MUSIC_Hub` | nhạc Hub / Tutorial (loop) | OpenGameArt CC0 chiptune chill / Pixabay Music |
| `MUSIC_Gameplay` | nhạc gameplay chung (loop) | OpenGameArt CC0 chiptune upbeat |
| `MUSIC_Boss` | nhạc ải Boss (loop) | OpenGameArt CC0 chiptune intense |
| `MUSIC_WinJingle` | đoạn ngắn thắng run (không loop) | Kenney Music Jingles: jingles_* |
| `MUSIC_LoseJingle` | đoạn ngắn thua / Game Over (không loop) | Kenney Music Jingles: jingles_* buồn |

Ghi chú: tiếng thắng / thua của run = hai jingle `MUSIC_WinJingle` / `MUSIC_LoseJingle` (phát qua kênh nhạc, crossfade ngắn). Tiếng ăn quả được hạ/tăng pitch theo combo (bán cung, trần ×2.0) nên nên chọn âm đơn, sạch.
