using System.Collections.Generic;
using Mamalyga.Core;
using UnityEngine;

namespace Mamalyga.Game
{
    /// <summary>Пара голубых ворот на тёмных стойках: крупное слово, под ним число.</summary>
    public sealed class GateView
    {
        public readonly LevelItem Item; public readonly Transform tr; readonly Transform[] _panel = new Transform[2]; readonly Label[] _title = new Label[2], _num = new Label[2]; int _picked = -1; float _t; public bool Passed; public bool Seen;
        const float PW = Track.W - 0.16f;
        public GateView(Transform root, LevelItem it)
        {
            Item = it; tr = new GameObject("gate").transform; tr.SetParent(root, false); tr.localPosition = new Vector3(0, 0, it.Z);
            var m = new MeshB(); var navy = Palette.Hex(0x22315F); for (int i = -1; i <= 1; i++) { m.Cyl(new Vector3(i * Track.W, 0, 0), new Vector3(i * Track.W, 2.62f, 0), 0.115f, 0.115f, 0.05f, navy, 14); m.Cyl(new Vector3(i * Track.W, 0, 0), new Vector3(i * Track.W, 0.12f, 0), 0.24f, 0.2f, 0.04f, navy, 14); }
            Kit.Obj("posts", tr, m.ToMesh("posts"), Kit.Clay);
            for (int s = 0; s < 2; s++)
            {
                var o = s == 0 ? it.L : it.R; float k = s == 0 ? -1 : 1; var g = new GameObject("panel").transform; g.SetParent(tr, false); g.localPosition = new Vector3(k * Track.W * 0.5f, 0.5f, 0); _panel[s] = g;
                var b = new MeshB(); Color top = Kit.Pal.Gate, bot = Kit.Pal.Gate; top.a = 0.80f; bot.a = 0.62f; float h = 1.95f, w = PW * 0.5f; b.Quad(new Vector3(-w, 0, 0), new Vector3(-w, h, 0), new Vector3(w, h, 0), new Vector3(w, 0, 0), bot, bot); for (int i = 0; i < 4; i++) b.C[i] = i == 1 || i == 2 ? top : bot;
                var hi = Color.white; hi.a = 0.55f; b.Quad(new Vector3(-w, h - 0.05f, -0.005f), new Vector3(-w, h, -0.005f), new Vector3(w, h, -0.005f), new Vector3(w, h - 0.05f, -0.005f), hi); Kit.Obj("glass", g, b.ToMesh("glass"), Kit.Flat, Vector3.zero, false);
                _title[s] = new Label(g, o.Def.Title, new Vector3(0, 1.26f, -0.06f), 0.74f, Palette.Hex(0xEAF6FF), Label.Blue, 0.36f, false, 2, PW - 0.35f); if (_title[s].Height > 1.25f) _title[s].tr.localScale = Vector3.one * (1.25f / _title[s].Height);
                bool bad = o.Def.Bad || (o.Def.Op == GateOp.Add && o.Value == 0); _num[s] = new Label(g, o.Label, new Vector3(0, 0.36f, -0.06f), 0.60f, bad ? Palette.Hex(0xFFD0D6) : Color.white, bad ? Palette.Hex(0xC2334C) : Palette.Hex(0x0E7C9E), 0.32f, false, 2);
            }
        }
        /// <summary>Герой прошёл: выбранная панель лопается, вторая обижается и падает.</summary>
        public void Pick(int side) { Passed = true; _picked = side; _t = 0; var c = Kit.Pal.Gate; Fx.Shards(tr.position + new Vector3(side == 0 ? -Track.W * 0.5f : Track.W * 0.5f, 1.5f, 0), 3, 1.8f, c, 22); _panel[side].gameObject.SetActive(false); }
        public void Miss() { Passed = true; }
        /// <summary>В меню ворот не видно: слова торчали бы из-за головы героя. На старте вырастают из дороги.</summary>
        public void Rise(float k) { if (tr.gameObject.activeSelf != k > 0) tr.gameObject.SetActive(k > 0); tr.localScale = new Vector3(1, Mathf.Max(0.01f, Ease.Back(k)), 1); }
        public void Tick(float heroZ)
        {
            if (_picked >= 0) { _t += Clock.Dt; var p = _panel[1 - _picked]; float k = Mathf.Clamp01(_t / 0.55f); p.localRotation = Quaternion.Euler(-92 * k * k, 0, 0); return; }
            float near = Mathf.Clamp01(1 - (Item.Z - heroZ) / 26f), pulse = 1 + 0.045f * Sfx.Beat * near; for (int s = 0; s < 2; s++) { _title[s].tr.localPosition = new Vector3(0, 1.26f, -0.06f); _num[s].tr.localScale = new Vector3(pulse, pulse, 1) * (1 + 0.1f * near * Sfx.Beat); }
        }
    }

    /// <summary>Красный клиент с числом. Слабее героя — улетает, сильнее — отбирает.</summary>
    public sealed class RedView
    {
        public readonly LevelItem Item; public readonly Body Body; readonly Label _num; public bool Done; public bool Awake; Vector3 _v; float _t; public Vector3 Pos; readonly float _s; readonly GameObject _phone; int _shown = -1; public bool Dancing; readonly Label _name;
        public static readonly Color Red = Palette.Hex(0xD9283E);
        static string[] Bosses => Loc.A("НАЧАЛЬНИК|СОСЕД СВЕРХУ|КЛИЕНТ ГОДА|ТАМАДА|ОХРАННИК|БЫВШИЙ КУРЬЕР|ТРЕНЕР|УПРАВДОМ|ДИДЖЕЙ|РЕВИЗОР", "THE BOSS|UPSTAIRS NEIGHBOUR|CLIENT OF THE YEAR|PARTY HOST|SECURITY|EX-COURIER|THE COACH|LANDLORD|THE DJ|THE AUDITOR");
        static readonly Hat[][] Wardrobe = { new[] { Hat.Cap, Hat.None, Hat.None }, new[] { Hat.Ushanka, Hat.Scarf, Hat.Bucket }, new[] { Hat.Cone, Hat.Cone, Hat.Bucket }, new[] { Hat.Party, Hat.Party, Hat.Shades }, new[] { Hat.Chef, Hat.Scarf, Hat.Box }, new[] { Hat.Shades, Hat.Shades, Hat.Crown }, new[] { Hat.Antenna, Hat.Antenna, Hat.Bucket } };
        public RedView(Transform root, LevelItem it, int power, LevelPlan plan, Rng r)
        {
            Item = it; _s = it.Boss ? 2.1f : (1f + Mathf.Min(0.35f, it.N / 400f)) * (plan.Law == Law.Tiny ? 0.62f : plan.Law == Law.Giants ? 1.45f : 1); Body = new Body(root, Red, 1); Body.Scale = _s; Pos = new Vector3(it.X, 0, it.Z); Body.tr.position = Pos; Body.tr.rotation = Quaternion.Euler(0, 180, 0); Body.Play(Clip.Stand, 0); Body.Time = it.Z;
            _num = new Label(root, it.N.ToString(), Pos, it.Boss ? 1.15f : 0.72f, Color.white, Palette.Hex(0x9E1329), 0.36f, false, 3); _phone = Kit.Obj("phone", Body.HandT(1), Phone(), Kit.Clay, new Vector3(0.09f, -0.09f, 0.05f)); _phone.transform.localScale = Vector3.one * 0.55f; Kit.Obj("face", Body.HeadT, Face.Plain(it.Boss ? 0 : r.Int(0, 3)), Kit.Clay, Vector3.zero, false); var hat = plan.Law == Law.Pigeons ? Hat.Pigeon : it.Boss || r.Chance(0.55f) ? r.Pick(Wardrobe[(int)plan.District]) : Hat.None; if (hat != Hat.None) Hats.Make(Body, hat); if (plan.Law == Law.BigHeads) Body.MutGoal[0] = 1.7f; Dancing = plan.Law == Law.Disco && !it.Boss; Pos.y = 0;
            if (it.Boss) { Body.MutGoal[3] = 1.35f; _name = new Label(root, r.Pick(Bosses), Pos, 0.62f, Palette.Hex(0xFFE14A), Palette.Hex(0x9E1329), 0.36f, false, 3, 5); } Body.Tick(0.01f);
        }
        static Mesh _ph;
        /// <summary>Телефон со штрихкодом: экран смотрит на –Z.</summary>
        static Mesh _mus; /// <summary>Телефон героя: на экране плеер.</summary>
        public static Mesh Player() { if (_mus) return _mus; var m = new MeshB(); m.Box(Vector3.zero, new Vector3(0.32f, 0.60f, 0.05f), 0.024f, Palette.Hex(0x3A2A8C)); m.Box(new Vector3(0.075f, 0.205f, 0.026f), new Vector3(0.13f, 0.13f, 0.012f), 0.004f, Palette.Hex(0x141A2E)); for (int s = -1; s <= 1; s += 2) m.Ball(new Vector3(0.075f, 0.205f + s * 0.031f, 0.034f), new Vector3(0.024f, 0.024f, 0.010f), Palette.Hex(0xB9D8FF), 10); m.Ball(new Vector3(0, -0.03f, 0.026f), new Vector3(0.055f, 0.055f, 0.006f), Palette.Hex(0xFFC62E), 14); m.Glow = 1; m.Box(new Vector3(0, 0, -0.026f), new Vector3(0.28f, 0.55f, 0.004f), 0, Palette.Hex(0x4B2FC9)); m.Box(new Vector3(0, 0.12f, -0.029f), new Vector3(0.18f, 0.18f, 0.004f), 0, Palette.Hex(0xFFC62E)); m.Box(new Vector3(0, -0.05f, -0.029f), new Vector3(0.20f, 0.03f, 0.004f), 0, Color.white); m.Box(new Vector3(0, -0.16f, -0.029f), new Vector3(0.09f, 0.09f, 0.004f), 0, Palette.Hex(0xFF4F9A)); for (int s = -1; s <= 1; s += 2) m.Box(new Vector3(s * 0.09f, -0.16f, -0.029f), new Vector3(0.05f, 0.05f, 0.004f), 0, Palette.Hex(0xB9AEF0)); return _mus = m.ToMesh("player"); }
        public static Mesh Phone()
        {
            if (_ph) return _ph; var m = new MeshB(); m.Box(Vector3.zero, new Vector3(0.30f, 0.58f, 0.045f), 0.022f, Palette.Hex(0x1A2238)); m.Glow = 1; m.Box(new Vector3(0, 0, -0.0235f), new Vector3(0.265f, 0.535f, 0.004f), 0, Color.white); float x = -0.095f; int[] w = { 2, 1, 3, 1, 1, 2, 1, 3, 2, 1, 2, 1 }; var ink = Palette.Hex(0x10141F);
            for (int i = 0; i < w.Length; i++) { float ww = w[i] * 0.0072f; if (x + ww > 0.1f) break; m.Box(new Vector3(x + ww * 0.5f, 0.02f, -0.0265f), new Vector3(ww, 0.20f, 0.003f), 0, ink); x += ww + 0.0085f; } m.Box(new Vector3(0, 0.235f, -0.0265f), new Vector3(0.08f, 0.018f, 0.003f), 0, ink); m.Box(new Vector3(0, -0.12f, -0.0265f), new Vector3(0.14f, 0.022f, 0.003f), 0, Palette.Hex(0x9AA6BD)); return _ph = m.ToMesh("phone");
        }
        public bool Over, Hidden; bool _dn; public bool InDance => _dn && !Item.Boss;
        public void Tick(float heroZ, float heroX, int power, bool calm, bool dance)
        {
            float d = Item.Z - heroZ; bool on = !Hidden && d < 72 && d > -14; if (Body.go.activeSelf != on) { Body.go.SetActive(on); _num.Active = on && !Done; if (_name != null) _name.Active = on && !Done; } if (!on) return;
            float dt = Clock.Dt; _t += dt; bool dn = (Dancing || dance) && !Item.Boss; if (_dn && !dn) Body.Play(Clip.Cheer, 0.2f, 1.1f); _dn = dn;
            if (Done) { _v.y -= 22 * dt; Pos += _v * dt; Body.FlipX -= 620 * dt; Body.tr.position = Pos; Body.Tick(dt); return; }
            if (!Awake && d < 24) { Awake = true; Body.Play(Item.Boss ? Clip.Stand : Clip.Cheer, 0.2f, 1.1f); Body.Punch(3); if (Item.Boss) Sfx.Play("horn", 0.5f, 0.7f); } if (dn && !Done) { Body.Play(Item.N % 3 == 0 ? Clip.Floss : Item.N % 3 == 1 ? Clip.Twist : Clip.Kazachok, 0.2f); Body.Time = Sfx.BeatTime * 0.5f; }
            if (Awake && !Item.Boss && !dn && !calm && d > 0.5f) { Pos.z -= 1.4f * dt; Pos.x = Mathf.MoveTowards(Pos.x, Mathf.Clamp(heroX, Item.X - 0.7f, Item.X + 0.7f), 0.7f * dt); }
            Item.Z = Pos.z; Body.tr.position = Pos; Body.tr.rotation = Quaternion.Euler(0, 180 + Mathf.Clamp((Pos.x - heroX) * 6, -30, 30), 0); Body.Tick(dt); _num.tr.position = Pos + new Vector3(0, 2.05f * _s + 0.1f * Mathf.Sin(_t * 5), 0);
            if (_name != null) _name.tr.position = Pos + new Vector3(0, 2.75f * _s, 0); int win = power >= Item.N || dn ? 1 : 0; if (win != _shown) { _shown = win; _num.Fill = win == 1 ? Color.white : Palette.Hex(0xFFE14A); }
        }
        public void Throw(float side) { Done = true; _num.Active = false; if (_name != null) _name.Active = false; _v = new Vector3(side * Fx.R(3, 7), Fx.R(8, 11), Fx.R(16, 24)); Body.Play(Clip.Thrown, 0.05f); Body.Release(); if (Body.blob) Body.blob.SetActive(false); }
        public void PassThrough() { Done = true; _num.Active = false; if (_name != null) _name.Active = false; _v = new Vector3(0, 0, -4); Body.Play(Clip.Cheer, 0.1f); Body.FlipX = 0; _v = new Vector3(Pos.x > 0 ? 5 : -5, 7, -2); }
    }

    /// <summary>Мамалыга на тарелочке — золотой акцент на дороге. Одна сетка на все.</summary>
    public sealed class CoinView
    {
        public Vector3 Pos; public readonly GameObject go; public bool Taken, Pulled; float _t; readonly float _ph; public float Vy; public bool Falling;
        public CoinView(Transform root, Vector3 p, float scale = 1) { Pos = p; _ph = p.z * 0.3f; _s = scale; go = Kit.Obj("coin", root, Dish.Coin, Kit.Clay, p); go.transform.localScale = Vector3.one * _s; } readonly float _s;
        public static IEnumerable<Vector3> Lay(LevelItem it, float g)
        {
            for (int i = 0; i < it.N; i++) switch (it.Pat)
                {
                    case CoinPat.Arc: { float f = (i + 1) / (it.N + 1f), T = LevelGenerator.PadAir; yield return new Vector3(it.X, g * T * T * 0.5f * f * (1 - f), it.Z + LevelGenerator.Speed * T * f); break; }
                    case CoinPat.Wave: yield return new Vector3(it.X + it.Amp * Mathf.Sin(i * 0.62f), 0, it.Z + i * 1.75f); break; case CoinPat.Diag: yield return new Vector3(it.X + it.Amp * i / Mathf.Max(1, it.N - 1), 0, it.Z + i * 1.75f); break; default: yield return new Vector3(it.X, 0, it.Z + i * 1.75f); break;
                }
        }
        public void Tick(float heroZ)
        {
            if (Taken) { if (_t < 1) { _t += Clock.Dt * 6; float s = Mathf.Max(0, 1 - _t) * _s; go.transform.localScale = Vector3.one * s; go.transform.position += Vector3.up * (Clock.Dt * 7); if (_t >= 1) go.SetActive(false); } return; }
            float d = Pos.z - heroZ; bool on = d < 70 && d > -8; if (go.activeSelf != on) go.SetActive(on); if (!on) return; if (Falling) { Vy -= 14 * Clock.Dt; Pos.y += Vy * Clock.Dt; if (Pos.y < 0) { Pos.y = 0; Vy = -Vy * 0.42f; if (Vy < 1) Falling = false; } } go.transform.SetPositionAndRotation(Pos + new Vector3(0, 0.18f + 0.10f * Mathf.Sin(Clock.Now * 4 + _ph), 0), Quaternion.Euler(-24, Clock.Now * 110 + _ph * 50, 0));
        }
    }

    /// <summary>Крутилка с боксёрскими перчатками.</summary>
    public sealed class SpinnerView
    {
        public readonly LevelItem Item; readonly Transform _bar; float _a; public float Cool; public const float R = 2.5f;
        public SpinnerView(Transform root, LevelItem it)
        {
            Item = it; var m = new MeshB(); m.Cyl(Vector3.zero, new Vector3(0, 1.15f, 0), 0.34f, 0.22f, 0.06f, Kit.Tone(0.95f)); m.Cyl(new Vector3(0, 0, 0), new Vector3(0, 0.16f, 0), 0.62f, 0.54f, 0.05f, Kit.Tone(0.62f)); Kit.Obj("spin-base", root, m.ToMesh("spin-base"), Kit.Clay, new Vector3(it.X, 0, it.Z));
            var b = new MeshB(); b.Cyl(new Vector3(-R + 0.3f, 0, 0), new Vector3(R - 0.3f, 0, 0), 0.10f, 0.10f, 0.03f, Palette.Hex(0x22315F), 10); b.Ball(Vector3.zero, 0.26f, Palette.Hex(0x22315F), 12);
            for (int s = -1; s <= 1; s += 2) { var c = RedView.Red; b.Ball(new Vector3(s * R, 0.02f, 0), new Vector3(0.36f, 0.32f, 0.36f), c, 14); b.Ball(new Vector3(s * (R - 0.02f), 0.10f, -s * 0.30f), new Vector3(0.17f, 0.15f, 0.14f), c, 10); b.Cyl(new Vector3(s * (R - 0.52f), 0, 0), new Vector3(s * (R - 0.24f), 0, 0), 0.22f, 0.26f, 0.04f, Color.white, 12); }
            _bar = Kit.Obj("spin-bar", root, b.ToMesh("spin-bar"), Kit.Clay, new Vector3(it.X, 1.0f, it.Z)).transform; _a = it.Z * 40;
        }
        public void Tick() { _a += 118 * Clock.Dt; Cool -= Clock.Dt; _bar.localRotation = Quaternion.Euler(0, _a, 0); }
        public bool Hits(float x, float z)
        {
            if (Cool > 0) return false; float r = -_a * Mathf.Deg2Rad; var d = new Vector2(Mathf.Cos(r), Mathf.Sin(r)); var p = new Vector2(x - Item.X, z - Item.Z); if (p.sqrMagnitude > 9.5f) return false; float t = Mathf.Clamp(Vector2.Dot(p, d), -R - 0.2f, R + 0.2f); return (p - d * t).magnitude < 0.46f || p.magnitude < 0.55f;
        }
    }
}
