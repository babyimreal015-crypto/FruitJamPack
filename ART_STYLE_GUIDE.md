# FruitJam Pack — Art Style & UI Design Bible

> **Hướng dẫn dùng file này ở phiên chat mới:**
> Khi mở khung chat song song để làm UI cho các scene còn lại (`Home`, `Loading`, `WinModal`, `LoseModal`, `SettingsModal`, `Shop`...), chỉ cần nhắn:
> **"Đọc `ART_STYLE_GUIDE.md` và `AGENTS.md`, giữ đúng phong cách đồ họa này để làm phần [tên màn hình/UI] cho game FruitJam Pack."**

---

## 1. Bản sắc đồ họa cốt lõi (Core Visual Identity)
- **Chủ đề:** **Cozy Artisan Jam Bakery** (*Tiệm Mứt Thủ Công Nắng Mai*) — ấm cúng, ngọt ngào, thân thiện, gợi cảm giác quầy mứt thủ công ở chợ nông sản châu Âu.
- **Kỹ thuật vẽ:** **Hand-painted 2D Casual Mobile** (vẽ tay 2D mềm mại, chuyển sắc ấm, có độ bóng nhẹ ở kính/nút/hoa quả, đồng bộ cảm giác mượt mà như *Royal Match* / *Coffee Pack*).
- **Quy tắc đường viền (BẮT BUỘC):** Luôn dùng viền **nâu sô-cô-la đậm `#4A2B18`** (dày vừa, sắc nét, bo tròn mềm) — **KHÔNG BAO GIỜ dùng viền đen tuyền `#000000`**.
- **Độ phân giải & Khung hình:** Mobile Portrait **`9:16` (`1080 × 1920`)**, Unity URP 2D (`CanvasScaler`: Scale With Screen Size `1080×1920`, Match `0.5`).
- **Góc nhìn chuẩn:**
  - **UI / Khung / Biển gỗ / Nút bấm / Nhân vật:** **Chính diện 2D (`straight-on front-facing 2D`)**.
  - **Đạo cụ trên bàn (`board props`):** **Chính diện từ trên xuống (`straight-on front-facing top-down`)**, **TUYỆT ĐỐI KHÔNG xoay 45° isometric**.

---

## 2. Bảng màu chính thức (Color Palette)

| Nhóm màu | Tên gọi | Mã HEX | Ứng dụng trong UI |
| :--- | :--- | :--- | :--- |
| **Viền & Chữ đậm** | Deep Cocoa Brown | `#4A2B18` | Toàn bộ viền asset, viền chữ tiêu đề, chữ đậm trên nền kem |
| **Gỗ & Khung** | Warm Honey Oak | `#C88A4B` / `#A86D38` | Khung bảng gỗ, biển treo tiêu đề, khung popup/modal |
| **Gỗ tối / Bóng** | Dark Walnut | `#7A4A22` | Đáy viền nổi 3D của khung gỗ, đinh tán, viền đậm |
| **Bìa Kraft** | Bakery Kraft | `#D6A572` | Hộp đóng gói thủ công, thẻ phụ, chi tiết chỉ khâu |
| **Nền giấy / Thẻ** | Bakery Cream | `#FFF6E0` / `#FFF9EB` | Nền giấy bên trong bảng đơn hàng, khung Coin, nền Popup |
| **Nền gạch / Phông** | Warm Ceramic Tile | `#F5E9CE` | Ô bàn gạch men kem, nền phụ ấm nhẹ |
| **Điểm nhấn Caro** | Berry Red + Cream | `#C93B3B` + `#FFF7EA` | Khăn trải bàn caro đỏ-trắng, cờ dây trang trí, nơ ruy-băng đỏ |
| **Nút hành động chính** | Fresh Leaf Green | `#6CA64E` *(sáng `#8CC862`, bóng `#497A31`)* | Nút `Play`, `Next Level`, `Home`, `Settings`, `Retry` |
| **Nút phụ / Thưởng** | Warm Honey Orange | `#EE9830` *(bóng `#C46B18`)* | Nút `Revive`, `Bonus Harvest`, thẻ nổi bật |
| **Xu / Vàng** | Sunlit Apple Gold | `#FFE066` → `#F2A01F` *(viền `#7A4614`)* | Đồng xu táo vàng, sao thưởng, hào quang chiến thắng |
| **Nút tắt / Đóng** | Soft Berry Red | `#E24844` *(bóng `#A62C28`)* | Nút `X` đóng popup, nút `Exit`, huy hiệu số Booster |

### Bảng màu 6 vị Mứt (Signature 6 Flavors)
1. **Dâu tây (`Strawberry`):** `#D93848`
2. **Cam (`Orange`):** `#F29424`
3. **Kiwi (`Kiwi`):** `#78B832`
4. **Việt quất (`Blueberry`):** `#3E58B5`
5. **Nho tím (`Grape`):** `#7B3FA0`
6. **Dứa (`Pineapple`):** `#F2C22E`

---

## 3. Nhận diện Linh vật (Mascot Identity — BẮT BUỘC GIỮ ĐỒNG NHẤT)
- **Nhân vật:** **Chú gấu mật ong lông vàng óng** (**KHÔNG BAO GIỜ vẽ gấu nâu!**).
- **Đặc điểm cố định:**
  - Màu lông vàng mật ong tươi: **`#F2B429`** (chuyển bóng cam-vàng ấm nhẹ).
  - Có **chỏm tóc nhỏ xoăn nhẹ** trên đỉnh đầu.
  - Tai tròn, lòng tai màu **hồng đào nhạt (`#F4A7B9`)**.
  - Mõm màu **kem sáng (`#FFF2D6`)**, mũi nhỏ nâu đậm, mắt to tròn nâu ấm có điểm sáng long lanh, má ửng hồng.
  - Trang phục: **Áo phông trắng** mặc trong + **quần yếm màu vàng ấm (`#F0B938`) có 2 cúc trắng tròn** phía trước.
- **Biểu cảm hiện có (`Assets/Image/Bear_animation.png`):** Cười thân thiện (Idle), nháy mắt vui vẻ (Cheer), hào hứng/chúc mừng (Win), bất ngờ/tiếc nuối nhẹ dễ thương (Lose).

---

## 4. Ngôn ngữ thiết kế UI (UI Component Patterns — Đồng bộ với `JamPackGameplay`)

1. **Biển tiêu đề treo dây (`Header Ribbon`):**
   - Tấm bảng gỗ ấm bo tròn góc có vân gỗ vẽ tay, treo bằng 2 sợi dây thừng nhỏ ở góc trên, viền nâu `#4A2B18`. Dùng cho chữ `Level X`, `VICTORY!`, `SETTINGS`, `OUT OF SPACE!`.
2. **Khung Popup / Bảng thẻ (`Cozy Wooden Card`):**
   - Khung gỗ ấm bo góc ngoài + tờ giấy màu kem **`#FFF6E0`** đính bên trong bằng **4 đinh tán tròn xám nâu ở 4 góc** (giống hệt `CustomerOrderCard` trong Gameplay).
   - Có thể điểm xuyết vài **lá xanh nhỏ / cờ dây caro đỏ-trắng (`bunting flags`)** ở mép trên cho sinh động.
3. **Nút bấm (`Chunky Bakery Buttons`):**
   - Hình viên thuốc (pill) hoặc vuông bo góc tròn đầy đặn, có **dải sáng bóng mỏng ở cạnh trên** + **phần đế nổi dày ở cạnh dưới** tạo cảm giác bấm êm tay, viền `#4A2B18`.
   - Màu chính: **Xanh lá (`#6CA64E`)** cho hành động tiến tiếp (`Play`, `Next`, `Home`, `Settings`); **Cam mật ong (`#EE9830`)** cho nút phụ/hồi sinh; **Đỏ dâu (`#E24844`)** cho nút đóng `X` / thoát.
4. **Thanh Coin / Tài nguyên (`Coin Pill`):**
   - Khung viên thuốc nền kem `#FFF6E0` viền nâu ấm + icon đồng xu táo vàng bóng đặt chồng nhẹ sang mép trái.
5. **Typography (Kiểu chữ):**
   - **Font duy nhất:** `BalooBhaina-Regular SDF` (bo tròn mũm mĩm thân thiện).
   - **Chữ tiêu đề / Chữ nổi trên nền màu & hình:** Chữ **trắng `#FFFFFF`** + viền SDF **nâu đậm `#4A2B18`** (giống chữ `Level 1` và số đếm ngược Target).
   - **Chữ nội dung trên nền giấy kem:** Màu **nâu đậm `#4A2B18`**, không cần viền dày.
   - **Lưu ý font:** `BalooBhaina-Regular SDF` **không có ký tự Unicode đặc biệt** như `✓`, `◻` → dùng chữ `"OK"` hoặc icon ảnh thay thế.

---

## 5. Tài sản UI đã có sẵn trong `Assets/Image/` (Dùng lại, không vẽ thừa)
- **Nền (Backgrounds):** `bgmenu.png`, `bgloading.png`, `bggameplay.png`, `bgfruitjam.png`, `fruitbackground.png`
- **Thanh điều hướng Menu:** `menubar.png`, `menubar selected.png`, `menushape.png`, `menuselected.png`, `playbutton.png`, `iconstore.png`, `iconfactory.png`, `icongroup.png`, `iconcup.png`
- **Khung & Biểu tượng Gameplay:** `boarder_level.png`, `UI-Level.png`, `decoration_boarder.png`, `coinapple.png`, `icon_settings,home.png`, `loadingbar.png`, `count-badge-empty.png`
- **Thư mục Settings (`Assets/Image/FruitJamSettings/`):** `ban.png`, `Music.png`, `Sound.png`, `Vibration.png`, `Exit.png`
- **Mascot:** `Bear_animation.png`, `Assets/Image/FruitHarvest/Bear*.png`
- **Popup cần hoàn thiện / đồng bộ:** `WinModal`, `LoseModal`, `SettingsModal`, `LoadingScene`, `HomeScene`.

---

## 6. Bộ đuôi Prompt chuẩn (Copy ghép vào cuối mọi Prompt tạo ảnh UI)
> **Quy tắc dự án:** KHÔNG tự gọi tool sinh ảnh (`image-generator`), chỉ cung cấp prompt tiếng Anh sạch cho người dùng tự tạo ảnh.

**Đuôi Prompt chuẩn cho UI / Nút / Khung Popup:**
```text
cozy artisan jam bakery 2D mobile casual game UI art style, warm sunlit hand-painted shading, glossy soft highlights, warm honey-oak wood (#C88A4B), bakery cream (#FFF6E0), berry-red gingham accents (#C93B3B), leaf green buttons (#6CA64E), clean consistent dark cocoa brown outlines (#4A2B18), NO pure black outlines, STRAIGHT-ON FRONT-FACING 2D VIEW, NOT isometric, isolated cleanly on a pure solid white background (#FFFFFF), no drop shadow outside, no text, no watermark.
```

**Đuôi Prompt chuẩn khi có Linh vật Gấu Vàng:**
```text
cute golden-yellow honey bear mascot (#F2B429 fur, NOT brown bear), small curly hair tuft on top of head, soft pastel pink inner ears, cream muzzle, warm sparkly brown eyes, wearing a white t-shirt under warm yellow overalls with two white round buttons, cozy artisan jam bakery hand-painted 2D casual game illustration, clean dark brown outlines (#4A2B18), warm sunlit lighting, isolated on pure solid white background (#FFFFFF).
```
