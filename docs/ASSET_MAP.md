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
| UI: `UI_Buttons, HUD, Joystick, Gacha_Shop, Popups, Menus, Panels, Icons`, Tutorial UI | 100 | Center | Single (Canvas) |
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
