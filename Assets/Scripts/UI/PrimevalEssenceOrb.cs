using UnityEngine;
using CoChanNhan.Aperture;

namespace CoChanNhan.UI
{
    /// <summary>
    /// Thanh chân nguyên hình cầu (uGUI). Nước được vẽ pixel art mỗi khung hình bởi EssenceLiquidSim
    /// nên độ lớn con sóng tỉ lệ đúng với lượng chân nguyên vừa dùng.
    ///   EssenceOrb (script này)
    ///   ├─ Back    (Image: essence_orb_back)
    ///   ├─ Liquid  (RawImage – texture 192x192 do script tạo)
    ///   └─ Gloss   (Image: essence_orb_gloss)
    /// </summary>
    public class PrimevalEssenceOrb : MonoBehaviour
    {
        [Header("Nguồn dữ liệu")]
        public PrimevalEssence essence;

        [Header("Tham chiếu UI")]
        public UnityEngine.UI.RawImage liquidImage;

        [Header("Hiển thị")]
        [Tooltip("Số khung hình nước mỗi giây. 12–14 cho cảm giác pixel art vẽ tay.")]
        public float animationFps = 14f;
        [Tooltip("Bật: quả cầu = cả không khiếu (10 thành), có vạch giới hạn tư chất. Tắt: đầy = tối đa.")]
        public bool loreVolumeFill = true;
        public bool drawNumber = true;
        public bool drawMaxNumber = true;
        [Tooltip("Dùng >= tỉ lệ này so với lượng đang có thì sóng cuộn trào")]
        [Range(0.05f, 1f)] public float surgeThreshold = 0.25f;

        EssenceLiquidSim _sim;
        Texture2D _tex;
        float _acc;
        bool _synced;

        void Awake()
        {
            _sim = new EssenceLiquidSim();
            _tex = new Texture2D(EssenceLiquidSim.N, EssenceLiquidSim.N, TextureFormat.RGBA32, false)
            {
                filterMode = FilterMode.Point,
                wrapMode = TextureWrapMode.Clamp,
                name = "EssenceLiquid"
            };
            if (liquidImage != null)
            {
                liquidImage.texture = _tex;
                liquidImage.color = Color.white;
                liquidImage.raycastTarget = false;
            }
            ApplySettings();
            Upload();
        }

        void OnValidate() { if (_sim != null) ApplySettings(); }

        void ApplySettings()
        {
            _sim.LoreVolumeFill = loreVolumeFill;
            _sim.DrawNumber = drawNumber;
            _sim.DrawMaxNumber = drawMaxNumber;
            _sim.SurgeThreshold = surgeThreshold;
        }

        void OnEnable()
        {
            if (essence == null) essence = FindFirstObjectByType<PrimevalEssence>();
            if (essence == null) return;
            essence.Changed += OnChanged;
            essence.Consumed += OnConsumed;
            essence.AbsorbingChanged += OnAbsorbing;
            essence.GradeChanged += OnGrade;
            if (essence.IsReady)
            {
                OnGrade(essence.Grade, essence.Stage);
                OnChanged(essence.Current, essence.Max);
                OnAbsorbing(essence.IsAbsorbing);
            }
        }

        void OnDisable()
        {
            if (essence == null) return;
            essence.Changed -= OnChanged;
            essence.Consumed -= OnConsumed;
            essence.AbsorbingChanged -= OnAbsorbing;
            essence.GradeChanged -= OnGrade;
        }

        void OnDestroy()
        {
            if (_tex != null) Destroy(_tex);
        }

        void OnChanged(float current, float max)
        {
            _sim.SetEssence(current, max, !_synced);
            _synced = true;
        }

        void OnConsumed(float amount, float before) => _sim.Impact(amount, before);
        void OnAbsorbing(bool on) => _sim.SetAbsorbing(on);

        void OnGrade(EssenceGrade g, EssenceStage s)
        {
            Color c = EssenceColors.Get(g, s);
            _sim.SetTint(c.r * 255f, c.g * 255f, c.b * 255f);
        }

        void Update()
        {
            float step = 1f / Mathf.Max(1f, animationFps);
            _acc += Time.unscaledDeltaTime;
            if (_acc < step) return;
            int n = 0;
            while (_acc >= step && n < 3) { _sim.Step(step); _acc -= step; n++; }
            if (_acc > step) _acc = 0f; // tụt khung hình nặng thì bỏ qua, không đuổi theo
            Upload();
        }

        void Upload()
        {
            if (_tex == null) return;
            _sim.Render();
            _tex.SetPixelData(_sim.Pixels, 0);
            _tex.Apply(false);
        }
    }
}
