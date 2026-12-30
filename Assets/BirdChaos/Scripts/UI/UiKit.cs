using System;
using UnityEngine;
using UnityEngine.TextCore.Text;
using UnityEngine.UIElements;

namespace BirdChaos
{
    public enum IconKind { Star, Feather, Clock, Home, Target, Drop, Beak, Wings, Mute, Bolt, Shout, Arrow, Eye, Play, Gear, Keys, Exit, Restart, Check, Lock, Net, Weight, Skull }

    /// <summary>Общий стиль интерфейса: цвета, шрифт, кнопки, плашки и векторные значки. Картинок-ассетов нет.</summary>
    public static class Ui
    {
        public static readonly Color Ink = C(0x0F1622), Ink2 = C(0x1B2637), Paper = C(0xFFF7E8), Dim = new Color(1f, .97f, .91f, .66f), Yellow = C(0xFFC93C), Coral = C(0xFF5D50), Sky = C(0x62CBFF), Mint = C(0x5FE3A1), Orange = C(0xFF9A3D), Lilac = C(0xC3A8FF);
        public static Color C(int h, float a = 1f) => new Color((h >> 16 & 255) / 255f, (h >> 8 & 255) / 255f, (h & 255) / 255f, a);
        public static Color A(Color c, float a) { c.a = a; return c; }

        static FontAsset _black, _bold;
        static bool _fonts;
        static void Fonts()
        {
            if (_fonts) return;
            _fonts = true;
            // шрифты берём из системы игрока, в сборку они не входят; если их нет — остаётся шрифт Unity
            _black = Os("Segoe UI", "Black") ?? Os("Arial", "Black") ?? Os("Arial", "Bold");
            _bold = Os("Segoe UI", "Semibold") ?? Os("Segoe UI", "Bold") ?? Os("Arial", "Bold");
        }
        static FontAsset Os(string family, string style) { try { return FontAsset.CreateFontAsset(family, style, 90); } catch (Exception) { return null; } }

        public static Color Of(PC c)
        {
            switch (c)
            {
                case PC.Yellow: case PC.Gold: return Yellow;
                case PC.Red: return Coral;
                case PC.Green: return Mint;
                case PC.Orange: return Orange;
                case PC.SkyBlue: return Sky;
                case PC.Lavender: return Lilac;
                case PC.LightGray: return C(0xC9D3DE);
                default: return Paper;
            }
        }

        // ------------------------------------------------------------------ элементы
        public static VisualElement Box(VisualElement parent, string name = null) { var e = new VisualElement { name = name, pickingMode = PickingMode.Ignore }; parent?.Add(e); return e; }
        public static VisualElement Row(VisualElement parent, Align a = Align.Center) { var e = Box(parent); e.style.flexDirection = FlexDirection.Row; e.style.alignItems = a; return e; }

        public static Label Text(VisualElement parent, string text, float size, Color c, bool black = true, TextAnchor anchor = TextAnchor.MiddleLeft)
        {
            Fonts();
            var l = new Label(text) { pickingMode = PickingMode.Ignore };
            l.style.fontSize = size; l.style.color = c; l.style.unityTextAlign = anchor;
            l.style.marginLeft = l.style.marginRight = l.style.marginTop = l.style.marginBottom = 0;
            l.style.paddingLeft = l.style.paddingRight = l.style.paddingTop = l.style.paddingBottom = 0;
            var f = black ? _black : _bold;
            if (f != null) l.style.unityFontDefinition = FontDefinition.FromSDFFont(f);
            else l.style.unityFontStyleAndWeight = FontStyle.Bold;
            parent?.Add(l);
            return l;
        }

        /// <summary>Тень под текстом поверх игры, чтобы он читался на любом фоне без плашки.</summary>
        public static T Shadow<T>(T e, float a = .75f) where T : VisualElement { e.style.textShadow = new TextShadow { offset = new Vector2(0, 2.5f), blurRadius = 6f, color = new Color(.02f, .04f, .08f, a) }; return e; }

        public static T Round<T>(T e, float r) where T : VisualElement { e.style.borderTopLeftRadius = e.style.borderTopRightRadius = e.style.borderBottomLeftRadius = e.style.borderBottomRightRadius = r; return e; }
        public static T Pad<T>(T e, float x, float y) where T : VisualElement { e.style.paddingLeft = e.style.paddingRight = x; e.style.paddingTop = e.style.paddingBottom = y; return e; }
        public static T Border<T>(T e, float w, Color c) where T : VisualElement
        {
            e.style.borderLeftWidth = e.style.borderRightWidth = e.style.borderTopWidth = e.style.borderBottomWidth = w;
            e.style.borderLeftColor = e.style.borderRightColor = e.style.borderTopColor = e.style.borderBottomColor = c; return e;
        }
        public static T Abs<T>(T e, float l = float.NaN, float t = float.NaN, float r = float.NaN, float b = float.NaN) where T : VisualElement
        {
            e.style.position = Position.Absolute;
            if (!float.IsNaN(l)) e.style.left = l; if (!float.IsNaN(t)) e.style.top = t; if (!float.IsNaN(r)) e.style.right = r; if (!float.IsNaN(b)) e.style.bottom = b; return e;
        }
        public static T Fill<T>(T e) where T : VisualElement => Abs(e, 0, 0, 0, 0);
        public static T Size<T>(T e, float w, float h) where T : VisualElement { e.style.width = w; e.style.height = h; e.style.flexShrink = 0; return e; }
        public static void Show(VisualElement e, bool on) { var d = on ? DisplayStyle.Flex : DisplayStyle.None; if (e.style.display != d) e.style.display = d; }

        /// <summary>Большая «объёмная» кнопка: при наведении приподнимается и желтеет.</summary>
        public static Button Btn(VisualElement parent, string text, IconKind? icon, Action click, bool primary = false, float w = 420, float h = 68, float font = 27)
        {
            var b = new Button(click) { text = "", focusable = false };
            Round(Border(b, 0, Color.clear), 16);
            Size(b, w, h);
            b.style.marginLeft = b.style.marginRight = 0; b.style.marginTop = 0; b.style.marginBottom = 14;
            b.style.flexDirection = FlexDirection.Row; b.style.alignItems = Align.Center; b.style.paddingLeft = 22; b.style.paddingRight = 22; b.style.paddingTop = 0; b.style.paddingBottom = 0;
            b.style.borderBottomWidth = 6;
            Icon ic = null;
            if (icon.HasValue) { ic = new Icon(icon.Value, Paper); Size(ic, h * .44f, h * .44f); ic.style.marginRight = 16; b.Add(ic); }
            var l = Text(b, text, font, Paper);
            l.style.flexGrow = 1; if (!icon.HasValue) l.style.unityTextAlign = TextAnchor.MiddleCenter;
            b.userData = l;
            b.style.transitionProperty = new System.Collections.Generic.List<StylePropertyName> { "translate", "background-color", "scale" };
            b.style.transitionDuration = new System.Collections.Generic.List<TimeValue> { new TimeValue(120, TimeUnit.Millisecond) };
            void Paint(bool hot)
            {
                bool lit = hot || primary;
                b.style.backgroundColor = lit ? (hot && primary ? C(0xFFD968) : Yellow) : A(Ink2, .94f);
                b.style.borderBottomColor = lit ? C(0xC98A12) : A(C(0x080C14), .95f);
                l.style.color = lit ? Ink : Paper; if (ic != null) ic.Set(lit ? Ink : Paper);
                b.style.translate = new Translate(hot ? 10 : 0, 0);
            }
            Paint(false);
            b.RegisterCallback<PointerEnterEvent>(_ => Paint(true));
            b.RegisterCallback<PointerLeaveEvent>(_ => Paint(false));
            parent?.Add(b);
            return b;
        }

        /// <summary>Клавиша на подсказках.</summary>
        public static VisualElement Key(VisualElement parent, string k, float h = 40)
        {
            var e = Box(parent);
            Round(Pad(e, k.Length > 1 ? 13 : 0, 0), 9);
            e.style.height = h; e.style.minWidth = h; e.style.flexShrink = 0; e.style.alignItems = Align.Center; e.style.justifyContent = Justify.Center;
            e.style.backgroundColor = Paper; e.style.borderBottomWidth = 5; e.style.borderBottomColor = C(0xB9AE97); e.style.marginRight = 12;
            Text(e, k, h * .46f, Ink, true, TextAnchor.MiddleCenter);
            return e;
        }

        public static void Pop(VisualElement e, float from = 1.35f, int ms = 260)
        {
            e.style.scale = new Scale(Vector3.one * from);
            e.experimental.animation.Start(from, 1f, ms, (x, v) => x.style.scale = new Scale(Vector3.one * v)).Ease(UnityEngine.UIElements.Experimental.Easing.OutBack);
        }
    }

    /// <summary>Векторный значок. fill — доля заливки снизу вверх (для звёзд розыска).</summary>
    public class Icon : VisualElement
    {
        IconKind _k; Color _c; public float Fill01 = 1f; public Color Empty = new Color(0, 0, 0, .45f);
        public Icon(IconKind k, Color c) { _k = k; _c = c; pickingMode = PickingMode.Ignore; generateVisualContent += Draw; }
        public void Set(Color c) { if (_c == c) return; _c = c; MarkDirtyRepaint(); }
        public void SetKind(IconKind k) { if (_k == k) return; _k = k; MarkDirtyRepaint(); }
        public void SetFill(float f) { if (Mathf.Abs(f - Fill01) < .004f) return; Fill01 = f; MarkDirtyRepaint(); }

        void Draw(MeshGenerationContext ctx)
        {
            var p = ctx.painter2D; float w = contentRect.width, h = contentRect.height;
            if (w < 1 || h < 1) return;
            Vector2 P(float x, float y) => new Vector2(x * w, y * h);
            float lw = w * .11f;
            p.fillColor = _c; p.strokeColor = _c; p.lineWidth = lw; p.lineCap = LineCap.Round; p.lineJoin = LineJoin.Round;
            void Poly(bool fill, bool close, params float[] a) { p.BeginPath(); p.MoveTo(P(a[0], a[1])); for (int i = 2; i < a.Length; i += 2) p.LineTo(P(a[i], a[i + 1])); if (close) p.ClosePath(); if (fill) p.Fill(); else p.Stroke(); }
            void Dot(float x, float y, float r, bool fill = true) { p.BeginPath(); p.Arc(P(x, y), r * w, 0, 360); if (fill) p.Fill(); else p.Stroke(); }
            void Arc(float x, float y, float r, float a, float b) { p.BeginPath(); p.Arc(P(x, y), r * w, a, b); p.Stroke(); }
            switch (_k)
            {
                case IconKind.Star:
                {
                    var v = new Vector2[10];
                    for (int i = 0; i < 10; i++) { float a = (-90 + i * 36) * Mathf.Deg2Rad, r = i % 2 == 0 ? .47f : .215f; v[i] = P(.5f + Mathf.Cos(a) * r, .53f + Mathf.Sin(a) * r); }
                    void S(Color c, float cut)
                    {
                        // отсекаем верх: заливка поднимается снизу
                        var o = new System.Collections.Generic.List<Vector2>(); float y = h * (1f - cut);
                        for (int i = 0; i < 10; i++)
                        {
                            Vector2 a = v[i], b = v[(i + 1) % 10]; bool ia = a.y >= y, ib = b.y >= y;
                            if (ia) o.Add(a); if (ia != ib) o.Add(Vector2.Lerp(a, b, (y - a.y) / (b.y - a.y)));
                        }
                        if (o.Count < 3) return;
                        p.fillColor = c; p.BeginPath(); p.MoveTo(o[0]); for (int i = 1; i < o.Count; i++) p.LineTo(o[i]); p.ClosePath(); p.Fill();
                    }
                    p.strokeColor = new Color(.04f, .06f, .1f, .9f); p.lineWidth = w * .13f;
                    p.BeginPath(); p.MoveTo(v[0]); for (int i = 1; i < 10; i++) p.LineTo(v[i]); p.ClosePath(); p.Stroke();
                    S(Empty, 1f);
                    if (Fill01 > .01f) S(_c, .07f + .91f * Mathf.Clamp01(Fill01));
                    break;
                }
                case IconKind.Feather: p.BeginPath(); p.MoveTo(P(.86f, .1f)); p.BezierCurveTo(P(.3f, .1f), P(.12f, .45f), P(.27f, .75f)); p.BezierCurveTo(P(.62f, .85f), P(.95f, .55f), P(.86f, .1f)); p.ClosePath(); p.Fill(); Poly(false, false, .1f, .93f, .3f, .7f); p.strokeColor = new Color(0, 0, 0, .35f); p.lineWidth = lw * .5f; Poly(false, false, .3f, .7f, .7f, .28f); break;
                case IconKind.Clock: Dot(.5f, .5f, .4f, false); Poly(false, false, .5f, .27f, .5f, .52f, .66f, .62f); break;
                case IconKind.Home: Poly(true, true, .5f, .08f, .95f, .48f, .82f, .48f, .82f, .92f, .6f, .92f, .6f, .62f, .4f, .62f, .4f, .92f, .18f, .92f, .18f, .48f, .05f, .48f); break;
                case IconKind.Target: Poly(true, true, .5f, .04f, .96f, .5f, .5f, .96f, .04f, .5f); break;
                case IconKind.Drop: p.BeginPath(); p.MoveTo(P(.5f, .05f)); p.BezierCurveTo(P(.62f, .32f), P(.84f, .48f), P(.84f, .66f)); p.Arc(P(.5f, .64f), .34f * w, 0, 180); p.BezierCurveTo(P(.16f, .48f), P(.38f, .32f), P(.5f, .05f)); p.ClosePath(); p.Fill(); break;
                case IconKind.Beak: Poly(true, true, .06f, .3f, .4f, .18f, .78f, .28f, .96f, .62f, .8f, .55f, .1f, .52f); Poly(true, true, .1f, .62f, .74f, .64f, .6f, .8f, .2f, .78f); break;
                case IconKind.Wings: p.BeginPath(); p.MoveTo(P(.5f, .62f)); p.BezierCurveTo(P(.4f, .25f), P(.2f, .2f), P(.02f, .3f)); p.BezierCurveTo(P(.2f, .4f), P(.3f, .55f), P(.5f, .8f)); p.BezierCurveTo(P(.7f, .55f), P(.8f, .4f), P(.98f, .3f)); p.BezierCurveTo(P(.8f, .2f), P(.6f, .25f), P(.5f, .62f)); p.ClosePath(); p.Fill(); break;
                case IconKind.Mute: Poly(true, true, .08f, .36f, .28f, .36f, .54f, .14f, .54f, .86f, .28f, .64f, .08f, .64f); Poly(false, false, .68f, .38f, .92f, .62f); Poly(false, false, .92f, .38f, .68f, .62f); break;
                case IconKind.Bolt: Poly(true, true, .6f, .03f, .16f, .56f, .44f, .56f, .36f, .97f, .84f, .4f, .54f, .4f); break;
                case IconKind.Shout: Poly(true, true, .06f, .38f, .26f, .38f, .56f, .16f, .56f, .84f, .26f, .62f, .06f, .62f); Arc(.56f, .5f, .17f, -45, 45); Arc(.56f, .5f, .36f, -45, 45); break;
                case IconKind.Arrow: Poly(true, true, .5f, .04f, .9f, .92f, .5f, .72f, .1f, .92f); break;
                case IconKind.Eye: p.BeginPath(); p.MoveTo(P(.04f, .5f)); p.BezierCurveTo(P(.3f, .1f), P(.7f, .1f), P(.96f, .5f)); p.BezierCurveTo(P(.7f, .9f), P(.3f, .9f), P(.04f, .5f)); p.ClosePath(); p.Stroke(); Dot(.5f, .5f, .15f); break;
                case IconKind.Play: Poly(true, true, .2f, .08f, .92f, .5f, .2f, .92f); break;
                case IconKind.Gear: Dot(.5f, .5f, .25f, false); for (int i = 0; i < 8; i++) { float a = i * 45 * Mathf.Deg2Rad; Poly(false, false, .5f + Mathf.Cos(a) * .33f, .5f + Mathf.Sin(a) * .33f, .5f + Mathf.Cos(a) * .42f, .5f + Mathf.Sin(a) * .42f); } break;
                case IconKind.Keys: Poly(false, true, .06f, .24f, .94f, .24f, .94f, .78f, .06f, .78f); Dot(.27f, .44f, .055f); Dot(.5f, .44f, .055f); Dot(.73f, .44f, .055f); Poly(false, false, .32f, .63f, .68f, .63f); break;
                case IconKind.Exit: Poly(false, false, .55f, .1f, .14f, .1f, .14f, .9f, .55f, .9f); Poly(false, false, .4f, .5f, .9f, .5f); Poly(false, false, .7f, .3f, .9f, .5f, .7f, .7f); break;
                case IconKind.Restart: Arc(.5f, .52f, .36f, -30, 250); Poly(true, true, .66f, .2f, .97f, .12f, .92f, .44f); break;
                case IconKind.Check: p.lineWidth = lw * 1.5f; Poly(false, false, .12f, .54f, .4f, .8f, .88f, .22f); break;
                case IconKind.Lock: Poly(true, true, .16f, .45f, .84f, .45f, .84f, .94f, .16f, .94f); p.BeginPath(); p.Arc(P(.5f, .44f), .23f * w, 180, 360); p.Stroke(); break;
                case IconKind.Net: Dot(.62f, .36f, .3f, false); Poly(false, false, .4f, .58f, .06f, .94f); p.lineWidth = lw * .5f; Poly(false, false, .62f, .08f, .62f, .64f); Poly(false, false, .34f, .36f, .9f, .36f); break;
                case IconKind.Weight: Poly(true, true, .22f, .34f, .78f, .34f, .94f, .92f, .06f, .92f); Dot(.5f, .22f, .13f, false); break;
                case IconKind.Skull: Dot(.5f, .42f, .36f); Poly(true, true, .32f, .68f, .68f, .68f, .68f, .94f, .32f, .94f); p.fillColor = new Color(0, 0, 0, .75f); Dot(.36f, .44f, .095f); Dot(.64f, .44f, .095f); break;
            }
        }
    }

    /// <summary>Кольцевая шкала.</summary>
    public class Ring : VisualElement
    {
        public float Value = 1f, Width = 9f, From = 90f, Sweep = 360f; public Color Fg = Ui.Sky, Bg = new Color(0, 0, 0, .5f);
        public Ring() { pickingMode = PickingMode.Ignore; generateVisualContent += Draw; }
        public void Set(float v, Color c) { if (Mathf.Abs(v - Value) < .002f && c == Fg) return; Value = v; Fg = c; MarkDirtyRepaint(); }
        void Draw(MeshGenerationContext ctx)
        {
            var p = ctx.painter2D; var c = contentRect.center; float r = Mathf.Min(contentRect.width, contentRect.height) * .5f - Width * .5f - 1f; if (r < 2) return;
            p.lineCap = LineCap.Round; p.lineWidth = Width + 5; p.strokeColor = Bg; p.BeginPath(); p.Arc(c, r, From, From + Sweep * .9999f); p.Stroke();
            if (Value <= .004f) return;
            p.lineWidth = Width; p.strokeColor = Fg; p.BeginPath(); p.Arc(c, r, From, From + Sweep * Mathf.Clamp01(Value) * .9999f); p.Stroke();
        }
    }
}
