using System;
using UnityEngine;
using Aperture_SO_Model;
using GU_SO_Model;
using Player_Model;

namespace CoChanNhan.Aperture
{
    /// <summary>
    /// Chân nguyên trong không khiếu (logic, không vẽ). Gắn cùng GameObject với PlayerData.
    ///
    /// Đơn vị: THÀNH = 10% thể tích không khiếu (1 thành = 10 phần). Bính đẳng 44% => đầy nhất 4.4 thành.
    /// Lượng nước (thể tích) trong không khiếu là Current. Chất lượng (chuyển + tiểu cảnh giới) quyết định
    /// mỗi thành "đáng giá" bao nhiêu: mỗi tiểu cảnh giới tinh tuý gấp đôi.
    ///
    /// Giá Cổ trong JSON (consumption.amount) = số thành chân nguyên SƠ GIAI cùng chuyển với Cổ.
    ///   Thể tích thực tốn = giá gốc / 2^((chuyển người - chuyển Cổ) * 4 + tiểu cảnh giới)
    ///   Ví dụ Nguyệt Quang Cổ (1): sơ giai 1 thành, trung 0.5, cao 0.25, đỉnh phong 0.125.
    ///   Ngọc Bì Cổ (6.4): sơ giai không đủ (6.4 > 4.4), đỉnh phong chỉ tốn 0.8 thành ("tám phần").
    /// Cổ chuyển cao hơn người dùng: không thôi động được.
    /// </summary>
    [DefaultExecutionOrder(50)]
    [DisallowMultipleComponent]
    public class PrimevalEssence : MonoBehaviour
    {
        [Header("Nguồn dữ liệu")]
        [SerializeField] PlayerData playerData;
        [Tooltip("Để trống: tự tìm Aperture_SO trong Resources/Aperture theo PlayerData.apertureId")]
        [SerializeField] Aperture_SO apertureOverride;

        [Header("Tự hồi (không khiếu tự sinh chân nguyên, rất chậm)")]
        [Tooltip("Thành mỗi giây")]
        [SerializeField] float naturalRegenPerSecond = 0.005f;
        [SerializeField] float regenDelay = 3f;

        [Header("Hấp thu Nguyên Thạch")]
        [Tooltip("Một viên nguyên thạch nạp lại bao nhiêu thành chân nguyên")]
        [SerializeField] float essencePerStone = 1f;
        [Tooltip("Thời gian hấp thu hết một viên (giây)")]
        [SerializeField] float secondsPerStone = 3f;

        public float Current { get; private set; }
        public float Max { get; private set; }
        public float Normalized => Max > 0f ? Current / Max : 0f;
        public int Rank { get; private set; } = 1;
        public EssenceGrade Grade => EssenceColors.FromRank(Rank);
        public EssenceStage Stage { get; private set; } = EssenceStage.Initial;
        public bool IsReady { get; private set; }
        public bool IsAbsorbing { get; private set; }

        /// <summary>(current, max) – mỗi khi lượng chân nguyên đổi.</summary>
        public event Action<float, float> Changed;
        /// <summary>(lượng vừa dùng, lượng có trước khi dùng) – UI dùng để tính độ lớn con sóng.</summary>
        public event Action<float, float> Consumed;
        /// <summary>(lượng cần) – không đủ chân nguyên.</summary>
        public event Action<float> ConsumeFailed;
        /// <summary>(chuyển của Cổ) – Cổ chuyển cao hơn người dùng.</summary>
        public event Action<int> TierTooHigh;
        /// <summary>Bắt đầu / kết thúc hấp thu nguyên thạch.</summary>
        public event Action<bool> AbsorbingChanged;
        /// <summary>Đột phá: đổi chuyển hoặc tiểu cảnh giới.</summary>
        public event Action<EssenceGrade, EssenceStage> GradeChanged;

        float _lastUseTime = -999f;
        float _absorbRemaining;

        void Awake()
        {
            if (playerData == null) playerData = GetComponent<PlayerData>();
        }

        void Start() => Initialize();

        [ContextMenu("Nạp lại chân nguyên từ Aperture")]
        public void Initialize()
        {
            Aperture_SO ap = apertureOverride != null ? apertureOverride : FindAperture();
            if (ap != null && ap.primevalEssence != null)
            {
                // Chỉ copy ra runtime – không ghi ngược vào asset.
                Max = Mathf.Max(0f, ap.primevalEssence.primevalEssence_max);
                Current = Mathf.Clamp(ap.primevalEssence.primevalEssence_current, 0f, Max);
                Stage = EssenceColors.ParseStage(ap.stage);
            }
            else
            {
                Debug.LogWarning("PrimevalEssence: không tìm thấy Aperture_SO – dùng mặc định 4.4 thành.");
                Max = Current = 4.4f;
            }

            if (playerData != null)
            {
                Rank = Mathf.Clamp(playerData.rank, 1, 9);
                if (!string.IsNullOrEmpty(playerData.stage)) Stage = EssenceColors.ParseStage(playerData.stage);
            }

            IsReady = true;
            GradeChanged?.Invoke(Grade, Stage);
            Changed?.Invoke(Current, Max);
        }

        Aperture_SO FindAperture()
        {
            string id = playerData != null ? playerData.apertureId : null;
            if (string.IsNullOrEmpty(id)) return null;
            foreach (var ap in Resources.LoadAll<Aperture_SO>("Aperture"))
                if (ap.code == id || ap.name == id) return ap;
            return null;
        }

        // ---------------- Quy đổi ----------------

        /// <summary>Số bậc tinh tuý giữa chân nguyên người dùng và chân nguyên sơ giai của chuyển Cổ.</summary>
        public int QualitySteps(int guTier) => (Rank - guTier) * 4 + (int)Stage;

        public bool CanUseTier(int guTier) => guTier <= Rank;

        /// <summary>Thể tích (thành) thực sự mất khi thôi động Cổ có giá gốc baseCost.</summary>
        public float GetVolumeCost(float baseCost, int guTier)
        {
            if (!CanUseTier(guTier)) return float.PositiveInfinity;
            return baseCost / Mathf.Pow(2f, QualitySteps(Mathf.Max(1, guTier)));
        }

        public float GetVolumeCost(GU_SO gu) => GetVolumeCost(gu.consumptionAmount, gu.tier);

        /// <summary>Thôi động Cổ: tự quy đổi theo chuyển + tiểu cảnh giới rồi trừ chân nguyên.</summary>
        public bool TryActivateGu(GU_SO gu)
        {
            if (gu == null) return false;
            return TryActivate(gu.consumptionAmount, gu.tier);
        }

        public bool TryActivate(float baseCost, int guTier)
        {
            if (!CanUseTier(guTier)) { TierTooHigh?.Invoke(guTier); return false; }
            return TryConsume(GetVolumeCost(baseCost, guTier));
        }

        /// <summary>Trừ thẳng một thể tích chân nguyên (thành), không quy đổi.</summary>
        public bool TryConsume(float volume)
        {
            if (volume <= 0f) return true;
            if (Current + 1e-4f < volume)
            {
                ConsumeFailed?.Invoke(volume);
                return false;
            }
            float before = Current;
            _lastUseTime = Time.time;
            SetCurrent(Current - volume);
            Consumed?.Invoke(before - Current, before);
            return true;
        }

        // ---------------- Hồi phục ----------------

        /// <summary>
        /// Bắt đầu hấp thu nguyên thạch. Trả về số viên thực sự dùng (bên gọi tự trừ trong túi đồ).
        /// Chân nguyên dâng dần, không tăng tức thì.
        /// </summary>
        public int StartAbsorbing(int stonesAvailable)
        {
            if (stonesAvailable <= 0 || essencePerStone <= 0f) return 0;
            float missing = Max - Current - _absorbRemaining;
            if (missing <= 0.0001f) return 0;
            int use = Mathf.Min(stonesAvailable, Mathf.CeilToInt(missing / essencePerStone - 0.0001f));
            _absorbRemaining += use * essencePerStone;
            SetAbsorbing(true);
            return use;
        }

        /// <summary>Ngắt hấp thu (bị đánh, di chuyển...). Trả về số viên chưa hấp thu để hoàn lại.</summary>
        public int CancelAbsorbing()
        {
            int refund = Mathf.FloorToInt(_absorbRemaining / Mathf.Max(0.0001f, essencePerStone));
            _absorbRemaining = 0f;
            SetAbsorbing(false);
            return refund;
        }

        void Update()
        {
            if (!IsReady) return;

            if (IsAbsorbing)
            {
                float rate = essencePerStone / Mathf.Max(0.1f, secondsPerStone);
                float add = Mathf.Min(rate * Time.deltaTime, _absorbRemaining, Max - Current);
                _absorbRemaining -= add;
                SetCurrent(Current + add);
                if (_absorbRemaining <= 0.0001f || Current >= Max - 0.0001f)
                {
                    _absorbRemaining = 0f;
                    SetAbsorbing(false);
                }
                return;
            }

            if (Current < Max && naturalRegenPerSecond > 0f && Time.time - _lastUseTime >= regenDelay)
                SetCurrent(Current + naturalRegenPerSecond * Time.deltaTime);
        }

        public void SetMax(float newMax, bool refill = false)
        {
            Max = Mathf.Max(0f, newMax);
            SetCurrent(refill ? Max : Mathf.Min(Current, Max));
        }

        /// <summary>Đột phá. Thể tích giữ nguyên, chân nguyên đổi màu và tinh tuý hơn.</summary>
        public void SetGrade(int rank, EssenceStage stage)
        {
            Rank = Mathf.Clamp(rank, 1, 9);
            Stage = stage;
            GradeChanged?.Invoke(Grade, Stage);
        }

        void SetAbsorbing(bool on)
        {
            if (IsAbsorbing == on) return;
            IsAbsorbing = on;
            AbsorbingChanged?.Invoke(on);
        }

        void SetCurrent(float value)
        {
            float v = Mathf.Clamp(value, 0f, Max);
            if (Mathf.Approximately(v, Current)) return;
            Current = v;
            Changed?.Invoke(Current, Max);
        }

        [ContextMenu("Test: Nguyệt Quang Cổ (giá 1, chuyển 1)")]
        void TestSmall() => TryActivate(1f, 1);

        [ContextMenu("Test: Ngọc Bì Cổ (giá 6.4, chuyển 1)")]
        void TestBig() => TryActivate(6.4f, 1);

        [ContextMenu("Test: dùng 40% chân nguyên đang có")]
        void TestSurge() => TryConsume(Current * 0.4f);

        [ContextMenu("Test: hấp thu 3 viên nguyên thạch")]
        void TestAbsorb() => StartAbsorbing(3);
    }
}
