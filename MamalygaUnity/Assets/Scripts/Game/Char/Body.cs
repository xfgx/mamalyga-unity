using System;
using System.Collections.Generic;
using System.IO;
using UnityEngine;

namespace Mamalyga.Game
{
    /// <summary>Сетка и скелет человечка (Resources/Data/hero.bytes, генератор Tools/assets/make_hero.py).</summary>
    static class BodyData
    {
        public static int[] Parent; public static Vector3[] Rest; public static Mesh[] Lod; public static Matrix4x4[] Bind;
        public static void Load()
        {
            if (Lod != null && Lod[0]) return;
            using (var r = new BinaryReader(new MemoryStream(Resources.Load<TextAsset>("Data/hero").bytes)))
            {
                r.ReadInt32(); int n = r.ReadInt32(); Parent = new int[n]; Rest = new Vector3[n]; var bind = new Matrix4x4[n];
                for (int i = 0; i < n; i++) { Parent[i] = r.ReadInt32(); Rest[i] = V(r); bind[i] = Matrix4x4.Translate(-Rest[i]); } Bind = bind;
                Lod = new Mesh[r.ReadInt32()];
                for (int l = 0; l < Lod.Length; l++)
                {
                    int vc = r.ReadInt32(), ic = r.ReadInt32(); var v = new Vector3[vc]; var nn = new Vector3[vc]; var w = new BoneWeight[vc]; var c = new Color32[vc]; var u = new Vector2[vc]; var t = new int[ic];
                    for (int i = 0; i < vc; i++)
                    {
                        v[i] = V(r); nn[i] = V(r); c[i] = new Color32(255, 255, 255, 255); var b = new BoneWeight();
                        b.boneIndex0 = r.ReadByte(); b.boneIndex1 = r.ReadByte(); b.boneIndex2 = r.ReadByte(); b.boneIndex3 = r.ReadByte(); b.weight0 = r.ReadSingle(); b.weight1 = r.ReadSingle(); b.weight2 = r.ReadSingle(); b.weight3 = r.ReadSingle(); w[i] = b;
                    }
                    for (int i = 0; i < ic; i++) t[i] = r.ReadUInt16();
                    Lod[l] = new Mesh { name = "hero" + l, vertices = v, normals = nn, colors32 = c, uv = u, triangles = t, boneWeights = w, bindposes = bind }; Lod[l].RecalculateBounds();
                }
            }
        }
        static Vector3 V(BinaryReader r) => new Vector3(r.ReadSingle(), r.ReadSingle(), r.ReadSingle());
    }

    public static class B // индексы костей
    {
        public const int Hips = 0, Spine = 1, Chest = 2, Head = 3, Belly = 4, Arm = 5, Fore = 6, Hand = 7, Fing = 8, Thigh = 9, Shin = 10, Foot = 11, Side = 7, Count = 19;
    }

    public sealed class Pose
    {
        public readonly Quaternion[] Q = new Quaternion[B.Count]; public Vector3 Hip; public Quaternion Spin;
        public void Clear() { for (int i = 0; i < Q.Length; i++) Q[i] = Quaternion.identity; Hip = Vector3.zero; Spin = Quaternion.identity; }
        public void Blend(Pose a, Pose b, float k) { for (int i = 0; i < Q.Length; i++) Q[i] = Quaternion.Slerp(a.Q[i], b.Q[i], k); Hip = Vector3.Lerp(a.Hip, b.Hip, k); Spin = Quaternion.Slerp(a.Spin, b.Spin, k); }

        // Углы в градусах от позы «руки по швам». side: 0 — левая, 1 — правая.
        public void Leg(int side, float forward, float knee, float foot = 0, float outward = 0) { int b = side * B.Side; Q[B.Thigh + b] = Quaternion.Euler(-forward, 0, side == 1 ? outward : -outward); Q[B.Shin + b] = Quaternion.Euler(knee, 0, 0); Q[B.Foot + b] = Quaternion.Euler(foot, 0, 0); }
        public void ArmP(int side, float forward, float outward, float elbow, float twistIn = 0, float curl = 25)
        {
            int b = side * B.Side; float s = side == 1 ? 1 : -1; Q[B.Arm + b] = Quaternion.Euler(-forward, 0, 0) * Quaternion.Euler(0, 0, s * outward) * Quaternion.Euler(0, -s * twistIn, 0);
            Q[B.Fore + b] = Quaternion.Euler(-elbow, 0, 0); Q[B.Hand + b] = Quaternion.identity; Q[B.Fing + b] = Quaternion.Euler(0, 0, -s * curl);
        }
        public void Torso(float lean, float twist, float tilt = 0) { Q[B.Spine] = Quaternion.Euler(lean * 0.5f, twist * 0.5f, tilt * 0.5f); Q[B.Chest] = Quaternion.Euler(lean * 0.5f, twist * 0.5f, tilt * 0.5f); }
        public void Neck(float nod, float turn, float tilt = 0) => Q[B.Head] = Quaternion.Euler(nod, turn, tilt);
    }

    /// <summary>Человечек: герой и красные клиенты. Анимация процедурная (Clips), руки дотягиваются до целей через IK.</summary>
    public sealed class Body
    {
        public readonly GameObject go; public Transform tr => go.transform; public readonly Transform[] Bones = new Transform[B.Count]; readonly Transform _spin, _hipRoot;
        public readonly Material mat; readonly SkinnedMeshRenderer _smr; public readonly GameObject blob;
        public Clip Current { get; private set; } = Clip.Idle; Clip _prev = Clip.Idle; Take _via, _prevVia; public float Time, Speed = 1; float _prevTime, _mix = 1, _mixDur = 0.15f;
        readonly Pose _a = new Pose(), _b = new Pose(), _o = new Pose();
        public float Scale = 1, FlipX, SpinY; // FlipX — сальто
        public float Look, LookTilt; public Vector2 Wobble; // добавки к позе
        // цели мутаций: голова, кисти, стопы, руки, живот, шея
        public readonly float[] MutGoal = { 1, 1, 1, 1, 1, 0 }; readonly float[] _mut = { 1, 1, 1, 1, 1, 0 }, _mutV = new float[6];
        public float Squash = 0; float _squashV; public float JellyAmp;
        public struct Reach { public bool On; public Vector3 Target, Pole; public float W; public bool Orient; public Vector3 Fingers, Palm; }
        public Reach[] Hands = new Reach[2];
        public static readonly Quaternion[] QA = { Quaternion.Euler(0, 0, 45), Quaternion.Euler(0, 0, -45) };
        public static readonly Quaternion[] QAi = { Quaternion.Euler(0, 0, -45), Quaternion.Euler(0, 0, 45) };

        public Body(Transform parent, Color color, int lod = 0, bool shadowBlob = true)
        {
            BodyData.Load(); go = new GameObject("body"); go.transform.SetParent(parent, false);
            _spin = new GameObject("spin").transform; _spin.SetParent(tr, false); _spin.localPosition = new Vector3(0, 0.85f, 0);
            _hipRoot = new GameObject("rig").transform; _hipRoot.SetParent(_spin, false); _hipRoot.localPosition = new Vector3(0, -0.85f, 0);
            for (int i = 0; i < B.Count; i++) { var t = new GameObject("b" + i).transform; int p = BodyData.Parent[i]; t.SetParent(p < 0 ? _hipRoot : Bones[p], false); t.localPosition = p < 0 ? BodyData.Rest[i] : BodyData.Rest[i] - BodyData.Rest[p]; Bones[i] = t; }
            var mg = new GameObject("mesh"); mg.transform.SetParent(tr, false); _smr = mg.AddComponent<SkinnedMeshRenderer>(); mat = Kit.NewClay(color, 0.3f);
            _smr.sharedMesh = BodyData.Lod[lod]; _smr.bones = Bones; _smr.rootBone = Bones[0]; _smr.sharedMaterial = mat; _smr.localBounds = new Bounds(Vector3.zero, new Vector3(4, 5, 4)); _smr.quality = lod == 0 ? SkinQuality.Bone4 : SkinQuality.Bone2;
            if (shadowBlob) blob = Kit.Blob(tr, 0.55f); _a.Clear(); _b.Clear(); _takes = Take.For(null);
        }

        public Color Color { set => mat.SetColor("_Color", value); }
        public Face Face; SkinnedMeshRenderer _shirt, _shorts; int _shirtC = -1, _shortsC = -1;
        SkinnedMeshRenderer Cloth(int lod) { var g = new GameObject("cloth"); g.transform.SetParent(tr, false); g.layer = go.layer; var s = g.AddComponent<SkinnedMeshRenderer>(); s.sharedMesh = BodyData.Lod[lod]; s.bones = Bones; s.rootBone = Bones[0]; s.sharedMaterial = Kit.NewClay(Color.white, 0.12f); s.localBounds = new Bounds(Vector3.zero, new Vector3(4, 5, 4)); s.quality = SkinQuality.Bone2; return s; }
        /// <summary>Футболка и шорты поверх тела; −1 — снять.</summary>
        public void Wear(int shirt, int shorts) { _shirtC = shirt; _shortsC = shorts; Put(ref _shirt, 2, shirt); Put(ref _shorts, 3, shorts); }
        void Put(ref SkinnedMeshRenderer r, int lod, int c) { if (c < 0) { if (r) r.gameObject.SetActive(false); return; } if (!r) r = Cloth(lod); r.gameObject.SetActive(true); r.sharedMaterial.SetColor("_Color", Palette.Hex(c)); }
        Take[] _takes; List<SkinnedMeshRenderer> _own; public bool Suited => _own != null;
        /// <summary>Готовый персонаж художника (Art/skin_имя) вместо тела, одежды, обуви и чуба; лицо остаётся живым. false — такого нет, одеваем сами.</summary>
        public bool Costume(string id)
        {
            if (_own != null) foreach (var o in _own) UnityEngine.Object.Destroy(o.gameObject); _own = null; _takes = Take.For(id); var l = Slots.Skin(id); _smr.gameObject.SetActive(l == null); if (l == null) return false; Wear(-1, -1); Print(null, Color.white, false); _own = new List<SkinnedMeshRenderer>();
            foreach (var (mesh, tex) in l) { var g = new GameObject("suit"); g.transform.SetParent(tr, false); g.layer = go.layer; var s = g.AddComponent<SkinnedMeshRenderer>(); s.sharedMesh = mesh; s.bones = Bones; s.rootBone = Bones[0]; s.sharedMaterial = Slots.Mat(tex, false); s.localBounds = new Bounds(Vector3.zero, new Vector3(4, 5, 4)); s.quality = SkinQuality.Bone4; s.enabled = _smr.enabled; if (tex == Slots.Glass) s.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off; _own.Add(s); } return true;
        }
        public void Dress(Mamalyga.Core.SkinDef d) { if (Face == null) Face = new Face(this); if (Costume(d.Id)) { Face.Bare(true, d.Id == "pigeon"); return; } Face.Bare(false); Color = Palette.Hex(d.Body); Wear(d.Shirt, d.Shorts); Print(d.Shirt < 0 ? null : d.Back.Ru == null ? null : d.Back.ToString(), Color.Lerp(Palette.Hex(Mathf.Max(0, d.Shirt)), new Color(0.02f, 0.05f, 0.2f), 0.55f), d.Shirt == 0xFFFFFF || d.Shirt == 0xF7F3E8); Face.Colors(Palette.Hex(d.Body), Palette.Hex(d.Shoes), Hats.ShowsHair(d.Hat)); }
        Label _back, _front; /// <summary>Принт: крупно на спине (герой бежит спиной к нам) и маленький на груди.</summary>
        void Print(string s, Color dark, bool gold)
        {
            foreach (var l in new[] { _back, _front }) if (l != null) UnityEngine.Object.Destroy(l.go); _back = _front = null; if (s == null) return; var c = gold ? Palette.Hex(0xFFB81F) : Color.white; if (gold) dark = Palette.Hex(0x7A4A00);
            _back = new Label(Bones[B.Chest], s, new Vector3(0, 0.015f, -0.153f), 0.185f, c, dark, 0.24f, false, 1, -0.20f); _back.tr.localRotation = Quaternion.Euler(6, 0, 0); _front = new Label(Bones[B.Chest], s, new Vector3(0.062f, 0.035f, 0.156f), 0.085f, c, dark, 0.24f, false, 1, -0.10f); _front.tr.localRotation = Quaternion.Euler(4, 188, 0); if (go.layer != 0) foreach (var l in new[] { _back, _front }) l.go.layer = go.layer;
        }
        public void Feel(Mood m, float sec = 1.2f) => Face?.Feel(m, sec); public Mood Base { set { if (Face != null) Face.Base = value; } }
        /// <summary>false — видны только одежда на вешалке характера: лицо, кроссовки и носки (режим «меня нет»).</summary>
        public bool Skin { set { if (_smr.enabled != value) { _smr.enabled = value; if (_shirt) _shirt.enabled = value; if (_shorts) _shorts.enabled = value; if (_own != null) foreach (var o in _own) o.enabled = value; if (_back != null) _back.Active = _front.Active = value; } } }
        public float Flat; // 0..1 — раскатан
        public Vector3 HeadPos => Bones[B.Head].TransformPoint(new Vector3(0, 0.28f, 0));
        public Transform HeadT => Bones[B.Head];
        public Transform HandT(int side) => Bones[B.Hand + side * B.Side];

        /// <summary>Есть ли у персонажа такое готовое движение.</summary>
        public bool Has(Clip c) => _takes != null && _takes[(int)c] != null;
        /// <summary>via — сыграть переход из банка, если он есть: пока он идёт, Time меньше нуля.</summary>
        public void Play(Clip c, float blend = 0.15f, float speed = 1, bool restart = false, bool via = true)
        {
            Speed = speed; if (c == Current && !restart) return; _prev = Current; _prevTime = Time; _prevVia = _via; _via = via && blend > 0 && Has(c) ? Take.Between(Current, c) : null; Current = c; Time = _via != null ? -_via.Len : 0; _mix = blend <= 0 ? 1 : 0; _mixDur = Mathf.Max(0.001f, blend);
        }
        public void Punch(float v) => _squashV += v;
        public void Reset() { for (int i = 0; i < 5; i++) MutGoal[i] = 1; MutGoal[5] = 0; JellyAmp = 0; Scale = 1; Hands[0].On = Hands[1].On = false; FlipX = 0; SpinY = 0; Wobble = Vector2.zero; Look = 0; LookTilt = 0; }

        static void Spring(ref float x, ref float v, float goal, float k, float d, float dt) { v += (k * (goal - x) - d * v) * dt; x += v * dt; }

        public void Tick(float dt)
        {
            Gait(dt); Time += dt * _rate; _prevTime += dt; _mix = Mathf.Min(1, _mix + dt / _mixDur);
            Eval(Current, Time, _b, _via); var p = _b;
            if (_mix < 1) { Eval(_prev, _prevTime, _a, _prevVia); float k = _mix * _mix * (3 - 2 * _mix); _o.Blend(_a, _b, k); p = _o; }
            for (int h = dt > 0.02f ? 2 : 1, i = 0; i < h; i++) { for (int m = 0; m < 6; m++) Spring(ref _mut[m], ref _mutV[m], MutGoal[m], 190, 13, dt / h); Spring(ref Squash, ref _squashV, 0, 260, 12, dt / h); }
            float jel = JellyAmp > 0 ? Mathf.Sin(Clock.Now * 17) * JellyAmp : 0; float sq = Mathf.Clamp(Squash + jel, -0.45f, 0.6f); float fy = 1 - 0.80f * Flat, fx = 1 + 0.30f * Flat; tr.localScale = new Vector3(Scale * (1 + sq * 0.5f) * fx, Scale * (1 - sq) * fy, Scale * (1 + sq * 0.5f) * fx);
            _spin.localRotation = Quaternion.Euler(FlipX, SpinY, 0) * p.Spin * Quaternion.Euler(Wobble.y, 0, Wobble.x);
            Bones[0].localPosition = BodyData.Rest[0] + p.Hip;
            for (int i = 0; i < B.Count; i++)
            {
                var q = p.Q[i]; if (i == B.Head) q = q * Quaternion.Euler(LookTilt, Look, JellyAmp > 0 ? jel * 90 : 0);
                if (i >= B.Arm) { int side = (i - B.Arm) / B.Side, k = (i - B.Arm) % B.Side; if (k == 0) q = q * QA[side]; else if (k < 4) q = QAi[side] * q * QA[side]; }
                Bones[i].localRotation = q;
            }
            if (_stride > 1.005f) for (int s = 0; s < 2; s++) Step(s); Bones[B.Head].localScale = One(_mut[0]); Bones[B.Head].localPosition = BodyData.Rest[B.Head] - BodyData.Rest[B.Chest] + new Vector3(0, _mut[5], 0);
            for (int s = 0; s < 2; s++) { int o = s * B.Side; Bones[B.Hand + o].localScale = One(_mut[1]); Bones[B.Foot + o].localScale = One(_mut[2]); Bones[B.Arm + o].localScale = One(_mut[3]); if (Hands[s].On) Solve(s); }
            Bones[B.Belly].localScale = One(_mut[4]); Face?.Tick(dt);
        }
        void Eval(Clip c, float t, Pose p, Take via) { if (t < 0 && via != null) { via.Eval(t + via.Len, p); return; } var k = _takes?[(int)c]; if (k != null) k.Eval(t, p, c == Clip.Run ? _push : 0); else Clips.Eval(c, t, p); }

        // Шаг под скорость: стопа в опоре должна уходить назад так же быстро, как дорога. У бега из банка это 2.1 м/с, у шага 0.9 — до скорости игры добираем темпом, длиной шага и короткой опорой.
        Vector3 _at; float _going, _rate = 1, _stride = 1, _push; bool _was;
        void Gait(float dt)
        {
            var at = tr.position; if (dt > 1e-5f) { float v = _was ? new Vector2(at.x - _at.x, at.z - _at.z).magnitude / (dt * Mathf.Max(0.2f, Scale)) : 0; if (v < 45) _going = Mathf.Lerp(_going, v, Ease.K(12, dt)); _was = true; } _at = at;
            float stride = 1, push = 0; _rate = Speed; bool run = Current == Clip.Run; if (_going > 0.4f && (run || Current == Clip.Walk || Current == Clip.Sneak) && Has(Current))
            {
                float own = run ? 2.14f : Current == Clip.Walk ? 0.88f : 0.59f; _rate = run ? Mathf.Clamp(0.72f + 0.075f * _going, 0.8f, 1.6f) : Mathf.Clamp(0.55f + 0.36f * _going, 0.6f, 1.6f); float need = _going / (own * _rate); stride = Mathf.Clamp(need, 1, run ? 1.42f : 1.30f); push = run ? 0.42f * Mathf.Clamp01(need / stride - 1) : 0;
            }
            _stride = Mathf.Lerp(_stride, stride, Ease.K(10, dt)); _push = Mathf.Lerp(_push, push, Ease.K(10, dt));
        }
        /// <summary>Сколько раз стопа коснулась земли: целая часть меняется в миг касания.</summary>
        public float Steps => Has(Clip.Run) ? (Time / _takes[(int)Clip.Run].Len + 0.3f) * 2 : Time * Clips.RunRate / Mathf.PI;
        /// <summary>Вынести стопу дальше от таза, не меняя её наклон. Где ноги не хватает, стопа чуть отрывается: шаг с пятки и толчок носком.</summary>
        void Step(int s)
        {
            int o = s * B.Side; Transform a = Bones[B.Thigh + o], f = Bones[B.Shin + o], w = Bones[B.Foot + o]; Vector3 pa = a.position, pf = f.position, pw = w.position, fw = _hipRoot.forward, up = _hipRoot.up; var foot = w.rotation; float lu = (pf - pa).magnitude, ll = (pw - pf).magnitude, L = (lu + ll) * 0.995f;
            var d = pw - pa; float z = Vector3.Dot(d, fw), y = Vector3.Dot(d, up); var side = d - fw * z - up * y; z *= _stride; z = Mathf.Clamp(z, -L * 0.86f, L * 0.86f); float r2 = L * L - z * z - side.sqrMagnitude; if (y * y > r2) y = -Mathf.Sqrt(Mathf.Max(0, r2)); d = side + fw * z + up * y;
            float len = Mathf.Max(d.magnitude, Mathf.Abs(lu - ll) + 0.01f); var dir = d.normalized; float cos = Mathf.Clamp((lu * lu + len * len - ll * ll) / (2 * lu * len), -1, 1), sin = Mathf.Sqrt(1 - cos * cos); var pole = (fw - dir * Vector3.Dot(fw, dir)).normalized; var knee = pa + dir * (cos * lu) + pole * (sin * lu);
            a.rotation = Quaternion.FromToRotation(pf - pa, knee - pa) * a.rotation; f.rotation = Quaternion.FromToRotation(w.position - f.position, pa + d - f.position) * f.rotation; w.rotation = foot;
        }
        static Vector3 One(float s) => new Vector3(s, s, s);

        void Solve(int s)
        {
            var h = Hands[s]; int o = s * B.Side; Transform a = Bones[B.Arm + o], f = Bones[B.Fore + o], w = Bones[B.Hand + o]; Vector3 pa = a.position, pf = f.position, pw = w.position;
            float lu = (pf - pa).magnitude, ll = (pw - pf).magnitude; var tgt = Vector3.Lerp(pw, h.Target, h.W); var d = tgt - pa; float len = Mathf.Clamp(d.magnitude, Mathf.Abs(lu - ll) + 0.01f, lu + ll - 0.002f); var dir = d.normalized;
            float cos = Mathf.Clamp((lu * lu + len * len - ll * ll) / (2 * lu * len), -1, 1), sin = Mathf.Sqrt(1 - cos * cos); var pole = h.Pole - dir * Vector3.Dot(h.Pole, dir); if (pole.sqrMagnitude < 1e-5f) pole = -tr.forward; pole = pole.normalized;
            var elbow = pa + dir * (cos * lu) + pole * (sin * lu); var end = pa + dir * len;
            a.rotation = Quaternion.FromToRotation(pf - pa, elbow - pa) * a.rotation; f.rotation = Quaternion.FromToRotation(w.position - f.position, end - f.position) * f.rotation;
            if (h.Orient) { var m = Quaternion.LookRotation(h.Fingers, h.Palm) * Quaternion.Inverse(Quaternion.LookRotation(Vector3.down, s == 1 ? Vector3.left : Vector3.right)); w.rotation = Quaternion.Slerp(w.rotation, m * QA[s], h.W); }
        }
        public void ReachTo(int side, Vector3 target, Vector3 pole, float w = 1) { Hands[side].On = true; Hands[side].Target = target; Hands[side].Pole = pole; Hands[side].W = w; Hands[side].Orient = false; }
        public void ReachTo(int side, Vector3 target, Vector3 pole, Vector3 fingers, Vector3 palm, float w = 1) { ReachTo(side, target, pole, w); Hands[side].Orient = true; Hands[side].Fingers = fingers; Hands[side].Palm = palm; }
        public void Release() { Hands[0].On = Hands[1].On = false; }
    }
}
