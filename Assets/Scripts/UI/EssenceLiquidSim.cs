using System;
using System.Collections.Generic;
using System.Globalization;

namespace CoChanNhan.UI
{
    /// <summary>
    /// Mô phỏng + vẽ pixel art nước chân nguyên trong không khiếu (192x192).
    /// Không phụ thuộc UnityEngine: PrimevalEssenceOrb chỉ việc gọi Step/Render rồi đẩy Pixels lên Texture2D.
    /// Pixels: RGBA32, hàng 0 là ĐÁY ảnh (đúng thứ tự Texture2D của Unity).
    ///
    /// Trạng thái:
    ///  - Mặc định: mặt nước phẳng lặng, không gợn.
    ///  - Dùng ít chân nguyên (so với lượng đang có): nước chuyển động nhanh, sóng to theo tỉ lệ rồi lắng dần.
    ///  - Dùng nhiều (>= SurgeThreshold): sóng cuộn trào, đầu sóng bạc bọt, bọt bắn lên thành cầu.
    ///  - Mực nước tụt xuống để lại vệt trắng, vệt trắng tụt theo sau.
    ///  - Hấp thu nguyên thạch: mực nước dâng chậm, hạt sáng rơi vào, bọt nổi từ đáy.
    ///  - Con số chân nguyên (đơn vị: thành) ở giữa.
    /// </summary>
    public sealed class EssenceLiquidSim
    {
        public const int N = 192;
        public readonly byte[] Pixels = new byte[N * N * 4];

        // ---------- Tuỳ chỉnh ----------
        /// <summary>Lượng dùng / lượng đang có >= giá trị này thì sóng cuộn trào.</summary>
        public float SurgeThreshold = 0.25f;
        public bool DrawNumber = true;
        public bool DrawMaxNumber = true;
        /// <summary>Định dạng số: "0.0" = thành + phần (vd 3.6 = ba thành sáu phần).</summary>
        public string NumberFormat = "0.0";
        /// <summary>
        /// true (mặc định, đúng nguyên tác): quả cầu = toàn bộ không khiếu (10 thành).
        /// Bính đẳng 44% thì nước đầy nhất chỉ chiếm 4 thành 4 thể tích quả cầu, có vạch đứt đánh dấu giới hạn.
        /// false: quả cầu = chân nguyên tối đa (đầy = max), giống bình mana thường.
        /// </summary>
        public bool LoreVolumeFill = true;
        /// <summary>Dung tích không khiếu, tính bằng thành.</summary>
        public float ApertureCapacity = 10f;
        public bool DrawCapacityLine = true;
        /// <summary>Vệt trắng đứng yên bao lâu trước khi tụt theo.</summary>
        public float TrailHoldSeconds = 0.45f;

        // ---------- Trạng thái ----------
        float _level = 1f, _target = 1f, _ghost, _ghostHold;
        float _energy, _surge, _phase, _time;
        float _cur, _max, _shown, _maxFrac = 1f;
        bool _absorbing;
        float _tr = 110, _tg = 215, _tb = 212;

        readonly Random _rng = new Random(7);
        readonly List<Particle> _parts = new List<Particle>();
        readonly float[] _front = new float[N];
        readonly float[] _back = new float[N];
        readonly bool[] _inside = new bool[N * N];
        float _amp; // biên độ sóng hiện tại (px)

        struct Particle { public float x, y, vx, vy, life; public int kind; } // kind 0 bọt bắn, 1 bong bóng, 2 hạt nguyên thạch

        const float TAU = 6.2831853f;

        public EssenceLiquidSim()
        {
            for (int y = 0; y < N; y++)
                for (int x = 0; x < N; x++)
                {
                    float dx = x - 95.5f, dy = y - 95.5f;
                    _inside[y * N + x] = dx * dx + dy * dy <= 95.5f * 95.5f;
                }
        }

        public float Level { get { return _level; } }
        public float Energy { get { return _energy; } }

        public void SetTint(float r, float g, float b) { _tr = r; _tg = g; _tb = b; }

        /// <summary>Cập nhật lượng chân nguyên (đơn vị thành). instant = nhảy thẳng, không hiệu ứng.</summary>
        public void SetEssence(float current, float maximum, bool instant = false)
        {
            _cur = current; _max = maximum;
            float denom = LoreVolumeFill ? ApertureCapacity : maximum;
            float t = denom > 0f ? Clamp01(current / denom) : 0f;
            _maxFrac = denom > 0f ? Clamp01(maximum / denom) : 1f;
            if (instant)
            {
                _level = _target = t; _ghost = 0f; _shown = current;
                return;
            }
            if (t < _level - 0.0005f)
            {
                // Bắt đầu vệt trắng tại mực nước cũ
                if (_ghost < _level) _ghost = _level;
                _ghostHold = TrailHoldSeconds;
            }
            _target = t;
        }

        /// <summary>Gọi khi thôi động Cổ. amount và before cùng đơn vị (thành).</summary>
        public void Impact(float amount, float before)
        {
            float r = before > 0f ? Clamp01(amount / before) : 1f;
            if (r >= SurgeThreshold)
            {
                _surge = Math.Max(_surge, Math.Min(1f, 0.55f + r));
                _energy = Math.Max(_energy, Math.Min(1.5f, 0.75f + 1.1f * r));
            }
            else
            {
                // Sóng to theo tỉ lệ lượng dùng
                _energy = Math.Min(1.1f, _energy + 0.2f + 2.4f * r);
            }
        }

        public void SetAbsorbing(bool on) { _absorbing = on; }

        public void Step(float dt)
        {
            _time += dt;
            float tau = _surge > 0.05f ? 1.5f : 1.0f;
            _energy *= (float)Math.Exp(-dt / tau);
            if (_energy < 0.015f) _energy = 0f;
            _surge *= (float)Math.Exp(-dt / 1.1f);
            if (_surge < 0.02f) _surge = 0f;
            if (_absorbing) _energy = Math.Max(_energy, 0.1f);

            _phase += dt * (0.55f + 2.6f * _energy);

            // Mực nước: tụt nhanh, dâng thì bám theo dữ liệu (dữ liệu đã dâng chậm)
            if (_target < _level) _level = Math.Max(_target, _level - dt * (0.6f + 3f * (_level - _target)));
            else _level += (_target - _level) * Math.Min(1f, dt * 5f);

            // Vệt trắng
            if (_ghost > _level)
            {
                if (_ghostHold > 0f) _ghostHold -= dt;
                else _ghost = Math.Max(_level, _ghost - dt * (0.25f + 1.6f * (_ghost - _level)));
            }
            else _ghost = 0f;

            // Con số
            _shown += (_cur - _shown) * Math.Min(1f, dt * 9f);
            if (Math.Abs(_cur - _shown) < 0.004f) _shown = _cur;

            ComputeSurface();
            UpdateParticles(dt);
        }

        float SurfaceBase(float lvl)
        {
            float u = LoreVolumeFill ? HeightForVolume(lvl) : lvl;
            return (-0.02f + u * 1.04f) * N;
        }

        /// <summary>Khối cầu: phần thể tích v (0..1) -> chiều cao mặt nước u (0..1 theo đường kính). v = u²(3 - 2u).</summary>
        static float HeightForVolume(float v)
        {
            v = Clamp01(v);
            float lo = 0f, hi = 1f;
            for (int i = 0; i < 20; i++)
            {
                float u = (lo + hi) * 0.5f;
                if (u * u * (3f - 2f * u) < v) lo = u; else hi = u;
            }
            return (lo + hi) * 0.5f;
        }

        static float W(float x, float p)
        {
            return 2.4f * (float)Math.Sin(TAU * (x / 96f - p))
                 + 1.4f * (float)Math.Sin(TAU * (x / 64f + 2f * p) + 1f)
                 + 0.8f * (float)Math.Sin(TAU * (x / 48f - 3f * p) + 2f);
        }

        void ComputeSurface()
        {
            float A = 5.2f * _energy;
            float s = _surge, p = _phase;
            float maxAbs = 0f;
            for (int x = 0; x < N; x++)
            {
                float w = W(x, p) + 0.6f * (float)Math.Sin(TAU * (x / 80f + 1.3f * p) + 0.7f);
                float f = A * w;
                if (s > 0f)
                {
                    f += s * A * 0.55f * (float)Math.Sin(TAU * (x / 40f - 2.4f * p) + 0.3f);
                    f += s * A * 0.4f * (float)Math.Sin(TAU * (x / 23f - 5f * p)) * (float)Math.Sin(TAU * (x / 37f + 3.3f * p));
                    f = f > 0f ? f * (1f + 0.3f * s) : f * (1f - 0.25f * s); // đỉnh nhọn, đáy bẹt
                }
                _front[x] = f;
                float backOff = 2f * Math.Min(1f, _energy * 5f);
                _back[x] = 0.9f * A * W(x, p + 0.35f) - backOff;
                if (Math.Abs(f) > maxAbs) maxAbs = Math.Abs(f);
            }
            _amp = maxAbs;
        }

        void UpdateParticles(float dt)
        {
            float L = SurfaceBase(_level);

            // bọt bắn từ đỉnh sóng khi cuộn trào
            if (_surge > 0.35f && _amp > 6f)
            {
                for (int k = 0; k < 3; k++)
                {
                    int x = _rng.Next(16, N - 16);
                    if (_front[x] > 0.6f * _amp && _front[x] >= _front[x - 1] && _front[x] >= _front[x + 1])
                        _parts.Add(new Particle { x = x, y = L + _front[x] + 1, vx = (float)(_rng.NextDouble() - 0.5) * 70f, vy = 70f + (float)_rng.NextDouble() * 90f * _surge, life = 1.2f, kind = 0 });
                }
            }
            // bong bóng
            if ((_absorbing && _rng.NextDouble() < 0.5) || (_energy > 0.5f && _rng.NextDouble() < 0.35))
                _parts.Add(new Particle { x = _rng.Next(30, N - 30), y = 4, vx = 0, vy = 22f + (float)_rng.NextDouble() * 22f, life = 8f, kind = 1 });
            // hạt nguyên thạch rơi vào
            if (_absorbing && _rng.NextDouble() < 0.6)
            {
                float top = N - 10;
                if (top > L + 12)
                    _parts.Add(new Particle { x = _rng.Next(40, N - 40), y = top - (float)_rng.NextDouble() * 12f, vx = (float)(_rng.NextDouble() - 0.5) * 6f, vy = -28f - (float)_rng.NextDouble() * 18f, life = 6f, kind = 2 });
            }

            for (int i = _parts.Count - 1; i >= 0; i--)
            {
                var q = _parts[i];
                q.life -= dt;
                if (q.kind == 0) q.vy -= 420f * dt;
                q.x += q.vx * dt;
                q.y += q.vy * dt;
                if (q.kind == 1) q.x += (float)Math.Sin(_time * 5f + q.vy) * 0.4f;
                int xi = (int)Math.Round(q.x);
                bool dead = q.life <= 0f || xi < 0 || xi >= N || q.y < 0 || q.y >= N;
                if (!dead)
                {
                    float surf = L + _front[xi];
                    if (q.kind == 0 && q.vy < 0f && q.y < surf) dead = true;
                    if (q.kind == 1 && q.y > surf - 2f) dead = true;
                    if (q.kind == 2 && q.y < surf + 1f) dead = true;
                }
                if (dead) _parts.RemoveAt(i); else _parts[i] = q;
            }
        }

        // ---------- Vẽ ----------
        void Put(int x, int yTop, byte r, byte g, byte b, byte a)
        {
            if (x < 0 || x >= N || yTop < 0 || yTop >= N) return;
            int y = N - 1 - yTop; // đổi sang hàng 0 = đáy
            if (!_inside[y * N + x]) return;
            int i = (y * N + x) * 4;
            Pixels[i] = r; Pixels[i + 1] = g; Pixels[i + 2] = b; Pixels[i + 3] = a;
        }

        void Shade(float v, out byte r, out byte g, out byte b)
        {
            // v: 0..1 giá trị sáng trong ramp. Tối = tint nhân, sáng = pha trắng.
            float rr, gg, bb;
            if (v <= 0.78f) { float k = v / 0.78f; rr = _tr * k; gg = _tg * k; bb = _tb * k; }
            else { float k = (v - 0.78f) / 0.22f * 0.45f; rr = _tr + (255 - _tr) * k; gg = _tg + (255 - _tg) * k; bb = _tb + (255 - _tb) * k; }
            r = (byte)Math.Min(255f, rr); g = (byte)Math.Min(255f, gg); b = (byte)Math.Min(255f, bb);
        }

        public void Render()
        {
            Array.Clear(Pixels, 0, Pixels.Length);
            float L = SurfaceBase(_level);
            float G = _ghost > _level ? SurfaceBase(_ghost) : -999f;
            float p = _phase, m = Math.Min(1f, 0.35f + _energy);
            bool showLiquid = _level > 0.001f || _ghost > 0.001f;

            byte hiR, hiG, hiB, hi2R, hi2G, hi2B, bkR, bkG, bkB, lR, lG, lB, bdR, bdG, bdB, boR, boG, boB, dpR, dpG, dpB;
            Shade(1.0f, out hiR, out hiG, out hiB);
            Shade(0.78f, out hi2R, out hi2G, out hi2B);
            Shade(0.59f, out bkR, out bkG, out bkB);
            Shade(0.41f, out lR, out lG, out lB);
            Shade(0.29f, out bdR, out bdG, out bdB);
            Shade(0.20f, out boR, out boG, out boB);
            Shade(0.13f, out dpR, out dpG, out dpB);

            if (showLiquid)
            {
                for (int x = 0; x < N; x++)
                {
                    int sf = N - (int)Math.Round(L + _front[x]);
                    int sb = N - (int)Math.Round(L + _back[x]);
                    int b1 = sf + (int)Math.Round(7 + m * (4 * Math.Sin(TAU * (x / 150f - p) + 0.5) + 2 * Math.Sin(TAU * (x / 40f + p))));
                    int b2 = sf + (int)Math.Round(26 + m * (9 * Math.Sin(TAU * (x / 180f + p) + 2.0) + 3 * Math.Sin(TAU * (x / 55f - 2 * p))));
                    int b3 = sf + (int)Math.Round(70 + m * 12 * Math.Sin(TAU * (x / 200f - p) + 1.0));
                    int gr = G > -900f ? N - (int)Math.Round(G + _front[x] * 0.35f) : N + 1;
                    bool crest = _surge > 0.3f && _front[x] > 0.55f * _amp && _amp > 5f;
                    int top = Math.Min(Math.Min(sf, sb), gr);
                    if (top < 0) top = 0;

                    for (int y = top; y < N; y++)
                    {
                        if (y >= sf || (y >= sb && sb < sf))
                        {
                            if (y < sf) { if (y == sb) Put(x, y, hi2R, hi2G, hi2B, 255); else Put(x, y, bkR, bkG, bkB, 255); }
                            else if (y == sf) { if (crest) Put(x, y, 255, 255, 255, 255); else Put(x, y, hiR, hiG, hiB, 255); }
                            else if (y == sf + 1) { if (crest && ((x + y) & 1) == 0) Put(x, y, 255, 255, 255, 255); else Put(x, y, hi2R, hi2G, hi2B, 255); }
                            else if (y < b1) Put(x, y, lR, lG, lB, 255);
                            else if (y < b2) Put(x, y, bdR, bdG, bdB, 255);
                            else if (y < b3) Put(x, y, boR, boG, boB, 255);
                            else Put(x, y, dpR, dpG, dpB, 255);
                        }
                        else if (y >= gr)
                        {
                            // vệt trắng: viền trên đặc, thân hơi trong
                            Put(x, y, 255, 255, 255, (byte)(y == gr ? 255 : 205));
                        }
                    }
                    if (crest) Put(x, sf - 1, 255, 255, 255, 255);
                }
            }

            if (DrawCapacityLine && LoreVolumeFill && _maxFrac < 0.999f)
            {
                int yc = N - (int)Math.Round(SurfaceBase(_maxFrac));
                for (int x = 0; x < N; x++)
                    if ((x / 3) % 2 == 0) PutIfEmpty(x, yc, 255, 255, 255, 80);
            }

            foreach (var q in _parts)
            {
                int x = (int)Math.Round(q.x), y = N - 1 - (int)Math.Round(q.y);
                if (q.kind == 0) { Put(x, y, 255, 255, 255, 255); if (q.life > 0.9f) Put(x + 1, y, 255, 255, 255, 255); }
                else if (q.kind == 1) Put(x, y, hi2R, hi2G, hi2B, 255);
                else
                {
                    byte r = (byte)(_tr + (255 - _tr) * 0.6f), g = (byte)(_tg + (255 - _tg) * 0.6f), b = (byte)(_tb + (255 - _tb) * 0.6f);
                    Put(x, y, r, g, b, 255);
                    if (((int)(_time * 14f) + x) % 3 == 0) { Put(x, y - 1, r, g, b, 160); Put(x, y + 1, r, g, b, 160); }
                }
            }

            if (DrawNumber)
            {
                string s = _shown.ToString(NumberFormat, CultureInfo.InvariantCulture);
                DrawText(s, 3, DrawMaxNumber ? 54 : 62);
                if (DrawMaxNumber)
                    DrawText("/" + _max.ToString(NumberFormat, CultureInfo.InvariantCulture), 2, 80);
            }
        }

        // ---------- Font pixel 5x7 ----------
        static readonly Dictionary<char, string[]> Font = new Dictionary<char, string[]>
        {
            {'0', new[]{".###.","#...#","#..##","#.#.#","##..#","#...#",".###."}},
            {'1', new[]{"..#..",".##..","..#..","..#..","..#..","..#..",".###."}},
            {'2', new[]{".###.","#...#","....#","...#.","..#..",".#...","#####"}},
            {'3', new[]{"####.","....#","....#",".###.","....#","....#","####."}},
            {'4', new[]{"...#.","..##.",".#.#.","#..#.","#####","...#.","...#."}},
            {'5', new[]{"#####","#....","####.","....#","....#","#...#",".###."}},
            {'6', new[]{"..##.",".#...","#....","####.","#...#","#...#",".###."}},
            {'7', new[]{"#####","....#","...#.","..#..",".#...",".#...",".#..."}},
            {'8', new[]{".###.","#...#","#...#",".###.","#...#","#...#",".###."}},
            {'9', new[]{".###.","#...#","#...#",".####","....#","...#.",".##.."}},
            {'.', new[]{".....",".....",".....",".....",".....",".##..",".##.."}},
            {'/', new[]{"....#","....#","...#.","..#..",".#...","#....","#...."}},
        };

        void DrawText(string s, int scale, int yTop)
        {
            int adv = 6 * scale;
            int width = -scale;
            foreach (char c in s) width += (c == '.' ? 4 : 6) * scale;
            int x0 = (N - width) / 2;
            // viền tối trước, chữ sau
            for (int pass = 0; pass < 2; pass++)
            {
                int cx = x0;
                foreach (char c in s)
                {
                    string[] g;
                    if (Font.TryGetValue(c, out g))
                    {
                        for (int gy = 0; gy < 7; gy++)
                            for (int gx = 0; gx < 5; gx++)
                                if (g[gy][gx] == '#')
                                    for (int sy = 0; sy < scale; sy++)
                                        for (int sx = 0; sx < scale; sx++)
                                        {
                                            int px = cx + gx * scale + sx, py = yTop + gy * scale + sy;
                                            if (pass == 0)
                                            {
                                                for (int oy = -1; oy <= 1; oy++)
                                                    for (int ox = -1; ox <= 1; ox++)
                                                        PutRaw(px + ox, py + oy, 14, 20, 24, 255);
                                            }
                                            else PutRaw(px, py, 245, 250, 250, 255);
                                        }
                        cx += (c == '.' ? 4 : 6) * scale;
                    }
                    else cx += adv;
                }
            }
        }

        void PutIfEmpty(int x, int yTop, byte r, byte g, byte b, byte a)
        {
            if (x < 0 || x >= N || yTop < 0 || yTop >= N) return;
            int i = ((N - 1 - yTop) * N + x) * 4;
            if (Pixels[i + 3] != 0) return;
            Put(x, yTop, r, g, b, a);
        }

        void PutRaw(int x, int yTop, byte r, byte g, byte b, byte a)
        {
            if (x < 0 || x >= N || yTop < 0 || yTop >= N) return;
            int i = ((N - 1 - yTop) * N + x) * 4;
            Pixels[i] = r; Pixels[i + 1] = g; Pixels[i + 2] = b; Pixels[i + 3] = a;
        }

        static float Clamp01(float v) { return v < 0f ? 0f : (v > 1f ? 1f : v); }
    }
}
