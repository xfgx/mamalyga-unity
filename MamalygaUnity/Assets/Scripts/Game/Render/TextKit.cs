using System.Collections.Generic;
using UnityEngine;

namespace Mamalyga.Game
{
    /// <summary>Объёмные подписи. Контур — в шейдере по альфе атласа (одна сетка, без копий и проблем порядка отрисовки).</summary>
    public static class TextKit
    {
        static Font _font;
        public static Font Font
        {
            get
            {
                if (_font != null) return _font;
                try { _font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf"); } catch { _font = null; }
                if (_font == null) { try { _font = Resources.GetBuiltinResource<Font>("Arial.ttf"); } catch { _font = null; } }
                if (_font == null) _font = Font.CreateDynamicFontFromOSFont(new[] { "Roboto", "Noto Sans", "Arial", "DejaVu Sans" }, 64);
                Font.textureRebuilt += f => { if (f == _font) foreach (var m in Mats.Values) if (m) m.mainTexture = f.material.mainTexture; };
                return _font;
            }
        }
        static readonly Dictionary<string, Material> Mats = new Dictionary<string, Material>();
        public static Material MaterialFor(Color outline, float width)
        {
            string k = ColorUtility.ToHtmlStringRGBA(outline) + width;
            if (Mats.TryGetValue(k, out var m) && m) return m;
            var sh = Shader.Find("Mamalyga/Text3D");
            if (sh == null) return Font.material;
            m = new Material(sh) { mainTexture = Font.material.mainTexture };
            m.SetColor("_OutlineColor", outline); m.SetFloat("_Outline", width);
            Mats[k] = m; return m;
        }
        public static readonly Color PanelInk = new Color(0.06f, 0.36f, 0.62f, 1f);

        public static TextMesh Make(Transform parent, string text, Vector3 localPos, float size, Color color, TextAnchor anchor = TextAnchor.MiddleCenter, string name = "Text", Color? outline = null, float outlineWidth = 2.4f)
        {
            var go = new GameObject(name); go.transform.SetParent(parent, false); go.transform.localPosition = localPos;
            var tm = go.AddComponent<TextMesh>();
            tm.font = Font; tm.text = text; tm.fontSize = 96; tm.characterSize = size / 15f; tm.anchor = anchor;
            tm.alignment = TextAlignment.Center; tm.color = color; tm.fontStyle = FontStyle.Bold;
            var mr = go.GetComponent<MeshRenderer>();
            mr.sharedMaterial = MaterialFor(outline ?? new Color(0, 0, 0, 0), outlineWidth);
            mr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off; mr.receiveShadows = false;
            return tm;
        }

        /// <summary>Крупный белый текст с контуром — как на панелях ворот из видео.</summary>
        public static GameObject Outlined(Transform parent, string text, Vector3 localPos, float size, Color fill, Color stroke, float stroke01 = 0.06f)
        {
            var tm = Make(parent, text, localPos, size, fill, TextAnchor.MiddleCenter, "Outlined", stroke, 2.6f);
            return tm.gameObject;
        }

        /// <summary>Сжимает подпись, если самая длинная строка шире maxWidth (в локальных метрах).</summary>
        public static void FitWidth(TextMesh tm, float maxWidth)
        {
            float widest = 0;
            foreach (var line in tm.text.Split('\n'))
            {
                float w = 0; Font.RequestCharactersInTexture(line, tm.fontSize, tm.fontStyle);
                foreach (char ch in line) w += Font.GetCharacterInfo(ch, out var ci, tm.fontSize, tm.fontStyle) ? ci.advance : tm.fontSize * 0.6f;
                widest = Mathf.Max(widest, w);
            }
            float world = widest * tm.characterSize * 0.1f;
            if (world > maxWidth) tm.characterSize *= maxWidth / world;
        }

        public static void SetOutlined(GameObject root, string text)
        {
            foreach (var tm in root.GetComponentsInChildren<TextMesh>()) tm.text = text;
        }
    }
}
