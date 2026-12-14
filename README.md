# Cổ Chân Nhân — Fan-made 2D Action RPG *(tên tạm)*

> Game hành động nhập vai 2D pixel-art phi thương mại, chuyển thể từ tiểu thuyết **Cổ Chân Nhân** (蛊真人 / *Reverend Insanity*).
> Dự án được làm với **sự đồng ý của tác giả** (xin phép qua Douyin). Mọi quyền với cốt truyện, nhân vật và thế giới thuộc về tác giả nguyên tác.

![screenshot](Document/media/screenshot_placeholder.png)
<!-- TODO: thay bằng ảnh chụp / GIF gameplay thật -->

---

## Mục lục

1. [Giới thiệu](#1-giới-thiệu)
2. [Tính năng & trạng thái](#2-tính-năng--trạng-thái)
3. [Công nghệ](#3-công-nghệ)
4. [Cài đặt & chạy](#4-cài-đặt--chạy)
5. [Điều khiển](#5-điều-khiển)
6. [Cấu trúc dự án](#6-cấu-trúc-dự-án)
7. [Hệ thống dữ liệu (JSON → ScriptableObject)](#7-hệ-thống-dữ-liệu-json--scriptableobject)
8. [Thuật ngữ game](#8-thuật-ngữ-game)
9. [Quy ước code](#9-quy-ước-code)
10. [Lộ trình](#10-lộ-trình)
11. [Credits & bản quyền](#11-credits--bản-quyền)

---

## 1. Giới thiệu

Người chơi vào vai một **Cổ sư** mới khai mở **Không khiếu**, dùng **Chân nguyên** để thôi động **Cổ trùng** chiến đấu, săn thú hoang để kiếm nguyên liệu, nuôi Cổ, luyện Cổ mới và từng bước thăng **cảnh giới**.

Mục tiêu thiết kế:

- **Trung thành với hệ thống tu luyện của nguyên tác**: Cổ phải được nuôi, phải tốn chân nguyên để dùng, chân nguyên phẩm chất cao hiệu quả hơn.
- **Data-driven**: mọi Cổ, vật phẩm, công thức, quái đều định nghĩa bằng JSON → không cần sửa code để thêm nội dung.
- **Bản offline**, chia sẻ cho bạn bè chơi thử; dùng làm sản phẩm portfolio.

## 2. Tính năng & trạng thái

| Hệ thống | Trạng thái | Ghi chú |
|---|---|---|
| Di chuyển 8 hướng, lật sprite | ✅ Xong | `PlayerMovement` |
| Đánh tay (punch) + knockback | ✅ Xong | Animation event gọi `dealDamage()` |
| AI sói: Idle → Chase → Attack | ✅ Xong | |
| AI sói: **Hú gọi bầy** khi cả hai bên < 50% máu | ✅ Xong | Spawn thêm sói quanh vị trí |
| AI sói: **Bỏ chạy** khi yếu thế hơn người chơi | ✅ Xong | Tự hủy khi ra khỏi camera |
| Địa hình nhiều tầng (leo núi / xuống núi) | ✅ Xong | `ElevationEntry` / `ElevationExit` |
| Pipeline dữ liệu JSON → ScriptableObject | ✅ Xong | Cổ, Vật phẩm, Công thức, Quái, Tư chất, Không khiếu |
| `DatabaseManager` tra cứu theo `code` | ✅ Xong | Singleton, `DontDestroyOnLoad` |
| Gửi phản hồi (feedback) từ trong game | ✅ Xong | Webhook n8n |
| Hệ thống hiệu ứng Cổ (Strategy) | 🟡 Đang làm | Mới có `Damage`; còn Shield / Buff / Scout / Storage |
| Chân nguyên & Không khiếu | 🟡 Mới có dữ liệu | Chưa trừ chân nguyên khi dùng Cổ |
| Thanh máu UI | 🟡 Đang làm | Đã có sprite, chưa nối logic |
| Kích hoạt Cổ bằng phím (Q/E/R…) | ⬜ Chưa làm | |
| **Luyện hóa Cổ** (kéo co ý chí) | ⬜ Chưa làm | Xem `Document/idea.txt` |
| **Luyện Cổ** theo công thức | ⬜ Chưa làm | Dữ liệu `Recipes.json` đã có |
| **Sát chiêu** (chuỗi Cổ) | ⬜ Chưa làm | Dữ liệu `Killer_Moves.json` đã có |
| Nuôi Cổ / độ đói | ⬜ Chưa làm | |
| Thăng cảnh giới | ⬜ Chưa làm | |
| Lưu / tải game | ⬜ Chưa làm | |

## 3. Công nghệ

| | |
|---|---|
| Engine | **Unity 6** (`6000.0.80f1`) |
| Render | Universal Render Pipeline 2D, Pixel Perfect Camera |
| Input | Input System *(hiện code vẫn dùng Input Manager cũ — xem lộ trình)* |
| Đồ họa | Aseprite (`com.unity.2d.aseprite`), 2D Animation, Tilemap |
| Camera | Cinemachine 3 |
| Dữ liệu | JSON + ScriptableObject, `JsonUtility` |
| Pathfinding | *AStar 2D Grid Pathfinding* (asset bên thứ ba) |
| Ngôn ngữ | C# |

## 4. Cài đặt & chạy

**Yêu cầu:** Unity Hub + Unity `6000.0.80f1` (hoặc bản 6000.0.x mới hơn).

```bash
git clone <repo-url>
```

1. Mở Unity Hub → **Add project from disk** → chọn thư mục dự án.
2. Đợi Unity import xong (lần đầu mất vài phút).
3. Mở scene `Assets/Scenes/SampleScene.unity` → bấm **Play**.

**Nạp lại dữ liệu sau khi sửa JSON:**
`Tools → Database → Bulk Import All Data` → kéo các file trong `Assets/Database/` vào → **Import All**.

## 5. Điều khiển

| Phím | Hành động |
|---|---|
| `W A S D` / phím mũi tên | Di chuyển |
| Phím gán cho `Punch` (Input Manager) | Đánh |

## 6. Cấu trúc dự án

> Cấu trúc **mục tiêu** sau khi tái cấu trúc. Lý do và cách chuyển đổi: xem [`ARCHITECTURE.md`](ARCHITECTURE.md).

```
Assets/
├── _Project/                  # Mọi thứ do mình làm
│   ├── Scripts/
│   │   ├── Core/              # Bootstrap, EventBus, tiện ích dùng chung
│   │   ├── Data/              # Định nghĩa ScriptableObject + Repository
│   │   ├── Gameplay/
│   │   │   ├── Combat/        # Health, IDamageable, Knockback
│   │   │   ├── Cultivation/   # Không khiếu, Chân nguyên, Cảnh giới
│   │   │   ├── Gu/            # Cổ: instance, slot, hiệu ứng (Strategy)
│   │   │   ├── Player/
│   │   │   ├── Enemies/       # AI dạng State Machine
│   │   │   └── World/         # Elevation, spawn…
│   │   └── UI/
│   ├── Editor/                # Importer JSON, custom inspector (không vào bản build)
│   ├── Data/
│   │   ├── Json/              # Nguồn dữ liệu (sửa ở đây)
│   │   └── Definitions/       # ScriptableObject sinh ra từ JSON
│   ├── Art/                   # Sprites, Animations, Tiles, UI
│   ├── Prefabs/
│   └── Scenes/
├── ThirdParty/                # AStar, ZombiSoft, Demo Map, TextMesh Pro…
Document/                      # Tài liệu thiết kế, ý tưởng, lore
```

## 7. Hệ thống dữ liệu (JSON → ScriptableObject)

```
Assets/Database/*.json ──(Editor Importer)──► Assets/Resources/<Type>/*.asset ──► DatabaseManager.GetGU("nguyet_quang_gu")
```

| File JSON | ScriptableObject | Nội dung |
|---|---|---|
| `GU.json` | `GU_SO` | Cổ trùng: đạo, phẩm, loại, thức ăn, tiêu hao chân nguyên, hiệu ứng |
| `Item.json` | `Item_SO` | Nguyên liệu, thức ăn cho Cổ, nguyên thạch |
| `Recipes.json` | `Recipe_SO` | Công thức luyện Cổ, tỉ lệ thành công |
| `Enermy.json` | `Enemy_SO` | Chỉ số quái, tầm phát hiện/tấn công, bảng rơi đồ |
| `Aptitude.json` | `Aptitude_SO` | Tư chất (Giáp/Ất/Bính/Đinh, Thập tuyệt thể) |
| `Aperture.json` | `Aperture_SO` | Không khiếu: vách, chân nguyên, danh sách Cổ |
| `GU_master.json` | — | Dữ liệu người chơi khởi đầu *(sẽ đổi tên thành `Player.json`)* |
| `Killer_Moves.json` | — | Sát chiêu: thứ tự các Cổ |

**Thêm một Cổ mới (không cần viết code):**

1. Thêm object vào `GU.json` với `code` duy nhất (snake_case, ví dụ `kim_cuong_gu`).
2. Khai báo `effect` dùng các loại đã hỗ trợ (`damage`, `shield`, …).
3. Chạy **Bulk Import** → asset mới xuất hiện trong `Resources/GU/`.
4. Gán icon cho asset vừa tạo.

## 8. Thuật ngữ game

| Tiếng Việt | Trong code | Ý nghĩa |
|---|---|---|
| Cổ / Cổ trùng | `Gu` | Sinh vật mang sức mạnh; mỗi con một năng lực |
| Bản mệnh Cổ | `guLife` | Cổ gắn với sinh mạng Cổ sư |
| Không khiếu | `Aperture` | “Kho” chứa chân nguyên và Cổ trong cơ thể |
| Chân nguyên | `PrimevalEssence` | Năng lượng để thôi động Cổ |
| Nguyên thạch | `primevalStones` | Đá hồi chân nguyên, đồng thời là tiền tệ |
| Tư chất | `Aptitude` | Quyết định dung lượng chân nguyên |
| Cảnh giới | `rank` + `stage` | Chuyển 1–9; Sơ / Trung / Cao giai / Đỉnh phong |
| Sát chiêu | `KillerMove` | Phối hợp nhiều Cổ theo thứ tự |
| Luyện hóa | `Refinement` | Dùng ý chí + chân nguyên để thu phục Cổ |

**Quy tắc chân nguyên:** phẩm chất tăng theo tiểu cảnh giới, mỗi bậc mạnh gấp đôi bậc trước:

| Tiểu cảnh giới | Màu chân nguyên | Hệ số | Tiêu hao cho 1 lần Nguyệt Quang Cổ |
|---|---|---|---|
| Sơ giai | Xanh lục | ×1 | 1 thành |
| Trung giai | Xanh biếc | ×2 | 1/2 thành |
| Cao giai | Xanh đậm | ×4 | 1/4 thành |
| Đỉnh phong | Xanh sẫm | ×8 | 1/8 thành |

## 9. Quy ước code

- **Namespace** gốc `CoChanNhan.*` theo thư mục (`CoChanNhan.Gameplay.Combat`, …).
- **Class / method / property:** `PascalCase`. **Field private:** `_camelCase`. **Field serialize:** `[SerializeField] private`.
- **Tên file = tên class**, không có dấu cách.
- Dùng `Enemy` (không phải `Enermy`).
- Script dùng `UnityEditor` **chỉ** được nằm trong thư mục `Editor/`.
- Không `GetComponent<LớpCụThể>()` chéo giữa các hệ thống; giao tiếp qua **interface** (`IDamageable`) hoặc **event**.
- Commit message: `feat:`, `fix:`, `refactor:`, `data:`, `art:`, `docs:`.

## 10. Lộ trình

- [ ] **M0 – Dọn dẹp:** build được, sạch cảnh báo, cấu trúc thư mục mới
- [ ] **M1 – Lõi chiến đấu:** Health/IDamageable thống nhất, thanh máu, AI sói dạng State Machine
- [ ] **M2 – Hệ Cổ:** kích hoạt Cổ bằng phím, trừ chân nguyên, đủ 5 loại hiệu ứng
- [ ] **M3 – Tu luyện:** Không khiếu, hồi chân nguyên bằng nguyên thạch, nuôi Cổ
- [ ] **M4 – Luyện hóa & Luyện Cổ:** minigame kéo co, chế tạo theo công thức
- [ ] **M5 – Sát chiêu & cảnh giới**
- [ ] **M6 – Bản chơi thử:** save/load, menu, build Windows, gửi bạn bè

## 11. Credits & bản quyền

- **Nguyên tác:** *Cổ Chân Nhân* (蛊真人) — tác giả Cổ Chân Nhân. Dự án fan-made, **phi thương mại**, đã được tác giả đồng ý.
- **Phát triển, thiết kế, pixel art:** Nguyễn Hồ Phúc Thịnh.
- **Asset bên thứ ba:** AStar 2D Grid Pathfinding, ZombiSoft Tiny Health System, Demo Map, TextMesh Pro — thuộc bản quyền của tác giả tương ứng.
- Mã nguồn công khai để tham khảo / portfolio. Không dùng lại nội dung nguyên tác cho mục đích thương mại.
