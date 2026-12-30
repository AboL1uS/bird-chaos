using System.Collections.Generic;
using UnityEngine;

namespace BirdChaos
{
    /// <summary>
    /// Модель чайки: скелет и гладкий меш со скиннингом. Каждое маховое и рулевое перо — отдельная кость,
    /// поэтому крыло складывается как у настоящей птицы. Ось +Z — клюв, +Y — вверх, начало координат — между лапами.
    /// Движением костей занимается BirdVisual.
    /// </summary>
    [ExecuteAlways]
    public class SeagullRig : MonoBehaviour
    {
        public const int Primaries = 10, Secondaries = 11, Tertials = 5, TailFeathers = 10;

        [System.Serializable]
        public class Wing
        {
            public Transform shoulder, elbow, wrist;
            public Transform[] primaries, secondaries, tertials;
        }

        [System.Serializable]
        public class Leg { public Transform thigh, shin, foot; }

        public Transform body, neck1, neck2, head, jaw, tail, lidL, lidR, beakTip;
        public Wing right = new Wing(), left = new Wing();
        public Leg legR = new Leg(), legL = new Leg();
        public Transform[] tailFeathers;
        public SkinnedMeshRenderer skin;

        [System.NonSerialized] Mesh _mesh;

        // ------------------------------------------------------------------ опорные точки (поза покоя: стоит, крылья раскрыты)
        public static readonly Vector3 BodyP = new Vector3(0, 0.58f, 0f);
        public static readonly Vector3 Neck1P = new Vector3(0, 0.67f, 0.27f);
        public static readonly Vector3 Neck2P = new Vector3(0, 0.80f, 0.36f);
        public static readonly Vector3 HeadP = new Vector3(0, 0.945f, 0.415f);
        public static readonly Vector3 JawP = new Vector3(0, 0.93f, 0.52f);
        public static readonly Vector3 TailP = new Vector3(0, 0.625f, -0.40f);
        public static readonly Vector3 ShoulderP = new Vector3(0.150f, 0.685f, 0.13f);
        public static readonly Vector3 ElbowP = ShoulderP + new Vector3(0.27f, 0.03f, -0.05f);
        public static readonly Vector3 WristP = ShoulderP + new Vector3(0.64f, 0.045f, 0.075f);
        public static readonly Vector3 HandEndP = ShoulderP + new Vector3(0.86f, 0.035f, 0.035f);
        public static readonly Vector3 ThighP = new Vector3(0.095f, 0.40f, 0.02f);
        public static readonly Vector3 ShinP = new Vector3(0.095f, 0.225f, -0.045f);
        public static readonly Vector3 FootP = new Vector3(0.095f, 0.022f, 0.005f);

        public static float PrimaryAngle(int i) => Mathf.Lerp(74f, 13f, Mathf.Pow(i / (Primaries - 1f), 0.9f));
        static float PrimaryLen(int i) => Mathf.Lerp(0.27f, 0.56f, Mathf.Pow(i / (Primaries - 1f), 0.8f)) - (i == Primaries - 1 ? 0.025f : 0f);
        static Vector3 PrimaryRoot(int i) => Vector3.Lerp(WristP + new Vector3(0.0f, 0f, -0.045f), HandEndP + new Vector3(0, 0, -0.012f), i / (Primaries - 1f));
        public static float SecondaryAngle(int i) => Mathf.Lerp(98f, 78f, i / (Secondaries - 1f));
        static Vector3 SecondaryRoot(int i) => Vector3.Lerp(ElbowP + new Vector3(0.0f, 0f, -0.05f), WristP + new Vector3(-0.03f, 0f, -0.05f), i / (Secondaries - 1f));
        public static float TertialAngle(int i) => Mathf.Lerp(112f, 99f, i / (Tertials - 1f));
        static Vector3 TertialRoot(int i) => Vector3.Lerp(ShoulderP + new Vector3(0.05f, 0f, -0.05f), ElbowP + new Vector3(-0.02f, 0f, -0.05f), i / (Tertials - 1f));
        public static float TailAngle(int i) => Mathf.Lerp(-1f, 1f, i / (TailFeathers - 1f));

        // ------------------------------------------------------------------ цвета серебристой чайки
        static readonly Color32 White = MeshKit.Hex(0xF6F4EE), Mantle = MeshKit.Hex(0x7E8A97), MantleDark = MeshKit.Hex(0x66727F),
            Tip = MeshKit.Hex(0x24262B), Beak = MeshKit.Hex(0xF7BE2E), BeakTip = MeshKit.Hex(0xFAD66A), Red = MeshKit.Hex(0xDA3A22),
            LegC = MeshKit.Hex(0xF0A24A), Web = MeshKit.Hex(0xEE9148), Iris = MeshKit.Hex(0xF3E08A), Ring = MeshKit.Hex(0xE8772C);

        // ================================================================== скелет
        /// <summary>Создаёт кости под tilt. Вызывается фабрикой при сборке сцены.</summary>
        public static SeagullRig Create(Transform parent, Vector3 origin)
        {
            var go = new GameObject("SeagullRig");
            go.transform.SetParent(parent, false);
            go.transform.localPosition = origin;
            go.SetActive(false);
            var r = go.AddComponent<SeagullRig>();
            r.BuildSkeleton();
            go.SetActive(true);
            return r;
        }

        static Transform Bone(string name, Transform parent, Vector3 parentPos, Vector3 pos)
        {
            var t = new GameObject(name).transform;
            t.SetParent(parent, false);
            t.localPosition = pos - parentPos;
            return t;
        }

        static Vector3 Mir(Vector3 v, float s) => new Vector3(v.x * s, v.y, v.z);

        void BuildSkeleton()
        {
            body = Bone("Body", transform, Vector3.zero, BodyP);
            neck1 = Bone("Neck1", body, BodyP, Neck1P);
            neck2 = Bone("Neck2", neck1, Neck1P, Neck2P);
            head = Bone("Head", neck2, Neck2P, HeadP);
            jaw = Bone("Jaw", head, HeadP, JawP);
            lidR = Bone("Lid_R", head, HeadP, EyeP(1));
            lidL = Bone("Lid_L", head, HeadP, EyeP(-1));
            beakTip = Bone("BeakTip", head, HeadP, new Vector3(0, 0.885f, 0.74f));
            tail = Bone("Tail", body, BodyP, TailP);
            tailFeathers = new Transform[TailFeathers];
            for (int i = 0; i < TailFeathers; i++) tailFeathers[i] = Bone("Rectrix" + i, tail, TailP, TailRoot(i));
            BuildWing(right, 1, "_R");
            BuildWing(left, -1, "_L");
            BuildLeg(legR, 1, "_R");
            BuildLeg(legL, -1, "_L");
            var m = new GameObject("Mesh");
            m.transform.SetParent(transform, false);
            skin = m.AddComponent<SkinnedMeshRenderer>();
        }

        static Vector3 EyeP(float s) => new Vector3(0.083f * s, 0.975f, 0.505f);
        static Vector3 TailRoot(int i) => TailP + new Vector3(TailAngle(i) * 0.045f, 0.004f * (1 - Mathf.Abs(TailAngle(i))), -0.03f);

        void BuildWing(Wing w, float s, string suf)
        {
            w.shoulder = Bone("Shoulder" + suf, body, BodyP, Mir(ShoulderP, s));
            w.elbow = Bone("Elbow" + suf, w.shoulder, Mir(ShoulderP, s), Mir(ElbowP, s));
            w.wrist = Bone("Wrist" + suf, w.elbow, Mir(ElbowP, s), Mir(WristP, s));
            w.primaries = new Transform[Primaries];
            w.secondaries = new Transform[Secondaries];
            w.tertials = new Transform[Tertials];
            for (int i = 0; i < Primaries; i++) w.primaries[i] = Bone("P" + i + suf, w.wrist, Mir(WristP, s), Mir(PrimaryRoot(i), s));
            for (int i = 0; i < Secondaries; i++) w.secondaries[i] = Bone("S" + i + suf, w.elbow, Mir(ElbowP, s), Mir(SecondaryRoot(i), s));
            for (int i = 0; i < Tertials; i++) w.tertials[i] = Bone("T" + i + suf, w.shoulder, Mir(ShoulderP, s), Mir(TertialRoot(i), s));
        }

        void BuildLeg(Leg l, float s, string suf)
        {
            l.thigh = Bone("Thigh" + suf, body, BodyP, Mir(ThighP, s));
            l.shin = Bone("Shin" + suf, l.thigh, Mir(ThighP, s), Mir(ShinP, s));
            l.foot = Bone("Foot" + suf, l.shin, Mir(ShinP, s), Mir(FootP, s));
        }

        // ================================================================== меш
        void OnEnable()
        {
            if (body == null || skin == null) return;
            var bones = new List<Transform>();
            var pos = new List<Vector3>();
            int Add(Transform t, Vector3 p) { bones.Add(t); pos.Add(p); return bones.Count - 1; }

            int bBody = Add(body, BodyP), bN1 = Add(neck1, Neck1P), bN2 = Add(neck2, Neck2P), bHead = Add(head, HeadP),
                bJaw = Add(jaw, JawP), bLR = Add(lidR, EyeP(1)), bLL = Add(lidL, EyeP(-1)), bTail = Add(tail, TailP);

            var k = new MeshKit();
            var w = new List<BoneWeight>();
            void Bind(System.Func<Vector3, BoneWeight> f) { while (w.Count < k.V.Count) w.Add(f(k.V[w.Count])); }
            BoneWeight One(int b) => new BoneWeight { boneIndex0 = b, weight0 = 1f };
            BoneWeight Two(int a, int b, float t) => new BoneWeight { boneIndex0 = a, weight0 = 1f - t, boneIndex1 = b, weight1 = t };

            // ---- Туловище, шея и голова: модель из Blender (ArtSource/gull.py), кости 0..5 в том же порядке
            if (ModelLibrary.Load("Models/gull").TryGetValue("body", out var src))
            {
                int[] map = { bBody, bN1, bN2, bHead, bJaw, bTail };
                for (int i = 0; i < src.v.Length; i++)
                {
                    k.V.Add(src.v[i]); k.N.Add(src.n[i]); k.C.Add(src.c[i]); k.UV.Add(Vector2.zero); k.D.Add(src.d[i]);
                    var bw = src.w[i]; bw.boneIndex0 = map[bw.boneIndex0]; bw.boneIndex1 = map[bw.boneIndex1];
                    w.Add(bw);
                }
                k.T.AddRange(src.t);
            }
            // лопаточные перья прикрывают место, где крыло входит в тело
            for (int side = -1; side <= 1; side += 2)
                for (int row = 0; row < 3; row++)
                    for (int i = 0; i < 5; i++)
                    {
                        Vector3 r = new Vector3(side * (0.060f + i * 0.026f), 0.768f - i * i * 0.0052f - row * 0.004f, 0.12f - row * 0.085f - i * 0.006f);
                        Vector3 dir = new Vector3(side * (0.05f + i * 0.07f), -0.16f - row * 0.05f, -1f).normalized;
                        Feather(k, r, dir, new Vector3(side * i * 0.16f, 1f, 0f).normalized, 0.17f + row * 0.02f, 0.034f, 0.10f, MeshKit.Mul(Mantle, 1.02f - 0.03f * row), row == 2 ? White : Mantle, row == 2 ? 0.88f : 0f, false);
                    }
            Bind(v => One(bBody));

            // ---- Клюв
            BeakPart(k, true);
            Bind(v => One(bHead));
            BeakPart(k, false);
            Bind(v => One(bJaw));
            // ротовая полость
            k.Brush(MeshKit.Hex(0xC9524A), M.Plain, 0.4f);
            k.Ellipsoid(new Vector3(0, 0.936f, 0.590f), new Vector3(0.020f, 0.004f, 0.065f), 10, 6);
            Bind(v => One(bJaw));

            // ---- Глаза и веки
            for (int e = 0; e < 2; e++)
            {
                float s = e == 0 ? 1 : -1;
                Vector3 c = EyeP(s);
                Quaternion q = Quaternion.LookRotation(new Vector3(s, 0.10f, 0.42f).normalized, Vector3.up);
                k.Brush(Ring, M.Plain, 0.35f);
                k.Ellipsoid(c - q * Vector3.forward * 0.010f, new Vector3(0.0365f, 0.0365f, 0.0215f), 18, 10, q);
                k.Brush(Iris, M.Plain, 0.96f);
                k.Ellipsoid(c, new Vector3(0.0285f, 0.0285f, 0.0195f), 20, 14, q);
                k.Brush(Tip, M.Plain, 0.96f);
                k.Ellipsoid(c + q * new Vector3(0, 0, 0.0095f), new Vector3(0.0148f, 0.0148f, 0.0108f), 20, 12, q);
                k.Brush(MeshKit.Hex(0xFFFFFF), M.Glow, 0.9f, 1.4f);
                k.Ellipsoid(c + q * new Vector3(-0.006f * s, 0.008f, 0.0185f), new Vector3(0.0045f, 0.0045f, 0.003f), 8, 6, q);
                Bind(v => One(bHead));
                // веко: верхняя половинка сферы, чуть «насупленная»
                Quaternion lq = q * Quaternion.Euler(0, 0, 14f * s);
                k.Brush(MeshKit.Hex(0xE9E6DF), M.Plain, 0.2f);
                var lid = new List<Vector3[]>();
                for (int j = 0; j <= 6; j++)
                {
                    var row = new Vector3[13];
                    float ph = Mathf.Lerp(28f, 100f, j / 6f) * Mathf.Deg2Rad;
                    for (int i = 0; i <= 12; i++)
                    {
                        float th = Mathf.Lerp(-10f, 190f, i / 12f) * Mathf.Deg2Rad;
                        row[i] = c + lq * new Vector3(Mathf.Cos(th) * Mathf.Cos(ph) * 0.0325f, Mathf.Sin(ph) * 0.0325f, Mathf.Sin(th) * Mathf.Cos(ph) * 0.0245f);
                    }
                    lid.Add(row);
                }
                k.Loft(lid, null, null, false);
                int lb = e == 0 ? bLR : bLL;
                Bind(v => One(lb));
            }

            // ---- Хвост
            for (int i = 0; i < TailFeathers; i++)
            {
                float a = TailAngle(i);
                int b = Add(tailFeathers[i], TailRoot(i));
                float layer = (1f - Mathf.Abs(a)) * 0.010f;
                Feather(k, TailRoot(i) + Vector3.up * layer, Quaternion.Euler(0, -a * 6f, 0) * Vector3.back, Vector3.up, 0.27f, 0.036f, 0.02f, i % 2 == 0 ? White : MeshKit.Mul(White, 0.97f), White, 0f, false);
                Bind(v => One(b));
            }

            // ---- Крылья
            WingMesh(k, Bind, Add, right, 1f, bBody);
            WingMesh(k, Bind, Add, left, -1f, bBody);
            // ---- Лапы
            LegMesh(k, Bind, Add, legR, 1f, bBody);
            LegMesh(k, Bind, Add, legL, -1f, bBody);

            if (_mesh != null) Kill(_mesh);
            _mesh = k.Build("Seagull");
            _mesh.hideFlags = HideFlags.DontSave;
            _mesh.boneWeights = w.ToArray();
            var bp = new Matrix4x4[bones.Count];
            for (int i = 0; i < bp.Length; i++) bp[i] = Matrix4x4.Translate(-pos[i]);
            _mesh.bindposes = bp;
            skin.sharedMesh = _mesh;
            skin.bones = bones.ToArray();
            skin.rootBone = body;
            skin.localBounds = new Bounds(Vector3.zero, new Vector3(3.4f, 2.6f, 2.6f));
            skin.quality = SkinQuality.Bone2;
            skin.sharedMaterial = Palette.Material;
        }

        void OnDestroy() { if (_mesh != null) Kill(_mesh); }
        static void Kill(Object o) { if (Application.isPlaying) Destroy(o); else DestroyImmediate(o); }

        static void BeakPart(MeshKit k, bool upper)
        {
            // сечения вдоль Z: z, центр y, полуширина, полувысота
            Vector4[] p = upper
                ? new[]
                {
                    new Vector4(0.560f, 0.950f, 0.034f, 0.026f), new Vector4(0.610f, 0.947f, 0.028f, 0.023f), new Vector4(0.665f, 0.944f, 0.022f, 0.019f),
                    new Vector4(0.705f, 0.941f, 0.018f, 0.019f), new Vector4(0.732f, 0.932f, 0.013f, 0.020f), new Vector4(0.748f, 0.917f, 0.007f, 0.014f), new Vector4(0.750f, 0.905f, 0.002f, 0.004f)
                }
                : new[]
                {
                    new Vector4(0.555f, 0.932f, 0.031f, 0.017f), new Vector4(0.610f, 0.930f, 0.026f, 0.016f), new Vector4(0.660f, 0.926f, 0.020f, 0.017f),
                    new Vector4(0.690f, 0.924f, 0.016f, 0.016f), new Vector4(0.715f, 0.925f, 0.009f, 0.010f), new Vector4(0.728f, 0.926f, 0.002f, 0.003f)
                };
            var l = new List<Vector3[]>();
            const int n = 24, seg = 14;
            for (int j = 0; j <= n; j++)
            {
                Vector4 q = MeshKit.Spline(p, j / (float)n);
                var r = new Vector3[seg + 1];
                for (int i = 0; i <= seg; i++)
                {
                    float a = (i % seg) / (float)seg * Mathf.PI * 2f, c = Mathf.Cos(a), s = Mathf.Sin(a);
                    float flat = (upper ? c < 0 : c > 0) ? 0.35f : 1f; // смыкаются плоской стороной
                    r[i] = new Vector3(s * q.z, q.y + c * q.w * flat, q.x);
                }
                l.Add(r);
            }
            k.Brush(Beak, M.Plain, 0.62f);
            k.Loft(l, (j, i) =>
            {
                Color32 c = MeshKit.Mix(MeshKit.Mul(Beak, 0.94f), BeakTip, Mathf.InverseLerp(0.68f, 0.75f, l[j][i].z));
                if (!upper)
                {
                    float d = Vector2.Distance(new Vector2(l[j][i].z, l[j][i].y), new Vector2(0.692f, 0.912f));
                    c = MeshKit.Mix(Red, c, Mathf.SmoothStep(0, 1, Mathf.InverseLerp(0.010f, 0.020f, d)));
                }
                return c;
            });
            if (upper) // ноздри
            {
                k.Brush(MeshKit.Hex(0x5E3B10), M.Plain, 0.2f);
                for (int s = -1; s <= 1; s += 2) k.Ellipsoid(new Vector3(0.0255f * s, 0.951f, 0.630f), new Vector3(0.002f, 0.0032f, 0.0125f), 8, 6);
            }
        }

        /// <summary>
        /// Перо: изогнутая пластинка от root вдоль dir. up — «лицевая» сторона, camber — прогиб, sweep — загиб кончика назад.
        /// tipFrom &gt; 0 — с этой доли длины начинается цвет кончика.
        /// </summary>
        static void Feather(MeshKit k, Vector3 root, Vector3 dir, Vector3 up, float len, float halfW, float camber, Color32 col, Color32 tipCol, float tipFrom, bool spot, float pointed = 0f, float sweepX = 0f)
        {
            Vector3 side = Vector3.Cross(up, dir).normalized;
            up = Vector3.Cross(dir, side).normalized;
            const int nl = 9, nw = 4;
            var rows = new List<Vector3[]>();
            for (int j = 0; j <= nl; j++)
            {
                float t = j / (float)nl;
                float round = Mathf.Sqrt(Mathf.Max(0f, 1f - Mathf.Pow(Mathf.InverseLerp(Mathf.Lerp(0.80f, 0.45f, pointed), 1f, t), 2f)));
                float hw = halfW * Mathf.Lerp(0.45f, 1f, Mathf.SmoothStep(0, 1, t / 0.3f)) * Mathf.Max(0.06f, round);
                Vector3 c = root + dir * (t * len) - up * (camber * len * t * t) + side * (sweepX * len * t * t);
                var r = new Vector3[nw + 1];
                for (int i = 0; i <= nw; i++)
                {
                    float x = i / (float)nw * 2f - 1f;
                    r[i] = c + side * x * hw - up * (x * x * hw * 0.16f);
                }
                rows.Add(r);
            }
            k.Brush(col, M.Feather, 0.3f);
            int s0 = k.V.Count, tr0 = k.T.Count;
            k.Loft(rows, (j, i) =>
            {
                float t = j / (float)nl;
                Color32 c = MeshKit.Mix(MeshKit.Mul(col, 0.86f), col, t / 0.35f);
                if (tipFrom > 0f) c = MeshKit.Mix(c, tipCol, Mathf.SmoothStep(0, 1, Mathf.InverseLerp(tipFrom - 0.05f, tipFrom + 0.05f, t)));
                if (spot && t > 0.93f) c = White;
                return c;
            }, (j, i) => new Vector2(i / (float)nw * 2f - 1f, j / (float)nl), false);
            // нормаль всегда «лицом» к up
            if (Vector3.Dot(k.N[s0 + (nw + 1) * 4 + 2], up) < 0)
            {
                for (int q = s0; q < k.N.Count; q++) k.N[q] = -k.N[q];
                for (int q = tr0; q < k.T.Count; q += 3) (k.T[q + 1], k.T[q + 2]) = (k.T[q + 2], k.T[q + 1]);
            }
        }

        static Vector3 Dir(float deg, float s) => new Vector3(Mathf.Cos(deg * Mathf.Deg2Rad) * s, 0, -Mathf.Sin(deg * Mathf.Deg2Rad));

        void WingMesh(MeshKit k, System.Action<System.Func<Vector3, BoneWeight>> bind, System.Func<Transform, Vector3, int> add, Wing wg, float s, int bBody)
        {
            Vector3 sh = Mir(ShoulderP, s), el = Mir(ElbowP, s), wr = Mir(WristP, s), he = Mir(HandEndP, s);
            int bS = add(wg.shoulder, sh), bE = add(wg.elbow, el), bW = add(wg.wrist, wr);
            BoneWeight One(int b) => new BoneWeight { boneIndex0 = b, weight0 = 1f };

            // «Рука» крыла: обтекаемый профиль
            Vector3[] pts = { sh + new Vector3(-0.05f * s, -0.01f, 0), sh, Vector3.Lerp(sh, el, 0.5f), el, Vector3.Lerp(el, wr, 0.35f), Vector3.Lerp(el, wr, 0.7f), wr, Vector3.Lerp(wr, he, 0.55f), he, he + new Vector3(0.035f * s, 0, -0.015f) };
            float[] chord = { 0.150f, 0.150f, 0.135f, 0.125f, 0.115f, 0.100f, 0.085f, 0.060f, 0.034f, 0.006f };
            float[] thick = { 0.050f, 0.050f, 0.042f, 0.036f, 0.031f, 0.026f, 0.023f, 0.016f, 0.010f, 0.003f };
            var rings = new List<Vector3[]>();
            var along = new List<float>();
            const int nr = 30, seg = 16;
            for (int j = 0; j <= nr; j++)
            {
                float f = j / (float)nr * (pts.Length - 1);
                int a = Mathf.Min((int)f, pts.Length - 2);
                float u = f - a;
                var v4 = new Vector4[pts.Length];
                for (int q = 0; q < pts.Length; q++) v4[q] = pts[q];
                Vector3 c = MeshKit.Spline(v4, j / (float)nr);
                float ch = Mathf.Lerp(chord[a], chord[a + 1], u), th = Mathf.Lerp(thick[a], thick[a + 1], u);
                var r = new Vector3[seg + 1];
                for (int i = 0; i <= seg; i++)
                {
                    float an = (i % seg) / (float)seg * Mathf.PI * 2f, cz = Mathf.Cos(an), sy = Mathf.Sin(an);
                    // толще у передней кромки, тонко сзади
                    float tk = th * (0.35f + 0.65f * Mathf.Clamp01(cz * 0.5f + 0.62f));
                    r[i] = c + new Vector3(0, sy * tk, cz * ch * 0.5f - ch * 0.18f);
                }
                rings.Add(r);
                along.Add(c.x * s);
            }
            k.Brush(Mantle, M.Plumage, 0.24f, 0.8f);
            k.Loft(rings, (j, i) =>
            {
                float sy = Mathf.Sin(i / (float)seg * Mathf.PI * 2f), cz = Mathf.Cos(i / (float)seg * Mathf.PI * 2f);
                float under = Mathf.SmoothStep(0, 1, Mathf.InverseLerp(0.10f, -0.15f, sy));
                Color32 c = MeshKit.Mix(Mantle, White, under);
                return MeshKit.Mix(c, White, Mathf.InverseLerp(0.80f, 0.97f, cz) * 0.9f); // белая передняя кромка
            }, (j, i) => new Vector2(i / (float)seg * 7f, along[j] * 22f), true);
            float xe = el.x * s, xw = wr.x * s, xs = sh.x * s;
            bind(v =>
            {
                float x = v.x * s;
                if (x < xs + 0.02f) return new BoneWeight { boneIndex0 = bS, weight0 = 0.6f, boneIndex1 = bBody, weight1 = 0.4f };
                float e = Mathf.SmoothStep(0, 1, Mathf.InverseLerp(xe - 0.045f, xe + 0.045f, x));
                float h = Mathf.SmoothStep(0, 1, Mathf.InverseLerp(xw - 0.04f, xw + 0.04f, x));
                if (h > 0f) return new BoneWeight { boneIndex0 = bE, weight0 = 1 - h, boneIndex1 = bW, weight1 = h };
                return new BoneWeight { boneIndex0 = bS, weight0 = 1 - e, boneIndex1 = bE, weight1 = e };
            });

            // Маховые: первостепенные (кончик крыла), второстепенные, третьестепенные + кроющие рядами сверху и снизу
            for (int i = 0; i < Primaries; i++)
            {
                Vector3 r = Mir(PrimaryRoot(i), s);
                int b = add(wg.primaries[i], r);
                float n = i / (Primaries - 1f), len = PrimaryLen(i), ang = PrimaryAngle(i);
                Vector3 lift = Vector3.up * (-0.0035f * i + 0.012f);
                Feather(k, r + lift, Dir(ang, s), Vector3.up, len, Mathf.Lerp(0.036f, 0.028f, n), 0.07f, MeshKit.Mix(Mantle, MantleDark, n), Tip,
                    Mathf.Lerp(0.90f, 0.48f, Mathf.Pow(n, 0.75f)), i > 2, Mathf.Lerp(0.2f, 0.9f, n), 0.05f * s);
                Feather(k, r + lift + Vector3.up * 0.012f, Dir(ang + 3f, s), Vector3.up, len * 0.46f, 0.030f, 0.07f, MeshKit.Mix(Mantle, MantleDark, n * 0.6f), White, 0f, false);
                Feather(k, r + lift - Vector3.up * 0.010f, Dir(ang + 3f, s), Vector3.up, len * 0.42f, 0.029f, 0.04f, White, White, 0f, false);
                bind(v => One(b));
            }
            for (int i = 0; i < Secondaries; i++)
            {
                Vector3 r = Mir(SecondaryRoot(i), s);
                int b = add(wg.secondaries[i], r);
                float ang = SecondaryAngle(i), len = Mathf.Lerp(0.235f, 0.255f, i / (Secondaries - 1f));
                Vector3 lift = Vector3.up * (0.0025f * (i % 2) + 0.006f);
                Feather(k, r + lift, Dir(ang, s), Vector3.up, len, 0.037f, 0.10f, MantleDark, White, 0.80f, false);
                Feather(k, r + lift + Vector3.up * 0.012f + Vector3.forward * 0.015f, Dir(ang, s), Vector3.up, len * 0.60f, 0.036f, 0.10f, Mantle, Mantle, 0f, false);
                Feather(k, r + lift + Vector3.up * 0.020f + Vector3.forward * 0.040f, Dir(ang, s), Vector3.up, len * 0.42f, 0.035f, 0.10f, MeshKit.Mul(Mantle, 1.05f), Mantle, 0f, false);
                Feather(k, r + lift - Vector3.up * 0.012f + Vector3.forward * 0.02f, Dir(ang, s), Vector3.up, len * 0.58f, 0.036f, 0.05f, White, White, 0f, false);
                bind(v => One(b));
            }
            for (int i = 0; i < Tertials; i++)
            {
                Vector3 r = Mir(TertialRoot(i), s);
                int b = add(wg.tertials[i], r);
                float ang = TertialAngle(i);
                Vector3 lift = Vector3.up * (0.010f + 0.003f * (i % 2));
                Feather(k, r + lift, Dir(ang, s), Vector3.up, 0.25f, 0.046f, 0.12f, Mantle, White, 0.84f, false);
                Feather(k, r + lift + Vector3.up * 0.014f + Vector3.forward * 0.03f, Dir(ang, s), Vector3.up, 0.17f, 0.044f, 0.12f, MeshKit.Mul(Mantle, 1.04f), Mantle, 0f, false);
                Feather(k, r + lift - Vector3.up * 0.014f + Vector3.forward * 0.02f, Dir(ang, s), Vector3.up, 0.17f, 0.044f, 0.05f, White, White, 0f, false);
                bind(v => One(b));
            }
        }

        void LegMesh(MeshKit k, System.Action<System.Func<Vector3, BoneWeight>> bind, System.Func<Transform, Vector3, int> add, Leg l, float s, int bBody)
        {
            Vector3 th = Mir(ThighP, s), sh = Mir(ShinP, s), ft = Mir(FootP, s);
            int bT = add(l.thigh, th), bS = add(l.shin, sh), bF = add(l.foot, ft);
            BoneWeight One(int b) => new BoneWeight { boneIndex0 = b, weight0 = 1f };

            // «штанишки»
            var rings = new List<Vector3[]>();
            for (int j = 0; j <= 8; j++)
            {
                float t = j / 8f;
                Vector3 c = Vector3.Lerp(th + new Vector3(0, 0.07f, 0.0f), Vector3.Lerp(th, sh, 0.72f), t);
                float r = Mathf.Lerp(0.082f, 0.020f, Mathf.Pow(t, 0.75f));
                var ring = new Vector3[13];
                for (int i = 0; i <= 12; i++)
                {
                    float a = (i % 12) / 12f * Mathf.PI * 2f;
                    ring[i] = c + new Vector3(Mathf.Sin(a) * r * 0.85f, 0, Mathf.Cos(a) * r);
                }
                rings.Add(ring);
            }
            k.Brush(White, M.Plumage, 0.2f, 0.7f);
            k.Loft(rings, null, (j, i) => new Vector2(i / 12f * 6f, j * 0.7f), true, (j, i) => Mathf.Lerp(0.7f, 0.9f, j / 8f));
            bind(v => One(bT));

            k.Brush(LegC, M.Plain, 0.45f);
            k.Tube(new[] { Vector3.Lerp(th, sh, 0.5f), Vector3.Lerp(th, sh, 0.8f), sh }, 0.0155f, 10, 0.0165f);
            bind(v => One(bT));
            k.Ellipsoid(sh, new Vector3(0.0195f, 0.021f, 0.0205f), 12, 8);
            k.Tube(new[] { sh, Vector3.Lerp(sh, ft, 0.5f), ft + new Vector3(0, 0.012f, 0) }, 0.0150f, 10, 0.0145f);
            bind(v => One(bS));

            // Стопа: три пальца с перепонкой и задний палец
            k.Ellipsoid(ft + new Vector3(0, 0.002f, 0), new Vector3(0.018f, 0.016f, 0.020f), 10, 8);
            float[] ang = { -30f, 0f, 30f };
            float[] len = { 0.125f, 0.150f, 0.125f };
            Vector3 fl = new Vector3(ft.x, 0.010f, ft.z);
            var tips = new Vector3[3];
            for (int t = 0; t < 3; t++)
            {
                Vector3 d = Quaternion.Euler(0, ang[t] + 7f * s, 0) * Vector3.forward;
                tips[t] = fl + d * len[t];
                k.Brush(LegC, M.Plain, 0.45f);
                k.Tube(new[] { ft, fl + d * len[t] * 0.35f + Vector3.up * 0.006f, fl + d * len[t] * 0.7f + Vector3.up * 0.002f, tips[t] }, 0.0125f, 8, 0.0085f);
                k.Brush(MeshKit.Hex(0x3A322C), M.Plain, 0.5f);
                k.Ellipsoid(tips[t] + d * 0.008f, new Vector3(0.0055f, 0.0055f, 0.014f), 8, 6, Quaternion.LookRotation(d));
            }
            k.Brush(LegC, M.Plain, 0.45f);
            k.Tube(new[] { ft, ft + new Vector3(0, -0.004f, -0.035f), new Vector3(ft.x, 0.008f, ft.z - 0.050f) }, 0.0085f, 6, 0.004f);
            for (int t = 0; t < 2; t++)
            {
                k.Brush(Web, M.Fabric, 0.3f, 0f);
                var rows = new List<Vector3[]>();
                for (int j = 0; j <= 6; j++)
                {
                    float r = Mathf.Lerp(0.08f, 0.95f, j / 6f);
                    var row = new Vector3[6];
                    for (int i = 0; i <= 5; i++)
                    {
                        float u = i / 5f;
                        Vector3 e = Vector3.Lerp(Vector3.Lerp(fl, tips[t], r), Vector3.Lerp(fl, tips[t + 1], r), u);
                        float scoop = Mathf.Sin(u * Mathf.PI) * r;                // вогнутый край перепонки
                        row[i] = Vector3.Lerp(e, fl, scoop * 0.16f) + Vector3.up * (0.003f - 0.005f * Mathf.Sin(u * Mathf.PI) * (1 - r));
                    }
                    rows.Add(row);
                }
                k.Loft(rows, null, null, false);
            }
            bind(v => One(bF));
        }
    }
}
