# Kiến trúc & Kế hoạch tái cấu trúc

Tài liệu này gồm 4 phần:

1. **Đánh giá hiện trạng** — cái gì tốt, cái gì đang gây rối
2. **Kiến trúc mục tiêu** — chia lớp, thư mục, pattern cho từng hệ thống
3. **Lộ trình refactor theo từng giai đoạn** — sau mỗi giai đoạn game vẫn chạy được
4. **Quy trình biến ý tưởng thành tính năng**

---

## 1. Đánh giá hiện trạng

### Những điểm đã làm tốt (giữ lại)

- **Pipeline dữ liệu JSON → ScriptableObject** cho 6 loại dữ liệu, có `BulkDatabaseImporter` nhập một lần. Đây là nền móng đúng.
- **`DatabaseManager`** tra cứu bằng `Dictionary<code, SO>`, có cảnh báo trùng key.
- **AI sói có “tính cách”**: hú gọi bầy khi hai bên cùng yếu, bỏ chạy khi yếu thế. Đây là điểm nhấn đáng đưa vào portfolio.
- **Đã có ý thức về pattern** (Strategy cho hiệu ứng Cổ, interface receiver).
- **Tài liệu thiết kế** về chân nguyên, luyện hóa có sẵn trong `Document/`.

### Vấn đề — xếp theo mức độ

#### 🔴 Nghiêm trọng (chặn việc build để gửi bạn bè)

| # | Vấn đề | Vị trí | Hậu quả |
|---|---|---|---|
| 1 | Script dùng `UnityEditor` nằm ngoài thư mục `Editor/` | 7 importer, `BulkDatabaseImporter`, `PlayerDataEditor` | **Build lỗi** biên dịch |
| 2 | `using UnityEditor.Experimental.GraphView;` thừa trong script runtime | `Player Movement.cs`, `Enermy_health.cs` | **Build lỗi** |
| 3 | Đọc JSON bằng `File.ReadAllText(Application.dataPath + "/../Assets/Database/...")` | `Player.cs` | Bản build **không có** thư mục `Assets/` → người chơi không load được |
| 4 | URL webhook nằm cứng trong code, là URL `webhook-test` của n8n | `FeedbackSender.cs` | URL test chỉ chạy khi đang mở editor n8n; lộ URL khi đưa repo lên GitHub |

#### 🟠 Kiến trúc (làm code khó mở rộng)

| # | Vấn đề | Vị trí |
|---|---|---|
| 5 | **Máu nằm ở 3 nơi**: `PlayerData.currentHealth`, `Enermy_health`, `SimpleHealth` — mỗi nơi một cách | Player, Enemy, Effect |
| 6 | **Phụ thuộc chéo trực tiếp**: Player gọi `GetComponent<Enermy_health>()`, Enemy gọi `PlayerData.ChangeHealth` + `PlayerMovement.knockBack`. Thêm một loại quái/đối tượng mới là phải sửa cả hai phía | `Player Combat.cs`, `Enermy_Combat.cs` |
| 7 | `PlayerData` (190 dòng) ôm cả: đọc file, parse JSON, chỉ số, máu, inventory, vị trí, tìm SO | `Player.cs` |
| 8 | AI sói là một class 300 dòng với `enum` + chuỗi `if/else`; animation vừa set bool vừa `anim.Play()` | `Enermy_movement.cs` |
| 9 | **Model bị nhân đôi**: `GU_json.Effect` và `GU_SO.Effect` giống hệt nhau, copy qua lại bằng `ToJson/FromJson` | `GU_json.cs`, `GU_SO.cs` |
| 10 | **`JsonHelper` bị copy 7 lần** (mỗi importer một bản, wrapper key khác nhau `items`/`Items`) | Các importer + `Player.cs` |
| 11 | `PlayerData` tự `Resources.LoadAll` trong khi đã có `DatabaseManager` | `Player.cs` |
| 12 | Hai bản EffectSystem: bản đầy đủ trong `Document/EffectSystem` (không được biên dịch) và bản rút gọn trong `Assets` | |
| 13 | Code dùng `Input.GetAxis` (Input Manager cũ) trong khi đã cài Input System và có `InputSystem_Actions` | `Player Movement.cs` |

#### 🟡 Bug nhỏ

- `DamageEffectStrategy.Execute`: điều kiện `if (CanExecute(target) == false)` rồi log `target.name` → **NullReferenceException** khi target null.
- `Enermy_Combat.Awake` đọc `enermyData.stats` không kiểm tra null.
- `ElevationExit` set `sortingOrder = 15` giống `ElevationEntry` → xuống núi không trả lại thứ tự vẽ.
- `Enermy_Knockback` có field `public Transform player` không dùng, bị che bởi tham số cùng tên.
- `Health.cs` (UI) rỗng.

#### ⚪ Vệ sinh dự án

- Tên: `Enermy`, `Frefabs`, file có dấu cách (`Player Combat.cs`), namespace kiểu `GU_SO_Model`, `Player_Json_Model`.
- `_Recovery/` chứa 3 scene backup ~4 MB mỗi cái.
- Asset bên thứ ba (`AStar…`, `ZombiSoft`, `Demo Map`) lẫn với code của mình ở gốc `Assets/`.
- `GU_master.json` thực ra chứa dữ liệu **người chơi**.
- Package không dùng: `ai.assistant` (pre-release), `ai.inference`, `multiplayer.center`, `visualscripting`, `collab-proxy`.
- `.gitignore` thiếu `UserSettings/`, `.vs/`, `*.slnx`.

---

## 2. Kiến trúc mục tiêu

### 2.1 Nguyên tắc

1. **Dữ liệu tĩnh ≠ trạng thái runtime.** `GuDefinition` (ScriptableObject, không đổi) khác `GuInstance` (object C# thường: độ đói, ý chí hiện tại, cooldown). Hiện tại hai thứ này đang lẫn.
2. **Hệ thống nói chuyện qua interface hoặc event**, không `GetComponent<ClassCụThể>()` của hệ thống khác.
3. **Một component — một trách nhiệm.** Player = `Health` + `Mover` + `MeleeAttacker` + `Aperture` + `GuSlots`.
4. **Editor code tách khỏi runtime** bằng Assembly Definition.
5. **Đừng áp mọi pattern một lúc.** Mỗi pattern chỉ dùng ở nơi nó giải quyết vấn đề thật.

### 2.2 Chia lớp & Assembly Definition

```
            ┌──────────────┐
            │      UI      │  CoChanNhan.UI
            └──────┬───────┘
                   │ đọc state / nghe event
            ┌──────▼───────┐
            │   Gameplay   │  CoChanNhan.Gameplay   (Combat, Gu, Cultivation, Player, Enemies, World)
            └──────┬───────┘
                   │ dùng định nghĩa
            ┌──────▼───────┐
            │     Data     │  CoChanNhan.Data       (Definitions SO, Repository, Save)
            └──────┬───────┘
            ┌──────▼───────┐
            │     Core     │  CoChanNhan.Core       (EventBus, tiện ích, JsonHelper)
            └──────────────┘
   CoChanNhan.Editor  →  chỉ chạy trong Editor (Importer, Inspector)
```

Mỗi lớp là một file `.asmdef`. Lớp dưới **không được** tham chiếu lớp trên — Unity sẽ báo lỗi nếu vi phạm, nên kiến trúc tự được giữ gìn. Bonus: biên dịch nhanh hơn.

### 2.3 Pattern dùng ở đâu

| Hệ thống | Pattern | Lý do |
|---|---|---|
| Cổ, Vật phẩm, Quái, Công thức | **ScriptableObject definition** + Repository | Thêm nội dung không sửa code |
| Hiệu ứng Cổ | **Strategy** | Mỗi loại hiệu ứng một class |
| AI quái | **State Machine** (mỗi state 1 class) | Thêm hành vi (hú, chạy trốn, phục kích) không phình class |
| Máu, sát thương | **Component + interface** `IDamageable` | Player, sói, Cổ phòng thủ đều nhận sát thương cùng một cách |
| Sự kiện game (chết, dùng Cổ, đói, luyện hóa xong) | **Event Bus / C# event** | UI, âm thanh, quest nghe mà không bị gọi trực tiếp |
| Kích hoạt Cổ bằng phím | **Command** + Input System | Gán phím động, ghi lại combo cho Sát chiêu |
| Cảnh giới | Dữ liệu + **State** đơn giản | Mỗi tiểu cảnh giới đổi hệ số chân nguyên |

### 2.4 Bộ khung code chính

**Combat — sát thương thống nhất**

```csharp
namespace CoChanNhan.Gameplay.Combat
{
    public readonly struct DamageInfo
    {
        public readonly float Amount;
        public readonly GameObject Source;
        public readonly float KnockbackForce;
        public readonly float StunTime;
        public DamageInfo(float amount, GameObject source, float knockback = 0, float stun = 0)
        { Amount = amount; Source = source; KnockbackForce = knockback; StunTime = stun; }
    }

    public interface IDamageable
    {
        void TakeDamage(in DamageInfo info);
    }

    public class Health : MonoBehaviour, IDamageable
    {
        [SerializeField] private float _max = 100;
        public float Current { get; private set; }
        public float Max => _max;
        public float Percent => Current / _max;

        public event Action<float, float> Changed; // current, max  → UI thanh máu nghe
        public event Action<DamageInfo> Damaged;    // → Knockback, hiệu ứng chớp đỏ nghe
        public event Action Died;

        public void Init(float max) { _max = max; Current = max; Changed?.Invoke(Current, _max); }

        public void TakeDamage(in DamageInfo info)
        {
            if (Current <= 0) return;
            Current = Mathf.Max(0, Current - info.Amount);
            Changed?.Invoke(Current, _max);
            Damaged?.Invoke(info);
            if (Current <= 0) Died?.Invoke();
        }
    }
}
```

Sau đó tấn công chỉ còn:

```csharp
foreach (var hit in Physics2D.OverlapCircleAll(_attackPoint.position, _radius, _targetMask))
    if (hit.TryGetComponent<IDamageable>(out var target))
        target.TakeDamage(new DamageInfo(_stats.Strength, gameObject, _knockback, _stun));
```

Không còn biết đối phương là `Enermy_health` hay `PlayerData`. Knockback trở thành component riêng nghe `Health.Damaged`.

**Cổ — định nghĩa vs. thực thể**

```csharp
// Data (ScriptableObject — sinh từ GU.json)
public class GuDefinition : ScriptableObject
{
    public string Code; public string DisplayName; public Sprite Icon;
    public int Tier; public GuCategory Category; public DaoType Dao;
    public float EssenceCost;        // tính theo "thành" chân nguyên xanh lục
    public float Cooldown;
    public GuEffectData[] Effects;   // [SerializeReference] để mỗi effect một kiểu
    public FeedingData Feeding;
}

// Runtime (object C# thường, được lưu vào save)
public class GuInstance
{
    public GuDefinition Def { get; }
    public float Hunger; public float Willpower; public float CooldownLeft;
    public bool IsRefined;           // đã luyện hóa chưa
}
```

**Chân nguyên — quy tắc phẩm chất nhân đôi**

```csharp
public class Aperture : MonoBehaviour
{
    [SerializeField] private int _rank = 1;
    [SerializeField] private SubStage _stage = SubStage.Initial; // Initial, Middle, Upper, Peak
    public float Essence { get; private set; }
    public float MaxEssence { get; private set; }

    // Sơ ×1, Trung ×2, Cao ×4, Đỉnh phong ×8
    public float QualityMultiplier => 1 << (int)_stage;

    public bool TrySpend(float baseCost)
    {
        float cost = baseCost / QualityMultiplier;
        if (Essence < cost) return false;
        Essence -= cost;
        EssenceChanged?.Invoke(Essence, MaxEssence);
        return true;
    }
    public event Action<float, float> EssenceChanged;
}
```

**AI quái — State Machine**

```csharp
public abstract class EnemyState
{
    protected readonly EnemyBrain Brain;
    protected EnemyState(EnemyBrain brain) => Brain = brain;
    public virtual void Enter() { }
    public virtual void Tick() { }
    public virtual void Exit() { }
}

public class ChaseState : EnemyState
{
    public ChaseState(EnemyBrain b) : base(b) { }
    public override void Enter() => Brain.Anim.Play("Chase");
    public override void Tick()
    {
        if (Brain.ShouldFlee)               { Brain.ChangeState(Brain.Flee); return; }
        if (Brain.ShouldHowl)               { Brain.ChangeState(Brain.Howl); return; }
        if (Brain.TargetInAttackRange)      { Brain.ChangeState(Brain.Attack); return; }
        Brain.Mover.MoveTowards(Brain.Target.position);
    }
}
// IdleState, AttackState, HowlState, FleeState, KnockbackState — mỗi cái ~20–40 dòng
```

Thêm hành vi mới cho sói (phục kích, bao vây theo bầy) = thêm một class, không đụng các state cũ.

### 2.5 Dữ liệu trong bản build

| Loại | Cách tải |
|---|---|
| Định nghĩa (Cổ, Item, Quái…) | ScriptableObject → tham chiếu qua một `GameDatabase` asset (hoặc Addressables). Bỏ dần `Resources.LoadAll`. |
| Dữ liệu người chơi khởi đầu | `TextAsset` gán trong Inspector, hoặc `StreamingAssets/` |
| Save game | `Application.persistentDataPath/save.json` |

---

## 3. Lộ trình refactor

> **Quy tắc vàng:** di chuyển / đổi tên script **trong cửa sổ Project của Unity**, không làm trong Explorer. Unity giữ file `.meta` (GUID) nên scene và prefab không bị mất tham chiếu.
> Khi đổi tên field đã serialize, thêm `[FormerlySerializedAs("tenCu")]` để không mất giá trị đã chỉnh trong Inspector.
> Mỗi giai đoạn: **commit trước → làm → Play thử → commit**.

### Giai đoạn 0 — Lưới an toàn (30 phút)
- [ ] Commit toàn bộ trạng thái hiện tại, tạo nhánh `refactor/architecture`.
- [ ] Xóa `Assets/_Recovery/` (sau khi chắc không cần).
- [ ] Bổ sung `.gitignore`: `[Uu]ser[Ss]ettings/`, `.vs/`, `*.slnx`.
- [ ] Đổi webhook sang URL production, đưa ra `ScriptableObject` config không commit (hoặc biến môi trường).

### Giai đoạn 1 — Build được (1 buổi)
- [ ] Tạo `Assets/_Project/Editor/` + `CoChanNhan.Editor.asmdef` (chỉ Editor platform).
- [ ] Chuyển 7 importer + `BulkDatabaseImporter` + `PlayerDataEditor` vào đó.
- [ ] Xóa `using` thừa (`GraphView`, `XR`, `VisualScripting`, `System.Net.Sockets`, `System.Runtime.ExceptionServices`).
- [ ] `File > Build Profiles > Build` thử bản Windows. **Mục tiêu: build không lỗi.**

### Giai đoạn 2 — Sắp xếp & đặt tên (1–2 buổi)
- [ ] Tạo cây thư mục `_Project/` như README; chuyển asset bên thứ ba vào `ThirdParty/`.
- [ ] Đổi `Enermy` → `Enemy`, `Frefabs` → `Prefabs`, bỏ dấu cách trong tên file.
- [ ] Gộp namespace về `CoChanNhan.*`.
- [ ] Gộp 7 `JsonHelper` thành 1 trong `Core`.
- [ ] Tạo 4 file `.asmdef` (Core, Data, Gameplay, UI).
- [ ] Đổi `GU_master.json` → `Player.json`.

### Giai đoạn 3 — Lõi chiến đấu (2–3 buổi)
- [ ] `Health` + `IDamageable` + `DamageInfo`; xóa máu trong `PlayerData`, `Enermy_health`, `SimpleHealth`.
- [ ] `Knockback` thành component chung cho Player và quái.
- [ ] Nối thanh máu UI vào `Health.Changed`.
- [ ] Chuyển input sang Input System (`InputSystem_Actions` đã có sẵn).

### Giai đoạn 4 — AI quái dạng State Machine (2 buổi)
- [ ] Tách `Enermy_movement` thành `EnemyBrain` + 6 state.
- [ ] Animator: chỉ dùng **một** cách (khuyên `anim.Play`/`CrossFade` từ state, bỏ các bool).

### Giai đoạn 5 — Tầng dữ liệu (2 buổi)
- [ ] Bỏ class `*_json` trùng lặp: parse JSON thẳng vào class `[Serializable]` dùng chung với SO.
- [ ] `PlayerData` → `PlayerProfile` (dữ liệu) + `PlayerStats` (component).
- [ ] `SaveService`: lưu/tải vào `persistentDataPath`.

### Giai đoạn 6 — Hệ Cổ chạy được (3–4 buổi)
- [ ] `GuDefinition` / `GuInstance`, `GuSlots` (gán Cổ vào phím).
- [ ] `Aperture.TrySpend` khi kích hoạt Cổ; hồi bằng nguyên thạch.
- [ ] Hoàn thiện 5 strategy: Damage, Shield, Buff, Scout, Storage (bản đầy đủ đã có trong `Document/EffectSystem`).

**Sau giai đoạn 6 mới bắt đầu tính năng mới** (luyện hóa, luyện Cổ, sát chiêu, cảnh giới).

---

## 4. Quy trình biến ý tưởng thành tính năng

Vấn đề “nhiều ý tưởng nhưng chưa làm được” thường do ý tưởng còn ở dạng cảm hứng, chưa thành việc cụ thể. Mỗi ý tưởng đi qua 4 bước:

```
Document/ideas/  ──►  Document/features/<ten>.md  ──►  JSON (nếu cần)  ──►  Code + Play test
   (ghi nhanh)         (điền template bên dưới)        (dữ liệu)          (1 nhánh git)
```

**Template thiết kế tính năng** (copy cho mỗi tính năng):

```markdown
# Tính năng: <tên>

## Một câu mô tả
## Trong nguyên tác như thế nào?
## Người chơi làm gì? (từng bước, phím bấm)
## Quy tắc / công thức (số liệu cụ thể)
## Dữ liệu cần thêm (JSON field nào)
## Hệ thống liên quan (Aperture? Health? GuSlots?)
## Event phát ra
## Bản tối thiểu (MVP) — làm được trong 1–2 buổi
## Để sau
```

**Ví dụ áp dụng — Luyện hóa Cổ (từ `Document/idea.txt`)**

- *Người chơi làm gì:* tương tác với Cổ chưa thu phục → mở minigame “kéo co”: thanh ý chí của Cổ và của người chơi đẩy nhau.
- *Quy tắc:* mỗi giây người chơi đổ chân nguyên vào để đẩy; hết chân nguyên tự thân thì dùng nguyên thạch; nếu dừng lại để hồi, ý chí Cổ cũng hồi về ban đầu.
- *Dữ liệu:* `GuDefinition.Willpower` (đã có `willpower`, `maxWillpower` trong `GU.json`).
- *Hệ thống:* `Aperture.TrySpend`, `Inventory` (nguyên thạch), `GuInstance.IsRefined`.
- *Event:* `RefinementStarted`, `RefinementSucceeded`, `RefinementFailed`.
- *MVP:* một UI slider, giữ phím Space để đẩy, không animation.
