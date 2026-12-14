using UnityEngine;

namespace CoChanNhan.Aperture
{
    /// <summary>Phẩm chất chân nguyên theo chuyển (rank) của Cổ Sư.</summary>
    public enum EssenceGrade
    {
        GreenCopper = 1,   // Thanh Đồng   - Nhất chuyển
        RedSteel = 2,      // Xích Thiết   - Nhị chuyển
        WhiteSilver = 3,   // Bạch Ngân    - Tam chuyển
        YellowGold = 4,    // Hoàng Kim    - Tứ chuyển
        PurpleCrystal = 5  // Tử Tinh      - Ngũ chuyển
    }

    /// <summary>Tiểu cảnh giới. Mỗi bậc chân nguyên tinh tuý gấp đôi bậc trước.</summary>
    public enum EssenceStage
    {
        Initial = 0,  // Sơ giai
        Middle = 1,   // Trung giai
        Upper = 2,    // Cao giai
        Peak = 3      // Đỉnh phong
    }

    public static class EssenceColors
    {
        // Nhất chuyển theo nguyên tác: xanh lục -> xanh biếc -> xanh đậm -> xanh sẫm (càng đậm càng tinh tuý).
        static readonly Color[] Rank1 =
        {
            new Color32(120, 222, 150, 255), // Sơ giai   - xanh lục
            new Color32( 96, 212, 200, 255), // Trung giai - xanh biếc
            new Color32( 70, 170, 140, 255), // Cao giai  - xanh đậm
            new Color32( 52, 132, 112, 255), // Đỉnh phong - xanh sẫm
        };
        static readonly Color RedSteel      = new Color32(235,  92,  80, 255);
        static readonly Color WhiteSilver   = new Color32(232, 238, 245, 255);
        static readonly Color YellowGold    = new Color32(250, 205,  90, 255);
        static readonly Color PurpleCrystal = new Color32(190, 120, 245, 255);

        public static Color Get(EssenceGrade grade, EssenceStage stage = EssenceStage.Initial)
        {
            if (grade == EssenceGrade.GreenCopper) return Rank1[(int)stage];
            Color c;
            switch (grade)
            {
                case EssenceGrade.RedSteel: c = RedSteel; break;
                case EssenceGrade.WhiteSilver: c = WhiteSilver; break;
                case EssenceGrade.YellowGold: c = YellowGold; break;
                default: c = PurpleCrystal; break;
            }
            // Đậm dần theo tiểu cảnh giới
            float k = 1f - 0.12f * (int)stage;
            return new Color(c.r * k, c.g * k, c.b * k, 1f);
        }

        public static EssenceGrade FromRank(int rank) => (EssenceGrade)Mathf.Clamp(rank, 1, 5);

        /// <summary>Đọc chuỗi stage trong JSON ("Initial", "Middle"/"Mid", "Upper"/"Late", "Peak").</summary>
        public static EssenceStage ParseStage(string s)
        {
            if (string.IsNullOrEmpty(s)) return EssenceStage.Initial;
            switch (s.Trim().ToLowerInvariant())
            {
                case "middle": case "mid": return EssenceStage.Middle;
                case "upper": case "late": case "high": return EssenceStage.Upper;
                case "peak": return EssenceStage.Peak;
                default: return EssenceStage.Initial;
            }
        }

        public static string DisplayName(EssenceGrade g, EssenceStage s)
        {
            if (g == EssenceGrade.GreenCopper)
            {
                switch (s)
                {
                    case EssenceStage.Middle: return "Xanh biếc";
                    case EssenceStage.Upper: return "Xanh đậm";
                    case EssenceStage.Peak: return "Xanh sẫm";
                    default: return "Xanh lục";
                }
            }
            switch (g)
            {
                case EssenceGrade.RedSteel: return "Xích Thiết";
                case EssenceGrade.WhiteSilver: return "Bạch Ngân";
                case EssenceGrade.YellowGold: return "Hoàng Kim";
                default: return "Tử Tinh";
            }
        }
    }
}
