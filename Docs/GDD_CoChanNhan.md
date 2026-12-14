# Cổ Chân Nhân — Tài liệu thiết kế game (GDD)

> Phiên bản tài liệu: 0.3 — 14/12/2026
> Dự án Unity: `D:\Work\Kien Tri Le\My project` (Unity 6, URP 2D)
> Tác giả game: Nguyễn Hồ Phúc Thịnh — dựa trên tiểu thuyết *Cổ Chân Nhân* (Cổ Chân Nhân / Reverend Insanity) của Cổ Chân Nhân (蛊真人), đã được tác giả đồng ý cho chuyển thể.

---

## Mục lục

1. [Tổng quan](#1-tổng-quan)
2. [Bối cảnh & câu chuyện](#2-bối-cảnh--câu-chuyện)
3. [Vòng lặp gameplay](#3-vòng-lặp-gameplay)
4. [Hệ thống tu luyện](#4-hệ-thống-tu-luyện)
5. [Chân nguyên](#5-chân-nguyên)
6. [Cổ trùng](#6-cổ-trùng)
7. [Sát chiêu](#7-sát-chiêu)
8. [Chiến đấu](#8-chiến-đấu)
9. [Kẻ địch](#9-kẻ-địch)
10. [Vật phẩm & kinh tế](#10-vật-phẩm--kinh-tế)
11. [Giao diện (UI / HUD)](#11-giao-diện-ui--hud)
12. [Mỹ thuật & animation](#12-mỹ-thuật--animation)
13. [Kiến trúc code](#13-kiến-trúc-code)
14. [Dữ liệu: JSON → ScriptableObject](#14-dữ-liệu-json--scriptableobject)
15. [Sprite sheet + JSON trong Unity](#15-sprite-sheet--json-trong-unity)
16. [Vấn đề đã biết](#16-vấn-đề-đã-biết)
17. [Lộ trình](#17-lộ-trình)

---

## 1. Tổng quan

| Mục | Nội dung |
|---|---|
| Thể loại | Action RPG 2D góc nhìn từ trên xuống (top-down), pixel art |
| Chế độ | Offline, chơi đơn. Giai đoạn đầu chia sẻ cho bạn bè chơi thử qua một server nhỏ |
| Nền tảng | PC (Windows) |
| Engine | Unity 6, URP 2D, Input System, Addressables |
| Mục tiêu | Bản hoàn chỉnh, chuyên nghiệp để đưa vào portfolio và chia sẻ cho bạn bè |

**Điểm khác biệt (pillars):**

1. **Cổ là tất cả** — mọi kỹ năng đến từ Cổ trùng. Người chơi phải *nuôi*, *bảo dưỡng* và *hợp luyện* Cổ, không có cây kỹ năng truyền thống.
2. **Chân nguyên là tài nguyên chiến đấu** — mỗi lần thôi động Cổ là một lần rút chân nguyên trong không khiếu. Hết chân nguyên là hết đường.
3. **Thế giới tàn nhẫn, lợi ích trên hết** — đúng tinh thần nguyên tác: lựa chọn ích kỷ thường có lợi, đạo đức có giá.

---

## 2. Bối cảnh & câu chuyện

- **Thế giới:** Cổ giới. Giai đoạn đầu bám theo arc *Thanh Mao Sơn* (sơn trại Cổ Nguyệt).
- **Nhân vật chính:** `player_001` — tên hiện tại trong data là *Tuyết Đồng*, tư chất **Bính**, Cổ bản mệnh **Nguyệt Quang Cổ**.
- **Cấu trúc:** chia chương theo arc nguyên tác. Mỗi chương = 1 khu vực bản đồ + 1 trùm.

| Chương | Khu vực | Mục tiêu chính | Trùm |
|---|---|---|---|
| 1 | Sơn trại & rừng trúc | Khai khiếu, nhận Cổ đầu tiên, học nuôi Cổ | Bách Lang Vương |
| 2 | Hang đá / bầy sói | Hợp luyện Cổ nhị chuyển đầu tiên | (dự kiến) |
| 3+ | Theo nguyên tác | — | — |

---

## 3. Vòng lặp gameplay

**Vòng ngắn (vài phút):**
Khám phá → gặp địch → thôi động Cổ (tốn chân nguyên) → thắng → nhặt nguyên liệu / nguyên thạch.

**Vòng trung (một buổi chơi):**
Về sơn trại → cho Cổ ăn → hấp thu nguyên thạch hồi chân nguyên → hợp luyện Cổ mới → đi khu vực mạnh hơn.

**Vòng dài:**
Đột phá tiểu cảnh giới → đột phá chuyển → chân nguyên đổi màu, dùng được Cổ chuyển cao hơn → mở chương mới.

---

## 4. Hệ thống tu luyện

### 4.1 Chuyển (rank) & tiểu cảnh giới

| Chuyển | Màu chân nguyên | Tiểu cảnh giới |
|---|---|---|
| Nhất chuyển | Thanh Đồng: xanh lục → biếc → đậm → sẫm | Sơ → Trung → Cao → Đỉnh phong |
| Nhị chuyển | Xích Thiết (đỏ sắt) | như trên |
| Tam chuyển | Bạch Ngân (trắng bạc) | như trên |
| Tứ chuyển | Hoàng Kim (vàng) | như trên |
| Ngũ chuyển | Tử Tinh (tím) | như trên |

Trong code: `EssenceGrade` (1–5) và `EssenceStage` (Initial / Middle / Upper / Peak). Tiểu cảnh giới làm chân nguyên **đậm dần** và tinh tuý gấp đôi mỗi bậc (xem mục 5).

### 4.2 Tư chất (Aptitude)

Đọc từ `Database/Aptitude.json`. Tư chất quyết định **lượng chân nguyên tối đa** và **tốc độ hồi**.

| Mã | Tên | Chân nguyên | Hồi/giờ |
|---|---|---|---|
| Giap | Giáp | 8 – 9.8 | 0.8 |
| At | Ất | 6 – 7.9 | 0.6 |
| Binh | Bính | 4 – 5.9 | 0.4 |
| Dinh | Đinh | thấp nhất | — |
| (10 loại) | Thập Tuyệt Thể: Thái Nhật Dương Mãng, Cổ Nguyệt Âm Hoang, Bắc Minh Băng Phách, Sâm Hải Luân Hồi, Viêm Hoàng Lôi Trạch, Vạn Kim Diệu Hoa, Đại Lực Chân Vũ, Tiêu Dao Trí Tâm, Hậu Thổ Nguyên Ương, Vũ Trụ Đại Diễn | 100% | đặc biệt |

### 4.3 Không khiếu (Aperture)

Đọc từ `Database/Aperture.json` → `Aperture_SO`.

- `aperture_wall` — vách không khiếu: `type`, `stability` (độ ổn định), `recovery_Rate`.
- `primevalEssence` — chân nguyên: `current`, `max`, `color`.
- `guList` — các Cổ đang nằm trong không khiếu (thứ tự, số lần dùng, bonus chí mạng).

---

## 5. Chân nguyên

### 5.1 Đơn vị: thành và phần

- **Thành** = 10% thể tích không khiếu. **Phần** = 1% (1 thành = 10 phần).
- Tư chất quyết định nguyên hải đầy nhất chiếm bao nhiêu thể tích không khiếu. Bính đẳng 44% → đầy nhất **4.4 thành** ("bốn thành bốn").
- Trong game, `Current` và `Max` của `PrimevalEssence` đều tính bằng thành. Cách viết `3.6` nghĩa là ba thành sáu phần.

### 5.2 Hai thứ khác nhau: lượng và chất

| | Ý nghĩa | Thay đổi khi nào |
|---|---|---|
| **Lượng** (thể tích) | Bao nhiêu nước trong không khiếu | Dùng Cổ thì giảm; hấp thu nguyên thạch hoặc tự hồi thì tăng |
| **Chất** (độ tinh tuý) | Mỗi thành nước "đáng giá" bao nhiêu | Đột phá tiểu cảnh giới / chuyển |

Theo nguyên tác (Nhất chuyển):

| Tiểu cảnh giới | Màu chân nguyên | Giá trị 1 thành (quy về xanh lục) |
|---|---|---|
| Sơ giai | Xanh lục | 1 |
| Trung giai | Xanh biếc | 2 |
| Cao giai | Xanh đậm | 4 |
| Đỉnh phong | Xanh sẫm | 8 |

"Một thành xanh sẫm tương đương hai thành xanh đậm, bốn thành xanh biếc, tám thành xanh lục." Càng đậm càng tinh tuý.

### 5.3 Công thức tiêu hao khi thôi động Cổ

Giá trong `GU.json` (`consumption.amount`) là **số thành chân nguyên sơ giai, cùng chuyển với Cổ**.

```
bậc tinh tuý = (chuyển người dùng - chuyển của Cổ) × 4 + tiểu cảnh giới   (sơ 0, trung 1, cao 2, đỉnh 3)
thể tích thực tốn = giá gốc ÷ 2^(bậc tinh tuý)
```

- Cổ chuyển **cao hơn** người dùng: không thôi động được (event `TierTooHigh`).
- Không đủ thể tích: không thôi động được (event `ConsumeFailed`).
- Phần **trong một chuyển** (×2 mỗi tiểu cảnh giới) lấy đúng từ nguyên tác. Phần **giữa các chuyển** (×16 mỗi chuyển, tức tiếp tục nhân đôi qua 4 tiểu cảnh giới) là đề xuất của game để công thức liền mạch. Đoạn trích chỉ mô tả quy đổi trong Nhất chuyển, nên phần này có thể chỉnh lại khi đối chiếu thêm nguyên tác.

**Bảng tính với Bính đẳng (đầy 4.4 thành), Nhất chuyển:**

| Cổ (giá gốc) | Sơ giai | Trung giai | Cao giai | Đỉnh phong |
|---|---|---|---|---|
| Nguyệt Quang Cổ (1) | 1 thành → dùng 4 lần | 0.5 → 8 lần | 0.25 → 17 lần | 0.125 → 35 lần |
| Ngọc Bì Cổ (6.4) | 6.4 → **không đủ** | 3.2 → 1 lần | 1.6 → 2 lần | **0.8 (tám phần)** → 5 lần |
| Tiểu Quang Cổ (0.5) | 0.5 | 0.25 | 0.125 | 0.0625 |
| Huyết Tỵ Cổ (0.25) | 0.25 | 0.125 | 0.0625 | 0.03 |

**Đối chiếu đoạn trích:** Phương Nguyên ở Nhất chuyển đỉnh phong, Bính đẳng (đầy 4.4), còn 3.6, tức mất 0.8 thành xanh sẫm = 0.8 × 8 = 6.4 thành xanh lục. Con số 6.4 trong `GU.json` **không sai**. Chỗ thiếu là code chưa quy đổi theo tiểu cảnh giới. Nhân vật trong data đang ở sơ giai, nên chưa dùng nổi Ngọc Bì Cổ. Điều này khớp tinh thần nguyên tác: phải tu lên mới dùng được Cổ tốn kém.

> Lưu ý: đoạn trích có câu "nhiều lần sử dụng Ngọc Bì cổ", nên 8 phần có thể là **tổng** của nhiều lần dùng trong trận chứ không phải một lần. Nếu theo cách hiểu đó thì giá một lần nhỏ hơn 6.4. Game đang chọn cách hiểu "một lần = 6.4 sơ giai" vì nó tạo mốc tiến trình rõ ràng. Nếu muốn đổi, chỉ cần sửa số trong JSON.

### 5.4 Hồi phục

- **Tự hồi:** không khiếu tự sinh chân nguyên rất chậm (`naturalRegenPerSecond`, mặc định 0.005 thành/giây), chỉ bắt đầu sau `regenDelay` giây không dùng.
- **Hấp thu Nguyên Thạch:** `StartAbsorbing(sốViên)` trả về số viên thực sự dùng (bên gọi tự trừ trong túi). Mỗi viên nạp `essencePerStone` thành (mặc định 1) trong `secondsPerStone` giây (mặc định 3). Nước **dâng dần**, không tăng tức thì như bình mana.
- `CancelAbsorbing()` ngắt giữa chừng (bị đánh, di chuyển) và trả về số viên chưa hấp thu để hoàn lại.
- Đột phá (`SetGrade`) giữ nguyên thể tích, chỉ đổi màu và độ tinh tuý.

### 5.5 Thanh chân nguyên tròn

Quả cầu trong ô tròn giữa `HUDmain` **chính là không khiếu**:

- **Mặc định:** mặt nước phẳng lặng, không gợn.
- **Mực nước theo thể tích thật:** quả cầu = 10 thành. Bính đẳng đầy nhất chỉ tới 44% thể tích khối cầu (tính theo thể tích hình cầu, không phải chiều cao). Một vạch đứt đánh dấu giới hạn tư chất. Tắt `loreVolumeFill` để quay về kiểu bình mana (đầy = max).
- **Con số** ở giữa: lượng hiện có (to) và tối đa (nhỏ), đơn vị thành, chạy số khi tăng/giảm.
- **Dùng Cổ tốn ít** so với lượng đang có: nước chuyển động nhanh, nổi sóng to. Độ lớn sóng tỉ lệ với `lượng dùng ÷ lượng đang có`. Sóng lắng dần về phẳng lặng (đoạn cuối chính là gợn nhẹ kiểu 16 frame cũ).
- **Dùng Cổ tốn nhiều** (≥ `surgeThreshold`, mặc định 25% lượng đang có): sóng **cuộn trào**, đầu sóng nhọn, bạc bọt, bọt bắn lên thành cầu.
- **Vệt trắng:** khi nước tụt, phần vừa mất hiện thành vệt trắng, đứng yên 0.45 giây rồi tụt theo.
- **Hấp thu nguyên thạch:** hạt sáng rơi vào, bong bóng nổi từ đáy, mặt nước gợn nhẹ, mực nước dâng chậm.
- **Màu:** Nhất chuyển đổi màu theo tiểu cảnh giới (xanh lục → biếc → đậm → sẫm). Chuyển cao hơn: Xích Thiết, Bạch Ngân, Hoàng Kim, Tử Tinh, đậm dần theo tiểu cảnh giới.

**Cách làm:** nước được vẽ pixel art bằng code (`EssenceLiquidSim`), 192×192, chạy 14 khung/giây cho cảm giác vẽ tay. Lý do không dùng sprite vẽ sẵn: sóng phải to/nhỏ **liên tục** theo tỉ lệ tiêu hao, mực nước đổi liên tục, vệt trắng và con số cũng đổi liên tục. Nếu làm bằng sprite thì cần rất nhiều bộ frame cho từng mức.

**File:**

| File | Vai trò |
|---|---|
| `Scripts/Aperture/EssenceGrade.cs` | Phẩm chất, tiểu cảnh giới, bảng màu |
| `Scripts/Aperture/PrimevalEssence.cs` | Logic: quy đổi, tiêu hao, tự hồi, hấp thu nguyên thạch, event |
| `Scripts/UI/EssenceLiquidSim.cs` | Mô phỏng + vẽ nước, vệt trắng, con số (C# thuần, không phụ thuộc Unity) |
| `Scripts/UI/PrimevalEssenceOrb.cs` | Đẩy hình lên `RawImage`, nối event |
| `Scripts/Editor/EssenceOrbTools.cs` | Import pixel art + menu tạo hierarchy |
| `Sprite/UI/EssenceOrb/essence_orb_back.png`, `essence_orb_gloss.png` | Nền và bóng kính |

**Hierarchy:**

```
EssenceOrb      (PrimevalEssenceOrb)
├─ Back         (Image: essence_orb_back)
├─ Liquid       (RawImage – texture tạo bằng code)
└─ Gloss        (Image: essence_orb_gloss)
```

**Cài đặt:**

1. Player → Add Component → `PrimevalEssence`.
2. Chọn ô tròn của HUD trong Canvas → **Tools → Co Chan Nhan → Tao Orb Chan Nguyen**.
3. Thử trong Play Mode: chuột phải component `PrimevalEssence` → các mục `Test: ...`.

**Gọi từ code Cổ:**

```csharp
if (essence.TryActivateGu(gu))   // tự quy đổi theo chuyển + tiểu cảnh giới
{
    // thôi động thành công
}

int used = essence.StartAbsorbing(inventory.CountOf("nguyen_thach"));
inventory.Remove("nguyen_thach", used);
```

---

## 6. Cổ trùng

### 6.1 Dữ liệu (`GU.json` → `GU_SO`)

| Trường | Ý nghĩa |
|---|---|
| `code`, `name` | Mã và tên Cổ |
| `dao` | Lưu phái: Light (Quang), Earth (Thổ), Blood (Huyết), Space (Vũ)... |
| `tier` | Chuyển của Cổ (cần cảnh giới tương ứng để dùng) |
| `category` | CongPhat (công phạt), PhongThu (phòng thủ), TraThám (trinh sát), Chứa đồ... |
| `feeding` | Thức ăn, số lượng, lượng no hồi lại |
| `consumption` | Kiểu tiêu hao (`onUse`) và lượng chân nguyên |
| `effect` | `damage` / `shield` / `buff` / `scout` / `storage` |
| `stats` | Độ bền, ý chí, độ đói, tốc độ đói, chí mạng |

### 6.2 Cổ hiện có

| Cổ | Chuyển | Lưu phái | Chân nguyên/lần |
|---|---|---|---|
| Nguyệt Quang Cổ | 1 | Light | 1 |
| Ngọc Bì Cổ | 1 | Earth | 6.4 (sơ giai; đỉnh phong chỉ 0.8) |
| Tiểu Quang Cổ | 1 | Light | 0.5 |
| Huyết Tỵ Cổ | 1 | Blood | 0.25 |
| Tam Nang Oa Cổ | 1 | Space | 0.25 |
| Nguyệt Mang Cổ | 2 | Light | 1 |
| Nguyệt Nghê Thường Cổ | 2 | Light | 1.5 |

### 6.3 Nuôi Cổ

- Mỗi Cổ có độ đói tăng theo `hungerSpeed`. Đói quá lâu → Cổ chết.
- Cho ăn đúng thức ăn (`feeding.code` hoặc `foodTags`) để hồi `hungerRestore`.
- Đây là vòng lặp "chăm sóc" giữ người chơi quay lại sơn trại.

### 6.4 Hợp luyện (`Recipes.json`)

- Công thức gồm: Cổ đích, chuyển, độ khó, tỉ lệ thành công gốc, yêu cầu (ý chí tối thiểu, cảnh giới tối thiểu), nguyên liệu, các bước.
- Nguyên thạch có lượng `"variable"` → cần quy tắc tính cụ thể (xem mục 16).

### 6.5 Hệ thống hiệu ứng (Strategy pattern)

`Scripts/DataModel/GU/Effect/`: `IEffectStrategy` → `DamageEffectStrategy`... được tạo qua `EffectStrategyFactory`. Mục tiêu nhận hiệu ứng qua interface (`IDamageReceiver`...). Giữ hướng này và thêm strategy cho shield / buff / scout / storage.

---

## 7. Sát chiêu

`Killer_Moves.json`: tổ hợp nhiều Cổ thôi động theo thứ tự.

- Ví dụ: **Nguyệt Mang Trảm** = Nguyệt Quang Cổ → Tiểu Quang Cổ. "Tạo một lưỡi sáng chém rách mọi bóng tối."
- Tổng chân nguyên = tổng tiêu hao các Cổ trong chuỗi (có thể giảm bằng hệ số sát chiêu).
- Thiếu Cổ hoặc thiếu chân nguyên giữa chừng → sát chiêu thất bại, mất phần chân nguyên đã dùng.

---

## 8. Chiến đấu

- Di chuyển 8 hướng (WASD), đánh thường (`Punch`), thôi động Cổ bằng phím tắt slot.
- Đánh thường: `OverlapCircleAll` tại `attackPoint`, sát thương = `strength`, có knockback.
- Chỉ số người chơi: health, hp_res, strength, defense, resistance, speed, critical, critical_Damage, luck.
- Kẻ địch có AI (tìm đường A* 2D), knockback, tiếng hú (`Enermy_howl`).

---

## 9. Kẻ địch

| Mã | Tên | Chuyển | Hành vi |
|---|---|---|---|
| old_wolf | Sói Già | 1 | Hung hăng; bỏ chạy khi máu < 20%. Đề xuất `damage: 11` |
| basic_wolf | Sói | 1 | Hung hăng |
| hundred_beast_king_wolf | Bách Lang Vương | 2 | Trùm chương 1 |

**Đề xuất chỉ số Sói Già:** Sói thường có damage 15, crit 0.3, speed 1.3. Sói già yếu và chậm nhưng liều mạng, nên:

| Chỉ số | Sói Già | So với Sói |
|---|---|---|
| health | 100 | 83% |
| damage | **11** | ~75% |
| defense | 2 | 50% |
| speed | 0.7 | 54% |
| critChance | 0.1 | thấp hơn: già, đánh không hiểm |

Nếu sát thương tính theo `damage × 100 / (100 + defense)`, với defense 30 của người chơi: Sói Già cắn ~8.5 máu/lần (~12 lần mới chết), Sói thường ~11.5 (~9 lần). Sói Già thành con quái tập đánh hợp lý cho đầu chương 1. Nhớ đổi key `" "` thành `"damage"` cho khớp hai con sói còn lại.

Mỗi địch có `behavior` (loại, điều kiện, độ ưu tiên), `skills`, `guList`, `drops` (mã, tỉ lệ, min/max).

---

## 10. Vật phẩm & kinh tế

| Vật phẩm | Loại | Công dụng |
|---|---|---|
| Nguyên Thạch | Tiền tệ | Hồi chân nguyên, nguyên liệu hợp luyện, mua bán |
| Cánh Hoa Nguyệt Lan | Thức ăn Cổ | Nuôi Nguyệt Quang Cổ |
| Vòng Ngọc Bích | Nguyên liệu | Thức ăn cho Ngọc Bì Cổ (tag jade) |
| Bùn | Nguyên liệu | — |

---

## 11. Giao diện (UI / HUD)

- **HUDmain** (1950×436): khung dưới màn hình. Ô tròn giữa = **thanh chân nguyên** (mục 5.2), thanh ngang bên phải = máu.
- **Ô Cổ (Gu slots)**: prefab `Frefabs/Gu_slots.prefab` — hiện icon Cổ, thời gian hồi, mờ đi khi không đủ chân nguyên.
- **Feedback**: `FeedbackUI` / `FeedbackSender` gửi góp ý từ bạn bè chơi thử.
- Phông chữ phải có đủ dấu tiếng Việt (TextMeshPro font asset có dải ký tự tiếng Việt).

---

## 12. Mỹ thuật & animation

### 12.1 Phong cách

- Pixel art, lọc **Point**, không nén, không mipmap.
- Gam màu tối, rêu phong, ánh sáng lạnh của ánh trăng (hợp Nguyệt Quang Cổ).

### 12.2 Nhân vật & kẻ địch 8 hướng

| Thứ tự | Hướng | Ghi chú |
|---|---|---|
| 0 | S (xuống) | vẽ tay |
| 1 | SW | vẽ tay |
| 2 | W | vẽ tay |
| 3 | NW | vẽ tay |
| 4 | N (lên) | vẽ tay |
| 5 | NE | có thể **lật ngang** NW |
| 6 | E | có thể **lật ngang** W |
| 7 | SE | có thể **lật ngang** SW |

- Chỉ cần vẽ 5 hướng; 3 hướng còn lại lật sprite (`flipX`), tiết kiệm ~40% công vẽ.
- Mỗi hướng cần: Idle, Walk, Run/Chase, Attack, Hurt, Death (+ Howl cho sói).
- Animator: dùng **Blend Tree 2D (Simple Directional)** với tham số `moveX`, `moveY`, lưu hướng nhìn cuối cùng (`lastX`, `lastY`) để Idle quay đúng hướng.
- Code di chuyển hiện tại chỉ lật trái/phải (`Flip()`), sẽ thay bằng việc truyền vector hướng vào Animator.

### 12.3 Làm mượt animation vẽ tay

Nguyên tắc khi sửa các animation cũ:
- Thời lượng frame không đều (hold) cho chuyển động có nhịp (anticipation → action → recovery), không để mọi frame 100 ms.
- Giữ khối lượng (volume) nhất quán giữa các frame: đầu, thân không co giãn ngẫu nhiên.
- Thêm frame trung gian (inbetween) ở đoạn chuyển động lớn.
- Animation lặp: frame cuối phải nối liền frame đầu.
- Chân nguyên trong cầu cũ (`ore.aseprite`, 30 frame vẽ tay) đã được thay bằng nước vẽ pixel art bằng code, nên sóng to nhỏ theo tỉ lệ và luôn liền mạch.

### 12.4 Danh sách asset

| Asset | File | Trạng thái |
|---|---|---|
| Player idle | `Sprite/FY_idle1-9.png` | Có (1 hướng) |
| Player run | `Sprite/run_1.aseprite` (12 frame) | Có (1 hướng) |
| Player punch | `Sprite/Animation/Player/FY_punch.aseprite` (15 frame) | Có (1 hướng) |
| Sói | `Sprite/Enermy/Wolf 02/wolf.aseprite` — tag walk 0–10, attack 11–17, idle 18–23 | Có (1 hướng) |
| Sói chạy / hú | `wolf_fast_run.aseprite`, `wolf_howl.aseprite` | Có |
| Chân nguyên trong cầu | Vẽ bằng code (`EssenceLiquidSim`) + `Sprite/UI/EssenceOrb/` (nền, bóng kính) | **Mới** |
| 8 hướng player / sói | — | Chưa làm |

---

## 13. Kiến trúc code

### 13.1 Hiện tại

```
Scripts/
├── DataModel/        JSON model + ScriptableObject + importer cho từng loại dữ liệu
├── Player/           PlayerData (Player.cs), PlayerMovement, PlayerCombat
├── Enermy/           movement (A*), combat, health, knockback, howl
├── UI/               Health (rỗng), FeedbackUI, FeedbackSender
└── TileMap Scripts/  Elevation Entry/Exit
```

### 13.2 Hướng tái cấu trúc

Mục tiêu: tách **dữ liệu**, **logic**, **hiển thị**; các phần nói chuyện qua event thay vì gọi thẳng nhau.

```
Scripts/
├── Core/             Bootstrap, GameManager, SaveSystem, EventBus
├── Data/             (DataModel hiện tại) JSON → SO
├── Cultivation/      PrimevalEssence, Aperture, Aptitude, Breakthrough
├── Gu/               GuInstance (runtime: đói, độ bền), GuInventory, GuActivator, Effects/
├── KillerMoves/      KillerMoveRunner
├── Actors/
│   ├── Common/       Health, Knockback, DirectionalAnimator (8 hướng)
│   ├── Player/       PlayerInput, PlayerMovement, PlayerCombat
│   └── Enemy/        EnemyBrain (behavior theo priority), EnemyMovement
├── UI/               PrimevalEssenceOrb, HealthBar, GuSlotView...
└── Editor/           Công cụ editor
```

Quy tắc:
- Namespace chung `CoChanNhan.*` (code mới đã dùng `CoChanNhan.Aperture`, `CoChanNhan.UI`).
- ScriptableObject là **dữ liệu gốc, chỉ đọc** lúc chạy. Giá trị thay đổi (chân nguyên hiện tại, độ đói Cổ) nằm trong class runtime và được lưu bằng SaveSystem.
- UI chỉ lắng nghe event, không tự sửa dữ liệu.
- Đổi tên thống nhất `Enermy` → `Enemy` (cả thư mục, file JSON, class).

---

## 14. Dữ liệu: JSON → ScriptableObject

- JSON gốc nằm ở `Assets/Database/` (xuất từ MongoDB nên có `_id.$oid`).
- Menu **Tools → Database → Bulk Import All Data** chuyển JSON thành SO trong `Resources/<Loại>/`.
- Lúc chạy, code dùng `Resources.LoadAll<T>("<Loại>")` và tìm theo `code`.
- `PlayerData` đọc `GU_master.json` qua `TextAsset` (phải gán trong Inspector để bản build chạy được).

---

## 15. Sprite sheet + JSON trong Unity

Khi xuất sprite từ Aseprite (hoặc TexturePacker), bạn thường nhận được **2 file**:

1. **Ảnh sprite sheet (.png)** — tất cả frame xếp chung một ảnh.
2. **File dữ liệu (.json)** — mô tả cách cắt ảnh đó:
   - `frames`: vị trí và kích thước từng frame trong ảnh (`x, y, w, h`), kích thước gốc trước khi cắt khoảng trống.
   - `duration`: thời gian từng frame (ms).
   - `meta.frameTags`: tên đoạn animation và khoảng frame (vd `walk 0–10`, `attack 11–17`, `idle 18–23`).
   - `meta.slices`: vùng đặc biệt như pivot, hitbox, điểm gắn vũ khí.

**Trong Unity, file JSON dùng để:**
- Tự **cắt** sprite sheet thành từng Sprite đúng vị trí (không phải cắt tay trong Sprite Editor).
- Tự **tạo AnimationClip** cho từng tag, giữ đúng thời lượng từng frame.
- Đặt **pivot / hitbox** chính xác theo dữ liệu.
- Bản chất Unity không tự đọc JSON này. Cần một script import (tự viết hoặc plugin) để làm các việc trên.

**Với dự án này:** Unity 6 có gói **2D Aseprite Importer** (`com.unity.2d.aseprite`) đọc thẳng file `.aseprite`, tự tách layer, frame, tag và tạo AnimationClip. Vì vậy **không bắt buộc** phải xuất JSON. JSON chỉ hữu ích khi:
- Dùng công cụ khác ngoài Aseprite (TexturePacker, Pixelorama...).
- Muốn tự viết pipeline (vd gom nhiều nhân vật vào một atlas, hoặc đọc hitbox từ slice).
- Nạp sprite lúc runtime (mod, tải từ server).

---

## 16. Vấn đề đã biết

| # | Vấn đề | Vị trí | Đề xuất / trạng thái |
|---|---|---|---|
| 1 | Key `" "` thay cho `damage` | `Enermy.json`, Sói Già | Đổi thành `"damage": 11` (xem mục 9) |
| 2 | Mã nguyên liệu `ngoc_bi_cu` sai | `Recipes.json` | Đổi thành `ngoc_bi_gu` |
| 3 | `"amount": "variable"` là chuỗi, trong khi các amount khác là số | `Recipes.json` | Dùng số + trường `amountMode: "variable"`, hoặc `minAmount/maxAmount` |
| 4 | ~~Ngọc Bì Cổ 6.4 > 4.4~~ | `GU.json` | **Đã rõ:** 6.4 là giá sơ giai, đúng nguyên tác. Code mới quy đổi theo tiểu cảnh giới (mục 5.3) |
| 5 | `ApplyTransform` xoay theo trục Y | `Player.cs` | Game 2D nên xoay theo Z, hoặc bỏ |
| 6 | `Health.cs` rỗng, slider máu chưa nối dữ liệu | `Scripts/UI` | Viết lại theo kiểu event như PrimevalEssenceOrb |
| 7 | Thôi động Cổ chưa trừ chân nguyên | Gu / Combat | Gọi `PrimevalEssence.TryActivateGu(gu)` |
| 8 | README liệt kê tên file JSON cũ (`GU_info.*`) | `DATABASE_MANAGER_README.md` | Cập nhật theo tên file hiện tại |
| 9 | Di chuyển chỉ lật trái/phải | `Player Movement.cs` | Chuyển sang Blend Tree 8 hướng |
| 10 | `Input.GetAxis` cũ, trong khi dự án có Input System | Player | Dùng `InputSystem_Actions` |
| 11 | Thư mục `Sprite/UI/EssenceOrb/Idle`, `Slosh` và `essence_orb_mask.png` không còn dùng | Sprite/UI/EssenceOrb | Có thể xoá (bản vẽ bằng code đã thay thế) |

---

## 17. Lộ trình

| Giai đoạn | Nội dung | Trạng thái |
|---|---|---|
| 0 | Thu thập dữ liệu JSON, importer SO | Xong |
| 1 | HUD + **thanh chân nguyên tròn** (sóng theo tỉ lệ, vệt trắng, con số, hấp thu nguyên thạch) + quy đổi chân nguyên theo nguyên tác | **Xong (14/12/2026)** |
| 2 | Tái cấu trúc code theo mục 13.2 | Tiếp theo |
| 3 | Sprite 8 hướng cho player và sói; làm mượt animation vẽ tay | Tiếp theo |
| 4 | Thôi động Cổ thật (trừ chân nguyên, cooldown, hiệu ứng) + ô Cổ trên HUD | |
| 5 | Nuôi Cổ, hợp luyện, sát chiêu | |
| 6 | Chương 1 hoàn chỉnh + trùm Bách Lang Vương | |
| 7 | Save/Load, menu, âm thanh | |
| 8 | Bản chơi thử cho bạn bè qua server nhỏ, thu feedback | |
