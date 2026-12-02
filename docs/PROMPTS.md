# Cách prompt Claude Code cho dự án Poinpy

## A. Chuẩn bị một lần (bạn tự làm, ~15 phút)
1. Clone repo, tạo branch: `git checkout -b v2-rebuild`.
2. Copy `CLAUDE.md` vào gốc repo, thư mục `docs/` vào `docs/`. Copy 2 file PDF gốc vào `docs/source/` (để tham chiếu).
3. Giải nén art (xem `docs/ASSET_MAP.md`):
   - `Unity_Ready_Sprites` → `Assets/Art/Poinpy/` **trừ** `_QA_Previews, _Metadata, _Scripts, _Legacy_Make2D1_Bunny` → đưa mấy thư mục đó vào `ArtSource~/`.
   - `Poinpy_Unity_Assets/Asset_Pack_v1` → `Assets/Art/Poinpy/Extra_v1/`.
   - Tutorial pack (`UI`, `Animations`) → `Assets/Art/Poinpy/Tutorial/`.
4. `git lfs install && git lfs track "*.png" "*.gif"` rồi commit.
5. Mở terminal ở gốc repo, chạy `claude`. Gõ `/init` **không cần** – đã có CLAUDE.md.
6. **Đóng Unity** mỗi khi để Claude Code chạy batchmode kiểm tra compile; mở lại để test tay.

## B. Nguyên tắc prompt
- **Một phiên = một phase (hoặc nửa phase).** Phiên dài quá thì `/clear` và bắt đầu lại bằng "đọc ROADMAP, tiếp tục Phase X".
- **Plan trước, code sau**: bật Plan mode (Shift+Tab) cho prompt đầu mỗi phase, đọc plan, sửa nếu cần rồi mới cho chạy.
- **Nói rõ "Xong khi"** và yêu cầu kiểm tra: compile 0 lỗi + EditMode test + danh sách test tay.
- **Unity scene/prefab**: luôn bảo Claude Code viết Editor menu tạo chúng. Bạn bấm menu trong Unity, báo lại kết quả.
- **Báo lỗi** bằng cách dán nguyên log Console (hoặc chỉ `Logs/unity.log`), kèm ảnh chụp màn hình nếu là lỗi hình.
- **Khi đổi thiết kế**: sửa `docs/GDD_v2.md` trước (hoặc bảo Claude Code sửa), rồi mới bảo code theo.
- Sau mỗi phase: `git commit`, chơi thử trên máy thật, ghi phản hồi vào prompt tiếp theo.

## C. Prompt mẫu theo phase (copy nguyên văn, sửa phần trong [ ])

### Phiên 0.1 – Định hướng & audit (Plan mode)
```
Đọc CLAUDE.md, docs/GDD_v2.md, docs/ROADMAP.md, docs/ASSET_MAP.md và toàn bộ Assets/Scripts.
Mục tiêu dài hạn: thay toàn bộ game hiện tại bằng GDD_v2, làm theo ROADMAP.
Phiên này chỉ làm Phase 0, mục đầu tiên: viết docs/LEGACY_AUDIT.md — với mỗi script cũ ghi
Giữ logic / Viết lại / Bỏ, lý do, và nó ứng với mục nào trong GDD_v2. Liệt kê cả prefab/scene/asset cũ nên bỏ.
Cuối cùng nêu các chỗ GDD_v2 còn mơ hồ mà bạn cần tôi quyết. Chưa sửa code.
```

### Phiên 0.2 – Đường ống asset
```
Làm Phase 0 phần còn lại trong ROADMAP (trừ audit đã xong):
cấu trúc Assets/_Project + asmdef, PoinpyAssetPostprocessor, menu Poinpy/Art/Slice Strips,
Poinpy/Art/Generate Animations, Poinpy/Art/Build Contact Sheets, GameBalance SO, scene Boot/Hub/Game + SceneLoader.
Import settings và FPS phải đọc từ Strips_Manifest.csv / Tutorial_Animation_Manifest.csv, không hard-code.
Thêm Editor menu Poinpy/Debug/Spawn Test Scene đặt Classic_Cat và Slime chạy animation.
Chạy batchmode compile + EditMode tests đến khi 0 lỗi. Cuối cùng cho tôi thứ tự bấm menu trong Unity
và những gì tôi phải nhìn thấy để xác nhận Phase 0 xong. Tick ROADMAP, ghi CHANGELOG, commit.
```

### Phiên 1.x – Solo cốt lõi (có thể chia 2–3 phiên)
```
Phase 1 trong ROADMAP. Phiên này: PlayerLauncher, ComboTracker, ScoreCalculator, quả, Fruit Coin,
Slime, KillZone, Checkpoint, tilemap Khu Vườn + parallax, camera. Tái dùng logic tốt trong
Assets/Scripts/PlayerController.cs và ScoreManager.cs theo LEGACY_AUDIT, nhưng viết vào _Project.
Viết EditMode test cho combo (0–4 ×1.0, 5 ×1.5, tuyến tính tới 10 ×2.0, >10 ×2.0, chạm đất reset)
và công thức điểm GDD §4. Dựng scene Game bằng Editor menu Poinpy/Build/Game Scene.
Kết thúc bằng checklist test tay cảm giác phóng (lực, slow-mo, đường ngắm).
```
```
Tiếp Phase 1: HUD, thông báo nổi, Revive panel (5s, quảng cáo giả, hồi sinh checkpoint + 2s bất tử),
Game Over, Hub tối thiểu, popup chọn chế độ, SaveSystem JSON + test. Sau khi luồng
Hub → Game → chết → hồi sinh/Game Over → Hub chạy được, xoá legacy theo LEGACY_AUDIT
(cả .meta), compile lại 0 lỗi, commit.
```

### Phiên 2 – Run & Biome
```
Phase 2 trong ROADMAP. Bắt đầu bằng plan: cách sinh màn theo chunk cho 4 loại ải với độ cao
150/250/300/150, cách lưu dữ liệu BiomeConfig/StageConfig, luồng chuyển ải qua Portal.
Sau khi tôi duyệt plan thì làm. RunRewards phải có test: 100 điểm = 1 coin, buff skin, ×2 khi thắng,
+1 Huy hiệu, thua giữ 100% coin nhặt được.
```

### Phiên 3 – Gacha/Shop/Tủ đồ
```
Phase 3 trong ROADMAP. GachaService nhận IRandom để test. Test bắt buộc: 100.000 lượt cho phân bố
trong ±0,5% của 70/20/9/1; lượt 50 không Legendary trước đó thì chắc chắn Legendary;
pity reset khi ra Legendary; trùng skin hoàn 250 coin; x10 trừ 4.500.
UI dùng sprite trong Assets/Art/Poinpy/Gacha_Shop. Buff skin phải thật sự ảnh hưởng gameplay.
```

### Phiên 4 – FTUE
```
Phase 4. Làm state machine tutorial theo 9 bước trong README của Tutorial pack và ROADMAP.
Cờ FTUE_Completed lưu qua SaveSystem (và PlayerPrefs cho tương thích). Thêm menu
Poinpy/Debug/Reset FTUE. Tutorial Hub mở lại từng bài từ Cài đặt.
```

### Phiên 5 – Co-op 1 máy (nên làm sớm một bản prototype)
```
Phase 5. Trước khi làm UI, dựng prototype dây trong scene riêng CoopSandbox: 2 Poinpy,
RopeLink, điều khiển bằng chuột (P1) + phím (P2) để chỉnh cảm giác. Cho tôi các tham số
chỉnh trong Inspector (độ dài, độ đàn hồi, damping, lực kéo cứu). Khi tôi xác nhận cảm giác ổn,
mới làm đa chạm 2 joystick, camera TargetGroup và HUD 2 người.
```

### Phiên 6 – Online
```
Phase 6. Tôi đã import Photon PUN 2 và đặt AppId [đã/chưa]. Bọc toàn bộ code mạng trong
#if POINPY_PHOTON. Master Client mô phỏng vật lý; client gửi input và nội suy state.
Viết tài liệu docs/NETWORK.md mô tả các RPC/serialize, rồi code. Cho checklist test 2 máy.
```

### Prompt sửa lỗi
```
Lỗi khi [bấm menu X / chơi tới đoạn Y]. Log:
[dán log]
Ảnh: [đính kèm nếu có]. Tìm nguyên nhân gốc, sửa, compile lại, nói tôi test lại thế nào.
Không đổi hành vi khác ngoài lỗi này.
```

### Prompt đổi thiết kế
```
Đổi thiết kế: [ví dụ: pity 30 thay vì 50]. Cập nhật docs/GDD_v2.md (mục 10 Quyết định mở),
GameBalance, test liên quan, rồi chạy lại test.
```

## D. Mẹo thêm
- Muốn Claude Code tự thấy Unity Editor (scene, Console) thì có thể cài một Unity MCP server (vài dự án cộng đồng làm việc này); không bắt buộc – cách Editor-menu + batchmode ở trên đủ dùng.
- Dùng `/compact` khi phiên dài, `/clear` khi đổi phase.
- Nếu Claude Code đề xuất tải package ngoài (Photon, AdMob, DOTween…) – bạn tự import qua Package Manager / Asset Store rồi báo lại.
