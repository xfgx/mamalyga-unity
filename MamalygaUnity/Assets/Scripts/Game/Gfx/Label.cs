using System;
using System.Collections.Generic;
using UnityEngine;

namespace Mamalyga.Game
{
    /// <summary>Атлас SDF: Nunito Black + Noto Emoji. Хранится байтами, поэтому не зависит от настроек импорта и системных шрифтов.</summary>
    public static class Glyphs
    {
        public struct G { public Vector2 uv0, uv1; public float ox, oy, w, h, adv; }
        static Dictionary<int, G> _map; public static Texture2D Tex; public static float LineH;
        static void Load()
        {
            var b = Resources.Load<TextAsset>("Data/font").bytes; int w = BitConverter.ToInt32(b, 0), h = BitConverter.ToInt32(b, 4); float em = BitConverter.ToInt32(b, 8); LineH = BitConverter.ToSingle(b, 16); int n = (int)BitConverter.ToSingle(b, 20);
            _map = new Dictionary<int, G>(n * 2); int o = 24;
            for (int i = 0; i < n; i++, o += 24)
            {
                int x = BitConverter.ToInt16(b, o + 4), y = BitConverter.ToInt16(b, o + 6), gw = BitConverter.ToInt16(b, o + 8), gh = BitConverter.ToInt16(b, o + 10);
                _map[BitConverter.ToInt32(b, o)] = new G { uv0 = new Vector2(x / (float)w, y / (float)h), uv1 = new Vector2((x + gw) / (float)w, (y + gh) / (float)h), ox = BitConverter.ToSingle(b, o + 12), oy = BitConverter.ToSingle(b, o + 16), adv = BitConverter.ToSingle(b, o + 20), w = gw / em, h = gh / em };
            }
            var px = new byte[w * h]; Buffer.BlockCopy(b, o, px, 0, px.Length);
            Tex = new Texture2D(w, h, TextureFormat.Alpha8, false, true) { filterMode = FilterMode.Bilinear, wrapMode = TextureWrapMode.Clamp }; Tex.LoadRawTextureData(px); Tex.Apply(false, false);
        }
        public static bool Get(int cp, out G g) { if (_map == null) Load(); return _map.TryGetValue(cp, out g) || _map.TryGetValue('?', out g); }
        static readonly Dictionary<string, Material> Mats = new Dictionary<string, Material>();
        public static Material Mat(Color outline, float width, bool ui)
        {
            if (_map == null) Load(); string k = (Color32)outline + "|" + width.ToString("F2") + ui; if (Mats.TryGetValue(k, out var m) && m) return m;
            m = new Material(Shader.Find("Mama/Text")); m.SetTexture("_MainTex", Tex); m.SetColor("_OutlineColor", outline); m.SetFloat("_Outline", width); m.SetFloat("_ZTest", ui ? 8 : 4); Mats[k] = m; return m;
        }
    }

    public sealed class Label
    {
        public readonly GameObject go; public Transform tr => go.transform; readonly Mesh _mesh; readonly MeshRenderer _r; readonly MaterialPropertyBlock _mpb = new MaterialPropertyBlock();
        public float Size, MaxWidth, Width, Height, Align = 0; string _text; Color _fill; float _alpha = 1;
        static readonly MeshB B = new MeshB(), P = new MeshB(); readonly bool _ui; readonly int _order; Mesh _pics; MeshRenderer _pr; // иконки лежат отдельной сеткой со своим листом
        public static readonly Color Ink = new Color(0.03f, 0.05f, 0.12f), Blue = new Color(0.10f, 0.42f, 0.90f);

        public Label(Transform parent, string text, Vector3 pos, float size, Color fill, Color outline, float width = 0.28f, bool ui = false, int order = 0, float maxWidth = 0, float align = 0)
        {
            _ui = ui; _order = order; go = new GameObject("label"); go.transform.SetParent(parent, false); go.transform.localPosition = pos; _mesh = new Mesh { name = "label" }; _mesh.MarkDynamic();
            go.AddComponent<MeshFilter>().sharedMesh = _mesh; _r = go.AddComponent<MeshRenderer>(); _r.sharedMaterial = Glyphs.Mat(outline, width, ui); _r.sortingOrder = order;
            _r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off; _r.receiveShadows = false; Size = size; MaxWidth = maxWidth; _fill = fill; Align = align; if (ui) go.layer = Ui.Layer; Set(text);
        }
        public string Text => _text;
        public Color Fill { get => _fill; set { if (_fill == value) return; _fill = value; var t = _text; _text = null; Set(t); } }
        public float Alpha { get => _alpha; set { if (Mathf.Abs(_alpha - value) < 0.004f) return; _alpha = value; _mpb.SetColor("_Color", new Color(1, 1, 1, value)); _r.SetPropertyBlock(_mpb); if (_pr) _pr.SetPropertyBlock(_mpb); } }
        public bool Active { get => go.activeSelf; set { if (go.activeSelf != value) go.SetActive(value); } }

        static float Measure(string s, int a, int b) { float w = 0; for (int i = a; i < b; i++) { int cp = char.ConvertToUtf32(s, i); if (cp > 0xFFFF) i++; if (Icons.Get(cp, out _)) w += Icons.Step; else if (Glyphs.Get(cp, out var g)) w += g.adv; } return w; }
        /// <summary>Перенос по словам под MaxWidth; если слово всё равно шире — уменьшается весь текст. Отрицательная ширина — всегда одна строка, просто мельче.</summary>
        public void Set(string text)
        {
            if (text == _text) return; _text = text ?? ""; var lines = new List<string>(); bool one = MaxWidth < 0; float mw = MaxWidth != 0 ? Mathf.Abs(MaxWidth) / Size : 1e9f, widest = 0;
            foreach (var para in _text.Split('\n'))
            {
                var cur = ""; foreach (var word in para.Split(' ')) { var t = cur.Length == 0 ? word : cur + " " + word; if (!one && cur.Length > 0 && Measure(t, 0, t.Length) > mw) { lines.Add(cur); cur = word; } else cur = t; }
                lines.Add(cur);
            }
            foreach (var l in lines) widest = Mathf.Max(widest, Measure(l, 0, l.Length));
            float k = Size * (widest > mw ? mw / widest : 1), lh = Glyphs.LineH == 0 ? 1.18f : Glyphs.LineH; B.V.Clear(); B.N.Clear(); B.C.Clear(); B.U.Clear(); B.T.Clear(); P.V.Clear(); P.N.Clear(); P.C.Clear(); P.U.Clear(); P.T.Clear();
            float y = (lines.Count - 1) * 0.5f * lh - 0.35f; Color32 c = _fill;
            foreach (var l in lines)
            {
                float x = -Measure(l, 0, l.Length) * (0.5f + 0.5f * Align);
                for (int i = 0; i < l.Length; i++)
                {
                    int cp = char.ConvertToUtf32(l, i); if (cp > 0xFFFF) i++; if (Icons.Get(cp, out var ic)) { float s = Icons.Side * k, ix = (x + (Icons.Step - Icons.Side) * 0.5f) * k, iy = (y + 0.35f - Icons.Side * 0.5f) * k; P.Pic(ix, iy, ix + s, iy + s, ic.uv0, ic.uv1, ic.Color ? new Color(1, 1, 1, _fill.a) : _fill); x += Icons.Step; continue; } if (!Glyphs.Get(cp, out var g)) continue;
                    if (g.w > 0)
                    {
                        float x0 = (x + g.ox) * k, x1 = x0 + g.w * k, y1 = (y + g.oy) * k, y0 = y1 - g.h * k; int b = B.V.Count;
                        B.V.Add(new Vector3(x0, y0, 0)); B.V.Add(new Vector3(x0, y1, 0)); B.V.Add(new Vector3(x1, y1, 0)); B.V.Add(new Vector3(x1, y0, 0));
                        B.U.Add(new Vector2(g.uv0.x, g.uv1.y)); B.U.Add(g.uv0); B.U.Add(new Vector2(g.uv1.x, g.uv0.y)); B.U.Add(g.uv1);
                        for (int q = 0; q < 4; q++) { B.N.Add(Vector3.back); B.C.Add(c); } B.T.Add(b); B.T.Add(b + 1); B.T.Add(b + 2); B.T.Add(b); B.T.Add(b + 2); B.T.Add(b + 3);
                    }
                    x += g.adv;
                }
                y -= lh;
            }
            Width = Mathf.Min(widest, mw) * Size; Height = lines.Count * lh * k; B.Fill(_mesh); Pics();
        }
        void Pics()
        {
            if (P.V.Count == 0) { if (_pr) _pr.enabled = false; return; }
            if (!_pr) { var g = new GameObject("icons"); g.layer = _ui ? Ui.Layer : go.layer; g.transform.SetParent(go.transform, false); _pics = new Mesh { name = "icons" }; _pics.MarkDynamic(); g.AddComponent<MeshFilter>().sharedMesh = _pics; _pr = g.AddComponent<MeshRenderer>(); _pr.sharedMaterial = _ui ? Kit.Pic(Icons.Sheet) : Kit.PicWorld(Icons.Sheet); _pr.sortingOrder = _order; _pr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off; _pr.receiveShadows = false; if (_alpha < 1) _pr.SetPropertyBlock(_mpb); }
            _pr.enabled = true; P.Fill(_pics);
        }
    }
}
