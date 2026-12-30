using System.Collections.Generic;
using UnityEngine;

namespace BirdChaos
{
    /// <summary>
    /// Житель города: модель сделана в Blender (ArtSource/people.py), хранится в Resources/Models/people.bytes.
    /// Здесь она загружается, получает скелет и двигается: шаг с коленями и локтями, взгляд на птицу, злость, замах.
    /// </summary>
    public class PersonRig : MonoBehaviour
    {
        // порядок костей совпадает с BONES в people.py
        public enum Bone { Hips, Spine, Chest, Neck, Head, ArmUR, ArmLR, HandR, ThighR, ShinR, FootR, ArmUL, ArmLL, HandL, ThighL, ShinL, FootL }
        const int BoneCount = 17;
        static readonly Vector3[] Rest =
        {
            new Vector3(0, .95f, 0), new Vector3(0, 1.04f, 0), new Vector3(0, 1.18f, 0), new Vector3(0, 1.46f, -.005f), new Vector3(0, 1.535f, .005f),
            new Vector3(.165f, 1.395f, -.002f), new Vector3(.285f, 1.152f, -.010f), new Vector3(.364f, .932f, .019f), new Vector3(.092f, .90f, 0), new Vector3(.10f, .50f, .012f), new Vector3(.10f, .095f, -.018f),
            new Vector3(-.165f, 1.395f, -.002f), new Vector3(-.285f, 1.152f, -.010f), new Vector3(-.364f, .932f, .019f), new Vector3(-.092f, .90f, 0), new Vector3(-.10f, .50f, .012f), new Vector3(-.10f, .095f, -.018f)
        };
        static readonly int[] Parent = { -1, 0, 1, 2, 3, 2, 5, 6, 0, 8, 9, 2, 11, 12, 0, 14, 15 };

        static readonly Dictionary<(string, int, int, int, int), Mesh> Cache = new Dictionary<(string, int, int, int, int), Mesh>();

        Transform[] _b;
        SkinnedMeshRenderer _skin;
        float _phase, _amp, _lean, _angry, _attack, _reach, _look, _idle;
        Transform _head;

        static readonly int[] Skins = { 0xECBB95, 0xDDA67C, 0xB98058, 0x8A5A3A, 0xF1C9A8 };
        static readonly int[] Hairs = { 0x4A3022, 0x1E1614, 0xC99A50, 0x7A4526, 0xA4522A };
        static readonly int[] Shirts = { 0x5E7F9E, 0xB4533E, 0x6C8A5A, 0xD6A84A, 0x8C6A98, 0x3F7F80, 0xE4DCCB, 0xC77A8A, 0x46526A };
        static readonly int[] Pants = { 0x3A4E70, 0x55606E, 0x8C7A60, 0x3B3A40, 0x6B5444 };
        static readonly string[] Walkers = { "man1", "woman1", "man2", "woman2", "man3", "woman3" };

        /// <summary>Меш с подобранными цветами одежды, волос и кожи. Одинаковые сочетания используются повторно.</summary>
        static Mesh GetMesh(string name, int shirt, int pants, int hair, int skin)
        {
            var key = (name, shirt, pants, hair, skin);
            if (Cache.TryGetValue(key, out var m) && m != null) return m;
            if (!ModelLibrary.Load("Models/people").TryGetValue(name, out var s)) return null;
            // цвета в файле уже содержат складки и румянец: сохраняем их как множитель к базовому цвету
            int[] target = { 0, shirt, pants, hair, skin };
            var sum = new Vector3[5]; var cnt = new int[5];
            for (int i = 0; i < s.c.Length; i++) { int t = s.tint[i]; sum[t] += new Vector3(s.c[i].r, s.c[i].g, s.c[i].b); cnt[t]++; }
            var col = new Color32[s.c.Length];
            for (int i = 0; i < col.Length; i++)
            {
                int t = s.tint[i]; var c = s.c[i];
                if (t > 0 && target[t] >= 0)
                {
                    Vector3 avg = sum[t] / cnt[t]; Color32 b = MeshKit.Hex(target[t]);
                    c = new Color32((byte)Mathf.Clamp(b.r * c.r / Mathf.Max(1, avg.x), 0, 255), (byte)Mathf.Clamp(b.g * c.g / Mathf.Max(1, avg.y), 0, 255), (byte)Mathf.Clamp(b.b * c.b / Mathf.Max(1, avg.z), 0, 255), c.a);
                }
                col[i] = c;
            }
            m = new Mesh { name = "Person_" + name, hideFlags = HideFlags.DontSave };
            if (s.v.Length > 65000) m.indexFormat = UnityEngine.Rendering.IndexFormat.UInt32;
            m.vertices = s.v; m.normals = s.n; m.colors32 = col; m.uv = new Vector2[s.v.Length];
            m.SetUVs(1, s.d); m.boneWeights = s.w; m.triangles = s.t;
            var bp = new Matrix4x4[BoneCount];
            for (int i = 0; i < BoneCount; i++) bp[i] = Matrix4x4.Translate(-Rest[i]);
            m.bindposes = bp;
            m.RecalculateBounds();
            m.UploadMeshData(Application.isPlaying); // в игре копия в памяти процессора не нужна
            Cache[key] = m;
            return m;
        }

        public static PersonRig Create(Transform parent, NPCType type, int seed)
        {
            // 24 внешности прохожих: меши хранятся между раундами, поэтому число сочетаний ограничено
            var rnd = new System.Random(seed % 24);
            T Pick<T>(T[] a) => a[rnd.Next(a.Length)];
            string model; int shirt = -1, pants = -1, hair = -1, skin = -1;
            switch (type)
            {
                case NPCType.Janitor: model = "janitor"; break;
                case NPCType.Babushka: model = "granny"; break;
                case NPCType.Guard: model = "guard"; skin = Pick(Skins); break;
                default:
                    model = Pick(Walkers); shirt = Pick(Shirts); pants = Pick(Pants); skin = Pick(Skins);
                    hair = model == "man3" ? -1 : skin == Skins[2] || skin == Skins[3] ? Hairs[rnd.Next(2)] : Pick(Hairs);
                    break;
            }
            var go = new GameObject("Person_" + model);
            go.transform.SetParent(parent, false);
            var p = go.AddComponent<PersonRig>();
            p._b = new Transform[BoneCount];
            for (int i = 0; i < BoneCount; i++)
            {
                var t = new GameObject(((Bone)i).ToString()).transform;
                t.SetParent(Parent[i] < 0 ? go.transform : p._b[Parent[i]], false);
                t.localPosition = Rest[i] - (Parent[i] < 0 ? Vector3.zero : Rest[Parent[i]]);
                p._b[i] = t;
            }
            p._head = p._b[(int)Bone.Head];
            var mg = new GameObject("Mesh");
            mg.transform.SetParent(go.transform, false);
            p._skin = mg.AddComponent<SkinnedMeshRenderer>();
            p._skin.sharedMesh = GetMesh(model, shirt, pants, hair, skin);
            p._skin.bones = p._b;
            p._skin.rootBone = p._b[0];
            p._skin.localBounds = new Bounds(new Vector3(0, 0, 0.1f), new Vector3(2.2f, 2.4f, 2.4f));
            p._skin.quality = SkinQuality.Bone2;
            p._skin.sharedMaterial = Palette.Material;
            p._phase = (float)rnd.NextDouble() * 6.28f;
            p._idle = (float)rnd.NextDouble() * 10f;
            // инструмент в правой руке
            int tool = type == NPCType.Janitor ? 1 : type == NPCType.Guard ? 2 : type == NPCType.Babushka ? 3 : 0;
            if (tool > 0)
            {
                var tg = new GameObject("Tool");
                tg.transform.SetParent(p._b[(int)Bone.HandR], false);
                Quaternion q = Quaternion.Euler(0, 0, 14f); // руки в исходной позе разведены, инструмент держим ровно
                tg.transform.localPosition = new Vector3(0.02f, -0.07f, 0.02f) + q * new Vector3(0, 0.6f, 0);
                tg.transform.localRotation = q;
                LowPolyModel.Add(tg, ModelKind.Tool, Vector3.one, PC.White, PC.Gray, tool);
            }
            float h = type == NPCType.Passerby ? 0.95f + (float)rnd.NextDouble() * 0.1f : type == NPCType.Babushka ? 0.92f : type == NPCType.Guard ? 1.06f : 1f;
            go.transform.localScale = Vector3.one * h;
            p.Animate(0f, false, false, false, null, 0.016f);
            return p;
        }

        static float Damp(float a, float b, float k, float dt) => Mathf.Lerp(a, b, 1f - Mathf.Exp(-k * dt));
        void R(Bone b, float x, float y = 0, float z = 0) => _b[(int)b].localRotation = Quaternion.Euler(x, y, z);

        /// <summary>speed — м/с; angry — машет руками; attacking — удар; reaching — тянется инструментом; look — на кого смотреть.</summary>
        public void Animate(float speed, bool angry, bool attacking, bool reaching, Transform look, float dt)
        {
            _idle += dt;
            _amp = Damp(_amp, Mathf.Clamp01(speed / 1.4f), 9f, dt);
            float run = Mathf.InverseLerp(1.8f, 4.5f, speed);
            float stride = Mathf.Lerp(1.35f, 2.3f, run);
            _phase += dt * speed / stride * Mathf.PI * 2f;
            _lean = Damp(_lean, run, 6f, dt);
            _angry = Damp(_angry, angry ? 1f : 0f, 10f, dt);
            _attack = Damp(_attack, attacking ? 1f : 0f, 18f, dt);
            _reach = Damp(_reach, reaching ? 1f : 0f, 7f, dt);

            float s = Mathf.Sin(_phase), breathe = Mathf.Sin(_idle * 1.7f), sway = Mathf.Sin(_idle * 0.6f) * (1 - _amp);
            float A = _amp;
            // таз и корпус: шаг, раскачка, наклон на бегу
            _b[0].localPosition = Rest[0] + new Vector3(sway * 0.014f, (Mathf.Abs(Mathf.Cos(_phase)) - 1f) * 0.028f * A * (1 + _lean) - 0.012f * A, 0);
            R(Bone.Hips, 0, s * 7f * A, Mathf.Cos(_phase) * 2.5f * A + sway * 1.2f);
            R(Bone.Spine, 3f * A + _lean * 7f + breathe * 0.6f, -s * 6f * A, -Mathf.Cos(_phase) * 1.8f * A - sway * 1.4f);
            R(Bone.Chest, _lean * 5f - breathe * 0.8f, -s * 7f * A - _attack * 18f, 0);

            Leg(Bone.ThighR, Bone.ShinR, Bone.FootR, _phase, A, sway);
            Leg(Bone.ThighL, Bone.ShinL, Bone.FootL, _phase + Mathf.PI, A, -sway);

            // руки: противоход ногам, согнуты на бегу
            float sw = Mathf.Lerp(24f, 38f, _lean) * A;
            float wave = Mathf.Sin(Time.time * 17f), wave2 = Mathf.Cos(Time.time * 17f);
            Arm(Bone.ArmUL, Bone.ArmLL, Bone.HandL, -1f, s * sw, 10f + 62f * _lean * A + 14f * A, _angry, wave, 0f, 0f);
            Arm(Bone.ArmUR, Bone.ArmLR, Bone.HandR, 1f, -s * sw * (1f - _reach * 0.7f), 10f + 62f * _lean * A + 14f * A, _angry * (1f - _attack), wave2, _attack, _reach);

            // голова следит за птицей
            float yaw = Mathf.Sin(_idle * 0.45f) * 22f * (1 - A), pitch = -_lean * 9f + Mathf.Sin(_idle * 0.31f) * 4f;
            bool see = false;
            if (look != null)
            {
                Vector3 d = transform.InverseTransformDirection(look.position + Vector3.up * 0.5f - _head.position);
                float y = Mathf.Atan2(d.x, d.z) * Mathf.Rad2Deg;
                if (d.magnitude < 14f && Mathf.Abs(y) < 100f) { see = true; yaw = Mathf.Clamp(y, -68f, 68f); pitch = Mathf.Clamp(-Mathf.Atan2(d.y, new Vector2(d.x, d.z).magnitude) * Mathf.Rad2Deg, -48f, 32f) - _lean * 12f; }
            }
            _look = Damp(_look, yaw, see ? 8f : 2.5f, dt);
            _lookP = Damp(_lookP, pitch, 6f, dt);
            R(Bone.Neck, _lookP * 0.35f, _look * 0.35f);
            R(Bone.Head, _lookP * 0.65f + _angry * wave * 3f, _look * 0.65f, _look * -0.06f);
        }
        float _lookP;

        void Leg(Bone th, Bone sh, Bone ft, float ph, float A, float sway)
        {
            float s = Mathf.Sin(ph), c = Mathf.Cos(ph);
            float amp = Mathf.Lerp(23f, 40f, _lean) * A;
            float thigh = -s * amp - 4f * A;                                             // вперёд — отрицательный угол
            float knee = (6f + Mathf.Max(0f, c) * Mathf.Lerp(48f, 88f, _lean)) * A + 2f; // сгиб при переносе ноги вперёд
            float roll = Mathf.Max(0f, -s) * 20f * A * Mathf.Max(0f, 1f - Mathf.Max(0f, c));
            R(th, thigh, 0, sway * -1.2f); R(sh, knee); R(ft, -(thigh + knee) * 0.75f + roll);
        }

        void Arm(Bone up, Bone lo, Bone hand, float side, float swing, float bend, float angry, float wave, float attack, float reach)
        {
            float x = swing, z = side * -14f, el = -bend;
            // злость: кулак вверх и трясёт
            x = Mathf.Lerp(x, -138f + wave * 16f, angry); z = Mathf.Lerp(z, side * 6f, angry); el = Mathf.Lerp(el, -52f - wave * 18f, angry);
            // погоня: инструмент вперёд
            x = Mathf.Lerp(x, -58f + Mathf.Sin(Time.time * 6f) * 10f, reach); el = Mathf.Lerp(el, -22f, reach);
            // удар
            x = Mathf.Lerp(x, -128f, attack); el = Mathf.Lerp(el, -8f, attack);
            R(up, x, 0, z); R(lo, el); R(hand, 0, 0, 0);
        }
    }
}
