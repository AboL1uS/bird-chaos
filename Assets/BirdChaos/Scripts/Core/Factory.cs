using UnityEngine;

namespace BirdChaos
{
    /// <summary>
    /// Фабрика игровых объектов: собирает GameObject из low-poly моделей, коллайдеров и скриптов.
    /// Используется и редактором (сборка сцены), и игрой (спавн NPC).
    /// </summary>
    public static class Factory
    {
        static GameObject Child(Transform parent, string name, Vector3 localPos)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            go.transform.localPosition = localPos;
            return go;
        }

        static GameObject Model(Transform parent, string name, Vector3 localPos, ModelKind kind, Vector3 size, PC c1, PC c2 = PC.Gray, int variant = 0, int seed = 0)
        {
            var go = Child(parent, name, localPos);
            LowPolyModel.Add(go, kind, size, c1, c2, variant, seed);
            return go;
        }

        // ================================================================== ПТИЦА
        public static BirdController CreateBird(Vector3 pos, float yaw)
        {
            var root = new GameObject("Bird_Seagull");
            root.transform.position = pos;
            root.transform.rotation = Quaternion.Euler(0, yaw, 0);
            var rb = root.AddComponent<Rigidbody>();
            rb.useGravity = false;
            rb.interpolation = RigidbodyInterpolation.Interpolate;
            rb.constraints = RigidbodyConstraints.FreezeRotation;
            var col = root.AddComponent<SphereCollider>();
            col.center = new Vector3(0, 0.42f, 0);
            col.radius = 0.42f;

            var visual = Child(root.transform, "Visual", Vector3.zero);
            var tilt = Child(visual.transform, "Tilt", new Vector3(0, 0.6f, 0));
            Model(tilt.transform, "Body", new Vector3(0, -0.6f, 0), ModelKind.SeagullBody, Vector3.one, PC.White);
            var wingR = Model(tilt.transform, "Wing_R", new Vector3(0.2f, 0.14f, 0.04f), ModelKind.SeagullWingRight, Vector3.one, PC.Gray);
            var wingL = Model(tilt.transform, "Wing_L", new Vector3(-0.2f, 0.14f, 0.04f), ModelKind.SeagullWingLeft, Vector3.one, PC.Gray);
            var legs = Child(tilt.transform, "Legs", new Vector3(0, -0.15f, 0));
            Model(legs.transform, "LegsMesh", new Vector3(0, -0.45f, 0), ModelKind.SeagullLegs, Vector3.one, PC.Yellow);
            var socket = Child(tilt.transform, "CarrySocket", new Vector3(0, 0.3f, 0.78f));

            var bv = visual.AddComponent<BirdVisual>();
            bv.tilt = tilt.transform;
            bv.wingRight = wingR.transform;
            bv.wingLeft = wingL.transform;
            bv.legs = legs.transform;

            var bc = root.AddComponent<BirdController>();
            bc.carrySocket = socket.transform;
            bc.visual = bv;
            bv.bird = bc;
            root.AddComponent<ModifierEffectHandler>();
            return bc;
        }

        // ================================================================== ЛЮДИ И ДРОНЫ
        public static NPCAgent CreateNPC(NPCType type, Vector3 pos, int seed)
        {
            var rnd = new System.Random(seed);
            var root = new GameObject("NPC_" + type);
            root.transform.position = pos;
            root.transform.rotation = Quaternion.Euler(0, rnd.Next(0, 360), 0);
            var agent = root.AddComponent<NPCAgent>();
            agent.type = type;
            var rb = root.AddComponent<Rigidbody>();
            rb.isKinematic = true;
            rb.interpolation = RigidbodyInterpolation.None;

            if (type == NPCType.Drone)
            {
                var body = Model(root.transform, "Drone", Vector3.zero, ModelKind.Drone, Vector3.one, PC.DarkGray);
                body.transform.localScale = Vector3.one * 1.3f;
                var col = root.AddComponent<SphereCollider>();
                col.radius = 0.8f;
                agent.body = body.transform;
                agent.speed = 7f;
                agent.detectRange = 999f;
                agent.maxBirdHeight = 999f;
                root.AddComponent<RotorSpin>();
                return agent;
            }

            PC shirt, pants, shoes = PC.DarkGray;
            int variant = 0, tool = 0;
            switch (type)
            {
                case NPCType.Janitor: shirt = PC.Teal; pants = PC.DarkBlue; variant = 1; tool = 1; agent.speed = 3.3f; agent.detectRange = 15f; agent.maxBirdHeight = 6f; break;
                case NPCType.Babushka: shirt = PC.Purple; pants = PC.Lavender; variant = 2; tool = 3; agent.speed = 2.3f; agent.detectRange = 18f; agent.maxBirdHeight = 9f; shoes = PC.Pink; break;
                case NPCType.Guard: shirt = PC.Blue; pants = PC.DarkBlue; variant = 3; tool = 2; agent.speed = 4.3f; agent.detectRange = 24f; agent.maxBirdHeight = 8f; shoes = PC.Black; break;
                default:
                {
                    PC[] shirts = { PC.Red, PC.Blue, PC.Green, PC.Yellow, PC.Pink, PC.Orange, PC.Mint, PC.LightBlue, PC.White };
                    PC[] pantsArr = { PC.DarkBlue, PC.DarkGray, PC.Beige, PC.Brown, PC.Black };
                    shirt = shirts[rnd.Next(shirts.Length)];
                    pants = pantsArr[rnd.Next(pantsArr.Length)];
                    agent.speed = 1.4f + (float)rnd.NextDouble() * 0.4f;
                    break;
                }
            }

            var bodyRoot = Child(root.transform, "BodyPivot", Vector3.zero);
            Model(bodyRoot.transform, "Body", Vector3.zero, ModelKind.HumanBody, Vector3.one, shirt, pants, variant, seed);
            var legL = Model(bodyRoot.transform, "Leg_L", new Vector3(-0.11f, 0.88f, 0), ModelKind.HumanLeg, Vector3.one, pants, shoes);
            var legR = Model(bodyRoot.transform, "Leg_R", new Vector3(0.11f, 0.88f, 0), ModelKind.HumanLeg, Vector3.one, pants, shoes);
            var armL = Model(bodyRoot.transform, "Arm_L", new Vector3(-0.32f, 1.38f, 0), ModelKind.HumanArm, Vector3.one, shirt, PC.Gray, 0);
            var armR = Model(bodyRoot.transform, "Arm_R", new Vector3(0.32f, 1.38f, 0), ModelKind.HumanArm, Vector3.one, shirt, PC.Gray, tool);
            agent.body = bodyRoot.transform;
            agent.legLeft = legL.transform;
            agent.legRight = legR.transform;
            agent.armLeft = armL.transform;
            agent.armRight = armR.transform;

            var cap = root.AddComponent<CapsuleCollider>();
            cap.center = new Vector3(0, 0.95f, 0);
            cap.height = 1.9f;
            cap.radius = 0.32f;
            return agent;
        }

        // ================================================================== ГОРОД
        public static GameObject Building(Transform parent, Vector3 pos, Vector3 size, PC wall, PC roof, int seed)
        {
            var go = Model(parent, "Building", pos, ModelKind.Building, size, wall, roof, 0, seed);
            var col = go.AddComponent<BoxCollider>();
            col.center = new Vector3(0, size.y * 0.5f + 0.15f, 0);
            col.size = new Vector3(size.x + 0.2f, size.y + 0.3f, size.z + 0.2f);
            go.AddComponent<Obstacle>();
            return go;
        }

        public static GameObject Slab(Transform parent, string name, Vector3 pos, Vector3 size, PC top, PC side)
        {
            var go = Model(parent, name, pos, ModelKind.Slab, size, top, side);
            var col = go.AddComponent<BoxCollider>();
            col.center = new Vector3(0, size.y * 0.5f, 0);
            col.size = size;
            return go;
        }

        public static GameObject Tree(Transform parent, Vector3 pos, float scale, int seed, int variant = 0)
        {
            var go = Model(parent, "Tree", pos, ModelKind.Tree, new Vector3(1, scale, 1), PC.Green, PC.Brown, variant, seed);
            var col = go.AddComponent<CapsuleCollider>();
            col.center = new Vector3(0, 1.2f * scale, 0);
            col.height = 2.4f * scale;
            col.radius = 0.25f * scale;
            var crown = go.AddComponent<SphereCollider>();
            crown.center = new Vector3(0, 3.2f * scale, 0);
            crown.radius = 1.4f * scale;
            return go;
        }

        public static GameObject Car(Transform parent, Vector3 pos, float yaw, PC color)
        {
            var go = Model(parent, "Car", pos, ModelKind.Car, Vector3.one, color);
            go.transform.rotation = Quaternion.Euler(0, yaw, 0);
            var col = go.AddComponent<BoxCollider>();
            col.center = new Vector3(0, 0.85f, 0);
            col.size = new Vector3(1.9f, 1.4f, 4.3f);
            var co = go.AddComponent<ChaosObject>();
            co.kind = ChaosKind.PoopTarget;
            co.label = "Обгадил машину";
            co.chaos = 6;
            co.maxTimes = 3;
            co.debrisColor = color;
            return go;
        }

        public static GameObject Bin(Transform parent, Vector3 pos)
        {
            var go = Model(parent, "Bin", pos, ModelKind.Bin, Vector3.one, PC.DarkGreen, PC.Green);
            // Плоское дно (BoxCollider): капсула на круглом торце сама падала и давала ОХ без участия игрока
            var col = go.AddComponent<BoxCollider>();
            col.center = new Vector3(0, 0.5f, 0);
            col.size = new Vector3(0.66f, 1.0f, 0.66f);
            var rb = go.AddComponent<Rigidbody>();
            rb.mass = 2.5f;
            var co = go.AddComponent<ChaosObject>();
            co.kind = ChaosKind.KnockOver;
            co.label = "Опрокинул урну";
            co.chaos = 8;
            co.debrisColor = PC.Brown;
            return go;
        }

        public static GameObject Cup(Transform parent, Vector3 pos, PC stripe)
        {
            var go = Model(parent, "Cup", pos, ModelKind.Cup, Vector3.one, stripe);
            var col = go.AddComponent<BoxCollider>();
            col.center = new Vector3(0, 0.1f, 0);
            col.size = new Vector3(0.15f, 0.2f, 0.15f);
            var rb = go.AddComponent<Rigidbody>();
            rb.mass = 0.2f;
            var co = go.AddComponent<ChaosObject>();
            co.kind = ChaosKind.KnockOver;
            co.label = "Разлил кофе";
            co.chaos = 3;
            co.debrisColor = PC.DarkBrown;
            return go;
        }

        public static GameObject Crate(Transform parent, Vector3 pos)
        {
            var go = Model(parent, "Crate", pos, ModelKind.Crate, Vector3.one, PC.Brown);
            var col = go.AddComponent<BoxCollider>();
            col.center = new Vector3(0, 0.3f, 0);
            col.size = Vector3.one * 0.6f;
            var rb = go.AddComponent<Rigidbody>();
            rb.mass = 1.2f;
            var co = go.AddComponent<ChaosObject>();
            co.kind = ChaosKind.KnockOver;
            co.label = "Развалил ящики";
            co.chaos = 5;
            co.debrisColor = PC.Brown;
            return go;
        }

        public static GameObject Static(Transform parent, string name, Vector3 pos, float yaw, ModelKind kind, PC c1, PC c2, Vector3 colCenter, Vector3 colSize, bool obstacle = false)
        {
            var go = Model(parent, name, pos, kind, Vector3.one, c1, c2);
            go.transform.rotation = Quaternion.Euler(0, yaw, 0);
            var col = go.AddComponent<BoxCollider>();
            col.center = colCenter;
            col.size = colSize;
            if (obstacle) go.AddComponent<Obstacle>();
            return go;
        }

        /// <summary>variant: 0 багет, 1 бургер, 2 пицца, 3 рыба, 4 хот-дог, 5 пончик.</summary>
        public static Pickup Food(Transform parent, Vector3 pos, int variant, bool questCandidate)
        {
            string[] names = { "Багет", "Бургер", "Пицца", "Рыба", "Хот-дог", "Пончик" };
            float[] masses = { 1.6f, 1.0f, 0.8f, 2.4f, 0.9f, 0.5f };
            int[] values = { 14, 12, 10, 20, 10, 6 };
            var go = Model(parent, "Food_" + names[variant], pos, ModelKind.Food, Vector3.one, PC.Beige, PC.Brown, variant, variant * 13 + 1);
            go.transform.localScale = Vector3.one * 1.5f;
            var col = go.AddComponent<BoxCollider>();
            col.size = variant == 0 || variant == 3 || variant == 4 ? new Vector3(0.22f, 0.2f, 0.8f) : new Vector3(0.45f, 0.2f, 0.45f);
            go.AddComponent<Rigidbody>();
            var p = go.AddComponent<Pickup>();
            p.displayName = names[variant];
            p.mass = masses[variant];
            p.value = values[variant];
            p.isQuestCandidate = questCandidate;
            return p;
        }
    }
}
