# CLAUDE.md – Poinpy (repo Make2D1)

Claude Code đọc file này đầu mỗi phiên. Giữ ngắn; chi tiết nằm trong `docs/`.

## Dự án
- Game mobile 2D kiểu **Poinpy**: Solo = kéo-thả để phóng (KHÔNG có dây). Co-op 2 người = 2 Poinpy nối bằng dây đàn hồi.
- Unity **2022.3.62f3**, URP 2D, Cinemachine 2.10, TextMeshPro, Input System cũ (Input Manager) trừ khi roadmap nói khác.
- Nguồn sự thật thiết kế: `docs/GDD_v2.md` (đã gộp Game.pdf + Kế hoạch Update; nếu hai tài liệu lệch nhau thì GDD_v2 ghi rõ đã chọn bên nào).
- Tiến độ & phase: `docs/ROADMAP.md`. Asset ở đâu, import ra sao: `docs/ASSET_MAP.md`.

## Quy tắc làm việc
1. Mỗi phiên chỉ làm **một phase hoặc một mục** trong ROADMAP. Bắt đầu bằng việc đọc ROADMAP, nói sẽ làm gì, rồi làm.
2. Trước khi sửa nhiều file: lập plan ngắn (plan mode). Sau khi xong: tick checklist trong ROADMAP và ghi 1–3 dòng vào `docs/CHANGELOG.md`.
3. **Không sửa tay file `.unity` / `.prefab` / `.asset` YAML** trừ thay đổi rất nhỏ. Thay vào đó viết **Editor script** (menu `Poinpy/...`) để tạo/cập nhật scene, prefab, ScriptableObject, AnimationClip. Người dùng chạy menu đó trong Unity.
4. Không xoá file `.meta` của asset đang dùng (mất reference). Khi xoá script cũ thì xoá cả `.meta` của nó.
5. Không bịa số liệu gameplay: mọi hằng số (giá, tỷ lệ, độ cao…) lấy từ GDD_v2 và đặt trong ScriptableObject `GameBalance`, không hard-code rải rác.
6. Code mới nằm trong `Assets/_Project/` theo cấu trúc dưới. Script cũ trong `Assets/Scripts/` là **legacy**: được đọc để tái dùng logic, sẽ bị xoá ở cuối Phase 1.
7. Commit nhỏ, message tiếng Anh dạng `feat(gacha): ...`. Không push nếu chưa được bảo.

## Cấu trúc thư mục đích
```
Assets/_Project/
  Scripts/
    Core/        (Bootstrap, SceneLoader, SaveSystem, GameBalance, Events)
    Gameplay/    (Player, Combo, Scoring, Fruit, Enemy, Hazard, Checkpoint, Portal, Boss, Camera)
    Run/         (RunManager, StageConfig, BiomeConfig, RoguelikeBuff)
    Meta/        (Economy, Skins, Gacha, Shop, Wardrobe, Achievements, Leaderboard)
    Coop/        (Rope, LocalCoop, Net/ – Photon)
    UI/          (Hub, HUD, Popups, Revive, GameOver, Settings, Tutorial)
    Editor/      (AssetPostprocessor, StripSlicer, AnimGenerator, SceneBuilders)
  Data/          (ScriptableObjects: GameBalance, Skins/, Biomes/, Stages/, Buffs/)
  Prefabs/  Scenes/ (Boot, Hub, Game)  Animations/  Audio/
Assets/Art/Poinpy/   (asset import từ zip – xem ASSET_MAP)
Assets/Tests/EditMode/
```

## Kiểm tra sau mỗi thay đổi (bắt buộc)
Đóng Unity Editor trước khi chạy batchmode (project đang mở sẽ bị khoá). Nếu project đang bị Unity Editor mở (lock), DỪNG và yêu cầu người dùng đóng Unity; không tạo bản sao project.
```bash
# compile + EditMode + PlayMode (Windows, sửa đường dẫn Unity nếu khác). Chạy CẢ HAI, tuần tự (cùng project, không chạy song song).
U="C:/Program Files/Unity/Hub/Editor/2022.3.62f3/Editor/Unity.exe"
"$U" -batchmode -nographics -projectPath . -runTests -testPlatform EditMode -testResults Logs/editmode.xml -logFile Logs/unity_edit.log
"$U" -batchmode -projectPath . -runTests -testPlatform PlayMode -testResults Logs/playmode.xml -logFile Logs/unity_play.log
```
- PlayMode **không** dùng `-nographics` (cần render/UI). Test ở `Assets/Tests/PlayMode/` (asmdef `Poinpy.Tests.PlayMode`): smoke Boot→Hub→Game + ép chuyển ải tới RunComplete, fail nếu có Error/Exception. Test sao lưu/khôi phục `save.json`.
- Đọc `Logs/unity_edit.log` / `Logs/unity_play.log` và `Logs/*.xml` tìm `error CS` → sửa đến khi 0 lỗi.
- Mọi thứ phụ thuộc thứ tự Awake/Start giữa component: khởi tạo trong `Awake` (API gọi từ ngoài phải dùng được ngay sau Awake). Logic thuần (gacha, pity, combo, điểm, quy đổi coin, save) phải có **EditMode test**.
- Phần không test tự động được (cảm giác điều khiển, UI) → ghi checklist "cần test tay" ở cuối câu trả lời.

## Quy ước code
- C# namespace `Poinpy.<Module>`. Một class public / file.
- Giao tiếp giữa hệ thống qua event C# hoặc `GameEvents` static, tránh `FindObjectOfType` trong Update.
- Singleton chỉ cho service thật sự toàn cục (SaveSystem, Economy, AudioManager), có `DontDestroyOnLoad` ở scene Boot.
- Chữ hiển thị: TextMeshPro + bảng localization (vi/en), không dùng chữ vẽ sẵn trong sprite.
- Mobile: dọc (portrait) cho Solo/Hub; ngang (landscape) cho Co-op 1 máy.
