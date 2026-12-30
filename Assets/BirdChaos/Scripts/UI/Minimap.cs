using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UIElements;

namespace BirdChaos
{
    /// <summary>Круглая карта: город рисуется один раз в текстуру, поворачивается вслед за птицей. Выносливость — кольцо вокруг.</summary>
    public class Minimap : VisualElement
    {
        const int Tex = 1024; const float World = 250f;            // сторона карты в метрах
        const float D = 236f, View = 66f;                           // диаметр на экране и радиус обзора в метрах
        static Texture2D _map;
        readonly VisualElement _disc, _img; readonly Ring _stamina, _sky; readonly Icon _bird, _quest, _home, _eye;
        readonly List<VisualElement> _dots = new List<VisualElement>();
        float _pulse;

        public Minimap()
        {
            pickingMode = PickingMode.Ignore;
            Ui.Size(this, D + 40, D + 40);
            _disc = Ui.Round(Ui.Size(Ui.Abs(Ui.Box(this), 20, 20), D, D), D * .5f);
            _disc.style.overflow = Overflow.Hidden; _disc.style.backgroundColor = Ui.C(0x222D3F);
            _img = Ui.Abs(Ui.Box(_disc)); float s = D / (2f * View) * World; Ui.Size(_img, s, s);
            _stamina = Ui.Abs(new Ring { Width = 10, From = 100, Sweep = 340 }, 4, 4); Ui.Size(_stamina, D + 32, D + 32); Add(_stamina);
            _sky = Ui.Abs(new Ring { Width = 6, From = 180, Sweep = 180, Fg = Ui.Orange }, -10, -10); Ui.Size(_sky, D + 60, D + 60); Add(_sky);
            _eye = Ui.Abs(new Icon(IconKind.Eye, Ui.Orange), D * .5f + 4, -44); Ui.Size(_eye, 32, 32); Add(_eye);
            _home = Mark(IconKind.Home, Ui.Mint, 30); _quest = Mark(IconKind.Target, Ui.Yellow, 28);
            _bird = Mark(IconKind.Arrow, Color.white, 30);
        }

        Icon Mark(IconKind k, Color c, float s)
        {
            var b = Ui.Round(Ui.Size(Ui.Abs(Ui.Box(this)), s, s), s * .5f);
            var i = new Icon(k, c); Ui.Size(i, s * .72f, s * .72f); b.Add(i); b.style.alignItems = Align.Center; b.style.justifyContent = Justify.Center;
            if (k != IconKind.Arrow) { b.style.backgroundColor = Ui.A(Ui.Ink, .92f); Ui.Border(b, 2, c); }
            return i;
        }

        void Place(VisualElement e, Vector3 world, Vector3 center, float yaw, bool clamp, float size)
        {
            Vector2 d = ToMap(world - center, yaw); float max = D * .5f - (clamp ? 8f : -10f);
            bool inside = d.magnitude <= max;
            if (!inside && clamp) d = d.normalized * max;
            Ui.Show(e, inside || clamp);
            e.style.left = 20 + D * .5f + d.x - size * .5f; e.style.top = 20 + D * .5f + d.y - size * .5f;
        }

        static Vector2 ToMap(Vector3 d, float yaw)
        {
            float a = -yaw * Mathf.Deg2Rad, k = D * .5f / View; // вперёд — вверх карты
            float x = d.x * Mathf.Cos(a) + d.z * Mathf.Sin(a), z = -d.x * Mathf.Sin(a) + d.z * Mathf.Cos(a);
            return new Vector2(x, -z) * k;
        }

        public void Tick(BirdController bird, GameFlow flow, float yaw, float dt)
        {
            if (_map == null) _map = BuildMap();
            _img.style.backgroundImage = _map;
            Vector3 c = bird.transform.position; float s = D / (2f * View) * World;
            // точка птицы на картинке должна попасть в центр диска; крутим вокруг неё же
            float px = (c.x / World + .5f) * s, py = (.5f - c.z / World) * s;
            _img.style.left = D * .5f - px; _img.style.top = D * .5f - py;
            _img.style.transformOrigin = new TransformOrigin(px, py); _img.style.rotate = new Rotate(-yaw);
            _pulse += dt;

            var bm = _bird.parent; bm.style.left = 20 + D * .5f - 15; bm.style.top = 20 + D * .5f - 15; bm.style.rotate = new Rotate(Mathf.DeltaAngle(yaw, bird.Yaw));
            var ev = EvacuationManager.Instance;
            if (ev != null && ev.feeder != null) Place(_home.parent, ev.feeder.position, c, yaw, true, 30);
            bool q = flow.QuestItem != null && !flow.QuestDone && bird.Carried != flow.QuestItem;
            if (q) Place(_quest.parent, flow.QuestItem.transform.position, c, yaw, true, 28); else Ui.Show(_quest.parent, false);
            // куда лететь сейчас — тот значок пульсирует
            float p = 1f + .14f * Mathf.Sin(_pulse * 5f);
            _quest.parent.style.scale = new Scale(Vector3.one * p); _home.parent.style.scale = new Scale(Vector3.one * (q ? 1f : p));

            int n = 0;
            foreach (var a in NPCAgent.All)
            {
                if (a == null || a.type == NPCType.Passerby) continue;
                if (n >= _dots.Count) { var e = Ui.Round(Ui.Size(Ui.Abs(Ui.Box(this)), 13, 13), 7); Ui.Border(e, 2, Ui.A(Ui.Ink, .9f)); Insert(IndexOf(_home.parent), e); _dots.Add(e); }
                var d = _dots[n++]; bool hot = a.IsChasing;
                d.style.backgroundColor = hot ? Ui.Coral : Ui.Orange; d.style.scale = new Scale(Vector3.one * (hot ? 1.25f + .3f * Mathf.Sin(_pulse * 12f) : .85f));
                Place(d, a.transform.position, c, yaw, hot, 13);
            }
            for (; n < _dots.Count; n++) Ui.Show(_dots[n], false);

            float st = bird.Stamina / bird.maxStamina;
            Color sc = bird.Exhausted ? Color.Lerp(Ui.Coral, Color.white, Mathf.PingPong(_pulse * 4f, .5f)) : bird.InThinAir ? Ui.Orange : st < .25f ? Ui.Coral : Ui.Sky;
            _stamina.Set(st, sc);
            float sky = HeatLevelAI.Instance != null ? HeatLevelAI.Instance.SkyExposure01 : 0f;
            Ui.Show(_sky, sky > .02f); Ui.Show(_eye, sky > .02f);
            if (sky > .02f) { Color k = sky >= 1f ? Ui.Coral : Ui.Orange; _sky.Set(sky, k); _eye.Set(k); }
        }

        /// <summary>Рисует план города по тем же объектам, из которых собрана сцена.</summary>
        static Texture2D BuildMap()
        {
            var px = new Color32[Tex * Tex]; Color32 road = Ui.C(0x3B4960), walk = Ui.C(0x5A6A82), grass = Ui.C(0x4C8A5C), path = Ui.C(0xB9A57C), house = Ui.C(0x8FA0B8), roofD = Ui.C(0x6B7C95), tree = Ui.C(0x3C7550), stall = Ui.C(0xE08A4A);
            for (int i = 0; i < px.Length; i++) px[i] = road;
            void Fill(Vector3 c, float w, float d, Color32 col)
            {
                int x0 = X(c.x - w * .5f), x1 = X(c.x + w * .5f), y0 = X(c.z - d * .5f), y1 = X(c.z + d * .5f);
                for (int y = Mathf.Max(0, y0); y <= Mathf.Min(Tex - 1, y1); y++) for (int x = Mathf.Max(0, x0); x <= Mathf.Min(Tex - 1, x1); x++) px[y * Tex + x] = col;
            }
            void Disc(Vector3 c, float r, Color32 col) { int cx = X(c.x), cy = X(c.z), rr = Mathf.CeilToInt(r / World * Tex); for (int y = -rr; y <= rr; y++) for (int x = -rr; x <= rr; x++) if (x * x + y * y <= rr * rr && cx + x >= 0 && cx + x < Tex && cy + y >= 0 && cy + y < Tex) px[(cy + y) * Tex + cx + x] = col; }
            int X(float w) => Mathf.RoundToInt((w / World + .5f) * Tex);
            var all = Object.FindObjectsByType<LowPolyModel>(FindObjectsSortMode.None);
            for (int pass = 0; pass < 4; pass++)
                foreach (var m in all)
                {
                    Vector3 p = m.transform.position;
                    if (pass == 0 && m.kind == ModelKind.Slab && m.color == PC.Sidewalk) Fill(p, m.size.x, m.size.z, walk);
                    if (pass == 1 && m.kind == ModelKind.Slab && m.color == PC.Grass) Fill(p, m.size.x, m.size.z, grass);
                    if (pass == 2 && m.kind == ModelKind.Slab && m.color == PC.Beige) Fill(p, m.size.x, m.size.z, path);
                    if (pass == 3 && m.kind == ModelKind.Tree) Disc(p, 1.7f, tree);
                    if (pass == 3 && (m.kind == ModelKind.Stall || m.kind == ModelKind.Kiosk || m.kind == ModelKind.Umbrella)) Disc(p, 1.4f, stall);
                    if (pass == 3 && m.kind == ModelKind.Building) { Fill(p + new Vector3(.7f, 0, -.7f), m.size.x, m.size.z, roofD); Fill(p, m.size.x, m.size.z, house); }
                }
            var t = new Texture2D(Tex, Tex, TextureFormat.RGBA32, true) { filterMode = FilterMode.Trilinear, wrapMode = TextureWrapMode.Clamp, hideFlags = HideFlags.DontSave };
            t.SetPixels32(px); t.Apply(true, true);
            return t;
        }
    }
}
