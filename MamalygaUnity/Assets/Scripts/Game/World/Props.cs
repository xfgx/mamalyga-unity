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
        public void Tick(float heroZ)
        {
            if (_picked >= 0) { _t += Clock.Dt; var p = _panel[1 - _picked]; float k = Mathf.Clamp01(_t / 0.55f); p.localRotation = Quaternion.Euler(-92 * k * k, 0, 0); return; }
            float near = Mathf.Clamp01(1 - (Item.Z - heroZ) / 26f), pulse = 1 + 0.045f * Sfx.Beat * near; for (int s = 0; s < 2; s++) { _title[s].tr.localPosition = new Vector3(0, 1.26f, -0.06f); _num[s].tr.localScale = new Vector3(pulse, pulse, 1) * (1 + 0.1f * near * Sfx.Beat); }
        }
    }

    /// <summary>Красный клиент с числом. Слабее героя — улетает, сильнее — отбирает.</summary>
    public sealed class RedView
    {
        public readonly LevelItem Item; public readonly Body Body; readonly Label _num; public bool Done; public bool Awake; Vector3 _v; float _t; public Vector3 Pos; readonly float _s; readonly GameObject _phone; int _shown = -1;
        public static readonly Color Red = Palette.Hex(0xD9283E);
        public RedView(Transform root, LevelItem it, int power)
        {
            Item = it; _s = it.Boss ? 2.1f : 1f + Mathf.Min(0.35f, it.N / 400f); Body = new Body(root, Red, 1); Body.Scale = _s; Pos = new Vector3(it.X, 0, it.Z); Body.tr.position = Pos; Body.tr.rotation = Quaternion.Euler(0, 180, 0); Body.Play(Clip.Stand, 0); Body.Time = it.Z;
            _num = new Label(root, it.N.ToString(), Pos, it.Boss ? 1.15f : 0.72f, Color.white, Palette.Hex(0x9E1329), 0.36f, false, 3); _phone = Kit.Obj("phone", Body.HandT(1), Phone(), Kit.Clay, new Vector3(0.09f, -0.09f, 0.05f)); _phone.transform.localScale = Vector3.one * 0.55f; Body.Tick(0.01f);
        }
        static Mesh _ph;
        /// <summary>Телефон со штрихкодом: экран смотрит на –Z.</summary>
        public static Mesh Phone()
        {
            if (_ph) return _ph; var m = new MeshB(); m.Box(Vector3.zero, new Vector3(0.30f, 0.58f, 0.045f), 0.022f, Palette.Hex(0x1A2238)); m.Glow = 1; m.Box(new Vector3(0, 0, -0.0235f), new Vector3(0.265f, 0.535f, 0.004f), 0, Color.white); float x = -0.095f; int[] w = { 2, 1, 3, 1, 1, 2, 1, 3, 2, 1, 2, 1 }; var ink = Palette.Hex(0x10141F);
            for (int i = 0; i < w.Length; i++) { float ww = w[i] * 0.0072f; if (x + ww > 0.1f) break; m.Box(new Vector3(x + ww * 0.5f, 0.02f, -0.0265f), new Vector3(ww, 0.20f, 0.003f), 0, ink); x += ww + 0.0085f; } m.Box(new Vector3(0, 0.235f, -0.0265f), new Vector3(0.08f, 0.018f, 0.003f), 0, ink); m.Box(new Vector3(0, -0.12f, -0.0265f), new Vector3(0.14f, 0.022f, 0.003f), 0, Palette.Hex(0x9AA6BD)); return _ph = m.ToMesh("phone");
        }
        public void Tick(float heroZ, float heroX, int power)
        {
            float d = Item.Z - heroZ; bool on = d < 72 && d > -14; if (Body.go.activeSelf != on) { Body.go.SetActive(on); _num.Active = on && !Done; } if (!on) return;
            float dt = Clock.Dt; _t += dt;
            if (Done) { _v.y -= 22 * dt; Pos += _v * dt; Body.FlipX -= 620 * dt; Body.tr.position = Pos; Body.Tick(dt); return; }
            if (!Awake && d < 24) { Awake = true; Body.Play(Item.Boss ? Clip.Stand : Clip.Cheer, 0.2f, 1.1f); Body.Punch(3); }
            if (Awake && !Item.Boss && d > 0.5f) { Pos.z -= 1.4f * dt; Pos.x = Mathf.MoveTowards(Pos.x, Mathf.Clamp(heroX, Item.X - 0.7f, Item.X + 0.7f), 0.7f * dt); }
            Item.Z = Pos.z; Body.tr.position = Pos; Body.tr.rotation = Quaternion.Euler(0, 180 + Mathf.Clamp((Pos.x - heroX) * 6, -30, 30), 0); Body.Tick(dt); _num.tr.position = Pos + new Vector3(0, 2.05f * _s + 0.1f * Mathf.Sin(_t * 5), 0);
            int win = power >= Item.N ? 1 : 0; if (win != _shown) { _shown = win; _num.Fill = win == 1 ? Color.white : Palette.Hex(0xFFE14A); }
        }
        public void Throw(float side) { Done = true; _num.Active = false; _v = new Vector3(side * Fx.R(3, 7), Fx.R(8, 11), Fx.R(16, 24)); Body.Play(Clip.Thrown, 0.05f); Body.Release(); if (Body.blob) Body.blob.SetActive(false); }
        public void PassThrough() { Done = true; _num.Active = false; _v = new Vector3(0, 0, -4); Body.Play(Clip.Cheer, 0.1f); Body.FlipX = 0; _v = new Vector3(Pos.x > 0 ? 5 : -5, 7, -2); }
    }

    /// <summary>Горка мамалыги с кубиком масла — золотой акцент на голубой дороге.</summary>
    public sealed class CoinView
    {
        static Mesh _m; public Vector3 Pos; public readonly GameObject go; public bool Taken; float _t; readonly float _ph;
        public static Mesh Mesh()
        {
            if (_m) return _m; var m = new MeshB(); var g = Palette.Hex(0xFFC21F); m.Lathe(Vector3.zero, new[] { new Vector2(0, 0.0f), new Vector2(0.30f, 0.01f), new Vector2(0.46f, 0.09f), new Vector2(0.46f, 0.09f), new Vector2(0.40f, 0.10f) }, Color.white, 16);
            m.Glow = 0.25f; m.Lathe(new Vector3(0, 0.07f, 0), new[] { new Vector2(0.39f, 0), new Vector2(0.36f, 0.12f), new Vector2(0.25f, 0.24f), new Vector2(0.12f, 0.30f), new Vector2(0, 0.31f) }, g, 16); m.At(new Vector3(0.02f, 0.40f, 0), Quaternion.Euler(6, 20, 8)); m.Box(Vector3.zero, new Vector3(0.16f, 0.09f, 0.16f), 0.025f, Palette.Hex(0xFFF6BE)); return _m = m.ToMesh("mamalyga");
        }
        public CoinView(Transform root, Vector3 p) { Pos = p; _ph = p.z * 0.3f; go = Kit.Obj("coin", root, Mesh(), Kit.Clay, p); }
        public void Tick(float heroZ)
        {
            if (Taken) { if (_t < 1) { _t += Clock.Dt * 6; float s = Mathf.Max(0, 1 - _t); go.transform.localScale = Vector3.one * s; go.transform.position += Vector3.up * (Clock.Dt * 7); if (_t >= 1) go.SetActive(false); } return; }
            float d = Pos.z - heroZ; bool on = d < 70 && d > -6; if (go.activeSelf != on) go.SetActive(on); if (!on) return; go.transform.SetPositionAndRotation(Pos + new Vector3(0, 0.16f + 0.10f * Mathf.Sin(Clock.Now * 4 + _ph), 0), Quaternion.Euler(0, Clock.Now * 110 + _ph * 50, 0));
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
