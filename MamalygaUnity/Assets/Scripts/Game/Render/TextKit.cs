using UnityEngine;

namespace Mamalyga.Game
{
    /// <summary>Объёмные подписи: крупный белый текст с обводкой (как на панелях из видео), таблички, реплики.</summary>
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
                return _font;
            }
        }

        static Material _mat;
        /// <summary>Материал текста с проверкой глубины; обновляется, когда динамический шрифт перестраивает атлас.</summary>
        public static Material Material
        {
            get
            {
                if (_mat != null) return _mat;
                var sh = Shader.Find("Mamalyga/Text3D");
                if (sh == null) return _mat = Font.material;
                _mat = new Material(sh) { mainTexture = Font.material.mainTexture };
                Font.textureRebuilt += f => { if (f == _font && _mat != null) _mat.mainTexture = f.material.mainTexture; };
                return _mat;
            }
        }

        public static TextMesh Make(Transform parent, string text, Vector3 localPos, float size, Color color, TextAnchor anchor = TextAnchor.MiddleCenter, string name = "Text")
        {
            var go = new GameObject(name); go.transform.SetParent(parent, false); go.transform.localPosition = localPos;
            var tm = go.AddComponent<TextMesh>();
            tm.font = Font; tm.text = text; tm.fontSize = 64; tm.characterSize = size / 10f; tm.anchor = anchor;
            tm.alignment = TextAlignment.Center; tm.color = color;
            var mr = go.GetComponent<MeshRenderer>(); mr.sharedMaterial = Material;
            return tm;
        }

        /// <summary>Текст с обводкой: 8 тёмных копий позади основной надписи.</summary>
        public static GameObject Outlined(Transform parent, string text, Vector3 localPos, float size, Color fill, Color stroke, float stroke01 = 0.06f)
        {
            var root = new GameObject("Outlined"); root.transform.SetParent(parent, false); root.transform.localPosition = localPos;
            float o = size * stroke01;
            for (int i = 0; i < 8; i++)
            {
                float a = i * Mathf.PI / 4;
                Make(root.transform, text, new Vector3(Mathf.Cos(a) * o, Mathf.Sin(a) * o, 0.01f), size, stroke, TextAnchor.MiddleCenter, "Stroke");
            }
            Make(root.transform, text, Vector3.zero, size, fill, TextAnchor.MiddleCenter, "Fill");
            return root;
        }

        public static void SetOutlined(GameObject root, string text)
        {
            foreach (var tm in root.GetComponentsInChildren<TextMesh>()) tm.text = text;
        }
    }
}
