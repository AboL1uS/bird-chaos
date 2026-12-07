using UnityEngine;

namespace BirdChaos
{
    /// <summary>
    /// Описания всех low-poly моделей прототипа (птица, люди, город).
    /// Стиль по референсу: граненые формы, чистые цвета, 1 материал-палитра.
    /// </summary>
    public static class LowPolyModels
    {
        public static void Build(LowPolyMeshBuilder b, LowPolyModel m)
        {
            switch (m.kind)
            {
                case ModelKind.SeagullBody: SeagullBody(b, m); break;
                case ModelKind.SeagullWingRight: SeagullWing(b, 1f); break;
                case ModelKind.SeagullWingLeft: SeagullWing(b, -1f); break;
                case ModelKind.SeagullLegs: SeagullLegs(b); break;
                case ModelKind.HumanBody: HumanBody(b, m); break;
                case ModelKind.HumanLeg: HumanLeg(b, m); break;
                case ModelKind.HumanArm: HumanArm(b, m); break;
                case ModelKind.Drone: Drone(b); break;
                case ModelKind.Building: Building(b, m); break;
                case ModelKind.Tree: Tree(b, m); break;
                case ModelKind.Car: Car(b, m); break;
                case ModelKind.Bin: Bin(b, m); break;
                case ModelKind.Bench: Bench(b); break;
                case ModelKind.CafeTable: CafeTable(b); break;
                case ModelKind.Umbrella: Umbrella(b, m); break;
                case ModelKind.Lamp: Lamp(b); break;
                case ModelKind.Feeder: Feeder(b); break;
                case ModelKind.Food: Food(b, m); break;
                case ModelKind.Cup: Cup(b, m); break;
                case ModelKind.Statue: Statue(b); break;
                case ModelKind.Poop: b.Ellipsoid(Vector3.zero, new Vector3(0.09f, 0.08f, 0.1f), 6, 4, PC.White, 0.15f, m.seed); break;
                case ModelKind.Splat: Splat(b, m); break;
                case ModelKind.Slipper: Slipper(b); break;
                case ModelKind.Marker: Marker(b, m); break;
                case ModelKind.Slab: b.Box(new Vector3(0, m.size.y * 0.5f, 0), m.size, m.color2, m.color); break;
                case ModelKind.Kiosk: Kiosk(b, m); break;
                case ModelKind.Hydrant: Hydrant(b); break;
                case ModelKind.Bush: b.Ellipsoid(new Vector3(0, 0.5f * m.size.y, 0), new Vector3(0.8f * m.size.x, 0.6f * m.size.y, 0.8f * m.size.z), 7, 4, PC.Green, 0.15f, m.seed, p => p.y < -0.1f ? PC.DarkGreen : PC.Green); break;
                case ModelKind.Crate: b.Box(new Vector3(0, 0.3f, 0), new Vector3(0.6f, 0.6f, 0.6f), PC.Brown, PC.Beige); break;
                case ModelKind.Stall: Stall(b, m); break;
                case ModelKind.RoadMarkings: RoadMarkings(b); break;
            }
        }

        // ------------------------------------------------------------------ ЧАЙКА
        // Ось +Z — вперёд (клюв), +Y — вверх. Пивот — между лапами на земле.

        static void SeagullBody(LowPolyMeshBuilder b, LowPolyModel m)
        {
            // Тело: белое, спинка светло-серая
            // Тело: каплевидное — широкая грудь, сужение и подъём к хвосту
            b.Ellipsoid(new Vector3(0, 0.62f, -0.02f), new Vector3(0.26f, 0.25f, 0.52f), 10, 7, PC.White, 0.04f, 11,
                p => (p.y > 0.3f && p.z < 0.3f) ? PC.LightGray : PC.White,
                p =>
                {
                    float back = Mathf.Clamp01(-p.z);              // 0 спереди, 1 у хвоста
                    float k = 1f - back * 0.55f;
                    return new Vector3(p.x * k, p.y * k + back * 0.35f, p.z);
                });
            // Грудь (чуть вперёд и вверх) — шея
            b.Ellipsoid(new Vector3(0, 0.8f, 0.3f), new Vector3(0.17f, 0.21f, 0.19f), 7, 5, PC.White, 0.05f, 12);
            // Голова
            Vector3 head = new Vector3(0, 1.0f, 0.43f);
            b.Ellipsoid(head, new Vector3(0.16f, 0.16f, 0.18f), 8, 6, PC.White, 0.05f, 13);
            // Клюв (верхняя и нижняя части), жёлтый, с красным пятнышком снизу
            Vector3 bL = head + new Vector3(-0.05f, -0.02f, 0.12f);
            Vector3 bR = head + new Vector3(0.05f, -0.02f, 0.12f);
            Vector3 bT = head + new Vector3(0, 0.035f, 0.11f);
            Vector3 bM = head + new Vector3(0, -0.035f, 0.12f);
            Vector3 tipU = head + new Vector3(0, -0.035f, 0.38f);
            b.Pyramid(new[] { bL, bT, bR, bM }, tipU, PC.Yellow);
            Vector3 lL = head + new Vector3(-0.035f, -0.04f, 0.12f);
            Vector3 lR = head + new Vector3(0.035f, -0.04f, 0.12f);
            Vector3 lB = head + new Vector3(0, -0.09f, 0.13f);
            Vector3 tipL = head + new Vector3(0, -0.06f, 0.3f);
            b.Pyramid(new[] { lL, lR, lB }, tipL, PC.Yellow);
            b.Octa(head + new Vector3(0, -0.07f, 0.27f), 0.018f, PC.Red);
            // Глаза
            b.Octa(head + new Vector3(0.125f, 0.035f, 0.06f), 0.03f, PC.Black);
            b.Octa(head + new Vector3(-0.125f, 0.035f, 0.06f), 0.03f, PC.Black);
            b.Octa(head + new Vector3(0.14f, 0.045f, 0.07f), 0.009f, PC.White);
            b.Octa(head + new Vector3(-0.14f, 0.045f, 0.07f), 0.009f, PC.White);
            // Хвост: серый веер с чёрными кончиками
            Vector3 t0 = new Vector3(0, 0.74f, -0.4f);
            Vector3 tl = new Vector3(-0.15f, 0.72f, -0.72f);
            Vector3 tr = new Vector3(0.15f, 0.72f, -0.72f);
            Vector3 tm = new Vector3(0, 0.74f, -0.78f);
            b.TriDouble(t0, tl, tm, PC.Gray, PC.LightGray);
            b.TriDouble(t0, tm, tr, PC.Gray, PC.LightGray);
            Vector3 tbl = new Vector3(-0.17f, 0.715f, -0.8f);
            Vector3 tbr = new Vector3(0.17f, 0.715f, -0.8f);
            Vector3 tbm = new Vector3(0, 0.735f, -0.86f);
            b.QuadDouble(tl, tbl, tbm, tm, PC.Black, PC.DarkGray);
            b.QuadDouble(tm, tbm, tbr, tr, PC.Black, PC.DarkGray);
            // Сложенные кончики крыльев на спине (видны, когда птица стоит)
        }

        /// <summary>Крыло. side = +1 правое, -1 левое. Пивот — плечо, крыло тянется вдоль ±X.</summary>
        static void SeagullWing(LowPolyMeshBuilder b, float side)
        {
            Vector3 S(float x, float y, float z) => new Vector3(x * side, y, z);
            Vector3 shF = S(0, 0.02f, 0.17f), shB = S(0, 0, -0.17f);
            Vector3 elF = S(0.45f, 0.06f, 0.2f), elB = S(0.45f, 0.03f, -0.26f), elMid = S(0.25f, 0.07f, 0f);
            Vector3 wrF = S(0.82f, 0.03f, 0.1f), hdB = S(0.8f, 0.0f, -0.3f);
            Vector3 tip = S(1.18f, -0.03f, -0.2f), tipB = S(1.0f, -0.02f, -0.34f);
            PC top = PC.Gray, under = PC.LightGray;
            // Внутренняя часть с небольшим «гребнем» — объём
            DoubleOriented(b, shF, elMid, shB, top, under, side);
            DoubleOriented(b, shF, elF, elMid, top, under, side);
            DoubleOriented(b, elMid, elB, shB, top, under, side);
            DoubleOriented(b, elMid, elF, elB, top, under, side);
            // Кисть
            DoubleOriented(b, elF, wrF, hdB, top, under, side);
            DoubleOriented(b, elF, hdB, elB, top, under, side);
            // Чёрный кончик
            DoubleOriented(b, wrF, tip, tipB, PC.Black, PC.Black, side);
            DoubleOriented(b, wrF, tipB, hdB, PC.Black, PC.DarkGray, side);
        }

        /// <summary>Двусторонний треугольник: «верхний» цвет всегда смотрит вверх.</summary>
        static void DoubleOriented(LowPolyMeshBuilder b, Vector3 a, Vector3 c1, Vector3 c2, PC top, PC under, float side)
        {
            Vector3 n = Vector3.Cross(c1 - a, c2 - a);
            if (n.y < 0) { var t = c1; c1 = c2; c2 = t; }
            b.Tri(a, c1, c2, top);
            b.Tri(a, c2, c1, under);
        }

        static void SeagullLegs(LowPolyMeshBuilder b)
        {
            for (int s = -1; s <= 1; s += 2)
            {
                float x = 0.1f * s;
                b.Box(new Vector3(x, 0.2f, 0.0f), new Vector3(0.045f, 0.4f, 0.045f), PC.Yellow);
                b.Box(new Vector3(x, 0.42f, -0.01f), new Vector3(0.07f, 0.1f, 0.07f), PC.Yellow);
                // Перепончатая лапа
                Vector3 h = new Vector3(x, 0.015f, 0.0f);
                b.Tri(h, h + new Vector3(-0.08f, 0, 0.14f), h + new Vector3(0.08f, 0, 0.14f), PC.Orange, h - Vector3.up);
                b.Tri(h, h + new Vector3(0.08f, 0, 0.14f), h + new Vector3(-0.08f, 0, 0.14f), PC.Orange, h + Vector3.up);
                b.Box(h + new Vector3(0, 0.005f, 0.06f), new Vector3(0.05f, 0.02f, 0.14f), PC.Yellow);
            }
        }

        // ------------------------------------------------------------------ ЛЮДИ
        // variant: 0 прохожий, 1 дворник, 2 бабушка, 3 охранник, 4 спецназ. color — одежда, color2 — штаны.

        static void HumanBody(LowPolyMeshBuilder b, LowPolyModel m)
        {
            PC shirt = m.color, pants = m.color2;
            int v = m.variant;
            var rnd = new System.Random(m.seed);
            if (v == 2)
            {
                // Бабушка: юбка-трапеция и кофта
                b.Frustum(new Vector3(0, 0.4f, 0), new Vector2(0.62f, 0.48f), new Vector2(0.44f, 0.3f), 0.48f, pants);
            }
            else
            {
                b.Box(new Vector3(0, 0.9f, 0), new Vector3(0.42f, 0.14f, 0.26f), pants); // таз
            }
            b.Frustum(new Vector3(0, 0.86f, 0), new Vector2(0.42f, 0.26f), new Vector2(0.52f, 0.3f), 0.58f, shirt);
            b.Box(new Vector3(0, 1.47f, 0), new Vector3(0.12f, 0.08f, 0.12f), PC.Skin);
            Vector3 head = new Vector3(0, 1.65f, 0);
            b.Ellipsoid(head, new Vector3(0.15f, 0.17f, 0.15f), 7, 5, PC.Skin, 0.04f, m.seed);
            b.Octa(head + new Vector3(0.055f, 0.02f, 0.135f), 0.022f, PC.Black);
            b.Octa(head + new Vector3(-0.055f, 0.02f, 0.135f), 0.022f, PC.Black);
            b.Pyramid(new[] { head + new Vector3(-0.025f, -0.01f, 0.13f), head + new Vector3(0.025f, -0.01f, 0.13f), head + new Vector3(0, -0.05f, 0.13f) },
                head + new Vector3(0, -0.04f, 0.19f), PC.Peach);

            switch (v)
            {
                case 0: // прохожий: волосы
                {
                    PC[] hair = { PC.DarkBrown, PC.Black, PC.Yellow, PC.Brown, PC.Orange };
                    PC h = hair[rnd.Next(hair.Length)];
                    b.Ellipsoid(head + new Vector3(0, 0.07f, -0.02f), new Vector3(0.16f, 0.12f, 0.16f), 7, 4, h, 0.06f, m.seed + 1,
                        p => p.y < -0.2f ? PC.Skin : h);
                    if (rnd.Next(3) == 0) // сумка
                        b.Box(new Vector3(0.28f, 1.0f, 0), new Vector3(0.08f, 0.3f, 0.25f), PC.Brown);
                    break;
                }
                case 1: // дворник: оранжевый жилет со светоотражающими полосами, кепка
                    b.Box(new Vector3(0, 1.17f, 0), new Vector3(0.5f, 0.5f, 0.31f), PC.Orange);
                    b.Box(new Vector3(0, 1.08f, 0), new Vector3(0.51f, 0.05f, 0.32f), PC.Yellow);
                    b.Box(new Vector3(0, 1.25f, 0), new Vector3(0.51f, 0.05f, 0.32f), PC.Yellow);
                    b.Cylinder(head + new Vector3(0, 0.08f, 0), 0.16f, 0.1f, 8, PC.Orange);
                    b.Box(head + new Vector3(0, 0.1f, 0.16f), new Vector3(0.22f, 0.025f, 0.14f), PC.Orange);
                    break;
                case 2: // бабушка: платок и очки
                    b.Ellipsoid(head + new Vector3(0, 0.04f, -0.02f), new Vector3(0.175f, 0.17f, 0.17f), 7, 4, PC.Red, 0.05f, m.seed + 2,
                        p => p.z > 0.55f && p.y < 0.4f ? PC.Skin : PC.Red);
                    b.Pyramid(new[] { head + new Vector3(-0.05f, -0.12f, -0.1f), head + new Vector3(0.05f, -0.12f, -0.1f), head + new Vector3(0, -0.1f, -0.16f) },
                        head + new Vector3(0, -0.25f, -0.17f), PC.Red);
                    b.Box(head + new Vector3(0, 0.02f, 0.15f), new Vector3(0.2f, 0.02f, 0.02f), PC.Gold);
                    b.Box(new Vector3(0, 1.0f, 0.14f), new Vector3(0.3f, 0.25f, 0.03f), PC.White); // фартук
                    break;
                case 3: // охрана: фуражка, бейдж, рация
                    b.Cylinder(head + new Vector3(0, 0.09f, 0), 0.17f, 0.1f, 8, PC.DarkBlue, PC.DarkBlue, 0.19f);
                    b.Box(head + new Vector3(0, 0.1f, 0.17f), new Vector3(0.24f, 0.025f, 0.12f), PC.Black);
                    b.Octa(head + new Vector3(0, 0.15f, 0.19f), 0.03f, PC.Gold);
                    b.Box(new Vector3(0.13f, 1.3f, 0.155f), new Vector3(0.08f, 0.06f, 0.02f), PC.Gold);
                    b.Box(new Vector3(0, 0.88f, 0), new Vector3(0.44f, 0.06f, 0.28f), PC.Black); // ремень
                    break;
                case 4: // спецназ: шлем, очки, бронежилет
                    b.Ellipsoid(head + new Vector3(0, 0.05f, -0.01f), new Vector3(0.18f, 0.15f, 0.18f), 7, 4, PC.DarkGray, 0.03f, m.seed + 3,
                        p => p.y < -0.2f ? PC.Skin : PC.DarkGray);
                    b.Box(head + new Vector3(0, 0.02f, 0.14f), new Vector3(0.24f, 0.06f, 0.04f), PC.Black);
                    b.Box(new Vector3(0, 1.15f, 0), new Vector3(0.54f, 0.5f, 0.33f), PC.Black);
                    break;
            }
        }

        /// <summary>Нога: пивот в тазобедренном суставе.</summary>
        static void HumanLeg(LowPolyMeshBuilder b, LowPolyModel m)
        {
            b.Box(new Vector3(0, -0.42f, 0), new Vector3(0.16f, 0.84f, 0.17f), m.color);
            b.Box(new Vector3(0, -0.84f, 0.05f), new Vector3(0.18f, 0.1f, 0.28f), m.color2);
        }

        /// <summary>Рука: пивот в плече. variant: 0 пусто, 1 метла, 2 сачок, 3 тапок.</summary>
        static void HumanArm(LowPolyMeshBuilder b, LowPolyModel m)
        {
            b.Box(new Vector3(0, -0.27f, 0), new Vector3(0.12f, 0.56f, 0.13f), m.color);
            b.Octa(new Vector3(0, -0.6f, 0), 0.075f, PC.Skin);
            switch (m.variant)
            {
                case 1: // метла
                    b.Box(new Vector3(0, -0.6f, 0.05f), new Vector3(0.045f, 1.4f, 0.045f), PC.Brown, null, Quaternion.Euler(20, 0, 0));
                    b.Frustum(new Vector3(0, -1.32f, -0.2f), new Vector2(0.36f, 0.12f), new Vector2(0.12f, 0.08f), 0.3f, PC.Yellow);
                    break;
                case 2: // сачок на длинной ручке
                {
                    Quaternion r = Quaternion.Euler(-60, 0, 0);
                    Vector3 basePt = new Vector3(0, -0.6f, 0);
                    Vector3 dir = r * Vector3.down;
                    b.Box(basePt + dir * 0.6f, new Vector3(0.04f, 1.2f, 0.04f), PC.DarkBrown, null, r);
                    Vector3 ringC = basePt + dir * 1.4f;
                    int n = 8;
                    for (int i = 0; i < n; i++)
                    {
                        float a0 = i / (float)n * Mathf.PI * 2f, a1 = (i + 1) / (float)n * Mathf.PI * 2f;
                        Vector3 p0 = ringC + r * new Vector3(Mathf.Cos(a0) * 0.3f, 0, Mathf.Sin(a0) * 0.3f);
                        Vector3 p1 = ringC + r * new Vector3(Mathf.Cos(a1) * 0.3f, 0, Mathf.Sin(a1) * 0.3f);
                        b.Box((p0 + p1) * 0.5f, new Vector3(0.035f, 0.035f, (p1 - p0).magnitude + 0.03f), PC.LightGray, null, Quaternion.LookRotation(p1 - p0));
                        Vector3 bag = ringC + dir * 0.35f;
                        b.TriDouble(p0, p1, bag, PC.OffWhite, PC.LightGray);
                    }
                    break;
                }
                case 3: // тапок
                    b.Box(new Vector3(0, -0.68f, 0.08f), new Vector3(0.12f, 0.05f, 0.28f), PC.Pink, PC.Pink);
                    break;
            }
        }

        // ------------------------------------------------------------------ ДРОН (ур. 4)
        static void Drone(LowPolyMeshBuilder b)
        {
            b.Box(Vector3.zero, new Vector3(0.55f, 0.18f, 0.55f), PC.DarkGray, PC.LightGray);
            b.Box(new Vector3(0, 0, 0), new Vector3(1.5f, 0.06f, 0.08f), PC.Black, null, Quaternion.Euler(0, 45, 0));
            b.Box(new Vector3(0, 0, 0), new Vector3(1.5f, 0.06f, 0.08f), PC.Black, null, Quaternion.Euler(0, -45, 0));
            for (int i = 0; i < 4; i++)
            {
                float a = (45 + 90 * i) * Mathf.Deg2Rad;
                Vector3 p = new Vector3(Mathf.Cos(a), 0, Mathf.Sin(a)) * 0.72f;
                b.Cylinder(p + Vector3.up * 0.03f, 0.06f, 0.08f, 6, PC.DarkGray);
                b.Cylinder(p + Vector3.up * 0.11f, 0.32f, 0.015f, 8, PC.LightGray);
            }
            b.Octa(new Vector3(0, 0, 0.3f), 0.06f, PC.Red);
            b.Octa(new Vector3(0, -0.13f, 0.12f), 0.08f, PC.Black);
            // Сеткомёт
            b.Box(new Vector3(0, -0.17f, 0.05f), new Vector3(0.16f, 0.14f, 0.4f), PC.Orange);
        }

        // ------------------------------------------------------------------ ГОРОД
        /// <summary>Здание: size = (ширина, высота, глубина), color = стены, color2 = крыша.</summary>
        static void Building(LowPolyMeshBuilder b, LowPolyModel m)
        {
            var rnd = new System.Random(m.seed);
            float w = m.size.x, h = m.size.y, d = m.size.z;
            b.Box(new Vector3(0, h * 0.5f, 0), new Vector3(w, h, d), m.color);
            // Карниз и крыша
            b.Box(new Vector3(0, h + 0.15f, 0), new Vector3(w + 0.4f, 0.3f, d + 0.4f), m.color2);
            b.Box(new Vector3(0, 0.4f, 0), new Vector3(w + 0.1f, 0.8f, d + 0.1f), PC.DarkGray, m.color);
            // Окна по всем четырём сторонам
            float floorH = 3f;
            int floors = Mathf.Max(1, Mathf.FloorToInt((h - 1.5f) / floorH));
            for (int side = 0; side < 4; side++)
            {
                float len = (side % 2 == 0) ? w : d;
                float half = (side % 2 == 0) ? d * 0.5f : w * 0.5f;
                int cols = Mathf.Max(1, Mathf.FloorToInt((len - 1.2f) / 2.4f));
                float step = len / cols;
                Quaternion r = Quaternion.Euler(0, side * 90f, 0);
                for (int f = 0; f < floors; f++)
                {
                    float y = 1.9f + f * floorH;
                    if (y + 1.4f > h - 0.4f) break;
                    for (int c = 0; c < cols; c++)
                    {
                        float x = -len * 0.5f + step * (c + 0.5f);
                        if (f == 0 && side == 0 && c == cols / 2)
                        {
                            // Дверь
                            Vector3 dc = r * new Vector3(x, 0, -half - 0.03f);
                            Vector3 dx = r * Vector3.right * 0.6f;
                            b.Quad(dc - dx, dc - dx + Vector3.up * 2.2f, dc + dx + Vector3.up * 2.2f, dc + dx, PC.DarkBrown, dc + r * Vector3.forward);
                            continue;
                        }
                        bool lit = rnd.Next(5) == 0;
                        Vector3 wc = r * new Vector3(x, y, -half - 0.03f);
                        Vector3 wx = r * Vector3.right * 0.55f;
                        Vector3 wy = Vector3.up * 0.75f;
                        Vector3 inside = wc + r * Vector3.forward;
                        b.Quad(wc - wx - wy, wc - wx + wy, wc + wx + wy, wc + wx - wy, lit ? PC.Yellow : PC.Window, inside);
                        // Подоконник
                        Vector3 sill = wc - wy - r * Vector3.forward * 0.06f;
                        b.Box(sill, new Vector3(1.3f, 0.08f, 0.14f), PC.OffWhite, null, r);
                    }
                }
            }
            // Объекты на крыше
            int roofItems = rnd.Next(1, 3);
            for (int i = 0; i < roofItems; i++)
            {
                float rx = (float)(rnd.NextDouble() - 0.5) * (w - 3f);
                float rz = (float)(rnd.NextDouble() - 0.5) * (d - 3f);
                if (rnd.Next(3) == 0)
                {
                    // водонапорный бак
                    Vector3 p = new Vector3(rx, h + 0.3f, rz);
                    for (int k = 0; k < 4; k++)
                        b.Box(p + new Vector3((k % 2 - 0.5f) * 1.2f, 0.8f, (k / 2 - 0.5f) * 1.2f), new Vector3(0.12f, 1.6f, 0.12f), PC.DarkBrown);
                    b.Cylinder(p + Vector3.up * 1.6f, 0.95f, 1.6f, 8, PC.Brown);
                    b.Cone(p + Vector3.up * 3.2f, 1.05f, 0.6f, 8, PC.DarkBrown);
                }
                else
                {
                    b.Box(new Vector3(rx, h + 0.75f, rz), new Vector3(1.4f, 0.9f, 1.0f), PC.LightGray, PC.Gray);
                }
            }
        }

        static void Tree(LowPolyMeshBuilder b, LowPolyModel m)
        {
            float s = m.size.y;
            b.Cylinder(Vector3.zero, 0.2f * s, 2.3f * s, 6, PC.Brown, null, 0.14f * s);
            var rnd = new System.Random(m.seed);
            int blobs = 2 + rnd.Next(2);
            for (int i = 0; i < blobs; i++)
            {
                Vector3 c = new Vector3((float)(rnd.NextDouble() - 0.5) * 1.0f, 2.8f + i * 0.7f, (float)(rnd.NextDouble() - 0.5) * 1.0f) * s;
                float r = (1.5f - i * 0.25f) * s;
                PC main = (m.variant == 1) ? PC.Mint : PC.Green;
                b.Ellipsoid(c, new Vector3(r, r * 0.85f, r), 7, 5, main, 0.14f, m.seed + i,
                    p => p.y < -0.15f ? PC.DarkGreen : main);
            }
        }

        static void Car(LowPolyMeshBuilder b, LowPolyModel m)
        {
            PC body = m.color;
            b.Box(new Vector3(0, 0.62f, 0), new Vector3(1.9f, 0.62f, 4.2f), body);
            b.Frustum(new Vector3(0, 0.93f, -0.25f), new Vector2(1.8f, 2.5f), new Vector2(1.5f, 1.6f), 0.62f, PC.Window, body);
            // Колёса — цилиндры, повёрнутые вдоль X
            Matrix4x4 old = b.Transform;
            for (int i = 0; i < 4; i++)
            {
                float x = (i % 2 == 0 ? -1 : 1) * 0.86f;
                float z = (i < 2 ? -1 : 1) * 1.3f;
                b.Transform = Matrix4x4.TRS(new Vector3(x, 0.38f, z), Quaternion.Euler(0, 0, 90), Vector3.one);
                b.Cylinder(new Vector3(0, -0.14f, 0), 0.38f, 0.28f, 8, PC.Black, PC.LightGray);
            }
            b.Transform = old;
            b.Box(new Vector3(-0.6f, 0.7f, 2.11f), new Vector3(0.35f, 0.18f, 0.05f), PC.Yellow);
            b.Box(new Vector3(0.6f, 0.7f, 2.11f), new Vector3(0.35f, 0.18f, 0.05f), PC.Yellow);
            b.Box(new Vector3(-0.65f, 0.72f, -2.11f), new Vector3(0.3f, 0.15f, 0.05f), PC.Red);
            b.Box(new Vector3(0.65f, 0.72f, -2.11f), new Vector3(0.3f, 0.15f, 0.05f), PC.Red);
            b.Box(new Vector3(0, 0.42f, 2.12f), new Vector3(1.9f, 0.16f, 0.12f), PC.DarkGray);
            b.Box(new Vector3(0, 0.42f, -2.12f), new Vector3(1.9f, 0.16f, 0.12f), PC.DarkGray);
        }

        static void Bin(LowPolyMeshBuilder b, LowPolyModel m)
        {
            b.Cylinder(Vector3.zero, 0.3f, 0.85f, 8, m.color, null, 0.34f);
            b.Cylinder(new Vector3(0, 0.85f, 0), 0.37f, 0.1f, 8, m.color2);
            b.Box(new Vector3(0, 0.98f, 0), new Vector3(0.2f, 0.05f, 0.05f), PC.DarkGray);
        }

        static void Bench(LowPolyMeshBuilder b)
        {
            for (int i = 0; i < 3; i++)
                b.Box(new Vector3(0, 0.46f, -0.15f + i * 0.15f), new Vector3(1.8f, 0.06f, 0.12f), PC.Brown);
            b.Box(new Vector3(0, 0.72f, -0.25f), new Vector3(1.8f, 0.12f, 0.05f), PC.Brown);
            b.Box(new Vector3(0, 0.9f, -0.27f), new Vector3(1.8f, 0.12f, 0.05f), PC.Brown);
            for (int s = -1; s <= 1; s += 2)
            {
                b.Box(new Vector3(0.75f * s, 0.22f, 0), new Vector3(0.08f, 0.44f, 0.45f), PC.DarkGray);
                b.Box(new Vector3(0.75f * s, 0.7f, -0.27f), new Vector3(0.08f, 0.5f, 0.06f), PC.DarkGray);
            }
        }

        static void CafeTable(LowPolyMeshBuilder b)
        {
            b.Cylinder(Vector3.zero, 0.25f, 0.04f, 6, PC.DarkGray);
            b.Cylinder(Vector3.zero, 0.05f, 0.75f, 6, PC.DarkGray);
            b.Cylinder(new Vector3(0, 0.75f, 0), 0.6f, 0.05f, 10, PC.White);
        }

        static void Umbrella(LowPolyMeshBuilder b, LowPolyModel m)
        {
            b.Cylinder(new Vector3(0, 0.8f, 0), 0.03f, 1.6f, 5, PC.LightGray);
            int n = 8;
            Vector3 tip = new Vector3(0, 2.7f, 0);
            for (int i = 0; i < n; i++)
            {
                float a0 = i / (float)n * Mathf.PI * 2f, a1 = (i + 1) / (float)n * Mathf.PI * 2f;
                Vector3 p0 = new Vector3(Mathf.Cos(a0) * 1.5f, 2.25f, Mathf.Sin(a0) * 1.5f);
                Vector3 p1 = new Vector3(Mathf.Cos(a1) * 1.5f, 2.25f, Mathf.Sin(a1) * 1.5f);
                PC c = i % 2 == 0 ? m.color : PC.White;
                b.TriDouble(tip, p1, p0, c, c);
            }
        }

        static void Lamp(LowPolyMeshBuilder b)
        {
            b.Cylinder(Vector3.zero, 0.15f, 0.3f, 6, PC.DarkGray);
            b.Cylinder(Vector3.zero, 0.07f, 4.3f, 6, PC.DarkGray);
            b.Box(new Vector3(0, 4.3f, 0.4f), new Vector3(0.08f, 0.08f, 0.9f), PC.DarkGray);
            b.Frustum(new Vector3(0, 3.95f, 0.8f), new Vector2(0.2f, 0.3f), new Vector2(0.4f, 0.5f), 0.3f, PC.Yellow, PC.DarkGray);
        }

        /// <summary>Кормушка — база птиц и зона эвакуации.</summary>
        static void Feeder(LowPolyMeshBuilder b)
        {
            for (int i = 0; i < 4; i++)
            {
                float x = (i % 2 == 0 ? -1 : 1) * 2.2f, z = (i < 2 ? -1 : 1) * 2.2f;
                b.Box(new Vector3(x, 2.4f, z), new Vector3(0.3f, 4.8f, 0.3f), PC.DarkBrown);
            }
            b.Box(new Vector3(0, 2.2f, 0), new Vector3(5.2f, 0.3f, 5.2f), PC.Brown, PC.Beige);
            // Бортики
            b.Box(new Vector3(0, 2.5f, 2.55f), new Vector3(5.2f, 0.3f, 0.12f), PC.Brown);
            b.Box(new Vector3(0, 2.5f, -2.55f), new Vector3(5.2f, 0.3f, 0.12f), PC.Brown);
            b.Box(new Vector3(2.55f, 2.5f, 0), new Vector3(0.12f, 0.3f, 5.2f), PC.Brown);
            b.Box(new Vector3(-2.55f, 2.5f, 0), new Vector3(0.12f, 0.3f, 5.2f), PC.Brown);
            // Двускатная крыша
            Vector3 rA = new Vector3(-3.2f, 4.7f, -3.2f), rB = new Vector3(-3.2f, 4.7f, 3.2f);
            Vector3 rC = new Vector3(0, 6.3f, 3.2f), rD = new Vector3(0, 6.3f, -3.2f);
            Vector3 rE = new Vector3(3.2f, 4.7f, 3.2f), rF = new Vector3(3.2f, 4.7f, -3.2f);
            b.QuadDouble(rA, rD, rC, rB, PC.Red, PC.DarkRed);
            b.QuadDouble(rF, rE, rC, rD, PC.Red, PC.DarkRed);
            b.TriDouble(new Vector3(-2.2f, 4.8f, 2.25f), new Vector3(0, 6.1f, 2.25f), new Vector3(2.2f, 4.8f, 2.25f), PC.Brown, PC.Brown);
            b.TriDouble(new Vector3(-2.2f, 4.8f, -2.25f), new Vector3(0, 6.1f, -2.25f), new Vector3(2.2f, 4.8f, -2.25f), PC.Brown, PC.Brown);
            // Горка семечек
            b.Ellipsoid(new Vector3(0, 2.35f, 0), new Vector3(1.3f, 0.35f, 1.3f), 8, 4, PC.Beige, 0.15f, 7,
                p => p.y > 0.6f ? PC.Gold : PC.Beige);
            // Табличка
            b.Box(new Vector3(0, 0.9f, 3.0f), new Vector3(0.12f, 1.8f, 0.12f), PC.DarkBrown);
            b.Box(new Vector3(0, 1.7f, 3.05f), new Vector3(1.6f, 0.6f, 0.08f), PC.Yellow);
        }

        /// <summary>Еда. variant: 0 багет, 1 бургер, 2 пицца, 3 рыба, 4 хот-дог, 5 пончик.</summary>
        static void Food(LowPolyMeshBuilder b, LowPolyModel m)
        {
            switch (m.variant)
            {
                case 0:
                    b.Ellipsoid(Vector3.zero, new Vector3(0.09f, 0.08f, 0.42f), 6, 4, PC.Beige, 0.06f, m.seed, p => p.y > 0.5f ? PC.Gold : PC.Beige);
                    for (int i = -1; i <= 1; i++)
                        b.Box(new Vector3(0, 0.075f, i * 0.13f), new Vector3(0.07f, 0.02f, 0.04f), PC.Cream, null, Quaternion.Euler(0, 35, 0));
                    break;
                case 1:
                    b.Cylinder(new Vector3(0, -0.12f, 0), 0.2f, 0.07f, 8, PC.Gold);
                    b.Cylinder(new Vector3(0, -0.05f, 0), 0.21f, 0.06f, 8, PC.DarkBrown);
                    b.Box(new Vector3(0, 0.02f, 0), new Vector3(0.36f, 0.02f, 0.36f), PC.Yellow, null, Quaternion.Euler(0, 45, 0));
                    b.Cylinder(new Vector3(0, 0.025f, 0), 0.23f, 0.03f, 8, PC.Green);
                    b.Ellipsoid(new Vector3(0, 0.06f, 0), new Vector3(0.21f, 0.12f, 0.21f), 8, 4, PC.Gold, 0.05f, m.seed, p => p.y < 0 ? PC.Gold : PC.Orange);
                    break;
                case 2:
                {
                    Vector3 a = new Vector3(0, 0, 0.3f), l = new Vector3(-0.2f, 0, -0.2f), r = new Vector3(0.2f, 0, -0.2f);
                    Vector3 up = Vector3.up * 0.05f;
                    b.Tri(a + up, r + up, l + up, PC.Yellow, Vector3.zero);
                    b.Tri(a, l, r, PC.Beige, up);
                    b.Quad(l, l + up, r + up, r, PC.Gold, new Vector3(0, 0, 0.1f));
                    b.Quad(a, a + up, l + up, l, PC.Beige, new Vector3(0.1f, 0, -0.05f));
                    b.Quad(r, r + up, a + up, a, PC.Beige, new Vector3(-0.1f, 0, -0.05f));
                    b.Box(new Vector3(0, 0.02f, -0.21f), new Vector3(0.44f, 0.08f, 0.06f), PC.Gold);
                    b.Octa(new Vector3(0, 0.055f, 0.05f), 0.05f, PC.Red);
                    b.Octa(new Vector3(-0.06f, 0.055f, -0.1f), 0.05f, PC.Red);
                    b.Octa(new Vector3(0.08f, 0.055f, -0.08f), 0.045f, PC.Red);
                    break;
                }
                case 3:
                    b.Ellipsoid(Vector3.zero, new Vector3(0.08f, 0.12f, 0.32f), 6, 4, PC.LightGray, 0.06f, m.seed, p => p.y > 0.3f ? PC.Gray : PC.LightGray);
                    b.TriDouble(new Vector3(0, 0, -0.28f), new Vector3(0, 0.15f, -0.48f), new Vector3(0, -0.15f, -0.48f), PC.Gray, PC.Gray);
                    b.Octa(new Vector3(0.06f, 0.03f, 0.22f), 0.02f, PC.Black);
                    b.Octa(new Vector3(-0.06f, 0.03f, 0.22f), 0.02f, PC.Black);
                    break;
                case 4:
                    b.Ellipsoid(Vector3.zero, new Vector3(0.1f, 0.07f, 0.3f), 6, 4, PC.Beige, 0.05f, m.seed);
                    b.Ellipsoid(new Vector3(0, 0.05f, 0), new Vector3(0.055f, 0.055f, 0.33f), 6, 4, PC.DarkRed, 0.03f, m.seed + 1);
                    b.Box(new Vector3(0, 0.1f, 0), new Vector3(0.03f, 0.02f, 0.4f), PC.Yellow);
                    break;
                default:
                    b.Cylinder(new Vector3(0, -0.05f, 0), 0.2f, 0.1f, 8, PC.Beige, PC.Pink, 0.18f);
                    b.Octa(new Vector3(0, 0.06f, 0), 0.07f, PC.White);
                    break;
            }
        }

        static void Cup(LowPolyMeshBuilder b, LowPolyModel m)
        {
            b.Cylinder(Vector3.zero, 0.065f, 0.2f, 7, PC.White, PC.DarkBrown, 0.085f);
            b.Cylinder(new Vector3(0, 0.07f, 0), 0.076f, 0.06f, 7, m.color);
        }

        static void Statue(LowPolyMeshBuilder b)
        {
            b.Box(new Vector3(0, 0.25f, 0), new Vector3(3.2f, 0.5f, 3.2f), PC.Gray, PC.LightGray);
            b.Box(new Vector3(0, 1.4f, 0), new Vector3(2f, 1.8f, 2f), PC.LightGray, PC.Gray);
            b.Box(new Vector3(0, 2.4f, 0), new Vector3(2.3f, 0.2f, 2.3f), PC.Gray);
            // «Важный человек» с поднятой рукой
            Vector3 o = new Vector3(0, 2.5f, 0);
            b.Box(o + new Vector3(-0.22f, 0.8f, 0), new Vector3(0.28f, 1.6f, 0.3f), PC.Teal);
            b.Box(o + new Vector3(0.22f, 0.8f, 0), new Vector3(0.28f, 1.6f, 0.3f), PC.Teal);
            b.Frustum(o + new Vector3(0, 1.6f, 0), new Vector2(0.8f, 0.45f), new Vector2(1.0f, 0.5f), 1.2f, PC.Teal);
            b.Ellipsoid(o + new Vector3(0, 3.15f, 0), new Vector3(0.28f, 0.32f, 0.28f), 7, 5, PC.Teal, 0.05f, 3);
            b.Box(o + new Vector3(0.65f, 3.2f, 0.2f), new Vector3(0.22f, 1.1f, 0.22f), PC.Teal, null, Quaternion.Euler(-20, 0, -25));
            b.Box(o + new Vector3(-0.6f, 2.2f, 0), new Vector3(0.22f, 0.9f, 0.22f), PC.Teal);
        }

        static void Splat(LowPolyMeshBuilder b, LowPolyModel m)
        {
            var rnd = new System.Random(m.seed);
            int n = 9;
            Vector3 c = new Vector3(0, 0.02f, 0);
            Vector3[] p = new Vector3[n];
            for (int i = 0; i < n; i++)
            {
                float a = i / (float)n * Mathf.PI * 2f;
                float r = (0.18f + (float)rnd.NextDouble() * 0.2f) * m.size.x;
                p[i] = new Vector3(Mathf.Cos(a) * r, 0.02f, Mathf.Sin(a) * r);
            }
            for (int i = 0; i < n; i++)
                b.Tri(c + Vector3.up * 0.01f, p[i], p[(i + 1) % n], i % 3 == 0 ? m.color2 : m.color, Vector3.down);
        }

        static void Slipper(LowPolyMeshBuilder b)
        {
            b.Box(new Vector3(0, 0.02f, 0), new Vector3(0.14f, 0.04f, 0.32f), PC.Purple);
            b.Box(new Vector3(0, 0.06f, 0.06f), new Vector3(0.15f, 0.06f, 0.14f), PC.Pink);
            b.Octa(new Vector3(0, 0.1f, 0.08f), 0.04f, PC.White);
        }

        static void Marker(LowPolyMeshBuilder b, LowPolyModel m)
        {
            float s = m.size.x;
            Vector3[] ring =
            {
                new Vector3(-0.35f, 0.8f, 0) * s, new Vector3(0, 0.8f, 0.35f) * s,
                new Vector3(0.35f, 0.8f, 0) * s, new Vector3(0, 0.8f, -0.35f) * s
            };
            b.Pyramid(ring, Vector3.zero, m.color);
            b.Box(new Vector3(0, 1.25f, 0) * s, new Vector3(0.28f, 0.28f, 0.28f) * s, m.color, null, Quaternion.Euler(45, 0, 45));
        }

        static void Kiosk(LowPolyMeshBuilder b, LowPolyModel m)
        {
            b.Box(new Vector3(0, 1.3f, 0), new Vector3(3f, 2.6f, 2.4f), m.color, PC.White);
            b.Box(new Vector3(0, 1.0f, 1.25f), new Vector3(2.8f, 0.1f, 0.5f), PC.OffWhite);
            b.Quad(new Vector3(-1.2f, 1.2f, 1.21f), new Vector3(-1.2f, 2.2f, 1.21f), new Vector3(1.2f, 2.2f, 1.21f), new Vector3(1.2f, 1.2f, 1.21f), PC.DarkGray, Vector3.zero);
            for (int i = 0; i < 6; i++)
            {
                float x = -1.5f + i * 0.5f + 0.25f;
                b.Box(new Vector3(x, 2.55f, 1.5f), new Vector3(0.5f, 0.06f, 0.9f), i % 2 == 0 ? m.color2 : PC.White, null, Quaternion.Euler(-22, 0, 0));
            }
            b.Box(new Vector3(0, 3.0f, 0), new Vector3(2.2f, 0.6f, 0.15f), PC.Yellow);
        }

        static void Stall(LowPolyMeshBuilder b, LowPolyModel m)
        {
            b.Box(new Vector3(0, 0.45f, 0), new Vector3(2.4f, 0.9f, 1.1f), PC.Brown, PC.Beige);
            for (int i = 0; i < 4; i++)
                b.Box(new Vector3((i % 2 == 0 ? -1.15f : 1.15f), 1.25f, (i < 2 ? -0.5f : 0.5f)), new Vector3(0.08f, 2.5f, 0.08f), PC.DarkBrown);
            for (int i = 0; i < 5; i++)
                b.Box(new Vector3(-1.0f + i * 0.5f, 2.5f, 0), new Vector3(0.5f, 0.06f, 1.5f), i % 2 == 0 ? m.color : PC.White, null, Quaternion.Euler(12, 0, 0));
        }

        /// <summary>Разметка всех улиц одним мешем: прерывистые осевые и «зебры» у перекрёстков.</summary>
        static void RoadMarkings(LowPolyMeshBuilder b)
        {
            int lines = CityGenerator.Blocks + 1;
            float half = CityGenerator.HalfExtent + CityGenerator.Margin;
            for (int i = 0; i < lines; i++)
            {
                float c = CityGenerator.Line(i);
                for (float t = -half; t < half; t += 6f)
                {
                    // пропускаем перекрёстки
                    bool nearCross = false;
                    for (int k = 0; k < lines; k++)
                        if (Mathf.Abs(t + 1.5f - CityGenerator.Line(k)) < CityGenerator.Street * 0.5f + 3.5f) nearCross = true;
                    if (nearCross) continue;
                    b.Box(new Vector3(c, 0.01f, t + 1.5f), new Vector3(0.25f, 0.02f, 3f), PC.White);
                    b.Box(new Vector3(t + 1.5f, 0.01f, c), new Vector3(3f, 0.02f, 0.25f), PC.White);
                }
            }
            // Зебры
            for (int x = 0; x < lines; x++)
                for (int z = 0; z < lines; z++)
                {
                    Vector3 n = new Vector3(CityGenerator.Line(x), 0.012f, CityGenerator.Line(z));
                    float off = CityGenerator.Street * 0.5f + 1.6f;
                    for (int s = -4; s <= 4; s++)
                    {
                        float o = s * 1.2f;
                        b.Box(n + new Vector3(o, 0, off), new Vector3(0.6f, 0.02f, 2.6f), PC.White);
                        b.Box(n + new Vector3(o, 0, -off), new Vector3(0.6f, 0.02f, 2.6f), PC.White);
                        b.Box(n + new Vector3(off, 0, o), new Vector3(2.6f, 0.02f, 0.6f), PC.White);
                        b.Box(n + new Vector3(-off, 0, o), new Vector3(2.6f, 0.02f, 0.6f), PC.White);
                    }
                }
        }

        static void Hydrant(LowPolyMeshBuilder b)
        {
            b.Cylinder(Vector3.zero, 0.16f, 0.6f, 7, PC.Red);
            b.Ellipsoid(new Vector3(0, 0.62f, 0), new Vector3(0.17f, 0.12f, 0.17f), 7, 3, PC.Red, 0f, 0);
            b.Box(new Vector3(0, 0.4f, 0), new Vector3(0.48f, 0.1f, 0.1f), PC.DarkRed);
        }
    }
}
