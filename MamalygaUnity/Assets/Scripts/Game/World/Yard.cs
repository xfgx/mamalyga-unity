using System.Collections.Generic;
using Mamalyga.Core;
using UnityEngine;

namespace Mamalyga.Game
{
    /// <summary>Двор под дорогой: животные, машины с сигнализацией, голуби, мяч, памятник мамалыге и батуты обратно наверх. Ничего из этого не обязательно.</summary>
    public sealed class Yard
    {
        enum K { Beast, Car, Dog, Birds, Ball, Statue, Tramp }
        sealed class Toy { public K Kind; public Transform tr; public Vector3 p, v; public float r, t, cool, yaw; public string snd; public bool done, on = true; public Transform[] kids; public Vector3[] kv; }
        readonly Round _g; readonly Transform _root; readonly List<Toy> _toys = new List<Toy>(); Toy _pet; readonly Rng _r;
        public IEnumerable<Vector3> Tramps { get { foreach (var t in _toys) if (t.Kind == K.Tramp) yield return t.p; } }
        static readonly string[][] Who = { new[] { "dog", "car", "van", "dog", "car" }, new[] { "cow", "pig", "sheep", "cow", "dog" }, new[] { "van", "car", "dog", "van", "pig" }, new[] { "llama", "horse", "dog", "llama", "sheep" }, new[] { "pig", "sheep", "van", "dog", "cow" }, new[] { "cop", "car", "dog", "car", "llama" }, new[] { "cow", "llama", "cow", "pig", "dog" } };

        public Yard(Round g)
        {
            _g = g; _root = new GameObject("yard").transform; _root.SetParent(g.Root, false); _r = new Rng(g.Plan.Seed * 5 + g.Plan.Number * 31); var who = Who[(int)g.Plan.District]; float L = g.Plan.Length;
            foreach (var i in g.Plan.Items) if (i.Kind == ItemKind.Bridge) Tramp(0, i.Z + i.Len - 2.4f); foreach (var e in g.Track.Exits) { Tramp(e.Side * 5.25f, e.Z + 27); Tramp(e.Side * 7.5f, e.Z + 68); }
            for (int s = -1; s <= 1; s += 2) for (float z = 6; z < L - 6; z += 40) { bool ok = true; foreach (var e in g.Track.Exits) if (e.Side == s && z > e.Z - 9 && z < e.Z + 75) ok = false; if (ok) Tramp(s * 7.5f, z); }
            for (float z = -4; z < L + 6; z += 13) if (Spot(z, 1.9f, 9.2f, 23, out var p)) { string n = _r.Pick(who); bool car = n == "car" || n == "van" || n == "cop"; var t = new Toy { Kind = car ? K.Car : n == "dog" ? K.Dog : K.Beast, p = p, r = car ? 2.0f : n == "dog" ? 0.9f : 1.25f, snd = n, yaw = _r.Range(0, 360) }; float sc = n == "dog" ? 1.25f : 1; t.tr = Models.Put(n, _root, p, t.yaw, sc).transform; if (g.Plan.District == District.Space && !car) Helmet(t.tr, n); _toys.Add(t); if (car) g.Track.Solids.Add(new Track.Solid { X = p.x, Z = p.z, W = 1.35f, D = 1.35f }); }
            for (int i = 0; i < 3; i++) if (Spot(_r.Range(10, L - 20), 2, 9, 20, out var p)) { var t = new Toy { Kind = K.Birds, p = p, r = 3.6f, tr = new GameObject("birds").transform }; t.tr.SetParent(_root, false); t.tr.localPosition = p; t.kids = new Transform[7]; t.kv = new Vector3[7]; for (int k = 0; k < 7; k++) { t.kids[k] = Kit.Obj("bird", t.tr, Hats.PigeonMesh(), Kit.Clay, new Vector3(_r.Range(-1.6f, 1.6f), 0, _r.Range(-1.3f, 1.3f))).transform; t.kids[k].localScale = Vector3.one * 1.5f; t.kids[k].localRotation = Quaternion.Euler(0, _r.Range(0, 360), 0); } _toys.Add(t); }
            if (Spot(_r.Range(20, L * 0.6f), 1.5f, 8.8f, 13, out var b)) { var t = new Toy { Kind = K.Ball, p = b + Vector3.up * 0.42f, r = 0.8f, tr = Kit.Obj("ball", _root, Ball.Model, Kit.Clay, b).transform }; t.tr.localScale = Vector3.one * 0.42f; _toys.Add(t); }
            if (Spot(_r.Range(30, L - 30), 2.6f, 11, 20, out var q)) // памятник мамалыге
            {
                var t = new Toy { Kind = K.Statue, p = q, r = 2.5f }; var m = new MeshB(); m.Box(new Vector3(0, 0.2f, 0), new Vector3(3.2f, 0.4f, 3.2f), 0.08f, Kit.Tone(0.98f)); m.Box(new Vector3(0, 1.1f, 0), new Vector3(1.7f, 1.5f, 1.7f), 0.08f, Kit.Tone(0.88f)); m.Box(new Vector3(0, 1.95f, 0), new Vector3(2.1f, 0.22f, 2.1f), 0.06f, Kit.Tone(1)); t.tr = Kit.Obj("statue", _root, m.ToMesh("statue"), Kit.Clay, q).transform; var d = Kit.Obj("dish", t.tr, Dish.Whole, Kit.Clay, new Vector3(0, 2.9f, 0)); d.transform.localRotation = Quaternion.Euler(-62, 0, 0); d.transform.localScale = Vector3.one * 1.05f; new Label(t.tr, Loc.T("МАМАЛЫГА\nот благодарных жильцов", "MAMALYGA\nfrom grateful residents"), new Vector3(0, 1.1f, -0.88f), 0.23f, Palette.Hex(0xFFE14A), Palette.Hex(0x22315F), 0.3f, false, 1, 1.6f); _toys.Add(t); g.Track.Solids.Add(new Track.Solid { X = q.x, Z = q.z, W = 1.6f, D = 1.6f });
                for (int k = 0; k < 9; k++) { float a = k * 40 * Mathf.Deg2Rad; g.AddCoin(q + new Vector3(Mathf.Cos(a) * 3.1f, 0, Mathf.Sin(a) * 3.1f)); }
            }
            for (float z = 12; z < L - 20; z += 31) if (Spot(z, 1.2f, 9, 18, out var c)) for (int k = 0; k < 5; k++) if (g.Track.Free(c.x, c.z + k * 1.6f, 0.3f) || k < 2) g.AddCoin(c + new Vector3(0, 0, k * 1.6f)); // дорожки мамалыги во дворе
        }
        void Helmet(Transform t, string n) { var m = new MeshB(); var c = Color.white; c.a = 0.28f; m.Ball(Vector3.zero, 0.42f, c, 14); var b = Models.Get(n).bounds; Kit.Obj("helmet", t, m.ToMesh("helmet"), Kit.Flat, new Vector3(0, b.center.y + b.size.y * 0.36f, b.center.z + b.size.z * 0.36f), false); }
        bool Spot(float z0, float rad, float x0, float x1, out Vector3 p) { p = Vector3.zero; for (int i = 0; i < 7; i++) { float x = _r.Sign * _r.Range(x0, x1), z = z0 + _r.Range(0, 12); if (!_g.Track.Free(x, z, rad)) continue; _g.Track.Take(x, z, rad); p = new Vector3(x, Track.GY, z); return true; } return false; }
        void Tramp(float x, float z)
        {
            var t = new Toy { Kind = K.Tramp, p = new Vector3(x, Track.GY, z), r = 1.35f }; t.tr = new GameObject("tramp").transform; t.tr.SetParent(_root, false); t.tr.localPosition = t.p; t.tr.localScale = Vector3.one * 1.3f; Kit.Obj("frame", t.tr, Pad.Frame, Kit.Clay); t.kids = new[] { Kit.Obj("net", t.tr, Pad.Net, Kit.Clay, new Vector3(0, 0.28f, 0)).transform, null };
            var m = new MeshB(); m.Glow = 0.8f; for (int s = -1; s <= 1; s += 2) m.At(new Vector3(s * 0.26f, 0, 0), Quaternion.Euler(0, 0, s * 45)).Box(Vector3.zero, new Vector3(0.86f, 0.24f, 0.2f), 0.08f, Palette.Hex(0xFFE14A)); t.kids[1] = Kit.Obj("arrow", t.tr, m.ToMesh("arrow"), Kit.Clay, new Vector3(0, 2.2f, 0)).transform; _toys.Add(t);
        }

        public void Tick()
        {
            float dt = Clock.Dt; var h = new Vector3(_g.X, _g.Y, _g.Z); bool roam = _g.State == Mode.Roam, low = _g.Y < Track.GY + 1.4f; foreach (var t in _toys)
            {
                float dz = t.p.z - _g.Z; bool on = dz < 66 && dz > -22; if (on != t.on) { t.on = on; t.tr.gameObject.SetActive(on || t == _pet); } if (!on && t != _pet) continue; t.cool -= dt; t.t += dt; float dx = t.p.x - h.x, d = Mathf.Sqrt(dx * dx + dz * dz); bool hit = roam && low && d < t.r + 0.35f && t.cool <= 0;
                switch (t.Kind)
                {
                    case K.Tramp: { float bk = Mathf.Repeat(Clock.Now * 1.5f, 1); t.kids[1].localPosition = new Vector3(0, 1.7f + 0.9f * bk, 0); float s = Mathf.Sin(bk * Mathf.PI); t.kids[1].localScale = new Vector3(s, s, s); t.kids[0].localPosition = new Vector3(0, 0.28f - Mathf.Max(0, t.cool) * 0.25f * Mathf.Abs(Mathf.Sin(t.cool * 18)), 0); if (hit) { t.cool = 1; _g.UseTramp(t.p); } break; }
                    case K.Beast: { t.yaw += 14 * Mathf.Sin(t.t * 0.5f + t.p.x) * dt; float hop = Mathf.Max(0, t.cool - 0.4f); t.tr.position = t.p + Vector3.up * (Mathf.Abs(Mathf.Sin(hop * 9)) * 0.8f * Mathf.Min(1, hop * 2) + 0.03f * Mathf.Abs(Mathf.Sin(t.t * 2))); t.tr.rotation = Quaternion.Euler(0, t.yaw + (hop > 0 ? hop * 500 : 0), 3 * Mathf.Sin(t.t * 2)); if (hit) { t.cool = 1.4f; Sfx.Play("moo", 0.9f, t.snd == "cow" ? 1 : t.snd == "pig" ? 1.7f : 1.35f); _g.Hud.Say("toy", 1); Fx.Text(t.p + Vector3.up * 2.4f, t.snd == "pig" ? Loc.T("ХРЮ", "OINK") : t.snd == "sheep" ? Loc.T("БЕ", "BAA") : t.snd == "llama" ? Loc.T("ПФУ", "PTOO") : Loc.T("МУ", "MOO"), Color.white, 0.9f, 0.9f); _g.App.Give(Feat.Cow); if (!t.done) { t.done = true; _g.AddCoins(2); Sfx.Coin(); } Haptics.Light(); _g.PushBack(dx, dz); } break; }
                    case K.Car: { float al = t.cool - 0.2f; t.tr.position = t.p + new Vector3(al > 0 ? Mathf.Sin(t.t * 60) * 0.03f : 0, al > 0 ? Mathf.Abs(Mathf.Sin(t.t * 11)) * 0.10f : 0, 0); if (roam && low && d < 2.35f && t.cool <= 0) { t.cool = 2.6f; Sfx.Play("alarm", 0.7f); _g.Hud.Say("car", 1); _g.App.Give(Feat.Car); Fx.Text(t.p + Vector3.up * 2.2f, Loc.T("ВИУ-ВИУ", "WEE-WOO"), Palette.Hex(0xFFE14A), 0.9f, 1.4f); Haptics.Medium(); } break; }
                    case K.Dog: Dog(t, h, dt, hit); break;
                    case K.Birds: { if (!t.done && roam && d < t.r) { t.done = true; t.t = 0; Sfx.Play("coo", 0.8f); Sfx.Play("whoosh", 0.6f, 1.3f); _g.App.Give(Feat.Flock); for (int k = 0; k < t.kids.Length; k++) { var o = t.kids[k].localPosition; t.kv[k] = new Vector3(o.x * 1.6f - dx * 0.6f + Fx.R(-1, 1), Fx.R(4, 7), o.z * 1.2f + Fx.R(1, 5)); } } for (int k = 0; k < t.kids.Length; k++) { var b = t.kids[k]; if (t.done) { if (t.t > 4) { if (b.gameObject.activeSelf) b.gameObject.SetActive(false); continue; } b.localPosition += t.kv[k] * dt; b.localRotation = Quaternion.LookRotation(new Vector3(t.kv[k].x, 0, t.kv[k].z)) * Quaternion.Euler(-20, 0, 40 * Mathf.Sin(t.t * 34 + k)); } else b.localRotation = Quaternion.Euler(Mathf.Max(0, Mathf.Sin(t.t * 5 + k * 2)) * 34, b.localEulerAngles.y, 0); } break; }
                    case K.Ball: { if (roam && low && d < 0.85f && t.cool <= 0) { t.cool = 0.3f; var n = new Vector3(dx, 0, dz).normalized; t.v = n * (6 + _g.Speed) + Vector3.up * 5; Sfx.Play("boing", 0.7f, 1.2f); _g.Hero.Punch(2); } t.v.y -= 22 * dt; t.p += t.v * dt; if (t.p.y < Track.GY + 0.42f) { t.p.y = Track.GY + 0.42f; t.v.y = -t.v.y * 0.5f; t.v.x *= 1 - 0.8f * dt; t.v.z *= 1 - 0.8f * dt; } float bx = t.p.x, bz = t.p.z; _g.Track.Push(ref bx, ref bz, 0.42f); if (Mathf.Abs(bx - t.p.x) > 0.001f) t.v.x *= -0.6f; if (Mathf.Abs(bz - t.p.z) > 0.001f) t.v.z *= -0.6f; t.p.x = bx; t.p.z = bz; t.tr.position = t.p; t.tr.Rotate(new Vector3(t.v.z, 0, -t.v.x) * (57.3f * dt / 0.42f), UnityEngine.Space.World); break; }
                    case K.Statue: if (!t.done && roam && d < 3.0f) { t.done = true; _g.AddCoins(10); _g.App.Give(Feat.Statue); Sfx.Play("win", 0.6f); Fx.Confetti(t.p + Vector3.up * 3, 50, 7); Fx.Text(t.p + Vector3.up * 4.4f, "+10 " + Loc.Mama, Ui.Gold, 1, 1.2f); _g.Hero.Play(Clip.Salute, 0.15f); _g.Hero.Feel(Mood.Happy, 2); } break;
                }
            }
        }
        /// <summary>Собака увязывается за героем и бежит с ним по дороге до конца уровня.</summary>
        void Dog(Toy t, Vector3 h, float dt, bool hit)
        {
            if (hit && _pet != t) { _pet = t; t.cool = 1; Sfx.Play("bark", 0.9f); _g.Hud.Say("dog", 2); _g.App.Give(Feat.Dog); Fx.Text(t.p + Vector3.up * 1.6f, Loc.T("ГАВ!", "WOOF!"), Color.white, 0.8f, 0.9f); } if (_pet != t) { t.yaw += 60 * dt * Mathf.Sin(t.t); t.tr.rotation = Quaternion.Euler(0, t.yaw, 0); return; }
            bool can = _g.State == Mode.Run || _g.State == Mode.Roam; if (!can) return; float gy = _g.State == Mode.Run ? 0 : Track.GY; var goal = new Vector3(h.x + (h.x > 0 ? -1.3f : 1.3f), gy, h.z - 1.1f); var to = goal - t.p; to.y = 0; if (Mathf.Abs(t.p.y - gy) > 0.5f || to.magnitude > 24) { t.p = goal; Fx.Dust(goal, 6, 2); } float sp = Mathf.Min(to.magnitude * 5, 19); if (to.magnitude > 0.25f) { t.p += to.normalized * (sp * dt); t.yaw = Mathf.LerpAngle(t.yaw, Mathf.Atan2(to.x, to.z) * Mathf.Rad2Deg, Ease.K(10, dt)); } t.p.y = gy; t.tr.position = t.p + Vector3.up * (Mathf.Abs(Mathf.Sin(t.t * 13)) * 0.22f * Mathf.Min(1, sp / 5)); t.tr.rotation = Quaternion.Euler(Mathf.Sin(t.t * 13) * 8 * Mathf.Min(1, sp / 5), t.yaw, 0); if (t.cool < -7) { t.cool = 0; Sfx.Play("bark", 0.35f, 1.1f); }
        }
    }
}
