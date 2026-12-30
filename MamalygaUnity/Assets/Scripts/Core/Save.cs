using System;
using System.IO;

namespace Mamalyga.Core
{
    [Serializable]
    public sealed class SaveData
    {
        public int version = 2, coins, level = 1, powerLvl, incomeLvl, skin, skinsOwned = 1, seed = 1, runs, bestMult;
        public bool sound = true, haptics = true, calm;
        public bool Owns(int i) => (skinsOwned & (1 << i)) != 0;
        public int OwnedCount { get { int c = 0; for (int i = 0; i < SkinCatalog.All.Length; i++) if (Owns(i)) c++; return c; } }
        public void Fix()
        {
            coins = Math.Max(0, coins); level = Math.Max(1, level); powerLvl = Math.Max(0, powerLvl); incomeLvl = Math.Max(0, incomeLvl); skinsOwned |= 1;
            if (skin < 0 || skin >= SkinCatalog.All.Length || !Owns(skin)) skin = 0;
        }
    }

    public interface ISaveSerializer { string ToJson(SaveData d); SaveData FromJson(string json); }

    /// <summary>Атомарная запись с резервной копией: битый файл не обнуляет кошелёк.</summary>
    public sealed class SaveService
    {
        readonly string _path; readonly ISaveSerializer _s; public SaveData Data;
        public SaveService(string path, ISaveSerializer s) { _path = path; _s = s; Data = Read(path) ?? Read(path + ".bak") ?? new SaveData(); Data.Fix(); }
        SaveData Read(string p) { try { return File.Exists(p) ? _s.FromJson(File.ReadAllText(p)) : null; } catch { return null; } }
        public void Save()
        {
            try
            {
                string tmp = _path + ".tmp"; File.WriteAllText(tmp, _s.ToJson(Data));
                if (File.Exists(_path)) File.Copy(_path, _path + ".bak", true);
                File.Copy(tmp, _path, true); File.Delete(tmp);
            }
            catch (IOException) { } catch (UnauthorizedAccessException) { }
        }
    }

    public enum Hat { None, Crown, Cone, Chef, Cap, Corn, Antenna, Pigeon, Pot, Halo, Bucket, Party }
    public sealed class SkinDef { public string Name; public float R, G, B; public Hat Hat; }
    public static class SkinCatalog
    {
        static SkinDef S(string n, int rgb, Hat h) => new SkinDef { Name = n, R = (rgb >> 16 & 255) / 255f, G = (rgb >> 8 & 255) / 255f, B = (rgb & 255) / 255f, Hat = h };
        public static readonly SkinDef[] All =
        {
            S("Обычный", 0x12B4FF, Hat.None), S("Клиент", 0xE0283C, Hat.None), S("Мамалыга", 0xFFC62E, Hat.Pot), S("Голубь", 0x9AA7BC, Hat.Pigeon),
            S("Конус", 0xFF7A1F, Hat.Cone), S("Повар", 0xFFFFFF, Hat.Chef), S("С района", 0x3D4663, Hat.Cap), S("Кукуруза", 0xF7D838, Hat.Corn),
            S("Марсианин", 0x57D94B, Hat.Antenna), S("Царь", 0x8E4DFF, Hat.Crown), S("Святой", 0xFFF1C9, Hat.Halo), S("Ведро", 0x1FC7B6, Hat.Bucket),
            S("Именинник", 0xFF62B0, Hat.Party),
        };
        /// <summary>Случайный ещё не открытый скин или −1.</summary>
        public static int Roll(SaveData d, Rng r) { var l = new System.Collections.Generic.List<int>(); for (int i = 0; i < All.Length; i++) if (!d.Owns(i)) l.Add(i); return l.Count == 0 ? -1 : r.Pick(l); }
    }
}
