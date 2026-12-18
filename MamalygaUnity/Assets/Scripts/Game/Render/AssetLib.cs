using System.Collections.Generic;
using UnityEngine;

namespace Mamalyga.Game
{
    /// <summary>Доступ к сторонним моделям из Resources/TP (их скачивает ci/fetch-assets.sh). Если ассетов нет — возвращает null,
    /// и игра строит процедурную замену: так проект собирается и без загрузки.</summary>
    public static class AssetLib
    {
        static readonly Dictionary<string, Object> Cache = new Dictionary<string, Object>();
        static T Load<T>(string path) where T : Object
        {
            string k = typeof(T).Name + ":" + path;
            if (!Cache.TryGetValue(k, out var o)) { o = Resources.Load<T>(path); Cache[k] = o; }
            return o as T;
        }
        public static GameObject Model(string path) => Load<GameObject>("TP/" + path);
        public static Texture2D Tex(string path) => Load<Texture2D>("TP/" + path);
        public static bool Has(string path) => Model(path) != null;

        /// <summary>Ставит модель так, чтобы её габарит лёг в мир: низ на pos.y, центр по горизонтали в pos (если center).</summary>
        public static GameObject Spawn(string path, Transform parent, Vector3 pos, Quaternion rot, float scale = 1f, bool center = false, string name = null)
        {
            var p = Model(path); if (p == null) return null;
            var g = Object.Instantiate(p, parent); g.name = name ?? p.name;
            g.transform.SetPositionAndRotation(pos, rot); g.transform.localScale = p.transform.localScale * scale;
            foreach (var r in g.GetComponentsInChildren<Renderer>(true)) if (r.name.StartsWith("UCX_")) r.enabled = false;
            if (center)
            {
                var b = WorldBounds(g); var off = pos - new Vector3(b.center.x, b.min.y, b.center.z);
                g.transform.position += off;
            }
            return g;
        }

        public static Bounds WorldBounds(GameObject g)
        {
            bool any = false; var b = new Bounds(g.transform.position, Vector3.zero);
            foreach (var r in g.GetComponentsInChildren<Renderer>())
            {
                if (!r.enabled) continue;
                if (!any) { b = r.bounds; any = true; } else b.Encapsulate(r.bounds);
            }
            return b;
        }

        /// <summary>Подогнать модель под размер: по наибольшей горизонтальной стороне или по высоте.</summary>
        public static float FitScale(GameObject g, float size, bool byHeight)
        {
            var b = WorldBounds(g); float cur = byHeight ? b.size.y : Mathf.Max(b.size.x, b.size.z);
            if (cur < 1e-3f) return 1f;
            float k = size / cur; g.transform.localScale *= k; return k;
        }

        public static void Collider(GameObject g)
        {
            var r0 = g.transform.rotation; g.transform.rotation = Quaternion.identity;
            var b = WorldBounds(g); var c = g.AddComponent<BoxCollider>();
            c.center = g.transform.InverseTransformPoint(b.center);
            var s = g.transform.lossyScale; g.transform.rotation = r0; c.size = new Vector3(b.size.x / Mathf.Max(1e-4f, Mathf.Abs(s.x)), b.size.y / Mathf.Max(1e-4f, Mathf.Abs(s.y)), b.size.z / Mathf.Max(1e-4f, Mathf.Abs(s.z)));
        }
    }
}
