using UnityEngine;

namespace BirdChaos
{
    /// <summary>
    /// Дома: фасады с настоящими нишами окон, рамами, карнизами, балконами, витринами и черепичными крышами.
    /// variant — битовая маска: 1,2,4,8 — стороны, выходящие на улицу (-Z, -X, +Z, +X), 16 — дальний фон (упрощённый).
    /// </summary>
    public static class ArtBuildings
    {
        public const int Far = 16;

        static readonly Color32 Frame = MeshKit.Hex(0xEDE8DC), DarkFrame = MeshKit.Hex(0x3A3F44), Stone = MeshKit.Hex(0xB9B0A0), Iron = MeshKit.Hex(0x2C3034);
        static readonly int[] Accent = { 0x2F5D50, 0x7C2F2A, 0x28476B, 0xB5792A, 0x4A3B5C, 0x1F6F78, 0x8E4A2B };
        static readonly int[] Shutter = { 0x3F6B5A, 0x4E6E8E, 0x8A4B3A, 0x6B7B4A, 0x5B5F66 };

        public static bool HipRoof(Vector3 size, int seed, int variant) => (variant & Far) == 0 && size.y < 17f && seed % 5 < 3;
        public static float HipHeight(Vector3 size) => Mathf.Min(size.x, size.z) * 0.27f;

        /// <summary>Выпуклый меш крыши для коллайдера.</summary>
        public static Mesh HipCollider(Vector3 s)
        {
            float w = s.x * 0.5f + 0.45f, d = s.z * 0.5f + 0.45f, y = s.y + 0.3f, rh = HipHeight(s);
            RidgeHalf(s, out float rx, out float rz);
            var m = new Mesh { name = "RoofCollider" };
            m.vertices = new[] { new Vector3(-w, y, -d), new Vector3(w, y, -d), new Vector3(w, y, d), new Vector3(-w, y, d), new Vector3(-rx, y + rh, -rz), new Vector3(rx, y + rh, rz) };
            m.triangles = rx > rz
                ? new[] { 0, 4, 5, 0, 5, 1, 2, 5, 4, 2, 4, 3, 0, 3, 4, 1, 5, 2, 0, 1, 2, 0, 2, 3 }
                : new[] { 0, 4, 1, 2, 5, 3, 0, 3, 5, 0, 5, 4, 1, 4, 5, 1, 5, 2, 0, 1, 2, 0, 2, 3 };
            return m;
        }

        static void RidgeHalf(Vector3 s, out float rx, out float rz)
        {
            float dx = Mathf.Max(0.02f, (s.x - s.z) * 0.5f + 1f), dz = Mathf.Max(0.02f, (s.z - s.x) * 0.5f + 1f);
            if (s.x >= s.z) { rx = dx; rz = 0f; } else { rx = 0f; rz = dz; }
        }

        public static void Build(MeshKit k, Vector3 size, Color32 wall, Color32 roof, int seed, int variant)
        {
            var rnd = new System.Random(seed);
            float R() => (float)rnd.NextDouble();
            float w = size.x, h = size.y, d = size.z;
            bool far = (variant & Far) != 0;
            bool brick = R() < 0.34f;
            if (brick) { int[] b = { 0x9C5A44, 0xA86B4C, 0x8A4E40, 0xB58A62 }; wall = MeshKit.Hex(b[rnd.Next(b.Length)]); }
            else wall = MeshKit.Mul(wall, Mathf.Lerp(0.86f, 0.98f, R()));
            int wmat = brick ? M.Brick : M.Plaster;
            bool shutters = !brick && !far && R() < 0.5f;
            bool balcon = !far && h > 9f && R() < 0.65f;
            bool dark = R() < 0.35f;
            bool quoins = !far && R() < 0.45f;
            bool arch = !far && R() < 0.3f;
            Color32 frame = dark ? DarkFrame : Frame, trim = brick ? MeshKit.Hex(0xD8CDB8) : MeshKit.Mix(wall, MeshKit.Hex(0xFFFDF5), 0.62f);
            Color32 shut = MeshKit.Hex(Shutter[rnd.Next(Shutter.Length)]);
            Color32 ground = R() < 0.5f ? Stone : MeshKit.Mul(MeshKit.Mix(wall, Stone, 0.55f), 0.92f);

            const float gh = 3.5f;
            int floors = Mathf.Max(1, Mathf.RoundToInt((h - gh) / 3.05f));
            float fh = (h - gh) / floors;

            for (int side = 0; side < 4; side++)
            {
                float len = side % 2 == 0 ? w : d, half = (side % 2 == 0 ? d : w) * 0.5f;
                k.X = Matrix4x4.TRS(Vector3.zero, Quaternion.Euler(0, side * 90f, 0), Vector3.one) * Matrix4x4.Translate(new Vector3(0, 0, -half));
                bool street = (variant & (1 << side)) != 0;
                int cols = Mathf.Max(2, Mathf.FloorToInt((len - 0.9f) / (far ? 2.7f : 2.35f)));
                float cw = len / cols;

                // ---- первый этаж
                if (street && !far && R() < 0.8f) Shop(k, len, gh, rnd, ground);
                else
                {
                    int door = street ? cols / 2 : -1;
                    for (int c = 0; c < cols; c++)
                    {
                        float x = -len * 0.5f + cw * c;
                        if (c == door) Door(k, x, cw, gh, ground, rnd);
                        else Cell(k, x, 0f, cw, gh, 1.10f, 1.45f, 1.15f, ground, M.Stone, frame, trim, far, false, shut, rnd, false);
                    }
                }
                // ---- верхние этажи
                int balCol = balcon && street ? rnd.Next(cols) : -1, balStep = 2 + rnd.Next(2);
                for (int f = 0; f < floors; f++)
                {
                    float y = gh + f * fh;
                    for (int c = 0; c < cols; c++)
                    {
                        float x = -len * 0.5f + cw * c;
                        bool bal = balCol >= 0 && c % balStep == balCol % balStep && f < floors;
                        if (bal) Cell(k, x, y, cw, fh, 1.25f, 2.15f, 0.14f, wall, wmat, frame, trim, false, false, shut, rnd, arch);
                        else Cell(k, x, y, cw, fh, 1.06f, 1.55f, 0.82f, wall, wmat, frame, trim, far, shutters, shut, rnd, arch && f == floors - 1);
                        if (bal) Balcony(k, new Vector3(x + cw * 0.5f, y + 0.08f, 0), Mathf.Min(cw + 0.2f, 2.3f), rnd);
                    }
                }
                // ---- пояса и карниз
                k.Brush(trim, M.Plaster, 0.15f);
                k.RBox(new Vector3(0, gh, -0.07f), new Vector3(len + 0.28f, 0.24f, 0.16f), 0.04f);
                if (!far && floors > 3) k.RBox(new Vector3(0, gh + fh * (floors - 1), -0.05f), new Vector3(len + 0.2f, 0.14f, 0.12f), 0.03f);
                k.RBox(new Vector3(0, h - 0.12f, -0.10f), new Vector3(len + 0.4f, 0.22f, 0.22f), 0.05f);
                k.RBox(new Vector3(0, h + 0.10f, -0.18f), new Vector3(len + 0.74f, 0.22f, 0.38f), 0.05f);
                if (!far && !brick)
                    for (float x = -len * 0.5f + 0.25f; x < len * 0.5f; x += 0.55f)
                        k.Box(new Vector3(x, h - 0.30f, -0.12f), new Vector3(0.16f, 0.16f, 0.16f), null, true);
                k.Brush(MeshKit.Mul(Stone, 0.72f), M.Stone, 0.15f);
                k.RBox(new Vector3(0, 0.24f, -0.03f), new Vector3(len + 0.16f, 0.48f, 0.14f), 0.03f);
                // руст на углах
                if (quoins)
                {
                    k.Brush(trim, M.Plaster, 0.15f);
                    for (float y = gh + 0.35f; y < h - 0.5f; y += 0.62f)
                    {
                        float q = Mathf.RoundToInt((y - gh) / 0.62f) % 2 == 0 ? 0.62f : 0.40f;
                        k.RBox(new Vector3(-len * 0.5f + q * 0.5f - 0.03f, y, -0.015f), new Vector3(q, 0.52f, 0.07f), 0.02f);
                        k.RBox(new Vector3(len * 0.5f - q * 0.5f + 0.03f, y, -0.015f), new Vector3(q, 0.52f, 0.07f), 0.02f);
                    }
                }
                // водосточная труба
                if (!far)
                {
                    k.Brush(MeshKit.Hex(0x6E7376), M.Metal, 0.45f);
                    float px = len * 0.5f - 0.30f;
                    k.Tube(new[] { new Vector3(px, h - 0.05f, -0.30f), new Vector3(px, h - 0.45f, -0.12f), new Vector3(px, 0.35f, -0.12f), new Vector3(px, 0.15f, -0.25f) }, 0.05f, 7);
                }
                // лампа у входа и кондиционеры на задних стенах
                if (!far && !street)
                    for (int a = 0; a < 2; a++)
                        if (R() < 0.7f) AC(k, new Vector3(-len * 0.5f + cw * rnd.Next(cols) + 0.02f, gh + fh * rnd.Next(floors) + 0.45f, -0.22f), 0.72f);
            }
            k.Reset();

            if (HipRoof(size, seed, variant)) Hip(k, size, roof, wall, wmat, rnd);
            else Flat(k, size, trim, rnd, far);
        }

        // ------------------------------------------------------------------ клетка фасада с окном в нише
        static void WallQ(MeshKit k, float x0, float y0, float x1, float y1, float ao = 1f)
        {
            if (x1 - x0 < 0.001f || y1 - y0 < 0.001f) return;
            k.Quad(new Vector3((x0 + x1) * 0.5f, (y0 + y1) * 0.5f, 0), new Vector3((x1 - x0) * 0.5f, 0, 0), new Vector3(0, (y1 - y0) * 0.5f, 0), Vector3.back, false, ao, 1f, new Vector2(x0, y0));
        }

        static void Cell(MeshKit k, float x, float y, float cw, float ch, float ww, float wh, float sill, Color32 wall, int mat, Color32 frame, Color32 trim, bool far, bool shutters, Color32 shut, System.Random rnd, bool arch)
        {
            ww = Mathf.Min(ww, cw - 0.4f);
            wh = Mathf.Min(wh, ch - sill - 0.35f);
            float x0 = x + (cw - ww) * 0.5f, x1 = x0 + ww, y0 = y + sill, y1 = y0 + wh, cx = (x0 + x1) * 0.5f, cy = (y0 + y1) * 0.5f;
            k.Brush(wall, mat, 0.15f);
            WallQ(k, x, y, x0, y + ch); WallQ(k, x1, y, x + cw, y + ch);
            WallQ(k, x0, y, x1, y0); WallQ(k, x0, y1, x1, y + ch);
            const float dp = 0.17f;
            // откосы
            k.Brush(MeshKit.Mul(trim, 0.92f), M.Plaster, 0.15f);
            Vector3 zf = new Vector3(0, 0, dp * 0.5f);
            k.Quad(new Vector3(x0, cy, dp * 0.5f), zf, Vector3.up * wh * 0.5f, Vector3.right);
            k.Quad(new Vector3(x1, cy, dp * 0.5f), zf, Vector3.up * wh * 0.5f, Vector3.left);
            k.Quad(new Vector3(cx, y1, dp * 0.5f), Vector3.right * ww * 0.5f, zf, Vector3.down);
            k.Quad(new Vector3(cx, y0, dp * 0.5f), Vector3.right * ww * 0.5f, zf, Vector3.up);
            // стекло
            float seed = (float)rnd.NextDouble();
            k.Brush(new Color32(255, 255, 255, 255), M.Window, 0.93f, seed, rnd.Next(9) == 0 ? 1f : 0f);
            k.Quad(new Vector3(cx, cy, dp), Vector3.right * ww * 0.5f, Vector3.up * wh * 0.5f, Vector3.back, true);
            // рама
            k.Brush(frame, M.Plain, 0.35f);
            float fw = 0.065f, z = dp - 0.035f;
            void F(float a, float b, float sx, float sy) => k.Quad(new Vector3(a, b, z), Vector3.right * sx * 0.5f, Vector3.up * sy * 0.5f, Vector3.back);
            F(x0 + fw * 0.5f, cy, fw, wh); F(x1 - fw * 0.5f, cy, fw, wh); F(cx, y1 - fw * 0.5f, ww, fw); F(cx, y0 + fw * 0.5f, ww, fw);
            F(cx, cy, 0.05f, wh);
            if (far) return;
            F(cx, y0 + wh * 0.68f, ww, 0.045f);
            // подоконник и наличник
            k.Brush(trim, M.Plaster, 0.2f);
            k.RBox(new Vector3(cx, y0 - 0.04f, -0.06f), new Vector3(ww + 0.3f, 0.09f, 0.24f), 0.02f);
            if (arch)
            {
                k.RBox(new Vector3(cx, y1 + 0.10f, -0.04f), new Vector3(ww + 0.34f, 0.16f, 0.12f), 0.03f);
                k.RBox(new Vector3(cx, y1 + 0.23f, -0.08f), new Vector3(ww + 0.5f, 0.09f, 0.20f), 0.03f);
                k.RBox(new Vector3(cx, y1 + 0.10f, -0.08f), new Vector3(0.18f, 0.26f, 0.14f), 0.03f, null, new Vector2(1.25f, 1f));
            }
            else k.RBox(new Vector3(cx, y1 + 0.07f, -0.03f), new Vector3(ww + 0.22f, 0.13f, 0.09f), 0.02f);
            if (shutters)
            {
                float sw = Mathf.Min(0.46f, (cw - ww) * 0.5f - 0.04f);
                if (sw > 0.2f)
                    for (int s = -1; s <= 1; s += 2)
                    {
                        float sx = cx + s * (ww * 0.5f + sw * 0.5f + 0.02f);
                        k.Brush(shut, M.Plain, 0.25f);
                        k.RBox(new Vector3(sx, cy, -0.035f), new Vector3(sw, wh + 0.04f, 0.05f), 0.012f);
                        k.Brush(MeshKit.Mul(shut, 0.78f), M.Plain, 0.25f);
                        for (int i = 0; i < 7; i++)
                            k.Quad(new Vector3(sx, y0 + wh * (0.12f + i * 0.127f), -0.066f), Vector3.right * (sw * 0.5f - 0.05f), new Vector3(0, 0.035f, 0.004f), new Vector3(0, 0.3f, -1f).normalized);
                    }
            }
            else if (rnd.Next(7) == 0) FlowerBox(k, new Vector3(cx, y0 - 0.02f, -0.22f), ww, rnd);
        }

        public static void FlowerBox(MeshKit k, Vector3 p, float w, System.Random rnd)
        {
            k.Brush(MeshKit.Hex(0x8A5136), M.Plain, 0.25f);
            k.RBox(p + new Vector3(0, 0.02f, 0), new Vector3(w, 0.18f, 0.2f), 0.02f);
            k.Leaves(p + new Vector3(0, 0.17f, 0), new Vector3(w * 0.5f, 0.13f, 0.14f), 42, 0.075f, MeshKit.Hex(0x5F8F43), rnd, 0.2f);
            int[] fl = { 0xE0455A, 0xF2C53D, 0xF3EDF0, 0xC55CC0 };
            k.Leaves(p + new Vector3(0, 0.22f, -0.02f), new Vector3(w * 0.48f, 0.10f, 0.13f), 26, 0.05f, MeshKit.Hex(fl[rnd.Next(fl.Length)]), rnd, 0.2f);
        }

        static void Balcony(MeshKit k, Vector3 p, float w, System.Random rnd)
        {
            const float dp = 0.95f;
            k.Brush(MeshKit.Hex(0xC9C0B0), M.Plaster, 0.15f);
            k.RBox(p + new Vector3(0, -0.02f, -dp * 0.5f), new Vector3(w, 0.16f, dp), 0.03f);
            for (int s = -1; s <= 1; s += 2)
                k.RBox(p + new Vector3(s * (w * 0.5f - 0.2f), -0.24f, -0.26f), new Vector3(0.12f, 0.32f, 0.5f), 0.04f);
            k.Brush(Iron, M.Plain, 0.45f);
            float y = p.y + 0.06f, top = y + 0.92f, zf = p.z - dp + 0.06f;
            k.Box(new Vector3(p.x, top, zf), new Vector3(w - 0.06f, 0.05f, 0.06f));
            k.Box(new Vector3(p.x, y + 0.08f, zf), new Vector3(w - 0.06f, 0.03f, 0.03f));
            int n = Mathf.RoundToInt(w / 0.14f);
            for (int i = 0; i <= n; i++) k.Box(new Vector3(p.x - w * 0.5f + 0.05f + (w - 0.1f) * i / n, (y + top) * 0.5f, zf), new Vector3(0.018f, 0.92f, 0.018f));
            for (int s = -1; s <= 1; s += 2)
            {
                float x = p.x + s * (w * 0.5f - 0.05f);
                k.Box(new Vector3(x, top, p.z - dp * 0.5f), new Vector3(0.06f, 0.05f, dp - 0.06f));
                for (int i = 0; i < 6; i++) k.Box(new Vector3(x, (y + top) * 0.5f, p.z - 0.08f - i * 0.15f), new Vector3(0.018f, 0.92f, 0.018f));
            }
            if (rnd.Next(2) == 0) FlowerBox(k, new Vector3(p.x, top - 0.12f, zf - 0.12f), w * 0.8f, rnd);
        }

        public static void AC(MeshKit k, Vector3 p, float s)
        {
            k.Brush(MeshKit.Hex(0xD6D6D0), M.Plain, 0.4f);
            k.RBox(p, new Vector3(1.05f, 0.7f, 0.42f) * s, 0.03f);
            k.Brush(MeshKit.Hex(0x33373A), M.Plain, 0.3f);
            k.Cyl(p + new Vector3(-0.18f, 0, -0.205f) * s, 0.27f * s, 0.03f * s, 14, -1, 0.005f, Quaternion.Euler(-90, 0, 0));
        }

        static void Door(MeshKit k, float x, float cw, float gh, Color32 wall, System.Random rnd)
        {
            float dw = 1.15f, dh = 2.35f, x0 = x + (cw - dw) * 0.5f, cx = x0 + dw * 0.5f;
            k.Brush(wall, M.Stone, 0.15f);
            WallQ(k, x, 0, x0, gh); WallQ(k, x0 + dw, 0, x + cw, gh); WallQ(k, x0, dh, x0 + dw, gh);
            Color32 c = MeshKit.Hex(Accent[rnd.Next(Accent.Length)]);
            k.Brush(c, M.Plain, 0.5f);
            k.RBox(new Vector3(cx, dh * 0.5f, 0.12f), new Vector3(dw, dh, 0.08f), 0.01f);
            k.Brush(MeshKit.Mul(c, 0.8f), M.Plain, 0.5f);
            for (int i = 0; i < 2; i++)
                for (int j = 0; j < 2; j++)
                    k.RBox(new Vector3(cx + (i - 0.5f) * 0.5f, 0.6f + j * 0.95f, 0.075f), new Vector3(0.36f, 0.72f, 0.04f), 0.015f);
            k.Brush(MeshKit.Hex(0xD9B25A), M.Metal, 0.8f);
            k.Ellipsoid(new Vector3(cx + 0.45f, 1.08f, 0.04f), Vector3.one * 0.04f, 10, 8);
            k.Brush(MeshKit.Hex(0xD8CDB8), M.Plaster, 0.15f);
            for (int s = -1; s <= 1; s += 2) k.RBox(new Vector3(cx + s * (dw * 0.5f + 0.12f), dh * 0.5f + 0.1f, -0.04f), new Vector3(0.22f, dh + 0.2f, 0.16f), 0.03f);
            k.RBox(new Vector3(cx, dh + 0.28f, -0.08f), new Vector3(dw + 0.75f, 0.2f, 0.3f), 0.04f);
            k.RBox(new Vector3(cx, 0.10f, -0.30f), new Vector3(dw + 0.5f, 0.2f, 0.6f), 0.03f);
            Lantern(k, new Vector3(cx + dw * 0.5f + 0.42f, 2.15f, -0.16f));
        }

        static void Lantern(MeshKit k, Vector3 p)
        {
            k.Brush(Iron, M.Plain, 0.4f);
            k.Box(p + new Vector3(0, 0.16f, 0.06f), new Vector3(0.05f, 0.05f, 0.18f));
            k.Cyl(p + new Vector3(0, 0.12f, 0), 0.10f, 0.08f, 6, 0.02f);
            k.Brush(MeshKit.Hex(0xFFE3A8), M.Glow, 0.5f, 1.3f);
            k.Cyl(p + new Vector3(0, -0.12f, 0), 0.055f, 0.24f, 6, 0.08f);
        }

        // ------------------------------------------------------------------ магазины
        static void Shop(MeshKit k, float len, float gh, System.Random rnd, Color32 stone)
        {
            int units = Mathf.Max(1, Mathf.RoundToInt(len / 5.2f));
            float uw = len / units;
            for (int u = 0; u < units; u++)
            {
                float x = -len * 0.5f + uw * u, cx = x + uw * 0.5f;
                Color32 ac = MeshKit.Hex(Accent[rnd.Next(Accent.Length)]);
                k.Brush(stone, M.Stone, 0.15f);
                float p = 0.32f; // пилястры
                WallQ(k, x, 0, x + p, gh); WallQ(k, x + uw - p, 0, x + uw, gh); WallQ(k, x + p, 3.05f, x + uw - p, gh);
                // витрина
                k.Brush(ac, M.Plain, 0.45f);
                k.RBox(new Vector3(cx, 0.26f, 0.06f), new Vector3(uw - 2 * p, 0.52f, 0.12f), 0.02f);
                k.RBox(new Vector3(cx, 2.86f, -0.05f), new Vector3(uw - 2 * p + 0.1f, 0.44f, 0.18f), 0.03f);
                float gx0 = x + p, gx1 = x + uw - p, gy0 = 0.52f, gy1 = 2.64f, dw = 1.0f;
                bool doorLeft = rnd.Next(2) == 0;
                float dx = doorLeft ? gx0 + dw * 0.5f + 0.1f : gx1 - dw * 0.5f - 0.1f;
                // интерьер витрины: задняя стенка с полками и товаром
                k.Brush(MeshKit.Mul(MeshKit.Mix(ac, MeshKit.Hex(0xD8C7A5), 0.6f), 0.62f), M.Plain, 0.1f);
                k.Quad(new Vector3(cx, 1.6f, 0.70f), Vector3.right * (gx1 - gx0) * 0.5f, Vector3.up * 1.2f, Vector3.back, false, 0.5f, 0.8f);
                k.Quad(new Vector3(cx, 0.52f, 0.35f), Vector3.right * (gx1 - gx0) * 0.5f, Vector3.forward * 0.35f, Vector3.up, false, 0.7f, 0.7f);
                k.Quad(new Vector3(cx, 2.66f, 0.35f), Vector3.right * (gx1 - gx0) * 0.5f, Vector3.forward * 0.35f, Vector3.down, false, 0.6f, 0.6f);
                k.Quad(new Vector3(gx0, 1.6f, 0.35f), Vector3.forward * 0.35f, Vector3.up * 1.2f, Vector3.right, false, 0.5f, 0.6f);
                k.Quad(new Vector3(gx1, 1.6f, 0.35f), Vector3.forward * 0.35f, Vector3.up * 1.2f, Vector3.left, false, 0.5f, 0.6f);
                int[] goods = { 0xD9A05B, 0xC0483C, 0xE8D9B0, 0x6D8F4E, 0x4F7FA8, 0xE2B13C };
                for (float gx = gx0 + 0.35f; gx < gx1 - 0.3f; gx += 0.42f)
                {
                    if (Mathf.Abs(gx - dx) < 0.65f) continue;
                    for (int lv = 0; lv < 2; lv++)
                    {
                        float gy = 0.53f + lv * 0.85f;
                        if (lv == 1) { k.Brush(MeshKit.Hex(0x8B6A45), M.Plain, 0.2f); k.Box(new Vector3(gx, gy - 0.02f, 0.52f), new Vector3(0.43f, 0.03f, 0.3f), null, true); }
                        k.Brush(MeshKit.Hex(goods[rnd.Next(goods.Length)]), M.Plain, 0.35f);
                        if (rnd.Next(2) == 0) k.Ellipsoid(new Vector3(gx, gy + 0.12f, 0.48f), new Vector3(0.14f, 0.12f, 0.12f), 10, 6);
                        else k.RBox(new Vector3(gx, gy + 0.17f, 0.5f), new Vector3(0.22f, 0.34f, 0.18f), 0.03f);
                    }
                }
                // импосты
                k.Brush(MeshKit.Mul(ac, 0.75f), M.Plain, 0.45f);
                k.Box(new Vector3(gx0 + 0.04f, 1.58f, 0.02f), new Vector3(0.08f, gy1 - gy0, 0.08f)); k.Box(new Vector3(gx1 - 0.04f, 1.58f, 0.02f), new Vector3(0.08f, gy1 - gy0, 0.08f));
                k.Box(new Vector3(cx, 2.18f, 0.02f), new Vector3(gx1 - gx0, 0.06f, 0.06f));
                float mid = doorLeft ? (dx + dw * 0.5f + gx1) * 0.5f : (gx0 + dx - dw * 0.5f) * 0.5f;
                k.Box(new Vector3(mid, 1.58f, 0.02f), new Vector3(0.06f, gy1 - gy0, 0.06f));
                // дверь
                k.Brush(MeshKit.Mul(ac, 0.9f), M.Plain, 0.45f);
                k.Box(new Vector3(dx - dw * 0.5f, 1.35f, 0f), new Vector3(0.09f, 2.6f, 0.12f)); k.Box(new Vector3(dx + dw * 0.5f, 1.35f, 0f), new Vector3(0.09f, 2.6f, 0.12f));
                k.RBox(new Vector3(dx, 0.36f, -0.01f), new Vector3(dw, 0.6f, 0.07f), 0.01f);
                k.Brush(MeshKit.Hex(0xE0C070), M.Metal, 0.8f);
                k.Box(new Vector3(dx + (doorLeft ? 0.36f : -0.36f), 1.1f, -0.06f), new Vector3(0.035f, 0.5f, 0.04f));
                // вывеска: название — светлыми «буквами»-плашками
                k.Brush(MeshKit.Hex(0xF4E6C2), M.Glow, 0.4f, 0.35f);
                string word = Words[rnd.Next(Words.Length)];
                int letters = word.Length;
                float lw = Mathf.Min(0.26f, (uw - 1.6f) / letters);
                for (int i = 0; i < letters; i++)
                {
                    float lx = cx + (i - (letters - 1) * 0.5f) * lw;
                    Letter(k, new Vector3(lx, 2.86f, -0.155f), lw * 0.68f, 0.24f, word[i]);
                }
                // маркиза
                if (rnd.Next(10) < 7) Awning(k, new Vector3(cx, 2.62f, -0.12f), uw - 2 * p + 0.05f, 1.15f, 0.55f, ac, MeshKit.Hex(0xF1EADB));
            }
        }

        static readonly string[] Words = { "ПОЧТА", "ТОРТЫ", "СЫР", "НОТЫ", "ПЕЧЕНЬЕ", "ЧАСЫ", "РЫБА", "ШАРЫ", "БУРГЕР" };

        /// <summary>Буква из планок. Каждый знак — набор отрезков семисегментного вида.</summary>
        static void Letter(MeshKit k, Vector3 p, float w, float h, char ch)
        {
            const float t = 0.042f;
            void B(float x, float y, float sx, float sy) => k.Box(p + new Vector3(x * w * 0.5f, y * h * 0.5f, 0), new Vector3(sx, sy, 0.025f));
            void Top() => B(0, 0.88f, w, t); void Mid() => B(0, 0, w, t); void Low() => B(0, -0.88f, w, t);
            void L() => B(-0.85f, 0, t, h); void Rt() => B(0.85f, 0, t, h);
            void RUp() => B(0.85f, 0.45f, t, h * 0.5f); void RLow() => B(0.85f, -0.45f, t, h * 0.5f); void LUp() => B(-0.85f, 0.45f, t, h * 0.5f);
            switch (ch)
            {
                case 'П': L(); Rt(); Top(); break;
                case 'О': L(); Rt(); Top(); Low(); break;
                case 'Ч': LUp(); Rt(); Mid(); break;
                case 'Т': Top(); B(0, 0, t, h); break;
                case 'А': L(); Rt(); Top(); Mid(); break;
                case 'Р': L(); Top(); Mid(); RUp(); break;
                case 'Ы': L(); B(-0.25f, 0, w * 0.6f, t); B(-0.25f, -0.88f, w * 0.6f, t); B(0.3f, -0.45f, t, h * 0.5f); B(0.95f, 0, t, h); break;
                case 'С': L(); Top(); Low(); break;
                case 'Н': L(); Rt(); Mid(); break;
                case 'Е': L(); Top(); Mid(); Low(); break;
                case 'Ь': L(); Mid(); Low(); RLow(); break;
                case 'Б': L(); Top(); Mid(); Low(); RLow(); break;
                case 'Ш': L(); Rt(); Low(); B(0, 0, t, h); break;
                case 'У': LUp(); Rt(); Mid(); Low(); break;
                case 'Г': L(); Top(); break;
            }
        }

        /// <summary>Полосатая маркиза с фестонами. p — верхний край у стены, выступает к -Z.</summary>
        public static void Awning(MeshKit k, Vector3 p, float w, float depth, float drop, Color32 a, Color32 b)
        {
            int n = Mathf.Max(4, Mathf.RoundToInt(w / 0.38f));
            float sw = w / n;
            for (int i = 0; i < n; i++)
            {
                k.Brush(i % 2 == 0 ? a : b, M.Fabric, 0.12f, 0f);
                float x0 = p.x - w * 0.5f + sw * i;
                const int m = 5;
                var rows = new System.Collections.Generic.List<Vector3[]>();
                for (int j = 0; j <= m; j++)
                {
                    float t = j / (float)m;
                    float y = p.y - drop * (t * 0.75f + 0.25f * t * t), z = p.z - depth * t;
                    rows.Add(new[] { new Vector3(x0, y, z), new Vector3(x0 + sw, y, z) });
                }
                k.Loft(rows, null, (j, q) => new Vector2(q * sw, j * 0.25f), false);
                // фестон
                var f = new Vector3[7];
                f[0] = new Vector3(x0, p.y - drop, p.z - depth); f[6] = new Vector3(x0 + sw, p.y - drop, p.z - depth);
                for (int q = 1; q < 6; q++) f[q] = new Vector3(x0 + sw * (q - 1) / 4f, p.y - drop - 0.12f - 0.07f * Mathf.Sin((q - 1) / 4f * Mathf.PI), p.z - depth - 0.01f);
                k.Poly(f, Vector3.back);
            }
        }

        // ------------------------------------------------------------------ крыши
        static void Hip(MeshKit k, Vector3 s, Color32 roof, Color32 wall, int wmat, System.Random rnd)
        {
            float w = s.x * 0.5f + 0.45f, d = s.z * 0.5f + 0.45f, y = s.y + 0.20f, rh = HipHeight(s) + 0.1f;
            RidgeHalf(s, out float rx, out float rz);
            Vector3 a = new Vector3(-w, y, -d), b = new Vector3(w, y, -d), c = new Vector3(w, y, d), e = new Vector3(-w, y, d);
            Vector3 r0 = new Vector3(-rx, y + rh, -rz), r1 = new Vector3(rx, y + rh, rz);
            int[] tones = { 0xA8553A, 0x9A4A34, 0xB4623F, 0x5C6670, 0x7A4A3C };
            Color32 tile = MeshKit.Hex(tones[rnd.Next(tones.Length)]);
            k.Brush(tile, M.Tiles, 0.22f);
            void Face(params Vector3[] v)
            {
                Vector3 n = Vector3.Cross(v[1] - v[0], v[v.Length - 1] - v[0]).normalized;
                if (n.y < 0) n = -n;
                Vector3 ax = (v[1] - v[0]).normalized, ay = Vector3.Cross(ax, n).normalized;
                if (ay.y < 0) ay = -ay;
                int i0 = k.V.Count;
                foreach (var p in v) k.Vert(p, n, new Vector2(Vector3.Dot(p - v[0], ax), Vector3.Dot(p - v[0], ay)));
                for (int i = 1; i < v.Length - 1; i++)
                    if (Vector3.Dot(Vector3.Cross(v[i] - v[0], v[i + 1] - v[0]), n) > 0) k.Tri(i0, i0 + i, i0 + i + 1); else k.Tri(i0, i0 + i + 1, i0 + i);
            }
            if (rx > rz) { Face(a, b, r1, r0); Face(c, e, r0, r1); Face(b, c, r1); Face(e, a, r0); }
            else { Face(b, c, r1, r0); Face(e, a, r0, r1); Face(a, b, r0); Face(c, e, r1); }
            k.Brush(MeshKit.Mul(tile, 0.8f), M.Plain, 0.2f);
            k.Tube(new[] { r0, r1 }, 0.13f, 8);
            k.Tube(new[] { a, rx > rz ? r0 : r0 }, 0.10f, 6); k.Tube(new[] { b, rx > rz ? r1 : r0 }, 0.10f, 6);
            k.Tube(new[] { c, r1 }, 0.10f, 6); k.Tube(new[] { e, rx > rz ? r0 : r1 }, 0.10f, 6);
            // желоб
            k.Brush(MeshKit.Hex(0x6E7376), M.Metal, 0.45f);
            k.Tube(new[] { a, b }, 0.07f, 6); k.Tube(new[] { b, c }, 0.07f, 6); k.Tube(new[] { c, e }, 0.07f, 6); k.Tube(new[] { e, a }, 0.07f, 6);
            // мансардные окна
            bool alongX = rx > rz;
            for (int sgn = -1; sgn <= 1; sgn += 2)
            {
                float t = 0.36f;
                float off = Mathf.Lerp(alongX ? d : w, 0f, t);
                Quaternion q = alongX ? Quaternion.Euler(0, sgn > 0 ? 180 : 0, 0) : Quaternion.Euler(0, sgn > 0 ? 270 : 90, 0);
                float span = (alongX ? s.x : s.z) * 0.5f;
                int n = span > 5.4f ? 2 : 1;
                for (int i = 0; i < n; i++)
                {
                    float o = n == 1 ? 0 : (i - 0.5f) * 3.0f;
                    Vector3 c0 = alongX ? new Vector3(o, y + rh * t, sgn * off) : new Vector3(sgn * off, y + rh * t, o);
                    k.X = Matrix4x4.TRS(c0, q, Vector3.one);
                    k.Brush(wall, wmat, 0.15f); k.RBox(new Vector3(0, 0.25f, 0.45f), new Vector3(1.2f, 1.3f, 1.3f), 0.03f);
                    k.Brush(Frame, M.Plain, 0.3f); k.RBox(new Vector3(0, 0.30f, -0.21f), new Vector3(0.88f, 0.98f, 0.06f), 0.02f);
                    k.Brush(new Color32(255, 255, 255, 255), M.Window, 0.93f, (float)rnd.NextDouble(), 0f);
                    k.Quad(new Vector3(0, 0.30f, -0.245f), Vector3.right * 0.36f, Vector3.up * 0.41f, Vector3.back, true);
                    k.Brush(tile, M.Tiles, 0.2f);
                    for (int u = -1; u <= 1; u += 2)
                    {
                        Vector3 nn = new Vector3(u * 0.55f, 0.83f, 0).normalized;
                        k.Quad(new Vector3(u * 0.36f, 1.12f, 0.42f), new Vector3(0, 0, 0.82f), new Vector3(-u * 0.38f, 0.25f, 0), nn);
                    }
                    k.Brush(Frame, M.Plain, 0.3f);
                    k.Poly(new[] { new Vector3(-0.68f, 0.88f, -0.30f), new Vector3(0, 1.35f, -0.30f), new Vector3(0.68f, 0.88f, -0.30f) }, Vector3.back);
                    k.Reset();
                }
            }
            Chimney(k, new Vector3((alongX ? 0.45f : 0.28f) * s.x * 0.6f, y + rh * 0.45f, 0.24f * s.z), 1.9f);
        }

        static void Chimney(MeshKit k, Vector3 p, float h)
        {
            k.Brush(MeshKit.Hex(0x93513D), M.Brick, 0.15f);
            k.RBox(p + Vector3.up * h * 0.5f, new Vector3(0.8f, h, 0.55f), 0.02f);
            k.Brush(MeshKit.Hex(0xB9B0A0), M.Plaster, 0.15f);
            k.RBox(p + Vector3.up * (h + 0.04f), new Vector3(0.98f, 0.14f, 0.73f), 0.03f);
            k.Brush(MeshKit.Hex(0xB06444), M.Plain, 0.2f);
            for (int i = -1; i <= 1; i += 2) k.Cyl(p + new Vector3(i * 0.2f, h + 0.1f, 0), 0.12f, 0.38f, 10, 0.09f);
        }

        static void Flat(MeshKit k, Vector3 s, Color32 trim, System.Random rnd, bool far)
        {
            float y = s.y + 0.29f, w = s.x, d = s.z;
            float R(float a, float b) => a + (float)rnd.NextDouble() * (b - a);
            k.Brush(MeshKit.Hex(0x77777A), M.Asphalt, 0.1f);
            k.Quad(new Vector3(0, y, 0), Vector3.right * (w * 0.5f + 0.2f), Vector3.forward * (d * 0.5f + 0.2f), Vector3.up);
            k.Brush(trim, M.Plaster, 0.15f);
            for (int i = 0; i < 4; i++)
            {
                bool x = i < 2; float sg = i % 2 == 0 ? -1 : 1;
                k.RBox(x ? new Vector3(0, y + 0.10f, sg * (d * 0.5f + 0.08f)) : new Vector3(sg * (w * 0.5f + 0.08f), y + 0.10f, 0),
                    x ? new Vector3(w + 0.4f, 0.42f, 0.26f) : new Vector3(0.26f, 0.42f, d + 0.4f), 0.04f);
            }
            // надстройка с выходом на крышу
            if (rnd.Next(3) != 0)
            {
                Vector3 p = new Vector3(R(-0.2f, 0.2f) * w, y, R(-0.2f, 0.2f) * d);
                k.Brush(MeshKit.Mul(trim, 0.85f), M.Plaster, 0.15f);
                k.RBox(p + Vector3.up * 1.15f, new Vector3(2.6f, 2.3f, 2.2f), 0.05f);
                k.RBox(p + Vector3.up * 2.36f, new Vector3(2.9f, 0.14f, 2.5f), 0.04f);
                k.Brush(MeshKit.Hex(0x5D6B70), M.Plain, 0.4f);
                k.RBox(p + new Vector3(0.4f, 0.98f, -1.11f), new Vector3(0.9f, 1.95f, 0.06f), 0.02f);
            }
            if (far) return;
            for (int i = 0; i < 2 + rnd.Next(2); i++)
            {
                Vector3 p = new Vector3(R(-0.38f, 0.38f) * w, y, R(-0.38f, 0.38f) * d);
                switch (rnd.Next(4))
                {
                    case 0:
                        k.Brush(MeshKit.Hex(0x4A3A2E), M.Plain, 0.2f);
                        for (int q = 0; q < 4; q++) k.Box(p + new Vector3((q % 2 - 0.5f) * 1.2f, 0.75f, (q / 2 - 0.5f) * 1.2f), new Vector3(0.11f, 1.5f, 0.11f));
                        k.Brush(MeshKit.Hex(0x8C6748), M.Wood, 0.2f, 0.6f);
                        k.Cyl(p + Vector3.up * 1.5f, 0.95f, 1.7f, 18);
                        k.Brush(MeshKit.Hex(0x4E5458), M.Metal, 0.4f);
                        k.Cyl(p + Vector3.up * 3.2f, 1.05f, 0.55f, 18, 0.04f);
                        for (int q = 0; q < 3; q++) k.Cyl(p + Vector3.up * (1.8f + q * 0.5f), 0.965f, 0.05f, 18);
                        break;
                    case 1:
                        AC(k, p + Vector3.up * 0.5f, 1.2f); AC(k, p + new Vector3(1.6f, 0.5f, 0), 1.2f);
                        break;
                    case 2:
                        Chimney(k, p, 1.5f);
                        break;
                    default: // зенитный фонарь и вытяжка
                        k.Brush(MeshKit.Hex(0xC8CCCC), M.Metal, 0.6f);
                        k.Cyl(p, 0.22f, 0.7f, 12); k.Ellipsoid(p + Vector3.up * 0.85f, new Vector3(0.32f, 0.2f, 0.32f), 14, 8);
                        break;
                }
            }
            // антенна
            Vector3 ap = new Vector3(R(-0.3f, 0.3f) * w, y, R(-0.3f, 0.3f) * d);
            k.Brush(MeshKit.Hex(0x8A8F92), M.Metal, 0.5f);
            k.Tube(new[] { ap, ap + Vector3.up * 3f }, 0.03f, 6);
            for (int i = 0; i < 4; i++) k.Box(ap + Vector3.up * (2f + i * 0.28f), new Vector3(1.1f - i * 0.2f, 0.025f, 0.025f));
        }
    }
}
