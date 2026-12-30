using System.Collections;
using Mamalyga.Core;
using UnityEngine;

namespace Mamalyga.Game
{
    /// <summary>Финиш: пушка или волшебный пендель гигантским кроссовком. Попал тапом в зелёное — полетел дальше, тапаешь в полёте — крутишь сальто и летишь ещё дальше.</summary>
    public sealed class Cannon
    {
        readonly Round _g; public readonly Vector3 Base; readonly Transform _barrel; readonly Body[] _pins = new Body[8]; readonly Vector3[] _pv = new Vector3[8]; readonly bool[] _hit = new bool[8]; readonly MeshRenderer[] _zone = new MeshRenderer[Finish.Zones]; float _tilt = 12, _tiltGoal = 12, _kick; public float Needle; public bool Aiming; public int Flips; public float Accuracy;
        const float SY = -3.6f, HalfX = 4.6f; static readonly int[] Rainbow = { 0x5CC8FF, 0x4FE0D2, 0x5BE58B, 0xB7E84F, 0xFFE14A, 0xFFC02E, 0xFF963A, 0xFF6B4D, 0xFF4F87, 0xC35CFF };
        public readonly bool Kick; const float LegLen = 8.3f, LegYaw = -34;
        /// <summary>Откуда улетает герой: дуло или отметка перед ногой.</summary>
        public Vector3 Muzzle => Kick ? Base + new Vector3(0, 0.34f, 0) : _barrel.TransformPoint(new Vector3(0, 2.35f, 0));

        public Cannon(Round g, float z)
        {
            _g = g; Kick = g.Plan.Finale == Finale.Kick; Base = new Vector3(0, 0, z + 3.4f); if (Kick) _barrel = Leg(); else _barrel = Gun();
            for (int i = 0; i < Finish.Zones; i++)
            {
                float z0 = Base.z + Finish.FirstZone + i * Finish.ZoneLen; var q = new MeshB(); var col = Palette.Hex(Rainbow[i]); q.Box(new Vector3(0, SY - 0.4f, z0 + Finish.ZoneLen * 0.5f), new Vector3(HalfX * 2, 0.8f, Finish.ZoneLen - 0.06f), 0.12f, col); _zone[i] = Kit.Obj("zone", g.Root, q.ToMesh("zone"), Kit.Clay).GetComponent<MeshRenderer>();
                var l = new Label(g.Root, "×" + (i + 1), new Vector3(0, SY + 0.03f, z0 + Finish.ZoneLen * 0.5f), 3.6f, Color.white, Color.Lerp(col, new Color(0, 0.05f, 0.3f), 0.45f), 0.24f); l.tr.rotation = Quaternion.Euler(90, 0, 0);
            }
            var w = new MeshB(); for (int s = -1; s <= 1; s += 2) w.Box(new Vector3(s * (HalfX + 0.2f), SY - 0.2f, Base.z + Finish.FirstZone + Finish.Zones * Finish.ZoneLen * 0.5f), new Vector3(0.4f, 1.6f, Finish.Zones * Finish.ZoneLen + 0.6f), 0.12f, Color.white); Kit.Obj("rails", g.Root, w.ToMesh("rails"), Kit.Clay);
            for (int i = 0; i < _pins.Length; i++) { _pins[i] = new Body(g.Root, RedView.Red, 1); _pins[i].tr.position = new Vector3((i % 2 == 0 ? -1 : 1) * g.R.Range(1.9f, 3.4f), SY, Base.z + Finish.FirstZone + (i + 1.2f) * Finish.ZoneLen + g.R.Range(0, 3)); _pins[i].tr.rotation = Quaternion.Euler(0, 180, 0); _pins[i].Play(Clip.Cheer, 0); _pins[i].Time = i * 0.37f; }
            Pose();
        }
        Transform Gun()
        {
            var m = new MeshB(); var navy = Palette.Hex(0x22315F); m.Cyl(new Vector3(0, 0, 0), new Vector3(0, 0.30f, 0), 1.6f, 1.45f, 0.1f, navy, 26); for (int s = -1; s <= 1; s += 2) { m.Cyl(new Vector3(s * 0.86f, 0.85f, 0), new Vector3(s * 1.12f, 0.85f, 0), 0.72f, 0.72f, 0.07f, Palette.Hex(0xFFC62E), 22); m.Cyl(new Vector3(s * 1.1f, 0.85f, 0), new Vector3(s * 1.18f, 0.85f, 0), 0.24f, 0.2f, 0.03f, navy, 14); } Kit.Obj("cannon-base", _g.Root, m.ToMesh("cannon-base"), Kit.Clay, Base);
            var b = new MeshB(); var c = Palette.Hex(0x2C78F2); b.Lathe(Vector3.zero, new[] { new Vector2(0, -0.75f), new Vector2(0.45f, -0.66f), new Vector2(0.75f, -0.35f), new Vector2(0.82f, 0.1f), new Vector2(0.70f, 1.2f), new Vector2(0.66f, 1.95f) }, c, 26); b.Lathe(Vector3.zero, new[] { new Vector2(0.66f, 1.92f), new Vector2(0.66f, 1.92f), new Vector2(0.86f, 2.0f), new Vector2(0.88f, 2.3f), new Vector2(0.80f, 2.4f), new Vector2(0.62f, 2.4f), new Vector2(0.62f, 2.4f), new Vector2(0.58f, 1.6f), new Vector2(0, 1.5f) }, Color.white, 26); b.Torus(new Vector3(0, 0.55f, 0), 0.79f, 0.07f, Palette.Hex(0xFFC62E), 26, 8); return Kit.Obj("barrel", _g.Root, b.ToMesh("barrel"), Kit.Clay, Base + new Vector3(0, 1.05f, 0)).transform;
        }
        /// <summary>Нога на полэкрана: штанина уходит за верх кадра, кроссовок в засохшей мамалыге.</summary>
        Transform Leg()
        {
            var m = new MeshB(); var navy = Palette.Hex(0x22315F); m.Cyl(Vector3.zero, new Vector3(0, 0.34f, 0), 0.95f, 0.85f, 0.08f, Color.white, 26); m.Cyl(new Vector3(0, 0.34f, 0), new Vector3(0, 0.36f, 0), 0.62f, 0.62f, 0.005f, Palette.Hex(0xFFC62E), 22); for (int s = -1; s <= 1; s += 2) m.Box(new Vector3(s * 0.17f, 0.37f, 0.02f), new Vector3(0.17f, 0.02f, 0.38f), 0.008f, navy); m.Box(new Vector3(1.75f, 0.95f, 0.5f), new Vector3(1.5f, 0.75f, 0.09f), 0.05f, Palette.Hex(0xFFC62E)); m.Cyl(new Vector3(1.75f, 0, 0.55f), new Vector3(1.75f, 0.7f, 0.55f), 0.06f, 0.06f, 0.01f, navy, 8); Kit.Obj("mark", _g.Root, m.ToMesh("mark"), Kit.Clay, Base); new Label(_g.Root, Loc.T("ВСТАНЬ\nСЮДА", "STAND\nHERE"), Base + new Vector3(1.75f, 0.96f, 0.44f), 0.34f, navy, Color.white, 0.02f, false, 1, 1.4f);
            var b = new MeshB(); var jean = Palette.Hex(0x3B63C9); var red = Palette.Hex(0xE93B4E); float y = -LegLen; b.Cyl(new Vector3(0, y + 1.9f, -0.95f), new Vector3(0, 3, -0.6f), 0.88f, 1.35f, 0.1f, jean, 22); b.Torus(new Vector3(0, y + 1.98f, -0.94f), 0.90f, 0.13f, Palette.Hex(0x2B49A0), 24, 8); b.Cyl(new Vector3(0, y + 0.9f, -1.0f), new Vector3(0, y + 2.0f, -0.95f), 0.60f, 0.66f, 0.05f, Color.white, 18); b.Torus(new Vector3(0, y + 1.55f, -0.97f), 0.65f, 0.06f, Palette.Hex(0x35C977), 20, 6);
            b.Box(new Vector3(0, y + 0.02f, 0.05f), new Vector3(1.42f, 0.36f, 3.5f), 0.17f, Color.white, 3); b.Ball(new Vector3(0, y + 0.42f, 0.95f), new Vector3(0.68f, 0.52f, 0.92f), red, 20); b.Ball(new Vector3(0, y + 0.55f, -0.55f), new Vector3(0.66f, 0.72f, 1.15f), red, 20); b.Ball(new Vector3(0, y + 0.40f, 1.52f), new Vector3(0.60f, 0.36f, 0.42f), Color.white, 16); for (int i = 0; i < 4; i++) b.At(new Vector3(0, y + 0.98f + 0.04f * i, 0.72f - 0.28f * i), Quaternion.Euler(28, 0, 0)).Box(Vector3.zero, new Vector3(0.72f, 0.07f, 0.12f), 0.03f, Color.white); b.Reset(); for (int s = -1; s <= 1; s += 2) b.At(new Vector3(s * 0.665f, y + 0.55f, -0.35f), Quaternion.Euler(18, 0, 0)).Box(Vector3.zero, new Vector3(0.06f, 0.16f, 0.9f), 0.03f, Color.white); b.Reset(); for (int i = 0; i < 5; i++) b.Ball(new Vector3(0.3f * Mathf.Sin(i * 2.1f), y - 0.12f, 1.1f - 0.5f * i), new Vector3(0.16f, 0.07f, 0.13f), Palette.Hex(0xFFC62E), 8);
            _tilt = _tiltGoal = 26; var yaw = Quaternion.Euler(0, LegYaw, 0); return Kit.Obj("leg", _g.Root, b.ToMesh("leg"), Kit.Clay, Muzzle + new Vector3(0, LegLen + 0.42f, 0) - yaw * new Vector3(0, 0, 1.95f)).transform;
        }
        void Pose() => _barrel.localRotation = Kick ? Quaternion.Euler(0, LegYaw, 0) * Quaternion.Euler(_tilt, 0, 0) : Quaternion.Euler(_tilt, 0, 0);
        public void Punch() { _kick = 1; _tiltGoal = Kick ? 52 : 46; }
        public void Tick()
        {
            float dt = Clock.Dt; _tilt = Mathf.Lerp(_tilt, _tiltGoal, Ease.K(6, dt)); _kick = Mathf.MoveTowards(_kick, 0, dt * 3); float k = Mathf.Sin(_kick * Mathf.PI) * 0.16f; if (Kick) _barrel.localRotation = Quaternion.identity; else _barrel.localScale = new Vector3(1 + k, 1 - k, 1 + k); Pose(); bool on = _g.Z > Base.z - 85;
            for (int i = 0; i < _pins.Length; i++) { var p = _pins[i]; if (p.go.activeSelf != on) p.go.SetActive(on); if (!on) continue; if (_hit[i]) { _pv[i].y -= 20 * dt; p.tr.position += _pv[i] * dt; p.FlipX -= 600 * dt; } p.Tick(dt); }
        }
        public void LookAim(Cam c, float rate) => c.Set(Base + new Vector3(-2.0f, 6.4f, -9.6f), Base + new Vector3(0.05f, 0.2f, 4.2f), 56, rate);

        public IEnumerator Aim()
        {
            var ui = Ui.Group(Ui.Root, new Vector2(0, Ui.Bottom + 420), "aim"); Ui.Rect(ui, new Vector2(0, -8), new Vector2(900, 120), 60, Palette.Hex(0x16305F), 40); var cols = new[] { 0xF2465A, 0xFFB62E, 0x35D07F, 0xFFB62E, 0xF2465A }; var ws = new[] { 250f, 130f, 110f, 130f, 250f }; float x = -435; for (int i = 0; i < 5; i++) { Ui.Rect(ui, new Vector2(x + ws[i] * 0.5f, 0), new Vector2(ws[i] - 4, 86), i == 0 || i == 4 ? 34 : 8, Color.Lerp(Palette.Hex(cols[i]), Color.white, 0.25f), Palette.Hex(cols[i]), 41); x += ws[i]; }
            var nd = Ui.Group(ui, Vector2.zero, "needle"); Ui.Rect(nd, Vector2.zero, new Vector2(30, 150), 15, Palette.Hex(0x16305F), 43); Ui.Rect(nd, Vector2.zero, new Vector2(16, 134), 8, Color.white, 44); _g.Hud.Gest(Gesture.Tap, 10); float t = 0, per = Mathf.Max(0.85f, 1.35f - 0.02f * _g.Plan.Number); Aiming = true; int tick = 0;
            while (true) { t += Clock.Dt; float ph = Mathf.PingPong(t / per, 1); Needle = ph; nd.localPosition = new Vector3((ph - 0.5f) * 870, 0, 0); if ((int)(t / per * 2) != tick) { tick = (int)(t / per * 2); Sfx.Play("tap", 0.5f, 0.8f + 0.4f * (tick & 1)); } LookAim(_g.App.Cam, 4); if ((Touch1.Down && t > 0.15f) || t > 12) break; yield return null; }
            Aiming = false; Accuracy = Finish.Accuracy(Needle); _g.App.Learn(10); _g.Hud.Gest(Gesture.None); Fx.Text(Base + new Vector3(0, 3.6f, 0), Accuracy > 0.98f ? Loc.T("ИДЕАЛЬНО!", "PERFECT!") : Accuracy > 0.6f ? Loc.T("НОРМ!", "NOT BAD!") : Loc.T("НУ… ЛАДНО", "WELL... OKAY"), Accuracy > 0.6f ? Ui.Gold : Color.white, 0.85f, 1.1f); Sfx.Play(Accuracy > 0.6f ? "good" : "bad", 0.8f); Sfx.Play("roll", 0.6f); float w = 0; while (w < 0.45f) { w += Clock.Dt; nd.localScale = new Vector3(1 + 0.6f * Mathf.Sin(w * 40), 1, 1); _kick = 0.5f + 0.3f * Mathf.Sin(w * 60); if (Kick) _tiltGoal = 74; yield return null; } Ui.Destroy(ui);
        }

        public IEnumerator Fly()
        {
            var h = _g.Hero; if (Kick) { Sfx.Play("whoosh", 1, 0.6f); float w0 = _tilt, sw = 0; while (sw < 1) { sw = Mathf.Min(1, sw + Clock.Dt / 0.17f); _tilt = _tiltGoal = Mathf.Lerp(w0, 4, sw * sw); LookAim(_g.App.Cam, 6); yield return null; } _tiltGoal = -62; Clock.Slow(0.06f, 0.10f); Sfx.Play("punch", 1, 0.6f); Fx.Spark(Muzzle + Vector3.up, 40, Color.white, 10, 0.24f); Fx.Text(Muzzle + Vector3.up * 2.4f, Loc.T("ПЕНДЕЛЬ!", "KICK!"), Ui.Gold, 1.6f, 0.9f); }
            var a = Muzzle; Sfx.Play("cannon"); Haptics.Heavy(); _g.App.Cam.Shake(1); _g.App.Cam.Punch(14); Fx.Dust(a, 18, 6); Fx.Confetti(a, 40, 9); _kick = 1; _g.Hud.Say("shot", 5); h.Play(Clip.Fly, 0.02f); h.tr.rotation = Quaternion.identity; Flips = 0; float raw = Finish.Raw(_g.St.Power, _g.Plan.Par, Accuracy, 0), dist = Finish.Distance(raw), t = 0, spin = 0, spun = 0, z = a.z; const float T = 2.5f; _g.Hud.Gest(Gesture.Tap, 11); int whoosh = 0;
            while (t < 1)
            {
                t = Mathf.Min(1, t + Clock.Dt / T); if (Touch1.Down && t < 0.86f) { Flips++; spin += 360; Sfx.Play("whoosh", 0.7f, 1 + 0.07f * Mathf.Min(8, Flips)); Haptics.Light(); if (Flips <= 6) { Fx.Text(h.HeadPos + Vector3.up, Loc.T("САЛЬТО", "FLIP") + (Flips > 1 ? " ×" + Flips : "!"), Ui.Gold, 0.75f, 0.6f); if (Flips == 1 || Flips == 4) _g.Hud.Say("flip", 4); } }
                raw = Finish.Raw(_g.St.Power, _g.Plan.Par, Accuracy, Flips); dist = Mathf.Lerp(dist, Finish.Distance(raw), Ease.K(5, Clock.Dt)); if (t > 0.86f) dist = Finish.Distance(raw); float hgt = 5.5f + dist * 0.09f, goalZ = Base.z + dist; z = Mathf.Max(z, Mathf.Lerp(a.z, goalZ, t)); var p = new Vector3(0, Mathf.Lerp(a.y, SY, t * t) + 4 * hgt * t * (1 - t), z);
                if (spun < spin) { spun = Mathf.Min(spin, spun + 980 * Clock.Dt); h.Play(Clip.Tuck, 0.06f); } else h.Play(t > 0.88f ? Clip.Fall : Clip.Fly, 0.12f); h.FlipX = spun % 360; h.tr.position = p; _g.X = 0; _g.Y = p.y; _g.Z = p.z; if ((int)(t * 5) != whoosh) { whoosh = (int)(t * 5); Sfx.Play("whoosh", 0.35f, 0.8f + 0.1f * whoosh); }
                _g.App.Cam.Set(p + new Vector3(-1.6f, 4.2f + 2 * (1 - t), -8.5f), p + new Vector3(0, -1.6f, 6), 60, 6); yield return null;
            }
            if (Flips > 0) _g.App.Learn(11); _g.Hud.Gest(Gesture.None); int mult = Finish.Multiplier(_g.St.Power, _g.Plan.Par, Accuracy, Flips); _g.Mult = mult; h.FlipX = 0; h.Play(Clip.Land, 0.03f); h.Punch(9); var at = new Vector3(0, SY, Base.z + Finish.Distance(Mathf.Min(raw, Finish.Zones + 0.6f))); h.tr.position = at; Fx.Dust(at, 20, 7); Sfx.Play("thud"); Sfx.Play("punch", 0.8f, 0.8f); Haptics.Heavy(); _g.App.Cam.Shake(1); Clock.Slow(0.2f, 0.25f);
            for (int i = 0; i < _pins.Length; i++) { var d = _pins[i].tr.position - at; if (d.magnitude < 9 && !_hit[i]) { _hit[i] = true; _pv[i] = new Vector3(Mathf.Sign(d.x) * Fx.R(3, 7), Fx.R(8, 12), Fx.R(2, 9)); _pins[i].Play(Clip.Thrown, 0.05f); if (_pins[i].blob) _pins[i].blob.SetActive(false); } }
            Fx.Text(at + new Vector3(0, 3.0f, 0), "×" + mult + "!", Ui.Gold, 2.4f, 1.6f); Fx.Confetti(at + Vector3.up, 90, 10, 3); Sfx.Play("win"); _g.Hud.Say("land", 5); _g.App.Cam.Set(at + new Vector3(-2.4f, 4.6f, -8), at + new Vector3(0, 0.8f, 1), 52, 5);
            var mpb = new MaterialPropertyBlock(); float w = 0; while (w < 1.25f) { w += Clock.Dt; mpb.SetFloat("_Flash", 0.45f * Mathf.Max(0, Mathf.Sin(w * 16)) * (1 - w / 1.25f)); _zone[Mathf.Clamp(mult - 1, 0, 9)].SetPropertyBlock(mpb); yield return null; }
        }
    }
}
