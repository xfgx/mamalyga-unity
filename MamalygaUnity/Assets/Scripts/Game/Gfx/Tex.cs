using System;
using System.Collections.Generic;
using System.IO;
using UnityEngine;

namespace Mamalyga.Game
{
    /// <summary>Из чего сделана поверхность. Порядок — как в Tools/assets/make_tex.py. Цвет задаёт вершина, фактура добавляет зерно, швы и потёртости.</summary>
    public enum Tx { None, Asphalt, Concrete, Plaster, Brick, Planks, Wood, Card, Paint, Rib, Cloth, Grass, Soil, Dirt, Roof, Tile, Pave, Rust, Straw, Leaf, Rock, Leather, Bark, Knit, Corn, Moon, Siding, Stone, Old }

    /// <summary>Фактуры мира (один массив на всю игру, Resources/Data/tex.bytes) и картинки: иконки, портреты, рисунки одежды.</summary>
    public static class Tex
    {
        /// <summary>Сколько метров занимает один повтор.</summary>
        public static readonly float[] Size = { 1, 3.4f, 3.6f, 3.0f, 2.0f, 1.7f, 1.3f, 0.9f, 1.6f, 1.7f, 0.42f, 2.4f, 5.5f, 3.6f, 2.6f, 2.0f, 2.4f, 2.2f, 1.8f, 1.7f, 3.2f, 0.5f, 1.3f, 0.36f, 0.55f, 6.0f, 2.0f, 2.3f, 3.6f };
        static Texture2DArray _all;
        public static void Load()
        {
            if (_all) return; using (var r = new BinaryReader(new MemoryStream(Resources.Load<TextAsset>("Data/tex").bytes)))
            {
                int n = r.ReadInt32(), s = r.ReadInt32(); _all = new Texture2DArray(s, s, n, TextureFormat.RGBA32, true, false) { wrapMode = TextureWrapMode.Repeat, filterMode = FilterMode.Trilinear, anisoLevel = 4 };
                for (int i = 0; i < n; i++) { var b = r.ReadBytes(r.ReadInt32()); var own = Resources.Load<TextAsset>("Art/fabric_" + (i + 1)); /* перерисованный материал */ var t = Picture(own ? own.bytes : b, false, true); _all.SetPixels32(t.GetPixels32(), i, 0); UnityEngine.Object.Destroy(t); } _all.Apply(true, true);
            }
            Shader.SetGlobalTexture("_Tex", _all);
        }
        /// <summary>PNG или JPEG из памяти.</summary>
        public static Texture2D Picture(byte[] b, bool mips, bool keep = false) { var t = new Texture2D(2, 2, TextureFormat.RGBA32, mips, false) { wrapMode = TextureWrapMode.Clamp, filterMode = mips ? FilterMode.Trilinear : FilterMode.Bilinear }; ImageConversion.LoadImage(t, b, !keep); return t; }
    }
}
