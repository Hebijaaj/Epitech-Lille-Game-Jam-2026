using System;
using System.Collections.Generic;

public static class LevelBackgroundPainter
{
    [Serializable]
    public class Settings
    {
        public int seed = 2026;
        public int width = 2048;
        public int height = 2048;
        public float mist = 1f;
        public float brightness = 1f;
        public float density = 1f;
    }

    public static readonly string[] LayerNames = { "0_fond", "1_lointain", "2_piliers", "3_proche", "4_lucioles" };
    public static int LayerCount => LayerNames.Length;

    static readonly float[] INK = Hex("#05070c");
    static readonly float[] LIP = Hex("#c3d0dd");
    public static byte[] PaintLayer(Settings s, int layer)
    {
        int W = Math.Max(256, s.width), H = Math.Max(256, s.height);
        float[] img;
        switch (layer)
        {
            case 0: img = Sky(s, W, H); break;
            case 1: img = Far(s, W, H); break;
            case 2: img = Mid(s, W, H); break;
            case 3: img = Near(s, W, H); break;
            default: img = Motes(s, W, H); break;
        }
        var o = new byte[W * H * 4];
        for (int i = 0; i < W * H; i++)
        {
            for (int c = 0; c < 3; c++)
                o[i * 4 + c] = (byte)(Clamp01(img[i * 4 + c] * s.brightness) * 255f + 0.5f);
            o[i * 4 + 3] = (byte)(Clamp01(img[i * 4 + 3]) * 255f + 0.5f);
        }
        return o;
    }

    static float[] Sky(Settings s, int W, int H)
    {
        var r = new Random(s.seed * 7 + 1);
        float k = (float)W / H;
        var top = Hex("#0b1120"); var bot = Hex("#2a3852");
        var glowC = Hex("#8fb0cf"); var coreC = Hex("#e3eef7"); var rayC = Hex("#b7cde0");
        var glow = new float[W * H]; var core = new float[W * H]; var rays = new float[W * H];
        int nGlow = Math.Max(1, (int)Math.Round(3 * k));
        for (int g = 0; g < nGlow; g++)
        {
            float cx = (g + Rf(r, 0.2f, 0.8f)) / nGlow * W, cy = Rf(r, 0.25f, 0.5f) * H;
            float rx = Rf(r, 0.16f, 0.26f) * H, ry = Rf(r, 0.28f, 0.4f) * H;
            float amp = Rf(r, 0.6f, 1f);
            for (int y = 0; y < H; y++)
                for (int x = 0; x < W; x++)
                {
                    float dx = WrapDist(x, cx, W) / rx, dy = (y - cy) / ry;
                    float d2 = dx * dx + dy * dy;
                    if (d2 > 12f) continue;
                    int i = y * W + x;
                    glow[i] = Math.Max(glow[i], amp * (float)Math.Exp(-d2 * 2.2f));
                    core[i] = Math.Max(core[i], amp * (float)Math.Exp(-d2 * 18f));
                }
        }
        int nRay = Math.Max(2, (int)Math.Round(9 * k));
        for (int n = 0; n < nRay; n++)
        {
            float x0 = Rf(r, 0, W), slope = Rf(r, -0.35f, 0.35f), w = Rf(r, 0.008f, 0.025f) * H;
            float amp = Rf(r, 0.3f, 1f);
            for (int y = 0; y < H; y++)
            {
                float t = (float)y / H;
                float fade = Clamp01(t * 3f) * (1f - t);
                float cx = x0 + slope * y;
                for (int x = 0; x < W; x++)
                {
                    float d = WrapDist(x, cx, W) / w;
                    if (d > 4f) continue;
                    rays[y * W + x] += amp * fade * (float)Math.Exp(-d * d);
                }
            }
        }
        var img = new float[W * H * 4];
        for (int y = 0; y < H; y++)
        {
            float t = (float)y / H;
            for (int x = 0; x < W; x++)
            {
                int i = y * W + x;
                for (int c = 0; c < 3; c++)
                {
                    float v = Lerp(top[c], bot[c], t);
                    v = Lerp(v, glowC[c], glow[i] * 0.5f);
                    v = Lerp(v, coreC[c], core[i] * 0.4f);
                    v = Lerp(v, rayC[c], Math.Min(0.3f, rays[i] * 0.18f));
                    img[i * 4 + c] = v;
                }
                img[i * 4 + 3] = 1f;
            }
        }
        return img;
    }

    static float[] Far(Settings s, int W, int H)
    {
        var r = new Random(s.seed * 7 + 2);
        float k = (float)W / H, d = s.density;
        var fl = Fractal1D(W, r.Next(), 6, 6);
        var fc = Fractal1D(W, r.Next(), 6, 6);
        var sp = Spires(W, r, N(10 * k * d), 0.06f * H, 0.24f * H, 0.012f * H, 0.035f * H);
        var st = Spires(W, r, N(12 * k * d), 0.04f * H, 0.26f * H, 0.008f * H, 0.025f * H);
        var floor = new float[W]; var ceil = new float[W];
        for (int x = 0; x < W; x++)
        {
            floor[x] = 0.80f * H + 0.03f * H * fl[x] - sp[x];
            ceil[x] = 0.10f * H + 0.04f * H * fc[x] + st[x];
        }
        var mask = Band(W, H, floor, ceil);
        AddColumns(mask, W, H, r, N(2 * k * d), 0.010f * H, 0.022f * H, 0.7f);
        float sc = H / 2048f;
        return Shade(mask, W, H, r.Next(), Hex("#2d3b55"), Hex("#3a4b68"), 0.45f * s.mist,
                     Hex("#7f97b3"), 18 * sc, 0, 0, 0.06f);
    }

    static float[] Mid(Settings s, int W, int H)
    {
        var r = new Random(s.seed * 7 + 3);
        float k = (float)W / H, d = s.density;
        int nP = Math.Max(1, N(2 * k * Math.Min(d, 1.5f)));
        var px = new float[nP];
        for (int i = 0; i < nP; i++) px[i] = (i + Rf(r, 0.3f, 0.7f)) / nP * W;
        var fl = Fractal1D(W, r.Next(), 6, 5);
        var fc = Fractal1D(W, r.Next(), 6, 6);
        var sp = Spires(W, r, N(6 * k * d), 0.03f * H, 0.12f * H, 0.015f * H, 0.04f * H);
        var st = Spires(W, r, N(10 * k * d), 0.03f * H, 0.18f * H, 0.01f * H, 0.03f * H);
        var floor = new float[W]; var ceil = new float[W];
        float archH = Rf(r, 0.18f, 0.26f) * H;
        for (int x = 0; x < W; x++)
        {
            float arch = 0;
            for (int i = 0; i < nP; i++)
            {
                float a = px[i], b = i + 1 < nP ? px[i + 1] : px[0] + W;
                float xx = x < a ? x + W : x;
                if (xx < a || xx > b) continue;
                float half = (b - a) * 0.5f, u = (xx - a - half) / half;
                arch = archH * (1f - (float)Math.Sqrt(Math.Max(0, 1 - u * u)));
            }
            floor[x] = 0.88f * H + 0.025f * H * fl[x] - sp[x];
            ceil[x] = 0.05f * H + 0.02f * H * fc[x] + arch + st[x];
        }
        var mask = Band(W, H, floor, ceil);
        var colW = new float[nP];
        for (int i = 0; i < nP; i++) colW[i] = Rf(r, 0.032f, 0.048f) * H;
        Columns(mask, W, H, r, px, colW, 0.9f);
        float sc = H / 2048f;
        return Shade(mask, W, H, r.Next(), Hex("#1d2739"), Hex("#2f3d58"), 0.40f * s.mist,
                     Hex("#8ea4be"), 22 * sc, 4 * sc, 10 * sc, 0.08f);
    }

    static float[] Near(Settings s, int W, int H)
    {
        var r = new Random(s.seed * 7 + 4);
        float k = (float)W / H, d = s.density, sc = H / 2048f;
        var fl = Fractal1D(W, r.Next(), 6, 4);
        var fc = Fractal1D(W, r.Next(), 6, 5);
        var hills = Spires(W, r, N(5 * k), 0.02f * H, 0.07f * H, 0.06f * H, 0.14f * H);
        var st = Spires(W, r, N(9 * k * d), 0.06f * H, 0.30f * H, 0.008f * H, 0.02f * H);
        var floor = new float[W]; var ceil = new float[W];
        for (int x = 0; x < W; x++)
        {
            floor[x] = 0.935f * H + 0.02f * H * fl[x] - hills[x];
            ceil[x] = 0.015f * H + 0.02f * H * fc[x] + st[x];
        }
        var mask = Band(W, H, floor, ceil);
        int nC = Math.Max(1, N(1f * k * Math.Min(d, 1.5f)));
        var cx = new float[nC]; var cw = new float[nC];
        for (int i = 0; i < nC; i++) { cx[i] = (i + Rf(r, 0.2f, 0.8f)) / nC * W; cw[i] = Rf(r, 0.045f, 0.07f) * H; }
        Columns(mask, W, H, r, cx, cw, 1.1f);
        var img = Shade(mask, W, H, r.Next(), Hex("#131b29"), Hex("#22304a"), 0.22f * s.mist,
                        Hex("#93a6bd"), 26 * sc, 6 * sc, 16 * sc, 0.10f);
        int nRoots = N(26 * k * d);
        for (int n = 0; n < nRoots; n++)
        {
            int x0 = (int)Rf(r, 0, W);
            int y0 = FirstEmptyBelowCeiling(mask, W, H, x0);
            if (y0 < 0 || y0 > H * 0.5f) continue;
            float len = Rf(r, 0.04f, 0.16f) * H, sway = Rf(r, -1f, 1f), w = Rf(r, 3f, 7f) * sc;
            var pts = new List<float[]>();
            for (int j = 0; j <= 12; j++)
            {
                float t = j / 12f;
                pts.Add(new[] { x0 + (float)Math.Sin(t * 2.6f + n) * 14 * sc * sway * t, y0 - 6 * sc + len * t, w * (1 - t * 0.7f) });
            }
            Stroke(img, W, H, pts, 4 * sc, INK, 1f);
            Stroke(img, W, H, pts, 0, Hex("#2a3650"), 1f);
        }
        int nGrass = N(110 * k * d);
        for (int n = 0; n < nGrass; n++)
        {
            int gx = (int)Rf(r, 0, W);
            int gy = SurfaceY(mask, W, H, gx);
            if (gy < H * 0.6f) continue;
            gy += (int)(6 * sc);
            float L = Rf(r, 18, 70) * sc, bend = Rf(r, -0.5f, 0.5f), w = Rf(r, 3, 7) * sc;
            var pts = new List<float[]>();
            for (int j = 0; j <= 8; j++)
            {
                float t = j / 8f;
                pts.Add(new[] { gx + bend * t * t * L, gy - L * t, w * (1 - t * 0.8f) });
            }
            float shade = Rf(r, 0, 0.15f);
            Stroke(img, W, H, pts, 4 * sc, INK, 1f);
            Stroke(img, W, H, pts, 0, new[] { 0.43f + shade, 0.50f + shade, 0.60f + shade }, 1f);
        }
        return img;
    }
    static float[] Motes(Settings s, int W, int H)
    {
        var r = new Random(s.seed * 7 + 5);
        float k = (float)W / H, sc = H / 2048f;
        var img = new float[W * H * 4];
        var halo = new[] { 0.67f, 0.80f, 0.92f };
        var core = new[] { 0.86f, 0.93f, 0.98f };
        int n = N(120 * k * s.density);
        for (int i = 0; i < n; i++)
        {
            float x = Rf(r, 0, W), y = Rf(r, 0.06f, 0.96f) * H;
            float sz = Rf(r, 2f, 6f) * sc, a = Rf(r, 0.35f, 0.9f);
            Soft(img, W, H, x, y, sz * 4f, halo, a * 0.22f);
            Soft(img, W, H, x, y, sz * 1.3f, core, a);
        }
        return img;
    }

    static bool[] Band(int W, int H, float[] floor, float[] ceil)
    {
        float lo = 0.012f * H + 8, hi = H - 1 - lo;
        var m = new bool[W * H];
        for (int y = 0; y < H; y++)
            for (int x = 0; x < W; x++)
                m[y * W + x] = y >= Math.Min(floor[x], hi) || y <= Math.Max(ceil[x], lo);
        return m;
    }

    static void Columns(bool[] m, int W, int H, Random r, float[] xs, float[] ws, float flare)
    {
        for (int i = 0; i < xs.Length; i++)
        {
            var wob = Fractal1D(H, r.Next(), 3, 2);
            for (int y = 0; y < H; y++)
            {
                float t = Math.Abs((float)y / H - 0.5f) * 2f;
                float half = ws[i] * 0.5f * (0.8f + flare * t * t * t * t);
                float c = xs[i] + wob[y] * ws[i] * 0.25f;
                for (int x = (int)(c - half) - 1; x <= (int)(c + half) + 1; x++)
                    if (Math.Abs(x - c) < half) m[y * W + Mod(x, W)] = true;
            }
        }
    }

    static void AddColumns(bool[] m, int W, int H, Random r, int count, float wmin, float wmax, float flare)
    {
        var xs = new float[count]; var ws = new float[count];
        for (int i = 0; i < count; i++) { xs[i] = Rf(r, 0, W); ws[i] = Rf(r, wmin, wmax); }
        Columns(m, W, H, r, xs, ws, flare);
    }

    static int SurfaceY(bool[] m, int W, int H, int x)
    {
        for (int y = (int)(H * 0.4f); y < H; y++) if (m[y * W + x]) return y;
        return -1;
    }

    static int FirstEmptyBelowCeiling(bool[] m, int W, int H, int x)
    {
        if (!m[x]) return -1;
        for (int y = 0; y < H; y++) if (!m[y * W + x]) return y;
        return -1;
    }

    static float[] Shade(bool[] mask, int W, int H, int seed, float[] baseC, float[] fogC, float fogAmt,
                         float[] rimC, float rimW, float inkW, float lipW, float texture)
    {
        int count = W * H;
        var warp = Noise2D(W, H, Math.Max(16, H / 40), seed + 1);
        var mf = new float[count];
        for (int y = 0; y < H; y++)
            for (int x = 0; x < W; x++)
            {
                float w = warp[y * W + x];
                int sx = Mod((int)Math.Round(x + w * 9f * H / 1440f), W);
                int sy = Clamp((int)Math.Round(y + w * 4f * H / 1440f), 0, H - 1);
                mf[y * W + x] = mask[sy * W + sx] ? 1f : 0f;
            }
        Blur(mf, W, H, 1.0f);
        var solid = new bool[count];
        for (int i = 0; i < count; i++) solid[i] = mf[i] > 0.5f;

        var depth = Chamfer(solid, W, H, 260);
        var up = new float[count];
        for (int x = 0; x < W; x++)
        {
            float run = 0;
            for (int y = 0; y < H; y++) { run = solid[y * W + x] ? run + 1 : 0; up[y * W + x] = run; }
        }
        var sm = (float[])mf.Clone();
        Blur(sm, W, H, 6f);
        var noise = Noise2D(W, H, Math.Max(8, H / 180), seed + 2);
        var noise2 = Noise2D(W, H, Math.Max(4, H / 500), seed + 3);

        var img = new float[count * 4];
        var col = new float[3];
        for (int y = 0; y < H; y++)
        {
            float yt = (float)y / H;
            for (int x = 0; x < W; x++)
            {
                int i = y * W + x;
                float a = Clamp01((mf[i] - 0.3f) / 0.4f);
                if (a <= 0f) continue;
                float gx = (sm[y * W + Mod(x + 1, W)] - sm[y * W + Mod(x - 1, W)]) * 0.5f;
                float gy = (sm[Math.Min(H - 1, y + 1) * W + x] - sm[Math.Max(0, y - 1) * W + x]) * 0.5f;
                float gl = (float)Math.Sqrt(gx * gx + gy * gy) + 1e-6f;
                float nx = -gx / gl, ny = -gy / gl;
                float nz = noise[i] * 0.7f + noise2[i] * 0.3f;
                float dk = 1f - 0.35f * Clamp01(depth[i] / 220f);
                for (int c = 0; c < 3; c++) col[c] = baseC[c] * (1f + texture * nz) * dk;

                float band = Clamp01(1f - depth[i] / rimW);
                float light = Clamp01(-ny * 0.9f - nx * 0.2f);
                Mix(col, rimC, band * light * 0.7f);

                if (lipW > 0 && ny < 0.2f && up[i] <= y)
                {
                    float lw = lipW * (1f + 0.4f * nz);
                    if (up[i] >= 1) Mix(col, LIP, Clamp01((lw - up[i]) / 2f));
                    if (up[i] > 2) Mix(col, INK, Clamp01(1f - Math.Abs(up[i] - lw) / 2.5f));
                }
                if (inkW > 0) Mix(col, INK, Clamp01(1f - (depth[i] - inkW) / 2f));

                float f = fogAmt * (0.55f + 0.45f * yt);
                Mix(col, fogC, Clamp01(f));
                img[i * 4] = col[0]; img[i * 4 + 1] = col[1]; img[i * 4 + 2] = col[2]; img[i * 4 + 3] = a;
            }
        }
        return img;
    }

    static float[] Chamfer(bool[] solid, int W, int H, int cap)
    {
        int P = Math.Min(W, cap + 8), Wp = W + 2 * P;
        const float BIG = 1e6f, D1 = 1f, D2 = 1.41421f;
        var d = new float[Wp * H];
        for (int y = 0; y < H; y++)
            for (int xp = 0; xp < Wp; xp++)
                d[y * Wp + xp] = solid[y * W + Mod(xp - P, W)] ? BIG : 0f;
        for (int y = 0; y < H; y++)
            for (int x = 0; x < Wp; x++)
            {
                int i = y * Wp + x; float v = d[i];
                if (v == 0f) continue;
                if (x > 0) v = Math.Min(v, d[i - 1] + D1);
                if (y > 0)
                {
                    v = Math.Min(v, d[i - Wp] + D1);
                    if (x > 0) v = Math.Min(v, d[i - Wp - 1] + D2);
                    if (x < Wp - 1) v = Math.Min(v, d[i - Wp + 1] + D2);
                }
                d[i] = v;
            }
        for (int y = H - 1; y >= 0; y--)
            for (int x = Wp - 1; x >= 0; x--)
            {
                int i = y * Wp + x; float v = d[i];
                if (v == 0f) continue;
                if (x < Wp - 1) v = Math.Min(v, d[i + 1] + D1);
                if (y < H - 1)
                {
                    v = Math.Min(v, d[i + Wp] + D1);
                    if (x < Wp - 1) v = Math.Min(v, d[i + Wp + 1] + D2);
                    if (x > 0) v = Math.Min(v, d[i + Wp - 1] + D2);
                }
                d[i] = v;
            }
        var o = new float[W * H];
        for (int y = 0; y < H; y++)
            for (int x = 0; x < W; x++)
                o[y * W + x] = Math.Min(d[y * Wp + x + P], cap);
        return o;
    }

    static void Blur(float[] a, int W, int H, float sigma)
    {
        int r = Math.Max(1, (int)Math.Round((Math.Sqrt(4 * sigma * sigma + 1) - 1) / 2));
        var tmp = new float[a.Length];
        for (int pass = 0; pass < 3; pass++)
        {
            float inv = 1f / (2 * r + 1);
            for (int y = 0; y < H; y++)
            {
                int row = y * W; float sum = 0;
                for (int k = -r; k <= r; k++) sum += a[row + Mod(k, W)];
                for (int x = 0; x < W; x++)
                {
                    tmp[row + x] = sum * inv;
                    sum += a[row + Mod(x + r + 1, W)] - a[row + Mod(x - r, W)];
                }
            }
            for (int x = 0; x < W; x++)
            {
                float sum = 0;
                for (int k = -r; k <= r; k++) sum += tmp[Clamp(k, 0, H - 1) * W + x];
                for (int y = 0; y < H; y++)
                {
                    a[y * W + x] = sum * inv;
                    sum += tmp[Clamp(y + r + 1, 0, H - 1) * W + x] - tmp[Clamp(y - r, 0, H - 1) * W + x];
                }
            }
        }
    }

    static float[] Noise2D(int W, int H, int cell, int seed)
    {
        var r = new Random(seed);
        int gw = Math.Max(1, W / cell), gh = H / cell + 2;
        var g = new float[gw * gh];
        for (int i = 0; i < g.Length; i++) g[i] = Rf(r, -1, 1);
        var o = new float[W * H];
        for (int y = 0; y < H; y++)
        {
            float v = (float)y / cell; int j = (int)v; float ty = Smooth(v - j);
            for (int x = 0; x < W; x++)
            {
                float u = (float)x / W * gw; int i0 = (int)u; float tx = Smooth(u - i0);
                int i1 = (i0 + 1) % gw; i0 %= gw;
                float a = Lerp(g[j * gw + i0], g[j * gw + i1], tx);
                float b = Lerp(g[(j + 1) * gw + i0], g[(j + 1) * gw + i1], tx);
                o[y * W + x] = Lerp(a, b, ty);
            }
        }
        return o;
    }

    static float[] Fractal1D(int n, int seed, int octaves, int baseFreq)
    {
        var r = new Random(seed);
        var o = new float[n];
        float amp = 1f;
        for (int k = 0; k < octaves; k++)
        {
            int f = baseFreq << k;
            var pts = new float[f];
            for (int i = 0; i < f; i++) pts[i] = Rf(r, -1, 1);
            for (int x = 0; x < n; x++)
            {
                float u = (float)x / n * f; int i0 = (int)u; float t = Smooth(u - i0);
                o[x] += amp * Lerp(pts[i0 % f], pts[(i0 + 1) % f], t);
            }
            amp *= 0.5f;
        }
        return o;
    }

    static float[] Spires(int n, Random r, int count, float hmin, float hmax, float wmin, float wmax)
    {
        var o = new float[n];
        for (int i = 0; i < count; i++)
        {
            float cx = Rf(r, 0, n), h = Rf(r, hmin, hmax), w = Rf(r, wmin, wmax);
            for (int x = (int)Math.Floor(cx - w); x <= (int)Math.Ceiling(cx + w); x++)
            {
                float d = Math.Abs(x - cx) / w;
                if (d >= 1f) continue;
                float p = (float)Math.Pow(1 - d, 1.6) * h;
                int xi = Mod(x, n);
                if (p > o[xi]) o[xi] = p;
            }
        }
        return o;
    }

    static void Stroke(float[] img, int W, int H, List<float[]> pts, float extra, float[] col, float alpha)
    {
        for (int k = 0; k + 1 < pts.Count; k++)
        {
            var a = pts[k]; var b = pts[k + 1];
            float len = (float)Math.Sqrt((b[0] - a[0]) * (b[0] - a[0]) + (b[1] - a[1]) * (b[1] - a[1]));
            int steps = Math.Max(1, (int)Math.Ceiling(len / 1.5f));
            for (int s = 0; s <= steps; s++)
            {
                float t = (float)s / steps;
                Disc(img, W, H, Lerp(a[0], b[0], t), Lerp(a[1], b[1], t), Lerp(a[2], b[2], t) * 0.5f + extra * 0.5f, col, alpha);
            }
        }
    }

    static void Disc(float[] img, int W, int H, float cx, float cy, float rad, float[] col, float alpha)
    {
        int y0 = Math.Max(0, (int)(cy - rad - 1)), y1 = Math.Min(H - 1, (int)(cy + rad + 1));
        for (int y = y0; y <= y1; y++)
            for (int x = (int)(cx - rad - 1); x <= (int)(cx + rad + 1); x++)
            {
                float dd = (float)Math.Sqrt((x - cx) * (x - cx) + (y - cy) * (y - cy));
                float cov = Clamp01(rad - dd + 0.5f) * alpha;
                if (cov > 0) Over(img, (y * W + Mod(x, W)) * 4, col, cov);
            }
    }

    static void Soft(float[] img, int W, int H, float cx, float cy, float rad, float[] col, float alpha)
    {
        int y0 = Math.Max(0, (int)(cy - rad - 1)), y1 = Math.Min(H - 1, (int)(cy + rad + 1));
        for (int y = y0; y <= y1; y++)
            for (int x = (int)(cx - rad - 1); x <= (int)(cx + rad + 1); x++)
            {
                float dd = (float)Math.Sqrt((x - cx) * (x - cx) + (y - cy) * (y - cy)) / rad;
                float f = Clamp01(1f - dd);
                float cov = f * f * alpha;
                if (cov > 0) Over(img, (y * W + Mod(x, W)) * 4, col, cov);
            }
    }

    static void Over(float[] img, int i, float[] col, float a)
    {
        float da = img[i + 3], oa = a + da * (1 - a);
        if (oa <= 0) return;
        for (int c = 0; c < 3; c++) img[i + c] = (col[c] * a + img[i + c] * da * (1 - a)) / oa;
        img[i + 3] = oa;
    }

    static void Mix(float[] col, float[] to, float t)
    {
        if (t <= 0) return;
        for (int c = 0; c < 3; c++) col[c] += (to[c] - col[c]) * t;
    }

    static float[] Hex(string h)
    {
        int v = Convert.ToInt32(h.Substring(1), 16);
        return new[] { ((v >> 16) & 255) / 255f, ((v >> 8) & 255) / 255f, (v & 255) / 255f };
    }

    static int N(float v) => Math.Max(0, (int)Math.Round(v));
    static float Rf(Random r, float a, float b) => a + (float)r.NextDouble() * (b - a);
    static float WrapDist(float x, float c, int W) { float d = Math.Abs(x - c) % W; return Math.Min(d, W - d); }
    static int Mod(int a, int n) { int m = a % n; return m < 0 ? m + n : m; }
    static int Clamp(int v, int a, int b) => v < a ? a : (v > b ? b : v);
    static float Clamp01(float v) => v < 0 ? 0 : (v > 1 ? 1 : v);
    static float Lerp(float a, float b, float t) => a + (b - a) * t;
    static float Smooth(float t) => t * t * (3 - 2 * t);
}
