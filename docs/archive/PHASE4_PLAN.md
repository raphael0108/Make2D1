# PHASE 4 – FTUE / Tutorial: kế hoạch chi tiết

> Lập ngày 2026-12-05. Phiên này **chỉ lập kế hoạch**. Nguồn: GDD_v2 §2, §3, §7, §10 (#9–#60), ROADMAP Phase 4,
> ASSET_MAP, README của Tutorial pack (`D:/DGame/_staging/tut/README_Tutorial_VI.txt`), art trong
> `Assets/Art/Poinpy/Tutorial/`, code hiện có (`PlayerLauncher`, `RunDirector`, `GameFlowController`, `StageBuilder`,
> chunk generator, `SaveSystem`, Hub UI builder). Các câu hỏi cần chốt ở **§9**; tới khi chốt, Claude dùng mặc định ghi ở đó.

---
## 1. Mục tiêu & phạm vi

**Xong khi (ROADMAP):** cài mới → vào Intro Stage → hoàn thành lưu `FTUE_Completed` (JSON + PlayerPrefs) → lần sau vào thẳng Hub;
Tutorial Hub mở lại từng bài.

Trong phạm vi:
- Intro Stage riêng, dựng sẵn từ chunk cố định (không RNG), cao ~52u, không thua được, không cộng coin/thưởng.
- State machine các bước có **điều kiện hoàn thành thật**, khoá input không liên quan, highlight, gợi ý chạm/kéo, nút Bỏ qua (có xác nhận).
- Popup **Cài đặt tối thiểu**: Xem lại hướng dẫn, âm lượng nhạc/hiệu ứng (lưu save, chưa có âm thanh), ngôn ngữ vi/en.
- **Tutorial Hub** 5 bài chơi lại được (mỗi bài = một đoạn của Intro Stage).
- Menu debug `Poinpy/Debug/Reset FTUE`, `Poinpy/Debug/Skip FTUE`.
- EditMode test cho state machine + luật thuần; PlayMode test chạy hết FTUE bằng input giả lập.

Ngoài phạm vi (giữ cho Phase 7): âm thanh thật / AudioManager, chất lượng đồ hoạ, UI kit Sprite Swap / popup 9-slice, art mới.

---
## 2. Hiện trạng liên quan (đã đọc code)

| Thứ có sẵn | Dùng lại thế nào |
|---|---|
| `SaveData.ftueCompleted` + `SaveStore` ghi cả PlayerPrefs `FTUE_Completed`, đọc "đã xong nếu một trong hai bảo vậy" (#27) | Chỉ cần gọi `SaveSystem.SetFtueCompleted`. **Lưu ý:** Reset FTUE phải ghi `false` vào cả hai (Save() đã ghi prefs theo JSON → đủ). |
| `SaveSettings` (musicVolume, sfxVolume, language, graphicsQuality) | Cài đặt chỉ cần UI + Commit. `Localization.SetLanguage` + `LocalizedText` đã nghe `LanguageChanged`. |
| `PlayerLauncher` đọc thẳng `Input` (touch/chuột), có `InputEnabled`, `IsAiming`, event `AimStarted`, `Launched`, `TryLaunch(drag)`; chạm nhanh = dậm qua `PointerGesture` | Thêm **seam input** (`IPointerSource`) + **cổng input** (`InputGate`) – xem §3.4. Bỏ qua chạm trên UI (`IsPointerOverUi`) → tấm phủ mờ có `raycastTarget` tự chặn chạm ngoài vùng highlight. |
| `PlayerDive.DiveStarted`, `PlayerGroundSensor.Landed`→`GameEvents.PlayerLanded` (chỉ khi đáp thật, #34/#36), `PlayerStomp`→`EnemyKilled` + refill, `Hazard`/quái cạnh → `PlayerLife.Die` | Tín hiệu hoàn thành bước. Thiếu: sự kiện **nảy tường** (thêm `PlayerWallBounce.Bounced`) và **bay xuyên platform** (dùng zone trigger, không sửa gameplay). |
| `StageGenerator` = `ChunkSequencer` (RNG) + `SpawnResolver`; `StageBuilder.Build(StageLayout, BiomeConfig)` | Intro Stage: xếp chồng **danh sách chunk cố định** thành `StageLayout` (bỏ qua sequencer), rồi `SpawnResolver` + `StageBuilder` như cũ. |
| `ChunkBaker` bake **mọi** prefab trong thư mục chunk vào `ChunkPool` | Chunk tutorial để thư mục riêng `Prefabs/Chunks_Tutorial/`, `stageMask = None` → không lọt vào run thật. |
| `GameCameraRig` chỉ đi lên; `Warp()` cho phép xuống (hồi sinh) | Đặt lại tại bước hiện tại = `RespawnAt` + `Warp()`. |
| `FallDeathLine` (rơi khỏi đáy camera = chết), `director` nullable | Dùng nguyên; tutorial bắt `Died` để đặt lại, không mở bảng hồi sinh. |
| `BuffChoicePanel.Show(choices, rules, callback)` | Bước Buff dùng nguyên panel với 3 buff cố định. |
| `ConfirmPopup`, `Toast`, `PopupAnimator`, `UiSpriteFlipbook`, `UiFactory` | Popup xác nhận Bỏ qua, panel hướng dẫn, flipbook vòng chạm/mũi tên/hiệu ứng. |
| Clip đã sinh: `Animations/Tutorial/{Hand,Effects,Stage}/TUT_*.anim` | Dùng sprite đã slice qua `UiSpriteFlipbook` (UI) hoặc clip (thế giới). |
| Settings popup Hub hiện chỉ có "Sắp ra mắt" (`HubUiBuilder.BuildSettingsPopup`) | Viết lại nội dung bằng builder. |

**Art – phát hiện quan trọng** (xem §9 Q2, Q3):
- `Tutorial_Instruction_Panel.png`, `Tutorial_Hub_Panel.png`, `Touch_Drag_Hint.png` đều có **chữ vẽ sẵn** ("HƯỚNG DẪN", "BỎ QUA", "TIẾP TỤC", tên 5 bài…) → trái quy tắc TMP + localization.
- Gói **không có bàn tay**: `TUT_Tap` = vòng tròn co giãn, `TUT_Drag` = chấm + mũi tên chạy ngang. `TUT_Hazard_Warning` = tam giác "!", `TUT_Fruit_Collect` = lấp lánh, `TUT_Stage_Clear` = vòng sáng nở.

---
## 3. Kiến trúc

### 3.1 Luồng scene
```
Boot ──(FtueRouter: !ftueCompleted)──► Tutorial [mode = Ftue] ──hoàn thành / Bỏ qua──► Hub  (ghi ftueCompleted = true)
Boot ──(ftueCompleted)───────────────► Hub
Hub ▸ Cài đặt ▸ "Xem lại hướng dẫn" ──► Tutorial Hub (màn trong Hub)
Tutorial Hub ▸ bài i  ───────────────► Tutorial [mode = Lesson(i)] ──xong / Thoát──► Hub, mở lại Tutorial Hub
Tutorial Hub ▸ "Chơi toàn bộ" ───────► Tutorial [mode = Replay]    ──xong / Thoát──► Hub, mở lại Tutorial Hub
```
- **Scene riêng `Tutorial`** (`SceneId.Tutorial = 3`, thêm cuối `BuildOrder`), dựng bằng `TutorialSceneBuilder` (menu `Poinpy/Build/Tutorial Scene`), tái dùng hàm dựng camera/player/vcam/KillZone/HUD của `GameSceneBuilder`/`GameUiBuilder` (tách thành helper dùng chung).
  *Lý do không nhét vào scene Game:* scene Game gắn chặt `RunDirector` + `GameFlowController` (chốt coin, quảng cáo, Game Over, buff seed). Scene riêng không có các hệ đó ⇒ **không thể** lỡ cộng coin/thưởng, không có bảng hồi sinh/Game Over.
- **`TutorialLauncher`** (static handoff như `RunLauncher`): `Begin(TutorialMode mode, int lesson = -1)`; `TryConsume`. Mở thẳng scene Tutorial trong Editor → mode Ftue.
- **`FtueRouter`** (thuần): `FirstScene(SaveData) → SceneId.Tutorial | SceneId.Hub`. `Bootstrap.Start` dùng nó thay cho `firstScene` cố định (Play From Boot về scene đang mở vẫn ưu tiên như cũ).
- **`HubLaunchIntent`** (static): khi quay lại từ Lesson/Replay → Hub mở thẳng màn Tutorial Hub.

### 3.2 State machine thuần (EditMode test được)
Thư mục `Scripts/Run/Tutorial/` (namespace `Poinpy.Run`):
- `TutorialStepId` – enum các bước (§4).
- `TutorialSignal` – enum + payload nhỏ: `Confirm`, `AimHeld`, `Launched(fromGround)`, `Landed`, `ZoneEntered(zoneId)`, `PassedThrough(zoneId)`, `WallBounced`, `DiveStarted`, `FruitCollected`, `CoinCollected`, `EnemyKilled`, `Died(cause)`, `BuffPicked`, `PortalReached`.
- `TutorialStepSpec` – dữ liệu một bước: id, khoá chữ (`titleKey`, `bodyKey`, `hintKey` tuỳ chọn), `InputGate` cho phép, kiểu gợi ý (`None/Tap/Drag`) + hướng kéo mẫu, mục tiêu highlight (`HudCharges`, `HudCombo`, `WorldZone(id)`, `ScreenArea`, `BuffCards`, `Portal`), điểm đặt lại (zoneId), và **luật hoàn thành** `CompletionRule` (danh sách yêu cầu `Requirement{signal, count, zoneId?, extra}` – tất cả phải đạt, có tuỳ chọn thứ tự).
- `TutorialFlow` – máy trạng thái: `Begin(firstStep, lastStep)`, `Notify(signal)`, `Current`, `Progress` (bộ đếm từng yêu cầu), event `StepStarted`, `StepCompleted`, `Finished`, `StepReset`. Luật:
  - Tín hiệu chỉ tính khi khớp bước hiện tại; tín hiệu bước khác bị bỏ qua.
  - `Died` → bộ đếm bước hiện tại về 0, phát `StepReset` (director đặt lại player). Không bao giờ ra Game Over.
  - Lệnh `Skip()` (sau xác nhận) → `Finished(skipped: true)`; `Finished` phát **đúng một lần**.
  - Bước có `minShowSeconds` (đọc chữ) chỉ hoàn thành sau khi đủ thời gian (thời gian thật, truyền vào từ ngoài → test được).
- `TutorialCatalog` (ScriptableObject `Data/Tutorial/TutorialCatalog.asset`, sinh bằng menu `Poinpy/Build/Tutorial Data`): danh sách `TutorialStepSpec` theo thứ tự + 5 `TutorialLesson{titleKey, descKey, firstStep, lastStep}` + 3 buff cố định cho bước Buff. Mọi số tinh chỉnh (§5) nằm ở đây hoặc `GameBalance`.

### 3.3 Runtime trong scene Tutorial
- `TutorialDirector` (MonoBehaviour, `Scripts/Run/Tutorial/`): Awake – đọc `TutorialLauncher`, dựng Intro Stage, tạo `TutorialFlow`. Nối tín hiệu từ: `GameEvents` (Launched, Landed, Fruit, Coin, EnemyKilled, PortalReached), instance event của player (`AimStarted`, `PlayerDive.DiveStarted`, `PlayerWallBounce.Bounced` mới, `PlayerLife.Died`), `TutorialZone` trigger, `BuffChoicePanel`. Mỗi `StepStarted`: áp `InputGate`, gọi overlay (chữ, highlight, gợi ý), đặt checkpoint bước. `StepReset`/chết: fade ngắn → `PlayerLife.RespawnAt(điểm bước, bất tử ngắn)` + `GameCameraRig.Warp()` + `launcher.ResetForStage()` (hồi đầy lượt, combo reset qua `PlayerRespawned`). `Finished`: Ftue → `SetFtueCompleted(true)` → Hub; Lesson/Replay → không ghi gì → Hub + `HubLaunchIntent.TutorialHub`.
- **Không thưởng:** scene không có `GameFlowController`/`RunSettlement`; `StageSession` vẫn chạy để HUD hiện điểm/combo/coin nhưng không gì được ghi save. Skin: dùng skin đang mặc **chỉ ngoại hình**, không áp buff skin/khiên (để số lượt = 2 đúng như lời dạy) – Q6.
- `TutorialStageLayout` (thuần): `Build(IReadOnlyList<ChunkDefinition> ordered, GenerationRules rules)` → `StageLayout` (xếp chồng, kiểm khe `TopGap+BottomGap ≤ maxPlatformGap`, Slot không dùng – mọi marker cố định). Rồi `SpawnResolver.Resolve` + `StageLayoutValidator` + `StageBuilder.Build`.
- Marker/zone mới: thêm **cuối** enum `MarkerKind.TutorialZone = 9` và `SpawnKind.TutorialZone = 8` (giữ số cũ để không hỏng chunk đã bake); `ChunkMarker` dùng `travel` làm kích thước hộp và thêm trường `zoneId`. `StageBuilder` đặt prefab `TutorialZone` (BoxCollider2D trigger, kiểu `Reach | Land | PassThrough | Prompt | Respawn`). Run thật không có marker này → không ảnh hưởng.
- `TutorialStage` asset (`Data/Tutorial/TutorialStage.asset`): danh sách chunk theo thứ tự + biome Khu Vườn. Chunk mô tả bằng code ở `Editor/Chunks/TutorialChunkLibrary.cs` → prefab `Prefabs/Chunks_Tutorial/` (người dùng chỉnh tay được) → menu `Poinpy/Chunks/Bake Tutorial Chunks`.

### 3.4 Input: seam + cổng
- `IPointerSource` (`Scripts/Gameplay/Player/`): `TryGetPointer(out PointerSample)` (id, phase Began/Moved/Ended/Canceled, screenPos) + `DivePressed`. Mặc định `LegacyPointerSource` đọc `Input` y như code hiện tại (không đổi cảm giác). Test gán `ScriptedPointerSource` (chuỗi lệnh: nhấn tại A, kéo tới B trong t giây, giữ, thả; chạm nhanh).
- `InputGate` (struct thuần, EditMode test): `AllowAim`, `AllowLaunch`, `AllowDive`, `PressArea` (Rect chuẩn hoá màn hình, null = cả màn). Luật: nhấn ngoài `PressArea` bị bỏ; `AllowLaunch = false` → thả tay = huỷ ngắm (không phóng); `AllowDive = false` → chạm nhanh/phím S không dậm. Mặc định `InputGate.All` ⇒ run thật không đổi hành vi.
- Lớp phủ mờ của highlight có `raycastTarget` ⇒ `PlayerLauncher.IsPointerOverUi` đã tự chặn chạm ngoài vùng sáng; `InputGate.PressArea` là lớp bảo vệ thứ hai, chạy cả khi không có EventSystem (test).
- **Khung dừng hướng dẫn (freeze prompt):** khi vào zone `Prompt` (ví dụ đỉnh cú nhảy ở bước Dậm), director đặt slow-mo rất chậm (`tutorialPromptTimeScale`) + gate chỉ cho đúng thao tác cần dạy; thao tác xong → trả tốc độ. Không dùng `Paused` (vì `PlayerLauncher` bỏ input khi Paused).

### 3.5 UI (`Scripts/UI/Tutorial/`, namespace `Poinpy.UI`)
- `TutorialOverlay` – điều phối UI một bước: `InstructionPanel` (tiêu đề + 1–2 dòng TMP, nút **Bỏ qua** góc phải; nút Tiếp tục chỉ ở bước Welcome/Complete), `SpotlightMask` (4 tấm mờ quanh lỗ sáng + viền nhấp nháy, nhận Rect màn hình từ RectTransform HUD hoặc từ toạ độ thế giới của zone), `HintGesture` (TUT_Tap tại điểm; TUT_Drag = vòng chạm chạy từ A→B theo hướng kéo mẫu + mũi tên quay theo hướng), `WorldFx` (TUT_Hazard_Warning trên bẫy, TUT_Fruit_Collect khi ăn quả, TUT_Stage_Clear khi xong bài).
- Bỏ qua → `ConfirmPopup` "Bỏ qua hướng dẫn? Bạn có thể xem lại trong Cài đặt." (Lesson/Replay: "Thoát bài luyện tập?"). Nút Back Android/Esc = mở xác nhận này. HUD: ẩn nút Pause trong tutorial (Bỏ qua thay chỗ).
- `SettingsPopup` (Hub, viết lại builder): nút "Xem lại hướng dẫn" → màn Tutorial Hub; 2 slider Nhạc / Hiệu ứng (0–1, ghi save khi thả tay); 2 nút ngôn ngữ Tiếng Việt / English (đổi ngay + ghi save); Đóng.
- `TutorialHubScreen` – thêm `HubScreen.Tutorial` (cuối enum): 5 thẻ bài (số thứ tự, tiêu đề, mô tả ngắn – TMP), dấu ✓ cho bài đã xong trong phiên (không lưu – Q8), nút "Chơi toàn bộ", nút Quay lại (về Home + mở lại Cài đặt? – mặc định về Home).

---
## 4. Các bước của Intro Stage (thứ tự dạy, điều kiện hoàn thành)

> **Cập nhật 2026-12-06 (sau test tay 4c) – bản CUỐI là 11 bước** (bỏ bước Buff riêng; Portal = chạm Cổng → chọn buff; Complete = màn kết "Bạn đã sẵn sàng!" phủ tối, ~2s hoặc chạm, tự lưu → Hub, không có nút Bỏ qua/Vào sảnh). Bảng 12 bước ngay dưới là bản trước đó, giữ làm lịch sử; mã `Buff` đã bỏ, `Portal` = 9, `Complete` = 10. Bài 5 "Buff & Portal" = đúng bước Portal.
>
> **Cập nhật 2026-12-06 (sau test tay 4b) – 12 bước, 2 trong đó là thẻ ghi chú.** Bảng 13 bước gốc ngay sau phần này giữ lại làm lịch sử thiết kế (mã cũ "Aim" = bước 01 đã gộp vào Launch).
>
> | # | Bước | Loại | Điều kiện qua bước | Mục tiêu thời gian |
> |---|---|---|---|---|
> | 00 | Welcome | Xác nhận | bấm "Bắt đầu" | ~5s |
> | 01 | **Launch** (gộp Ngắm + Phóng) | Thao tác | **một lần** kéo-rồi-thả, đáp lên bục sáng Z2 (không bắt kéo lại) | ~15s |
> | 02 | Lượt phóng & hồi lượt | Thao tác | phóng trên không rồi đáp Z3 | ~20s |
> | 03 | Nảy tường | Thao tác | nảy tường rồi đáp Z4 | ~15s |
> | 04 | Dậm xuống | Thao tác | dậm rồi đáp Z5 (vòng Tap + slow-mo nhẹ chỉ khi đang trên không) | ~15s |
> | 05 | Trái cây & Fruit Coin | **Thẻ ghi chú** | tự qua sau `tutorialNoteSeconds` (2.5s) hoặc chạm thẻ; không đòi thao tác, không khoá input | 2.5s (+ ~8s người chơi leo Z5→Z6) |
> | 06 | Combo | **Thẻ ghi chú** | như trên | 2.5s (+ ~8s leo Z6→Z7) |
> | 07 | Dẫm quái | Thao tác | hạ Slime rồi đáp Z8 | ~20s |
> | 08 | Né bẫy | Thao tác | đáp Z9 | ~15s |
> | 09 | Chọn buff | Thao tác | chọn 1 thẻ buff | ~8s |
> | 10 | Portal | Thao tác | chạm Cổng | ~10s |
> | 11 | Complete | Xác nhận | bấm "Vào sảnh" | ~5s |
>
> **Tổng mục tiêu ≈ 2′30″ – 3′** (người chơi thạo ~1′40″; mục tiêu GDD §10 #61 vẫn là 2–3 phút). Chỉ có Trái cây và Combo là thuần thông tin; Dẫm quái/Né bẫy/Buff/Portal phải làm thật vì chúng dẫn người chơi lên bục kế (và Buff chặn Portal).
>
> **Luật vượt bước:** đáp xuống bục (zone) CAO hơn đích của bước hiện tại = bước đó coi như xong (nhảy vượt Z5 lên thẳng Z6 không làm lại được vì camera chỉ đi lên). Đây là nguyên nhân gốc của lỗi "dòng hướng dẫn đôi khi không biến mất": trước đây bước Trái cây/Dẫm quái đòi nhặt/hạ thứ đã bỏ lại phía dưới nên kẹt mãi. Ngoài ra `TutorialOverlay.ShowStep` luôn dọn sạch lớp tối/gợi ý/dòng nhắc của bước cũ, `StepCompleted` và `Finished` đều tắt overlay.
>
> **Bài luyện tập (Tutorial Hub):** bài 3 "Thu thập" = hai thẻ ghi chú → ở chế độ Lesson, thẻ chỉ qua khi người chơi đã đáp tới bục của thẻ (`TutorialFlow.StrictNotes`), để bài không kết thúc ngay mà chẳng chơi gì. Bài 1 = đúng bước Launch.
>
> **Khung hướng dẫn:** hai khe cố định ngoài HUD (dưới: y 0.15–0.31, trên: y 0.57–0.73 của màn); mặc định khe dưới, tự đổi khe (tối thiểu `tutorialPanelSwitchSeconds` giữa hai lần) để né player/vùng highlight. Nút Bỏ qua nằm trong khung (góc trên-phải), nhãn ải của tutorial = "Hướng dẫn".


README gợi ý 9 bước (00 Welcome … 08 Complete) nhưng **thiếu** các cơ chế hiện tại: lượt phóng/hồi lượt khi đáp, bay xuyên platform, nảy tường, dậm xuống, dẫm quái. Đề xuất **13 bước**; ROADMAP sẽ sửa "9 bước" → "13 bước" khi được duyệt (Q1).
Độ cao tính từ sàn xuất phát (y = 0). Lòng màn 10 ô (x −5..4) như run thật. `maxLaunchHeight` = 7u nên mỗi đoạn được thiết kế quanh 1–2 cú phóng.

| # | Bước | Màn chơi (đoạn) | Chữ hướng dẫn (vi) | Cổng input | Highlight / gợi ý | **Điều kiện hoàn thành** | Điểm đặt lại |
|---|---|---|---|---|---|---|---|
| 00 | **Welcome** | sàn y 0 | "Chào mừng tới Poinpy! Leo lên thật cao và tới Cổng dịch chuyển." | khoá hết | panel giữa màn, nút "Bắt đầu" | bấm Bắt đầu (bước duy nhất cùng 08-Complete chỉ cần bấm) | – |
| 01 | **Aim – Ngắm** | sàn y 0, mục tiêu platform y 4 lệch phải | "Chạm giữ rồi KÉO ngược hướng muốn bay. Thời gian chậm lại khi ngắm." | Aim ✓, Launch ✗, Dive ✗; vùng chạm = nửa dưới màn | spotlight vùng chạm; TUT_Drag kéo xuống-trái | đường ngắm **hợp lệ** (kéo ≥ minDragDistance) hiển thị liên tục ≥ `aimHoldSeconds` (thời gian thật). Thả tay trước đó = huỷ, làm lại. | sàn y 0 |
| 02 | **Launch – Phóng** | như 01 | "Thả tay để phóng! Đáp lên bục sáng." | Aim ✓, Launch ✓, Dive ✗ | viền sáng bục y 4; TUT_Drag | `Landed` trong zone Land **Z02** (bục y 4). Rơi/đáp chỗ khác → không tính, chơi tiếp (không chết vì sàn còn trong khung). | sàn y 0 |
| 03 | **Lượt phóng & hồi lượt** | bục y 4 → bục rộng y 11, giữa có platform mỏng y 8 ngay trên đầu | "Bạn có 2 lượt phóng (cả cú từ mặt đất). Phóng tiếp trên không, rồi ĐÁP xuống bục để hồi lượt. Bay xuyên bục từ dưới lên không hồi lượt." | Aim/Launch ✓, Dive ✗ | spotlight ô lượt phóng HUD; zone PassThrough ở y 8 bật dòng nhắc "Bay xuyên – chưa hồi lượt!" | đủ cả: ≥1 `Launched(fromGround=false)` kể từ lần đáp gần nhất **và** `Landed` trong **Z03** (y 11) sau đó; HUD hiện lượt 0→2 (đánh dấu nháy). | bục y 4 |
| 04 | **Nảy tường** | chunk kiểu `W_Right`: tấm chắn che phía trên, bục đích bên kia (y 11 → y 18) | "Va vào tường để nảy sang bên kia. Tường không hồi lượt." | như 03 | mũi tên chỉ tường phải; TUT_Drag chéo về tường | `WallBounced` ≥1 **rồi** `Landed` trong **Z04** (y 18) – hình học buộc phải nảy. | bục y 11 |
| 05 | **Dậm xuống** | bục y 18 → bục hẹp y 23 phía trên-trái; zone Prompt ở đỉnh quỹ đạo | "Đang bay, CHẠM NHANH để dậm thẳng xuống. Không tốn lượt." | lúc vào Prompt: slow-mo + chỉ cho Dive | TUT_Tap giữa màn khi khung dừng | `DiveStarted` **rồi** `Landed` trong **Z05** (y 23). Dậm hụt rơi khỏi khung → đặt lại. | bục y 18 |
| 06 | **Quả & Fruit Coin** | y 23 → y 30: 3 quả xếp vòng cung + 2 Fruit Coin trên đường bay | "Ăn trái cây để ghi điểm. Fruit Coin là tiền để mua skin." | Aim/Launch/Dive ✓ | viền sáng các quả; TUT_Fruit_Collect khi ăn | `FruitCollected` ≥3 **và** `CoinCollected` ≥1 **và** `Landed` trong **Z06** (y 30). Quả/coin đã ăn không hồi lại khi đặt lại bước (đếm giữ nguyên) – Q7. | bục y 23 |
| 07 | **Combo** | y 30 → y 36: 3 quả nữa dọc đường cần 2 cú phóng liên tiếp | "Phóng liên tiếp không chạm đất để tăng Combo – combo càng cao, điểm quả càng nhiều. Chạm đất là mất combo." | Aim/Launch/Dive ✓ | spotlight ô Combo HUD | combo ≥ 2 lúc ăn ít nhất 1 quả của đoạn **và** `Landed` trong **Z07** (y 36). | bục y 30 |
| 08 | **Dẫm quái** | bục rộng y 36 có 1 Slime đi tuần; đích y 44 cần thêm 1 lượt | "Đáp lên ĐẦU quái để hạ nó và được +1 lượt phóng. Chạm cạnh quái là thua!" | Aim/Launch/Dive ✓ | viền đỏ quanh quái, mũi tên xuống đầu quái | `EnemyKilled` **rồi** `Landed` trong **Z08** (y 44). Chết vì chạm cạnh → dòng nhắc "Chạm cạnh quái = thua. Hãy đáp từ trên xuống." + đặt lại, Slime hồi sinh. | bục y 36 |
| 09 | **Né bẫy** | y 44 → y 50: bụi gai tĩnh ở giữa bục + 1 chướng ngại di động chậm | "Bẫy chạm vào là thua. Canh thời điểm rồi né qua." | Aim/Launch/Dive ✓ | khung dừng 1 giây ở đầu bước, nhấp TUT_Hazard_Warning trên từng bẫy | `ZoneEntered` **Z09** (bục y 50) không chết trong lần thử đó (chết = đặt lại nên tự thoả). | bục y 44 |
| 10 | **Chọn buff** | bục y 50 (đứng yên) | "Sau mỗi ải bạn được chọn 1 trong 3 phần thưởng. Chọn một!" | khoá gameplay | spotlight 3 thẻ của `BuffChoicePanel` (3 buff cố định) | `BuffPicked`. Buff **áp dụng tới hết tutorial** (không lưu). | bục y 50 |
| 11 | **Portal** | Portal trên bục y 52 | "Chạm Cổng dịch chuyển để qua ải!" | Aim/Launch/Dive ✓ | spotlight Portal + mũi tên | `PortalReached`. | bục y 50 |
| 12 | **Complete** | – | "Tuyệt vời! Bạn đã sẵn sàng." | khoá hết | TUT_Stage_Clear, nút "Vào sảnh" (Lesson: "Về Tutorial Hub") | bấm nút → `Finished`; mode Ftue ghi `ftueCompleted = true` (JSON + PlayerPrefs) **trước** khi load Hub. | – |

Ghi chú thiết kế:
- Tổng cao ≈ 52u (trong khoảng 40–60). Mọi đoạn nối phải thoả `TopGap + BottomGap ≤ maxPlatformGap` và `NarrowGapFinder` (kiểm bằng test như chunk run).
- "Không thua được": mọi `Died` (rơi, quái, bẫy) → đặt lại tại điểm của bước hiện tại sau fade `tutorialRespawnFadeSeconds`, bất tử `tutorialRespawnInvulnerableSeconds`. Không bảng hồi sinh, không quảng cáo, không Game Over.
- Bỏ qua ở bất kỳ bước nào (trừ đang hiện xác nhận) → xác nhận → Ftue: ghi `ftueCompleted = true` rồi Hub.
- Cứu kẹt của `PlayerLauncher` (hết lượt, đứng yên) vẫn chạy → tutorial không thể kẹt cứng.
- Mỗi bước có `minShowSeconds` ≈ 1s để chữ không bị lướt qua khi người chơi hoàn thành quá nhanh.

### 4.1 Năm bài của Tutorial Hub (chơi lại từng đoạn)
| Bài | Tên (vi / en) | Bước | Bắt đầu tại |
|---|---|---|---|
| 1 | Di chuyển / Movement – "Chạm, kéo, thả để phóng" | 01–02 | sàn y 0 |
| 2 | Phóng nhảy / Jumping – "Lượt phóng, nảy tường, dậm xuống" | 03–05 | bục y 4 |
| 3 | Thu thập / Collecting – "Trái cây, Fruit Coin & combo" | 06–07 | bục y 23 |
| 4 | Tránh bẫy / Dangers – "Dẫm quái, né bẫy" | 08–09 | bục y 36 |
| 5 | Buff & Portal – "Chọn buff, qua cổng" | 10–11 | bục y 50 |
Mỗi bài kết thúc bằng bước Complete rút gọn (Stage Clear + "Về Tutorial Hub"). Bài dùng cùng Intro Stage, chỉ khác bước đầu/cuối + điểm xuất phát; camera `Warp` tới điểm đó.

---
## 5. Số liệu (quy tắc 5 – không hard-code)
Thêm nhóm **Tutorial** vào `GameBalance` (giá trị "khởi đầu – Claude đặt", chỉnh sau test tay; không có trong GDD vì đây là tham số UX):

| Trường | Khởi đầu | Ý nghĩa |
|---|---|---|
| `tutorialAimHoldSeconds` | 0.6 | Bước 01: giữ đường ngắm hợp lệ bao lâu |
| `tutorialMinStepSeconds` | 1.0 | Thời gian tối thiểu hiện chữ trước khi bước được hoàn thành |
| `tutorialPromptTimeScale` | 0.05 | Slow-mo khi khung dừng hướng dẫn |
| `tutorialRespawnFadeSeconds` | 0.3 | Fade khi đặt lại bước |
| `tutorialRespawnInvulnerableSeconds` | 1.0 | Bất tử sau khi đặt lại |
| `tutorialHazardWarnSeconds` | 1.0 | Khung dừng cảnh báo bẫy bước 09 |
| `tutorialFruitsRequired`, `tutorialCoinsRequired`, `tutorialComboRequired` | 3 / 1 / 2 | Bước 06–07 |

Các số gameplay (lượt phóng 2, độ cao phóng 7u, dậm, điểm quả 10, combo) **giữ nguyên** từ GameBalance – tutorial dạy đúng game thật.

---
## 6. Chuỗi hiển thị (`strings.csv`, nhóm `# Tutorial (Phase 4)`)
Khoá dự kiến (nội dung vi như bảng §4; en dịch tương ứng, ngắn):
`tut.skip`, `tut.skip_confirm`, `tut.exit_lesson_confirm`, `tut.start`, `tut.continue`, `tut.to_hub`, `tut.to_tutorial_hub`,
`tut.step.welcome.title/body`, `tut.step.aim.*`, `tut.step.launch.*`, `tut.step.charges.*`, `tut.hint.pass_through`, `tut.step.wall.*`,
`tut.step.dive.*`, `tut.step.fruit.*`, `tut.step.combo.*`, `tut.step.stomp.*`, `tut.hint.enemy_side`, `tut.step.hazard.*`,
`tut.step.buff.*`, `tut.step.portal.*`, `tut.step.complete.*`, `tut.hub.title`, `tut.hub.subtitle`, `tut.hub.play_all`,
`tut.lesson.1..5.title/desc`, `settings.replay_tutorial`, `settings.music`, `settings.sfx`, `settings.language`, `settings.lang_vi`, `settings.lang_en`.
EditMode test: mọi khoá `tut.*`/`settings.*` mà `TutorialCatalog` + builder tham chiếu đều có đủ vi và en; mọi ký tự có trong font (`UiFontCharsetTests` đã có).

---
## 7. File dự kiến

**Mới – runtime**
- `Scripts/Run/Tutorial/`: `TutorialStepId.cs`, `TutorialSignal.cs`, `TutorialRequirement.cs`, `TutorialStepSpec.cs`, `TutorialLesson.cs`, `TutorialCatalog.cs` (SO), `TutorialFlow.cs`, `TutorialMode.cs`, `TutorialLauncher.cs`, `TutorialStageLayout.cs`, `TutorialStage.cs` (SO), `TutorialDirector.cs`, `TutorialZone.cs`, `TutorialZoneKind.cs`.
- `Scripts/Core/`: `FtueRouter.cs`, `HubLaunchIntent.cs`; sửa `SceneId.cs` (+Tutorial), `SceneLoader.BuildOrder`, `Bootstrap.cs`, `GameBalance.cs` (+nhóm Tutorial), `SaveSystem.cs` (+`SetVolumes`, `SetLanguage`).
- `Scripts/Gameplay/Player/`: `IPointerSource.cs`, `PointerSample.cs`, `LegacyPointerSource.cs`, `InputGate.cs`; sửa `PlayerLauncher.cs` (seam + gate), `PlayerWallBounce.cs` (+event `Bounced`).
- `Scripts/Run/Generation/`: sửa `MarkerKind.cs`, `SpawnKind.cs`, `ChunkMarker.cs` (+zoneId), `SpawnResolver.cs`, `StageBuilder.cs`/`StagePrefabs.cs` (+prefab TutorialZone), `StageLayoutValidator.cs` (bỏ qua zone khi kiểm chồng chéo).
- `Scripts/UI/Tutorial/`: `TutorialOverlay.cs`, `InstructionPanel.cs`, `SpotlightMask.cs`, `HintGesture.cs`, `TutorialWorldFx.cs`, `TutorialHubScreen.cs`, `TutorialLessonCard.cs`.
- `Scripts/UI/Hub/`: `SettingsPopup.cs`; sửa `HubController.cs` (+màn Tutorial, intent), `HubScreen.cs` (+Tutorial).

**Mới – editor**
- `Editor/Chunks/TutorialChunkLibrary.cs`, `Editor/Chunks/TutorialChunkBaker.cs` (menu `Poinpy/Chunks/Bake Tutorial Chunks`).
- `Editor/Build/TutorialDataBuilder.cs` (menu `Poinpy/Build/Tutorial Data` → `TutorialCatalog.asset`, `TutorialStage.asset`).
- `Editor/Build/TutorialSceneBuilder.cs` (menu `Poinpy/Build/Tutorial Scene`), `Editor/Build/TutorialUiBuilder.cs`; tách helper chung từ `GameSceneBuilder`/`GameUiBuilder`.
- Sửa `Editor/Build/HubUiBuilder.cs` (Settings popup thật + màn Tutorial Hub), `ProjectSetupMenu` (Build Settings có Tutorial).
- `Editor/Debug/FtueDebugMenu.cs`: `Poinpy/Debug/Reset FTUE`, `Poinpy/Debug/Skip FTUE` (sửa save thật + PlayerPrefs, reload save đang chạy như `SaveDebugMenu`).

**Data/scene/prefab sinh bằng menu:** `Scenes/Tutorial.unity`, `Prefabs/Chunks_Tutorial/*.prefab`, `Prefabs/Gameplay/TutorialZone.prefab`, `Data/Tutorial/*.asset`.

**Test**
- EditMode: `TutorialFlowTests`, `InputGateTests`, `FtueRouterTests`, `TutorialStageLayoutTests` (chiều cao 40–60, đủ zone cho mỗi bước, validator 0 lỗi, khe ≤ maxPlatformGap), `TutorialCatalogTests` (mọi bước có luật hoàn thành không rỗng – trừ Welcome/Complete chỉ Confirm; mọi bài phủ đúng dải bước; khoá chuỗi đủ vi/en), `SettingsSaveTests` (kẹp âm lượng 0–1, ngôn ngữ hợp lệ, ghi save).
- PlayMode: `TutorialFlowPlayTests` (§8). **Sửa test cũ:** save test mới tạo có `ftueCompleted = false` → Boot sẽ vào Tutorial và làm hỏng `HubFlowTests`/`RunSmokeTests`. Thêm hook `internal static FtueRouter.TestOverride` (InternalsVisibleTo PlayMode đã có) hoặc đặt `ftueCompleted = true` ngay sau Boot trong SetUp của các fixture cũ.

---
## 8. Chia phiên

### Phiên 4a – Lõi logic, định tuyến FTUE, seam input
- `TutorialStepId/Signal/Requirement/StepSpec/Flow`, `InputGate`, `FtueRouter`, `TutorialLauncher`, `HubLaunchIntent`; nhóm Tutorial trong `GameBalance`.
- `IPointerSource` + `LegacyPointerSource` + gate trong `PlayerLauncher` (hành vi mặc định không đổi), event `PlayerWallBounce.Bounced`.
- `SceneId.Tutorial` + Build Settings; `Bootstrap` dùng `FtueRouter` (scene Tutorial chưa có → tạm placeholder rỗng có nút "Hoàn thành" để luồng chạy được).
- `FtueDebugMenu` (Reset/Skip FTUE). Chuỗi `tut.*`, `settings.*` vào `strings.csv`.
- Sửa test cũ cho FTUE.
- **Xong khi:** compile 0 lỗi; EditMode `TutorialFlowTests`, `InputGateTests`, `FtueRouterTests` pass; toàn bộ PlayMode cũ pass; PlayMode mới: save trống → Boot vào Tutorial placeholder → "Hoàn thành" → Hub; boot lần 2 → thẳng Hub.
- **Test tay:** Reset FTUE → Play From Boot vào Tutorial; Skip FTUE → vào Hub; phóng/dậm trong run thật cảm giác y như trước.

### Phiên 4b – Intro Stage + TutorialDirector (chơi hết được, UI tối thiểu)
- `MarkerKind/SpawnKind.TutorialZone`, prefab `TutorialZone`, `TutorialChunkLibrary` + bake riêng, `TutorialStageLayout`, `TutorialStage`/`TutorialCatalog` + `TutorialDataBuilder`.
- `TutorialSceneBuilder` (camera/player/HUD/BuffChoicePanel, không có GameFlowController), `TutorialDirector` (tín hiệu, gate, đặt lại theo bước, không coin, kết thúc → save/Hub). Chữ hiện bằng một TMP đơn giản.
- `ScriptedPointerSource` + `TutorialBot` (test-only) dùng hướng kéo mẫu của từng bước (`demoDrags`) – cũng là hướng gợi ý TUT_Drag; bot đợi đáp/đỉnh quỹ đạo, thử lại tối đa N lần/bước.
- **Xong khi:** `TutorialStageLayoutTests` + `TutorialCatalogTests` pass; PlayMode `Ftue_FullRun_ByBot` chạy từ Boot qua 13 bước tới Hub, 0 Error/Exception, `ftueCompleted == true` (JSON) và PlayerPrefs key trong store test; `Ftue_DeathResetsStep` (ép chết ở bước 08 → về bục y 36, bước vẫn 08, không panel hồi sinh); coin save không đổi sau tutorial.
- **Test tay:** chơi hết Intro Stage bằng chuột và trên máy thật; mỗi đoạn leo được bằng đúng số cú phóng dự tính; rơi ở mỗi bước đặt lại đúng chỗ; không lọt sang Game Over.

### Phiên 4c – Trải nghiệm hướng dẫn (overlay, highlight, gợi ý, Bỏ qua)
- `InstructionPanel` (dựng bằng UiFactory + TMP, theo Q2), `SpotlightMask` (chặn chạm ngoài vùng sáng), `HintGesture` (TUT_Tap / TUT_Drag), `TutorialWorldFx` (Hazard Warning, Fruit Collect, Stage Clear), khung dừng Prompt, nhắc "bay xuyên"/"chạm cạnh quái", nút Bỏ qua + `ConfirmPopup` + Back/Esc, ẩn Pause HUD.
- **Xong khi:** PlayMode `Ftue_Skip_Confirm` (Bỏ qua → Có → Hub, ftue = true; Bỏ qua → Không → vẫn ở bước cũ); bot vẫn chạy hết khi overlay bật; PlayMode kiểm tra chạm ngoài vùng sáng ở bước 01 không bắt đầu ngắm.
- **Test tay:** đọc kịp chữ mỗi bước; vùng sáng đúng chỗ ở mọi tỉ lệ màn (9:16, 9:19.5, 9:20, tablet 3:4); vòng chạm/mũi tên chỉ đúng hướng; khung dừng ở bước Dậm/Bẫy không gây khó chịu; tiếng Anh không tràn khung.

### Phiên 4d – Cài đặt + Tutorial Hub + đóng Phase 4
- `SettingsPopup` (Xem lại hướng dẫn, slider Nhạc/Hiệu ứng lưu save, ngôn ngữ vi/en đổi ngay), `HubScreen.Tutorial` + `TutorialHubScreen` 5 bài + Chơi toàn bộ, mode Lesson/Replay (không ghi save), quay lại mở Tutorial Hub.
- Tick ROADMAP Phase 4, CHANGELOG, chuyển plan này vào `docs/archive/`.
- **Xong khi:** PlayMode `Settings_Language_Persists` (đổi en → chữ Hub đổi → khởi động lại Boot vẫn en), `Lesson_N_RunsAndReturns` (bot chơi bài 3 → về Hub ở màn Tutorial Hub, save không đổi ngoài settings); `SettingsSaveTests` pass; tổng EditMode + PlayMode pass.
- **Test tay:** mở Cài đặt → kéo slider → thoát/vào lại vẫn giữ giá trị; đổi ngôn ngữ cập nhật cả Hub + tutorial; chơi lần lượt 5 bài; Back/Esc ở từng lớp popup đúng thứ tự.

---
## 9. Câu hỏi cần bạn quyết (mặc định đang dùng in đậm)

| # | Câu hỏi | Lựa chọn | Mặc định |
|---|---|---|---|
| Q1 | Số bước: README chỉ có 9 bước, thiếu lượt phóng/hồi lượt, nảy tường, dậm, dẫm quái. | (a) 13 bước như §4; (b) giữ 9 bước, gộp các cơ chế mới vào bước 02 Drag; (c) bớt nảy tường/dậm khỏi FTUE, chỉ dạy ở Tutorial Hub | **(a)**, sửa ROADMAP "9 bước" → "13 bước" |
| Q2 | Panel hướng dẫn và Tutorial Hub có **chữ vẽ sẵn** (trái quy tắc TMP). | (a) dựng panel bằng UiFactory (màu tím/vàng giống art) + TMP, không dùng PNG; (b) dùng PNG làm nền, đè tấm che + TMP (như #50); (c) bạn cung cấp bản PNG không chữ (khung + nút trống) | **(a)**; nếu có (c) thì thay ở Phase 7 |
| Q3 | Gói art **không có bàn tay** (Tap = vòng tròn, Drag = mũi tên). | (a) dùng vòng + mũi tên như có; (b) vẽ bàn tay đơn giản bằng code (sprite sinh runtime); (c) bạn bổ sung sprite tay | **(a)** |
| Q4 | FTUE bắt đầu khi nào? | (a) ngay khi mở game lần đầu (Boot → Tutorial, theo ROADMAP); (b) vào Hub trước, lần đầu bấm Play mới vào Tutorial (như game cũ) | **(a)** |
| Q5 | Người chơi cũ (save đã có coin/skin nhưng `ftueCompleted = false`, ví dụ máy test của bạn) | (a) vẫn chạy FTUE một lần; (b) save đã có tiến trình (coin > 0 hoặc > 1 skin) → coi như đã xong | **(a)** (dùng menu Skip FTUE) |
| Q6 | Skin trong tutorial | (a) mặc skin đang mặc nhưng **không** áp buff (lượt luôn 2, không khiên) để lời dạy đúng; (b) áp đủ buff skin | **(a)** |
| Q7 | Coin/quả trong tutorial: HUD có hiện số coin không? Quả đã ăn có quay lại khi đặt lại bước? | HUD: hiện nhưng không lưu / ẩn ô coin · Quả: giữ đã ăn / hồi lại | **Hiện, không lưu; giữ đã ăn** (bộ đếm bước 06 không về 0 khi chết) |
| Q8 | Tutorial Hub có lưu "bài đã xong" (dấu ✓ qua các phiên)? | (a) không lưu; (b) lưu bitmask trong save | **(a)** |
| Q9 | Bước Buff: buff chọn có tác dụng trong phần còn lại của tutorial? | (a) có, chỉ trong tutorial; (b) chỉ minh hoạ, không tác dụng | **(a)** |
| Q10 | Bỏ qua: hiện ở mọi bước hay chỉ sau Welcome? Hỏi xác nhận cả trong bài luyện tập? | – | **Mọi bước kể cả Welcome; bài luyện tập hỏi "Thoát bài luyện tập?"** |
| Q11 | Combo: game thật chỉ ×1.5 từ 5 lần phóng – tutorial không thể đạt (2 lượt + 1 lượt dẫm). Bước Combo yêu cầu gì? | (a) combo ≥ 2 khi ăn quả (chỉ thấy số combo tăng); (b) thêm quái để đạt 5 lần (dài hơn, khó hơn) | **(a)** |
| Q12 | Cài đặt: nút "Chất lượng đồ hoạ" (GDD §8) | (a) để Phase 7; (b) làm luôn (Thấp/Vừa/Cao → QualitySettings) | **(a)** |
| Q13 | Menu Tạm dừng trong run thật có thêm "Cài đặt" (GDD §8)? | (a) để Phase 7; (b) làm luôn ở 4d | **(a)** |

### Đã chốt (2026-12-05) – ghi vào GDD_v2 §10 #61–#66
- **Q1** (a) 13 bước; mỗi bước chữ tối đa 1–2 dòng ngắn; toàn bộ FTUE ~2–3 phút. **Q2** (a). **Q3** (a). **Q4** (a) + nút Bỏ qua.
- **Q5** đổi: save đã có tiến trình (từng chơi run / coin > 0 / sở hữu skin ngoài Classic / có huy hiệu) → tự đặt `ftueCompleted = true` (không chạy tutorial). Logic nằm trong `FtueRouter`.
- **Q11** (a) combo ≥ 2 + dòng giải thích "Liên tục 5 lần không chạm đất → x1.5".
- Q6–Q10, Q12, Q13: theo mặc định.

---
## Tiến độ
- **Phiên 4a – xong 2026-12-05** (573 EditMode + 47 PlayMode pass). Còn lại cho 4b: `TutorialDirector` + Intro Stage + chunk/zone, `ScriptedPointerSource` + bot, `demoDrag` từng bước (hiện để 0), `TutorialCatalog`/`TutorialStage` SO (hiện dữ liệu bước nằm trong `TutorialSteps.CreateDefault`). `SaveSystem.SetVolumes/SetLanguage` để 4d.
- **Phiên 4b – xong 2026-12-05** (587 EditMode + 49 PlayMode pass). Khác kế hoạch: chunk Intro Stage mô tả bằng code (`TutorialChunkLibrary`, không prefab/SO `TutorialStage`/`TutorialCatalog`); zone dựng bằng code (không prefab); mọi mặt đáp cách ≤5u nên Intro Stage ~46u (trong 40–60); bước Bẫy yêu cầu `Landed Z9`; nút Bỏ qua tạm bỏ qua ngay (xác nhận ở 4c). `demoDrag` tính lúc chạy bằng `TutorialLaunchPlanner`. Bot chơi hết FTUE ~40–60s (đôi lúc Slime cần vài lần thử).
- **Sửa sau test tay 4b + Phiên 4c – xong 2026-12-06.** Gộp Ngắm+Phóng (12 bước), Trái cây/Combo thành thẻ ghi chú, luật vượt bước, gợi ý Dậm (vòng Tap + slow-mo nhẹ chỉ khi đang bay), bố cục khung/nút Bỏ qua/nhãn "Hướng dẫn", bot Stomp tất định, trường `tutorial*` ghi vào `GameBalance.asset` (menu `Poinpy/Build/Apply Tutorial Balance`), overlay 4c (`TutorialOverlay` = khung + `SpotlightMask` chặn chạm + viền sáng + `HintGesture` Tap/Drag + hộp xác nhận Bỏ qua + Back/Esc, ẩn Pause). **Hoãn:** `TutorialWorldFx` (TUT_Hazard_Warning / Fruit_Collect / Stage_Clear) và khung dừng 1s cảnh báo bẫy (`tutorialHazardWarnSeconds` chưa dùng) → để phiên 4d/Phase 7.
- **Sửa sau test tay 4c + Phiên 4d – xong 2026-12-06.** Bỏ bước Buff (màn chọn buff chỉ hiện sau khi chạm Cổng), màn kết "Bạn đã sẵn sàng!" (`isFinale`, `tutorialReadySeconds` = 2s), 11 bước. Dòng mục tiêu đầu ải (`StageGoalBanner`, `GameEvents.StageRevealed`, `StageGoal`, `stageGoalHoldSeconds`/`stageGoalFadeSeconds`). `SettingsPopup` (Xem lại hướng dẫn, 2 slider lưu khi nhả tay/đóng, vi/en đổi ngay, "Hiện mục tiêu ải"), `HubScreen.Tutorial` + `TutorialHubScreen` (5 bài + Chơi toàn bộ, dấu OK theo phiên – `TutorialProgress`), `SaveSystem.SetVolumes/SetLanguage/SetShowStageGoal`. Q12/Q13 theo mặc định: chất lượng đồ hoạ + Cài đặt trong menu Tạm dừng để Phase 7.

