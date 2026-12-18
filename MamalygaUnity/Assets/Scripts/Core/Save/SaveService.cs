using System;
using System.IO;

namespace Mamalyga.Core
{
    public interface ISaveSerializer { string ToJson(SaveData d); SaveData FromJson(string json); }

    /// <summary>Атомарное сохранение: пишем во временный файл и подменяем основной. Сбой посередине оставляет прежнюю версию.</summary>
    public sealed class SaveService
    {
        readonly string _path; readonly ISaveSerializer _ser;
        public SaveData Data { get; private set; }
        public SaveService(string path, ISaveSerializer ser) { _path = path; _ser = ser; Load(); }

        public void Load()
        {
            Data = null;
            foreach (var p in new[] { _path, _path + ".bak" })
            {
                try { if (File.Exists(p)) { Data = _ser.FromJson(File.ReadAllText(p)); if (Data != null) break; } }
                catch (Exception) { Data = null; }
            }
            if (Data == null) Data = new SaveData();
            if (Data.ownedSkins == null || Data.ownedSkins.Count == 0) Data.ownedSkins = new System.Collections.Generic.List<string> { SkinCatalog.DefaultId };
        }

        public void Save()
        {
            var dir = Path.GetDirectoryName(_path);
            if (!string.IsNullOrEmpty(dir)) Directory.CreateDirectory(dir);
            string tmp = _path + ".tmp";
            File.WriteAllText(tmp, _ser.ToJson(Data));
            if (File.Exists(_path))
            {
                File.Copy(_path, _path + ".bak", true);
                File.Delete(_path);
            }
            File.Move(tmp, _path);
            if (!File.Exists(_path + ".bak")) File.Copy(_path, _path + ".bak", true);
        }
    }
}
