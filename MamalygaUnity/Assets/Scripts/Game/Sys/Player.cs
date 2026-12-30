using System;
using System.Collections.Generic;
using Mamalyga.Core;
using UnityEngine;

namespace Mamalyga.Game
{
    /// <summary>Музыка с телефона игрока. Список даёт сам Android (MediaStore), играет системный проигрыватель — он понимает любые форматы. Файлы никуда не копируются и не отправляются.</summary>
    public static class OwnMusic
    {
        public struct Song { public string Title, By, Uri; }
        public enum St { Unknown, Asking, Denied, Empty, Ready, NoPhone }
        public static St State = St.Unknown; public static readonly List<Song> Songs = new List<Song>(); public static bool Ended; const float Volume = 0.42f;
#if UNITY_ANDROID && !UNITY_EDITOR
        static AndroidJavaObject _mp, _act; static bool _playing, _loud = true, _held; static float _poll, _askT; static Action _done; static volatile int _answer; // ответ системы приходит из чужого потока
        static AndroidJavaObject Act { get { if (_act == null) using (var u = new AndroidJavaClass("com.unity3d.player.UnityPlayer")) _act = u.GetStatic<AndroidJavaObject>("currentActivity"); return _act; } }
        static string Need { get { using (var v = new AndroidJavaClass("android.os.Build$VERSION")) return v.GetStatic<int>("SDK_INT") >= 33 ? "android.permission.READ_MEDIA_AUDIO" : "android.permission.READ_EXTERNAL_STORAGE"; } }
        /// <summary>Показать свои песни: при первом нажатии система спросит разрешение.</summary>
        public static void Ask(Action done)
        {
            if (UnityEngine.Android.Permission.HasUserAuthorizedPermission(Need)) { Scan(); done(); return; } if (State == St.Asking && Clock.UNow - _askT < 2) return;
            State = St.Asking; _askT = Clock.UNow; _done = done; _answer = 0; var cb = new UnityEngine.Android.PermissionCallbacks(); cb.PermissionGranted += _ => _answer = 1; cb.PermissionDenied += _ => _answer = 2; UnityEngine.Android.Permission.RequestUserPermission(Need, cb);
        }
        static void Scan()
        {
            Songs.Clear();
            try
            {
                using (var cr = Act.Call<AndroidJavaObject>("getContentResolver")) using (var m = new AndroidJavaClass("android.provider.MediaStore$Audio$Media")) using (var uri = m.GetStatic<AndroidJavaObject>("EXTERNAL_CONTENT_URI"))
                {
                    string root = uri.Call<string>("toString"); using (var c = cr.Call<AndroidJavaObject>("query", uri, new[] { "_id", "title", "artist" }, "is_music != 0 AND duration > 30000", new string[0], "date_added DESC"))
                        while (c != null && Songs.Count < 300 && c.Call<bool>("moveToNext")) { string by = c.Call<string>("getString", 2); Songs.Add(new Song { Uri = root + "/" + c.Call<long>("getLong", 0), Title = Playlist.Clean(c.Call<string>("getString", 1)), By = by == "<unknown>" ? "" : Playlist.Clean(by) }); }
                }
            }
            catch (Exception e) { Debug.LogWarning("own music: " + e.Message); } State = Songs.Count > 0 ? St.Ready : St.Empty;
        }
        public static bool Play(string uri)
        {
            Stop(); try { using (var u = new AndroidJavaClass("android.net.Uri")) using (var a = u.CallStatic<AndroidJavaObject>("parse", uri)) { _mp = new AndroidJavaObject("android.media.MediaPlayer"); _mp.Call("setDataSource", Act, a); _mp.Call("prepare"); _loud = true; _mp.Call("setVolume", Volume, Volume); _mp.Call("start"); _playing = true; _poll = 1; return true; } }
            catch (Exception e) { Debug.LogWarning("cannot play " + uri + ": " + e.Message); Stop(); return false; }
        }
        public static void Stop() { _playing = false; if (_mp == null) return; try { _mp.Call("release"); } catch (Exception) { } _mp.Dispose(); _mp = null; }
        /// <summary>Пауза игры, плеера и звонки: проигрыватель системный, сам он про игру не знает.</summary>
        public static void Tick(bool on, bool loud)
        {
            if (_answer != 0) { int a = _answer; _answer = 0; if (a == 1) Scan(); else State = St.Denied; _done?.Invoke(); _done = null; }
            if (_mp == null) return; on &= !_held; try { if (loud != _loud) { _loud = loud; float v = loud ? Volume : 0; _mp.Call("setVolume", v, v); } if (on != _playing) { _playing = on; _mp.Call(on ? "start" : "pause"); _poll = 1; } else if (on && (_poll -= Clock.Udt) < 0) { _poll = 0.5f; if (!_mp.Call<bool>("isPlaying")) Ended = true; } } catch (Exception) { Stop(); Ended = true; }
        }
        public static void Hold(bool h) { _held = h; if (h && _mp != null && _playing) { _playing = false; try { _mp.Call("pause"); } catch (Exception) { } } }
        /// <summary>Кнопка плеера для чужого приложения — как на наушниках: 85 пауза, 87 дальше, 88 назад.</summary>
        public static void Key(int code)
        {
            try { using (var am = Act.Call<AndroidJavaObject>("getSystemService", "audio")) for (int up = 0; up < 2; up++) using (var k = new AndroidJavaObject("android.view.KeyEvent", up, code)) am.Call("dispatchMediaKeyEvent", k); } catch (Exception e) { Debug.LogWarning("media key: " + e.Message); }
        }
#else
        public static void Ask(Action done) { State = St.NoPhone; done(); } public static bool Play(string uri) => false; public static void Stop() { } public static void Tick(bool on, bool loud) { } public static void Hold(bool h) { } public static void Key(int code) { }
#endif
    }

    /// <summary>Что играет в телефоне героя: радио района, свободные треки, чужой плеер или своя музыка.</summary>
    public static class Player
    {
        public struct Item { public string Id, Title, By; }
        static App _a; static SaveData S => _a.Save; public static bool On = true; public static readonly List<Item> Items = new List<Item>(); public static int Index { get; private set; } public static int FirstOwn => Playlist.All.Length + 2;
        public static void Init(App a) { _a = a; Fill(); if (!Sfx.Pick(S.track)) Set(Playlist.Radio); Find(); }
        /// <summary>Собрать список заново (язык сменился, нашлась музыка на телефоне).</summary>
        public static void Fill()
        {
            Items.Clear(); Items.Add(new Item { Id = Playlist.Radio, Title = Loc.T("Радио «Район»", "Hood Radio"), By = Loc.T("само знает, что включить", "knows what to play") }); foreach (var s in Playlist.All) Items.Add(new Item { Id = s.Id, Title = s.Title, By = s.Author });
            Items.Add(new Item { Id = Playlist.Other, Title = Loc.T("Другое приложение", "Another app"), By = Loc.T("включи музыку где угодно", "play music anywhere") }); foreach (var o in OwnMusic.Songs) Items.Add(new Item { Id = Playlist.Own + o.Uri, Title = o.Title, By = o.By }); Find();
        }
        static void Find() { Index = 0; for (int i = 0; i < Items.Count; i++) if (Items[i].Id == S.track) Index = i; if (Index == 0 && S.track.StartsWith(Playlist.Own, System.StringComparison.Ordinal)) { Items.Add(new Item { Id = S.track, Title = S.trackName, By = S.trackBy }); Index = Items.Count - 1; } }
        public static Item Now => Items[Mathf.Clamp(Index, 0, Items.Count - 1)]; public static bool Other => Now.Id == Playlist.Other;
        static void Set(string id) { S.track = id; Sfx.Pick(id); }
        public static bool Select(int i)
        {
            i = (i + Items.Count) % Items.Count; var it = Items[i]; On = true; if (!Sfx.Pick(it.Id)) { Set(Playlist.Radio); Find(); return false; } Index = i; S.track = it.Id; S.trackName = it.Title; S.trackBy = it.By; if (i > 0) _a.Give(Feat.Dj); if (it.Id.StartsWith(Playlist.Own, System.StringComparison.Ordinal)) _a.Give(Feat.OwnSong); _a.Saves.Save(); return true;
        }
        /// <summary>Дальше и назад. Если играет чужое приложение — нажимаем кнопки ему.</summary>
        public static void Step(int d) { if (Other) { OwnMusic.Key(d > 0 ? 87 : 88); return; } int from = Index; for (int k = 1; k < Items.Count; k++) { int i = (from + d * k + Items.Count * k) % Items.Count; if (Items[i].Id == Playlist.Other) continue; if (Select(i)) return; from = Index; } }
        public static void Toggle() { if (Other) OwnMusic.Key(85); else On = !On; }
        public static void Tick() { if (!OwnMusic.Ended) return; OwnMusic.Ended = false; if (Now.Id.StartsWith(Playlist.Own, System.StringComparison.Ordinal) && Select(Index + 1 < Items.Count ? Index + 1 : FirstOwn)) return; Step(1); } // свои песни идут по кругу
    }
}
