# FruitJam Pack — Artisan Jam Studio (Project Context)

> File lưu trạng thái mới nhất của dự án. Khi mở khung chat mới, chỉ cần nhắn:
> **"Đọc `PROJECT_CONTEXT.md` rồi làm tiếp [việc bạn muốn làm]"**

---

## 1. Thông tin kỹ thuật & Bối cảnh môn học (PTIT)
- **Tên dự án:** FruitJam Pack — Artisan Jam Studio
- **Đường dẫn:** `d:\Users\FruitJam`
- **Engine:** Unity `6000.5.9f1` (URP 2D, Mobile Portrait `9:16` / `1080×1920`, Input System, **FMOD** đã tích hợp)
- **Scene chính:** `Assets/Scenes/JamPackGameplay.unity`
- **Bối cảnh 3 môn học dùng chung 1 dự án:**
  1. **Lập trình Game cơ bản (LTGCB) — Hạn mùng 9:** Báo cáo 4 chương theo format `BaocaoThuctap_CDIT.pdf` (Tổng quan → GDD + Level Design + Biểu đồ tuần tự → Xây dựng dự án + UI + Demo → Kết luận).
  2. **Lập trình Âm thanh — Hạn mùng 9:** Cùng format báo cáo trên + **thêm 1 chương riêng** về các kỹ thuật âm thanh FMOD đã áp dụng trong game.
  3. **Thiết kế Màn chơi (Level Design) — Hạn dài hơn:** Min **50 Level**, Excel khảo sát đối thủ (*Coffee Pack*, *Hexa Sort/Cake Sort*), phân tích mechanic + Difficulty Curve + Công thức độ khó + bản in nộp quyển.

---

## 2. Core Gameplay, Hệ thống Mục tiêu & 4 Mechanic Chính thức
- **Giao diện Mục tiêu (`CustomerOrderCard -> LevelTargets`):**
  - Mỗi màn có object riêng **`LevelTarget_1..20`** trên Hierarchy để tự do chỉnh tay ảnh, kích thước, vị trí và màu chữ (không nền chữ nhật); code chỉ bật đúng `LevelTarget_N` và cập nhật số đếm ngược (tất cả đều **trừ `-1` cho mỗi lần đóng đủ 1 giỏ 6 hũ**):
    1. **Giỏ Picnic (`PicnicBaskets`):** `[Icon Giỏ Picnic + số đếm ngược: 4 → 3... → OK]` (-1 mỗi giỏ bất kỳ)
    2. **Hũ theo Vị (`FlavorJars`):** `[Icon Hũ vị cụ thể + số đếm ngược: 3 → 2 → 1 → OK]` (-1 mỗi lần đóng xong 1 giỏ 6/6 đúng vị đó!)
    3. **Ô Lát Hoa Quả (`StampedTiles`):** `[Icon Lát Hoa Quả + số đếm ngược: 3 → 2 → 1 → OK]` (-1 mỗi ô lát quả được đóng giỏ đúng vị)
- **4 Mechanic Độc quyền mở khóa dần (Lv 1–20 & mở rộng tới Lv 50 — đã bỏ hoàn toàn Hộp 2-HP):**
  1. **Lv 5 — Hộp Quà Cản (`Crate Blocker` — chỉ 1-HP):** Chặn cứng ô bàn, đóng giỏ ở **ô kề cạnh** để phá tan với animation thu nhỏ rắn (không mờ alpha).
  2. **Lv 8 — Ô Lát Hoa Quả Chỉ Định (`Fruit Slice Tile`):** Những lát hoa quả thái lát (6 vị: Dâu, Cam, Kiwi, Việt Quất, Nho, Dứa) trải trọn dưới 1 ô bàn (vẫn đặt khay lên được). Chỉ khi đóng gói `6/6` **đúng vị quả ngay trên ô đó** thì lát quả mới bay lên trừ mục tiêu.
  3. **Lv 10 — Khay Đôi Dọc Domino (`2×1`):** Mở khóa từ **Level 10+** cùng vị thứ 5 (Nho). Hai khay xếp **nằm dọc**, giữ nguyên kích thước 1 khay bình thường (`scale = 0.92f` trên kệ, `1.0f` khi kéo/đặt), chiếm 2 ô dọc kề nhau trên bàn `4×4`.
  4. **Lv 12 — Khay Đậy Nắp Buộc Nơ (`Covered Ribbon-Locked Tray`):** Khay đặt sẵn trên bàn được đậy nắp trong suốt/lồng kính rồi buộc dây ruy-băng khóa cứng (vẫn thấy hũ bên trong nhưng không thể nhảy đi/nhận hũ). Đóng gói 1 giỏ ở **ô kề cạnh** để mở nắp cắt dây → khay mở khóa và lập tức kích hoạt chuỗi nhảy hũ!
- **Bảng 50 Level & Công thức Độ khó (thang 100 điểm, đường răng cưa Sawtooth):**
  - File CSV mở thẳng bằng Excel: `Docs/FruitJam_50Levels.csv`
  - Công thức trong `JamPackTypes.cs`:
    `DI(L) = 8.5*(F - 3) + 1.4*(Beq - 4) + Gspec + 24*D + 3.6*C + 3.0*S + 2.8*R + 6.0*M` (Lv 1 = `0.6`, Lv 50 = `98.8`).

---

## 3. Phong cách đồ họa (Art Style)
- **Chủ đề:** Cozy Artisan Jam Bakery, vẽ tay 2D màu ấm, viền nâu đậm `#4A2B18`.
- **Mascot:** Gấu vàng mật ong (`#F2B429`, chỏm tóc nhỏ, tai trong hồng nhạt, mõm kem, áo phông trắng + yếm vàng 2 cúc trắng) — **không bao giờ dùng gấu nâu**.
- **Top HUD đã hoàn thiện:** Coin táo vàng + khung kem, biển gỗ `Level X` treo dây, nút `Home` & `Settings` nền xanh lá (`#6CA64E`), cờ dây caro đỏ-trắng.

---

## 4. Script, File JSON 50 Màn & Công cụ Hierarchy
- `Assets/Resources/JamPackLevels.json` (`schemaVersion = 4`): **File JSON chứa toàn bộ dữ liệu 50 màn chơi** (tự động xuất & đọc trực tiếp, Lv 1–9 `dominoChance = 0`, Lv 10+ mở Khay Đôi Dọc `DominoV2x1`).
- `SpriteCatalog_Hierarchy` (nằm ngay đầu `JamPackGameplayRoot` trên cửa sổ **Hierarchy**): Chứa các object gắn sẵn `Image` (`Mechanic_Crate1HP`, `Mechanic_RibbonLock`, `FruitSlice_Strawberry..Pineapple`, `Goal_PicnicBasket`, `Jar_Strawberry..Pineapple`) để kéo thả `Source Image` trực tiếp trên Hierarchy.
- `Assets/Script/JamPack/JamPackTypes.cs`: Bộ đọc/xuất JSON `JamPackLevels.json`, công thức `CalculateDifficultyIndex()`, và dữ liệu gốc 50 màn.
- `Assets/Script/JamPack/JamPackGameplayController.cs`: Toàn bộ gameplay, 4 Mechanic (hỗ trợ 6 ảnh `FruitSlice_*` riêng cho 6 loại quả), đồng bộ `SpriteCatalog_Hierarchy` & `LevelTargets`. **Tuyệt đối không chạy rebuild đè lên UI trong Scene.**
- `Assets/Editor/JamPackGameplayControllerEditor.cs`: Tự động đồng bộ Hierarchy + JSON khi mở Unity; bảng **`Quick Level Switcher`** + phím tắt **`F7`** (lùi màn) / **`F8`** (màn tiếp theo) hoạt động cả Edit Mode lẫn Play Mode.
- `Assets/Script/JamPack/JamPackMascotAnimator.cs` & `Assets/Editor/JamPackMascotAnimatorEditor.cs`: 1-Image 4-pose (`Bear_animation_0..3`) + Edit Mode Preview.
- `Assets/Script/AudioSettingsUI.cs` & `Assets/Script/LevelResultAudio.cs`: Quản lý FMOD Bus (`bus:/Music`, `bus:/SFX`) và nhạc Win/Lose.

---

## 5. Danh sách Ảnh đang thiếu trong Unity (Gán trực tiếp trên Hierarchy → `SpriteCatalog_Hierarchy`)
Mở `JamPackGameplayRoot → SpriteCatalog_Hierarchy` trên cửa sổ **Hierarchy**, chọn từng object và kéo ảnh vào **`Image → Source Image`**:
1. **`FruitSlice_Strawberry` .. `FruitSlice_Pineapple`** *(6 ảnh Lát Hoa Quả trải trọn 1 ô sàn bàn cho 6 vị Dâu, Cam, Kiwi, Việt Quất, Nho, Dứa — từ Lv 8)* — hiện đang fallback ô trắng + icon hũ nhỏ cho tới khi kéo ảnh lát quả vào.
2. **`Mechanic_RibbonLock`** *(Nắp đậy trong suốt / lồng kính có buộc ruy-băng úp lên khay gỗ — từ Lv 12)* — hiện là dải băng trắng ngang trên khay.
3. **UI Pop-up hoàn thiện để chụp ảnh báo cáo:** `WinModal`, `LoseModal`, `SettingsModal`.
*(Lưu ý: Đã bỏ hoàn toàn `Crate 2-HP`, chỉ dùng `Mechanic_Crate1HP` đã gắn sẵn `blockcrate_0`!)*.

---

## 6. Hệ thống Âm thanh FMOD (Cho môn Lập trình Âm thanh — Hạn mùng 9)
- **FMOD Events đã có sẵn trong Bank (`FMODStudioCache.asset`):**
  - BGM: `event:/MusicMagicSort/Gameplay`, `event:/MusicMagicSort/LoadingScene`
  - SFX: `event:/SFX/Notes/DO`, `Re`, `Mi`, `Fa`, `Sol`, `La`, `Si` *(dùng làm Melodic Combo Escalation khi hũ nhảy liên hoàn!)*, `event:/SFX/BottleSelected`, `event:/SFX/Pouring`, `event:/SFX/BottleComplete`, `event:/UI/Click`, `event:/SFX/Win`, `event:/SFX/Lose`.
- **Cần làm tiếp:** Tích hợp gọi FMOD Events vào `JamPackGameplayController.cs` (kéo/thả khay, chuỗi nốt `DO..Si` khi hũ nhảy, đóng nắp/giỏ, vỡ hộp 1HP/2HP, cắt dây Ruy-Băng, thu hoạch Ô Khuôn Vị, dùng Booster) → sau đó viết Chương Kỹ thuật Âm thanh cho báo cáo mùng 9.

---

## 7. Quy tắc làm việc bắt buộc (trong `AGENTS.md`)
1. **KHÔNG BAO GIỜ tự gọi `image-generator`** — chỉ viết prompt tiếng Anh sạch để user tự gen.
2. **KHÔNG tự gọi `browser`** trừ khi user yêu cầu.
3. **Trả lời ngắn gọn bằng tiếng Việt**, giữ nguyên bố cục Scene UI user đã căn chỉnh.
