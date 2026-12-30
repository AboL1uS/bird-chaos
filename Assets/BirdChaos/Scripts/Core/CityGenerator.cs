using UnityEngine;
using UnityEngine.Rendering;

namespace BirdChaos
{
    /// <summary>
    /// Генератор уровня «Городской квартал»: сетка 4x4 кварталов с улицами, парками, кафе, рынком,
    /// кормушкой-базой, машинами, урнами и едой. Также создаёт свет, камеру, птицу и все игровые системы.
    /// Вызывается Editor-скриптом (меню Bird Chaos → Собрать сцену прототипа).
    /// </summary>
    public static class CityGenerator
    {
        public const float DroneClearance = 42f;
        public const int Blocks = 4;
        public const float Street = 12f;
        public const float BlockSize = 30f;
        public const float Pitch = Street + BlockSize;           // 42
        public const float HalfExtent = Blocks * Pitch * 0.5f;   // 84
        public const float Margin = 14f;
        public const float Curb = 0.15f;

        public static float Line(int i) => i * Pitch - HalfExtent;
        public static Vector3 BlockCenter(int bx, int bz) => new Vector3(Line(bx) + Pitch * 0.5f, 0, Line(bz) + Pitch * 0.5f);

        static readonly PC[] Walls = { PC.Cream, PC.Peach, PC.LightBlue, PC.Mint, PC.Pink, PC.Lavender, PC.OffWhite, PC.Beige };
        static readonly PC[] Roofs = { PC.DarkRed, PC.DarkGray, PC.Brown, PC.Teal, PC.Gray };
        static readonly PC[] CarColors = { PC.Red, PC.Blue, PC.Yellow, PC.White, PC.Green, PC.Orange, PC.Teal, PC.Black };

        // Раскладка кварталов: F — кормушка, P — парк с памятником, C — кафе, M — рынок, B — дома
        static readonly char[,] Layout =
        {
            { 'F', 'B', 'C', 'B' },
            { 'B', 'B', 'P', 'M' },
            { 'C', 'P', 'B', 'B' },
            { 'B', 'M', 'B', 'C' },
        };

        public struct Result
        {
            public BirdController bird;
            public Transform feeder;
        }

        public static Result Build(int seed = 2026)
        {
            var rnd = new System.Random(seed);
            var res = new Result();

            Atmosphere.Setup();

            var city = new GameObject("City").transform;
            var props = new GameObject("Props").transform;
            var loot = new GameObject("Loot").transform;

            // Асфальт + разметка
            Factory.Slab(city, "Ground", new Vector3(0, -0.3f, 0), new Vector3(2 * (HalfExtent + Margin) + 160f, 0.3f, 2 * (HalfExtent + Margin) + 160f), PC.Asphalt, PC.DarkGray);
            var marks = new GameObject("RoadMarkings");
            marks.transform.SetParent(city, false);
            LowPolyModel.Add(marks, ModelKind.RoadMarkings, Vector3.one, PC.White);
            marks.GetComponent<MeshRenderer>().shadowCastingMode = ShadowCastingMode.Off;

            Transform feeder = null;
            Transform respawn = null;
            Transform pile = null;

            for (int bx = 0; bx < Blocks; bx++)
            {
                for (int bz = 0; bz < Blocks; bz++)
                {
                    Vector3 c = BlockCenter(bx, bz);
                    var block = new GameObject($"Block_{bx}_{bz}_{Layout[bx, bz]}").transform;
                    block.SetParent(city, false);
                    // Тротуар
                    Factory.Slab(block, "Sidewalk", c, new Vector3(BlockSize, Curb, BlockSize), PC.Sidewalk, PC.LightGray);
                    switch (Layout[bx, bz])
                    {
                        case 'F': BuildFeederPark(block, c, rnd, out feeder, out respawn, out pile); break;
                        case 'P': BuildPark(block, props, c, rnd); break;
                        case 'C': BuildCafe(block, props, loot, c, rnd, bx * 10 + bz); break;
                        case 'M': BuildMarket(block, props, loot, c, rnd, bx * 10 + bz); break;
                        default: BuildHouses(block, props, c, rnd); break;
                    }
                    // Фонари по углам квартала
                    for (int k = 0; k < 4; k++)
                    {
                        float sx = k % 2 == 0 ? -1 : 1, sz = k < 2 ? -1 : 1;
                        Vector3 p = c + new Vector3(sx * (BlockSize * 0.5f - 0.8f), Curb, sz * (BlockSize * 0.5f - 0.8f));
                        float yaw = Mathf.Atan2(-sx, -sz) * Mathf.Rad2Deg + 180f;
                        Factory.Static(props, "Lamp", p, yaw, ModelKind.Lamp, PC.DarkGray, PC.Yellow, new Vector3(0, 2.2f, 0), new Vector3(0.2f, 4.4f, 0.2f));
                    }
                }
            }

            BuildStreetProps(props, rnd);
            BuildBoundary(city, rnd);
            Decorate(props);

            // Птица
            Vector3 spawn = respawn != null ? respawn.position : Vector3.up * 3f;
            res.bird = Factory.CreateBird(spawn, respawn != null ? respawn.eulerAngles.y : 0f);
            res.feeder = feeder;

            // Камера
            var camGo = new GameObject("Main Camera");
            camGo.tag = "MainCamera";
            var cam = camGo.AddComponent<Camera>();
            Atmosphere.SetupCamera(cam);
            cam.fieldOfView = 62f;
            cam.nearClipPlane = 0.1f;
            cam.farClipPlane = 450f;
            camGo.AddComponent<AudioListener>();
            var follow = camGo.AddComponent<CameraFollow>();
            follow.target = res.bird.transform;
            camGo.transform.position = spawn + new Vector3(0, 3f, -7f);
            camGo.transform.LookAt(spawn);

            // Игровые системы
            var sys = new GameObject("GameSystems");
            sys.AddComponent<GameFlow>();
            sys.AddComponent<ChaosManager>();
            var ai = sys.AddComponent<HeatLevelAI>();
            ai.gridOrigin = new Vector3(Line(0), 0, Line(0));
            ai.gridCount = Blocks + 1;
            ai.gridStep = Pitch;
            var evac = sys.AddComponent<EvacuationManager>();
            evac.feeder = feeder;
            evac.respawnPoint = respawn;
            evac.pilePoint = pile;
            sys.AddComponent<ShopSystem>();
            sys.AddComponent<HUD>();
            var npcRoot = new GameObject("NPCs");
            npcRoot.transform.SetParent(sys.transform, false);

            return res;
        }

        // ------------------------------------------------------------------ Кварталы
        static void BuildFeederPark(Transform block, Vector3 c, System.Random rnd, out Transform feeder, out Transform respawn, out Transform pile)
        {
            Factory.Slab(block, "Grass", c + Vector3.up * Curb, new Vector3(BlockSize - 4f, 0.08f, BlockSize - 4f), PC.Grass, PC.Green);
            float y = Curb + 0.08f;

            var f = new GameObject("Feeder_Kormushka");
            f.transform.SetParent(block, false);
            f.transform.position = c + Vector3.up * y;
            LowPolyModel.Add(f, ModelKind.Feeder, Vector3.one, PC.Brown);
            // Коллайдеры кормушки
            var plat = f.AddComponent<BoxCollider>();
            plat.center = new Vector3(0, 2.2f, 0);
            plat.size = new Vector3(5.2f, 0.3f, 5.2f);
            for (int i = 0; i < 4; i++)
            {
                var post = f.AddComponent<BoxCollider>();
                post.center = new Vector3((i % 2 == 0 ? -1 : 1) * 2.2f, 2.4f, (i < 2 ? -1 : 1) * 2.2f);
                post.size = new Vector3(0.3f, 4.8f, 0.3f);
            }
            for (int s = -1; s <= 1; s += 2)
            {
                var roof = new GameObject("RoofCollider");
                roof.transform.SetParent(f.transform, false);
                roof.transform.localPosition = new Vector3(1.6f * s, 5.5f, 0);
                roof.transform.localRotation = Quaternion.Euler(0, 0, -26.6f * s);
                var rc = roof.AddComponent<BoxCollider>();
                rc.size = new Vector3(3.6f, 0.1f, 6.4f);
            }
            // Триггер-зона эвакуации
            var zone = new GameObject("EvacuationZone");
            zone.transform.SetParent(f.transform, false);
            var zc = zone.AddComponent<BoxCollider>();
            zc.isTrigger = true;
            zc.center = new Vector3(0, 5f, 0);
            zc.size = new Vector3(9f, 10f, 9f);
            zone.AddComponent<FeederZone>();

            var rp = new GameObject("RespawnPoint");
            rp.transform.SetParent(f.transform, false);
            // Спавн на траве перед кормушкой (а не под её крышей — там птица упиралась в крышу при взлёте)
            rp.transform.localPosition = new Vector3(3.4f, 0.15f, 3.4f);
            rp.transform.localRotation = Quaternion.Euler(0, 135f, 0); // камера сзади не упирается в столбы кормушки
            var pp = new GameObject("PilePoint");
            pp.transform.SetParent(f.transform, false);
            pp.transform.localPosition = new Vector3(0, 2.75f, 0.6f);

            feeder = f.transform;
            respawn = rp.transform;
            pile = pp.transform;

            // Деревья и кусты вокруг
            for (int i = 0; i < 8; i++)
            {
                float a = i / 8f * Mathf.PI * 2f + 0.3f;
                Vector3 p = c + new Vector3(Mathf.Cos(a) * 10.5f, y, Mathf.Sin(a) * 10.5f);
                if (i % 2 == 0) Factory.Tree(block, p, 0.9f + (float)rnd.NextDouble() * 0.4f, rnd.Next(9999), rnd.Next(4) == 0 ? 1 : 0);
                else
                {
                    var bush = new GameObject("Bush");
                    bush.transform.SetParent(block, false);
                    bush.transform.position = p;
                    LowPolyModel.Add(bush, ModelKind.Bush, Vector3.one * (0.8f + (float)rnd.NextDouble() * 0.5f), PC.Green, PC.DarkGreen, 0, rnd.Next(9999));
                }
            }
            Factory.Static(block, "Bench", c + new Vector3(0, y, -7f), 0f, ModelKind.Bench, PC.Brown, PC.Brown, new Vector3(0, 0.45f, 0), new Vector3(1.8f, 0.9f, 0.5f));
        }

        static void BuildPark(Transform block, Transform props, Vector3 c, System.Random rnd)
        {
            Factory.Slab(block, "Grass", c + Vector3.up * Curb, new Vector3(BlockSize - 4f, 0.08f, BlockSize - 4f), PC.Grass, PC.Green);
            float y = Curb + 0.08f;
            // Дорожки крестом
            Factory.Slab(block, "Path", c + Vector3.up * y, new Vector3(BlockSize - 4f, 0.03f, 3f), PC.Beige, PC.Beige);
            Factory.Slab(block, "Path", c + Vector3.up * y, new Vector3(3f, 0.03f, BlockSize - 4f), PC.Beige, PC.Beige);

            var statue = Factory.Static(block, "Statue", c + Vector3.up * y, (float)rnd.Next(0, 4) * 90f, ModelKind.Statue, PC.Gray, PC.Teal,
                new Vector3(0, 1.25f, 0), new Vector3(3.2f, 2.5f, 3.2f), true);
            var fig = statue.AddComponent<BoxCollider>();
            fig.center = new Vector3(0, 4.3f, 0);
            fig.size = new Vector3(1.2f, 3.6f, 0.8f);
            var co = statue.AddComponent<ChaosObject>();
            co.kind = ChaosKind.PoopTarget;
            co.label = "Обгадил памятник";
            co.chaos = 12;
            co.maxTimes = 3;
            co.cooldown = 2f;
            co.debrisColor = PC.Teal;

            for (int i = 0; i < 4; i++)
            {
                float sx = i % 2 == 0 ? -1 : 1, sz = i < 2 ? -1 : 1;
                Factory.Tree(block, c + new Vector3(sx * 8.5f, y, sz * 8.5f), 1f + (float)rnd.NextDouble() * 0.5f, rnd.Next(9999), rnd.Next(3) == 0 ? 1 : 0);
                Factory.Static(block, "Bench", c + new Vector3(sx * 4f, y, sz * 2.6f), sz > 0 ? 180f : 0f, ModelKind.Bench, PC.Brown, PC.Brown,
                    new Vector3(0, 0.45f, 0), new Vector3(1.8f, 0.9f, 0.5f));
            }
            Factory.Bin(props, c + new Vector3(2.5f, y, 2.5f));
            Factory.Bin(props, c + new Vector3(-2.5f, y, -2.5f));
            Factory.Food(props, c + new Vector3(4f, y + 0.6f, 2.6f), 5, false); // пончик на лавочке
        }

        static void BuildCafe(Transform block, Transform props, Transform loot, Vector3 c, System.Random rnd, int id)
        {
            float y = Curb;
            // Здание кафе в глубине квартала
            Factory.Building(block, c + new Vector3(0, y, 7.5f), new Vector3(24f, 9f + (float)rnd.NextDouble() * 6f, 12f),
                Walls[rnd.Next(Walls.Length)], PC.DarkRed, rnd.Next(9999), 15);
            // Летняя веранда: столики с зонтиками и едой
            PC[] umb = { PC.Red, PC.Blue, PC.Green, PC.Orange };
            int questTable = rnd.Next(6);
            for (int i = 0; i < 6; i++)
            {
                float x = -9f + (i % 3) * 9f;
                float z = i < 3 ? -2f : -9f;
                Vector3 p = c + new Vector3(x, y, z);
                Factory.Static(props, "CafeTable", p, 0f, ModelKind.CafeTable, PC.White, PC.DarkGray, new Vector3(0, 0.4f, 0), new Vector3(1.2f, 0.8f, 1.2f));
                Factory.Static(props, "Umbrella", p, 0f, ModelKind.Umbrella, umb[(i + id) % umb.Length], PC.White, new Vector3(0, 1.3f, 0), new Vector3(0.1f, 1.4f, 0.1f));
                int foodVariant = (id % 2 == 0) ? (i % 2 == 0 ? 1 : 2) : (i % 2 == 0 ? 2 : 5);
                bool quest = i == questTable;
                if (quest) foodVariant = id % 2 == 0 ? 1 : 2;
                Factory.Food(loot, p + new Vector3(0.15f, 0.95f, 0.1f), foodVariant, quest);
                Factory.Cup(props, p + new Vector3(-0.35f, 0.8f, -0.25f), umb[(i + 1) % umb.Length]);
                Factory.Cup(props, p + new Vector3(0.35f, 0.8f, -0.3f), umb[(i + 2) % umb.Length]);
            }
            // Ларёк с хот-догами
            Vector3 k = c + new Vector3(-11.5f, y, -11.5f);
            Factory.Static(block, "Kiosk", k, 0f, ModelKind.Kiosk, PC.Red, PC.Yellow, new Vector3(0, 1.3f, 0), new Vector3(3f, 2.6f, 2.4f), true);
            Factory.Food(loot, k + new Vector3(0, 1.15f, 1.3f), 4, id % 3 == 0);
            Factory.Bin(props, c + new Vector3(13f, y, -13f));
            Factory.Bin(props, c + new Vector3(4.5f, y, -13f));
        }

        static void BuildMarket(Transform block, Transform props, Transform loot, Vector3 c, System.Random rnd, int id)
        {
            float y = Curb;
            Factory.Building(block, c + new Vector3(7.5f, y, 7.5f), new Vector3(12f, 14f + (float)rnd.NextDouble() * 8f, 12f),
                Walls[rnd.Next(Walls.Length)], Roofs[rnd.Next(Roofs.Length)], rnd.Next(9999), 15);
            PC[] aw = { PC.Red, PC.Blue, PC.Green, PC.Orange };
            Vector3[] stalls = { new Vector3(-8f, 0, -9f), new Vector3(-8f, 0, -1f), new Vector3(1f, 0, -9f), new Vector3(-8f, 0, 8f) };
            int[] foods = { 3, 0, 5, 3 };
            for (int i = 0; i < stalls.Length; i++)
            {
                Vector3 p = c + stalls[i] + Vector3.up * y;
                Factory.Static(props, "Stall", p, 0f, ModelKind.Stall, aw[(i + id) % aw.Length], PC.White, new Vector3(0, 0.45f, 0), new Vector3(2.4f, 0.9f, 1.1f));
                bool quest = i < 2; // рыба и багет — кандидаты в задание
                Factory.Food(loot, p + new Vector3(-0.5f, 1.05f, 0), foods[i], quest);
                Factory.Food(loot, p + new Vector3(0.6f, 1.05f, 0), (foods[i] + 1) % 6, false);
                for (int k = 0; k < 3; k++)
                    Factory.Crate(props, p + new Vector3(-0.8f + k * 0.8f, 0, -1.2f));
                Factory.Crate(props, p + new Vector3(0, 0.62f, -1.2f));
            }
            Factory.Bin(props, c + new Vector3(-13f, y, 13f));
            Factory.Bin(props, c + new Vector3(0f, y, 13f));
        }

        static void BuildHouses(Transform block, Transform props, Vector3 c, System.Random rnd)
        {
            float y = Curb;
            for (int i = 0; i < 4; i++)
            {
                float sx = i % 2 == 0 ? -1 : 1, sz = i < 2 ? -1 : 1;
                Vector3 lot = c + new Vector3(sx * 7.5f, y, sz * 7.5f);
                if (rnd.Next(5) == 0)
                {
                    // Двор
                    Factory.Slab(block, "Yard", lot, new Vector3(11f, 0.06f, 11f), PC.Grass, PC.Green);
                    Factory.Tree(block, lot + new Vector3(-2f, 0.06f, 1.5f), 0.9f + (float)rnd.NextDouble() * 0.3f, rnd.Next(9999));
                    Factory.Bin(props, lot + new Vector3(3f, 0.06f, -3f));
                    Factory.Crate(props, lot + new Vector3(2f, 0.06f, 2.5f));
                    continue;
                }
                float w = 9.5f + (float)rnd.NextDouble() * 3f;
                float d = 9.5f + (float)rnd.NextDouble() * 3f;
                float h = 7f + (float)rnd.NextDouble() * 18f;
                if (rnd.Next(8) == 0) h += 12f; // иногда — высотка
                Factory.Building(block, lot, new Vector3(w, h, d), Walls[rnd.Next(Walls.Length)], Roofs[rnd.Next(Roofs.Length)], rnd.Next(99999), (sz < 0 ? 1 : 4) | (sx < 0 ? 2 : 8));
            }
            Factory.Bin(props, c + new Vector3(-14f, y, 0f));
            Factory.Bin(props, c + new Vector3(14f, y, 0f));
            if (rnd.Next(2) == 0)
                Factory.Static(props, "Hydrant", c + new Vector3(0f, y, -14f), 0f, ModelKind.Hydrant, PC.Red, PC.Red, new Vector3(0, 0.35f, 0), new Vector3(0.4f, 0.7f, 0.4f));
        }

        // ------------------------------------------------------------------ Улицы и границы
        static void BuildStreetProps(Transform props, System.Random rnd)
        {
            for (int line = 0; line <= Blocks; line++)
            {
                for (int seg = 0; seg < Blocks; seg++)
                {
                    float a = Line(seg) + Street * 0.5f + 3f;
                    float b = Line(seg + 1) - Street * 0.5f - 3f;
                    for (int axis = 0; axis < 2; axis++)
                    {
                        for (int side = -1; side <= 1; side += 2)
                        {
                            if (rnd.Next(100) > 45) continue;
                            float t = Mathf.Lerp(a, b, (float)rnd.NextDouble());
                            float off = Line(line) + side * 3.6f;
                            Vector3 p = axis == 0 ? new Vector3(off, 0, t) : new Vector3(t, 0, off);
                            float yaw = axis == 0 ? (side > 0 ? 0f : 180f) : (side > 0 ? 270f : 90f);
                            Factory.Car(props, p, yaw, CarColors[rnd.Next(CarColors.Length)]);
                        }
                    }
                }
            }
        }

        /// <summary>
        /// Оживление улиц: деревья вдоль тротуаров, клумбы, светофоры, знаки, велосипеды, остановки, гирлянды.
        /// Свой генератор случайных чисел, поэтому расположение домов, еды и заданий не меняется.
        /// </summary>
        static void Decorate(Transform props)
        {
            var root = new GameObject("Decor").transform;
            root.SetParent(props, false);
            var rnd = new System.Random(77);
            float R(float a, float b) => a + (float)rnd.NextDouble() * (b - a);
            PC[] bikes = { PC.Red, PC.Teal, PC.Blue, PC.Orange };
            float edge = BlockSize * 0.5f - 1.0f;
            for (int bx = 0; bx < Blocks; bx++)
                for (int bz = 0; bz < Blocks; bz++)
                {
                    char kind = Layout[bx, bz];
                    Vector3 c = BlockCenter(bx, bz) + Vector3.up * Curb;
                    bool green = kind == 'P' || kind == 'F';
                    for (int side = 0; side < 4; side++)
                    {
                        Quaternion q = Quaternion.Euler(0, side * 90f, 0);
                        Vector3 At(float along, float inset = 0f) => c + q * new Vector3(along, 0, -(edge - inset));
                        // открытая сторона рынка и веранда кафе остаются свободными
                        bool open = side == 0 && (kind == 'C' || kind == 'M');
                        if (!open)
                            foreach (float t in new[] { -8f, 4.5f })
                            {
                                if (rnd.Next(5) == 0) continue;
                                Factory.Decor(root, "StreetTree", At(t + R(-0.8f, 0.8f), 0.1f), 0f, ModelKind.Tree, new Vector3(1, 0.78f + 0.08f * rnd.Next(4), 1), PC.Green, rnd.Next(6) == 0 ? 1 : 0, rnd.Next(9999));
                            }
                        if (rnd.Next(2) == 0) Factory.Decor(root, "Planter", At(R(-3f, 0.5f)), side * 90f, ModelKind.Planter, Vector3.one, PC.White, 0, rnd.Next(100));
                        if (rnd.Next(4) == 0) Factory.Decor(root, "Bike", At(R(8.5f, 11f), 0.1f), side * 90f + 90f + R(-8, 8), ModelKind.Bike, Vector3.one, bikes[rnd.Next(4)]);
                        Factory.Decor(root, "TrafficLight", c + q * new Vector3(BlockSize * 0.5f - 0.45f, 0, -(BlockSize * 0.5f - 2.0f)), side * 90f + 90f, ModelKind.TrafficLight, Vector3.one);
                        if (rnd.Next(2) == 0) Factory.Decor(root, "Sign", At(-11.6f, -0.35f), side * 90f + 180f, ModelKind.StreetSign, Vector3.one, PC.White, rnd.Next(3));
                        if (green)
                            foreach (float t in new[] { -9.6f, -5.4f, 5.4f, 9.6f })
                                Factory.Decor(root, "Hedge", c + q * new Vector3(t, 0.06f, -(BlockSize * 0.5f - 2.7f)), side * 90f, ModelKind.Hedge, new Vector3(4f, 1, 1), PC.White, 0, rnd.Next(100));
                    }
                    if (kind == 'B' && rnd.Next(2) == 0)
                        Factory.Decor(root, "BusStop", c + new Vector3(8.8f, 0, -(edge - 0.2f)), 180f, ModelKind.BusStop, Vector3.one);
                }
            // Гирлянды через улицы у кафе и рынка
            for (int bx = 0; bx < Blocks; bx++)
                for (int bz = 0; bz < Blocks; bz++)
                    if (Layout[bx, bz] == 'C' || Layout[bx, bz] == 'M')
                        for (int i = 0; i < 3; i++)
                            Factory.Decor(root, "Festoon", new Vector3(BlockCenter(bx, bz).x - 9f + i * 9f, 7.4f, Line(bz)), 90f, ModelKind.Festoon, new Vector3(Street + 3.2f, 1, 1), PC.White, 0, rnd.Next(100));
        }

        static void BuildBoundary(Transform city, System.Random rnd)
        {
            float e = HalfExtent + Margin;
            var walls = new GameObject("Boundary").transform;
            walls.SetParent(city, false);
            for (int i = 0; i < 4; i++)
            {
                var w = new GameObject("InvisibleWall");
                w.transform.SetParent(walls, false);
                var col = w.AddComponent<BoxCollider>();
                bool xAxis = i < 2;
                float s = i % 2 == 0 ? -1 : 1;
                w.transform.position = xAxis ? new Vector3(s * (e + 1f), 40f, 0) : new Vector3(0, 40f, s * (e + 1f));
                col.size = xAxis ? new Vector3(2f, 80f, 2 * e + 4f) : new Vector3(2 * e + 4f, 80f, 2f);
            }
            // Второй ряд подальше: за крышами виден город, а не пустота
            var far = new System.Random(5);
            float e2 = e + 38f;
            for (int i = 0; i < 4; i++)
                for (float t = -e2; t <= e2; t += 24f)
                {
                    float off2 = (i % 2 == 0 ? -1 : 1) * (e2 + (float)far.NextDouble() * 10f);
                    float h2 = 22f + (float)far.NextDouble() * 30f;
                    var b = Factory.Decor(walls, "FarBuilding", i < 2 ? new Vector3(off2, 0, t) : new Vector3(t, 0, off2), 0f, ModelKind.Building,
                        new Vector3(15f, h2, 15f), Walls[far.Next(Walls.Length)], ArtBuildings.Far, far.Next(99999));
                    b.GetComponent<MeshRenderer>().shadowCastingMode = ShadowCastingMode.Off;
                }
            // Фоновые дома за границей — горизонт города
            for (int i = 0; i < 4; i++)
            {
                for (float t = -e - 10f; t <= e + 10f; t += 16f)
                {
                    float s = i % 2 == 0 ? -1 : 1;
                    float off = s * (e + 12f);
                    Vector3 p = i < 2 ? new Vector3(off, 0, t) : new Vector3(t, 0, off);
                    float h = 12f + (float)rnd.NextDouble() * 26f;
                    Factory.Building(walls, p, i < 2 ? new Vector3(13f, h, 15.9f) : new Vector3(15.9f, h, 13f), Walls[rnd.Next(Walls.Length)], Roofs[rnd.Next(Roofs.Length)], rnd.Next(99999), ArtBuildings.Far);
                }
            }
        }
    }
}
