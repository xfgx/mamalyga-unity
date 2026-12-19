using System.Collections.Generic;
using Mamalyga.Core;
using UnityEngine;
using UnityEngine.Animations;
using UnityEngine.Playables;

namespace Mamalyga.Game
{
    /// <summary>Модель персонажа из сторонних ассетов поверх общего «логического» скелета Rig.
    /// Герой — Customizable Stickman (thcyrax), попутчики и массовка — 100 Avatars R2 (Polygonal Mind).
    /// Оба рига Humanoid, поэтому все играют одни и те же Mixamo-анимации пакета Stickman. Поза берётся из ProcAnimator (он остаётся
    /// источником времени поз для игровой логики), клипы смешиваются PlayableGraph-ом; вис и подтягивание дополняются поворотом рук вверх.</summary>
    public sealed class CharModel : MonoBehaviour
    {
        public Animator animator; public Rig rig; public Transform handSocket, headSocket, spineSocket;
        PlayableGraph _graph; AnimationMixerPlayable _mix; readonly List<string> _names = new List<string>(); float[] _w; int _target = -1;
        Transform _lUp, _lLo, _lHand, _rUp, _rLo, _rHand;

        static readonly string[] ClipNames = { "Idle", "Walking", "Run", "Jump", "Dance1", "Cheers", "Boxing", "Sad", "Sitting", "Pushing", "Wave", "Idle2", "Clap", "Floating" };
        static Dictionary<string, AnimationClip> _clips;

        public const string HeroModel = "Hero/Stickman";

        static string ClipFor(Pose p)
        {
            switch (p)
            {
                case Pose.Walk: return "Walking";
                case Pose.Run: return "Run";
                case Pose.Jump: case Pose.Air: return "Jump";
                case Pose.Dance: return "Dance1";
                case Pose.Drink: case Pose.Open: return "Cheers";
                case Pose.Throw: return "Boxing";
                case Pose.Lie: case Pose.Stagger: case Pose.CoverEars: case Pose.EyesShut: case Pose.Shrug: return "Sad";
                case Pose.Tuck: case Pose.Sit: return "Sitting";
                case Pose.Carry: case Pose.Scan: case Pose.Pump: return "Pushing";
                case Pose.Wave: return "Wave";
                case Pose.Phone: case Pose.TurnAway: case Pose.HugL: case Pose.HugR: return "Idle2";
                case Pose.Knit: return "Clap";
                case Pose.Hang: case Pose.PullUp: case Pose.Climb: return "Floating";
                default: return "Idle";
            }
        }

        static void EnsureClips()
        {
            if (_clips != null) return;
            _clips = new Dictionary<string, AnimationClip>();
            foreach (var n in ClipNames)
            {
                AnimationClip pick = null;
                foreach (var c in Resources.LoadAll<AnimationClip>("TP/Anim/" + n)) if (!c.name.StartsWith("__preview__")) { pick = c; if (c.name == n) break; }
                if (pick != null) _clips[n] = pick;
            }
        }

        /// <summary>Путь модели для внешности: герой и скины — стикмен, персонажи каталога и массовка — аватары.</summary>
        public static string PathFor(Look look)
        {
            if (!string.IsNullOrEmpty(look.tag))
            {
                if (look.tag.StartsWith("skin:")) return HeroModel;
                if (AvatarMap.ForCharacter(look.tag, out var av)) return "Chars/" + av;
            }
            return "Chars/" + AvatarMap.ForColor(look.a);
        }

        public static CharModel Attach(Rig rig, string path, Look look)
        {
            var prefab = AssetLib.Model(path); if (prefab == null) return null;
            var inst = Instantiate(prefab, rig.model, false); inst.name = "asset_" + prefab.name;
            inst.transform.localPosition = Vector3.zero; inst.transform.localRotation = Quaternion.identity;
            var an = inst.GetComponentInChildren<Animator>();
            if (an == null || an.avatar == null || !an.avatar.isHuman) { Destroy(inst); return null; }
            var cm = rig.gameObject.AddComponent<CharModel>(); cm.animator = an; cm.rig = rig;
            an.applyRootMotion = false; an.cullingMode = AnimatorCullingMode.CullUpdateTransforms; an.runtimeAnimatorController = null;
            bool hero = path == HeroModel;
            // рост: голова героя ~1.55 м над землёй, у аватаров — их собственные пропорции в пределах 1.3–2.0 м
            var head = an.GetBoneTransform(HumanBodyBones.Head);
            float hy = head ? rig.transform.InverseTransformPoint(head.position).y : 1.5f;
            float want = hero ? 1.5f : Mathf.Clamp(hy, 1.25f, 1.7f);
            if (hy > 0.2f) inst.transform.localScale *= want / hy;
            Skin(inst, path, look, hero);
            foreach (var r in inst.GetComponentsInChildren<Renderer>(true)) { r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.On; r.receiveShadows = true; if (r is SkinnedMeshRenderer sm) sm.updateWhenOffscreen = false; }

            // сокеты: всё, что раньше крепилось к рукам/голове логического скелета, теперь едет за костями модели
            cm.handSocket = Socket(an.GetBoneTransform(HumanBodyBones.RightHand), rig, "HandSocketR");
            var lh = Socket(an.GetBoneTransform(HumanBodyBones.LeftHand), rig, "HandSocketL");
            cm.headSocket = Socket(head, rig, "HeadSocket");
            cm.spineSocket = Socket(an.GetBoneTransform(HumanBodyBones.Chest) ?? an.GetBoneTransform(HumanBodyBones.Spine), rig, "SpineSocket");
            var joints = new HashSet<Transform> { rig.hips, rig.spine, rig.head, rig.shoulderL, rig.shoulderR, rig.elbowL, rig.elbowR, rig.handL, rig.handR, rig.hipL, rig.hipR, rig.kneeL, rig.kneeR };
            Move(rig.handR, cm.handSocket, joints); Move(rig.handL, lh, joints); Move(rig.spine, cm.spineSocket, joints); Move(rig.head, cm.headSocket, joints);
            rig.handR = cm.handSocket; rig.handL = lh; rig.head = cm.headSocket; rig.spine = cm.spineSocket;
            rig.anim.drive = false;
            var top = AssetLib.WorldBounds(inst);
            rig.headTop = Mathf.Max(1.2f, top.max.y - rig.transform.position.y + 0.05f);

            cm._lUp = an.GetBoneTransform(HumanBodyBones.LeftUpperArm); cm._lLo = an.GetBoneTransform(HumanBodyBones.LeftLowerArm); cm._lHand = an.GetBoneTransform(HumanBodyBones.LeftHand);
            cm._rUp = an.GetBoneTransform(HumanBodyBones.RightUpperArm); cm._rLo = an.GetBoneTransform(HumanBodyBones.RightLowerArm); cm._rHand = an.GetBoneTransform(HumanBodyBones.RightHand);
            cm.BuildGraph();
            return cm;
        }

        static Transform Socket(Transform bone, Rig rig, string name)
        {
            var s = new GameObject(name).transform;
            if (bone == null) { s.SetParent(rig.model, false); return s; }
            s.SetParent(bone, false); s.rotation = rig.transform.rotation; s.localScale = new Vector3(1f / Mathf.Max(1e-4f, bone.lossyScale.x), 1f / Mathf.Max(1e-4f, bone.lossyScale.y), 1f / Mathf.Max(1e-4f, bone.lossyScale.z)) * rig.transform.lossyScale.x;
            return s;
        }
        /// <summary>Переносит предметы (не части процедурного тела) на сокет, сохраняя локальное смещение.</summary>
        static void Move(Transform from, Transform to, HashSet<Transform> joints)
        {
            if (from == null || to == null) return;
            var kids = new List<Transform>(); foreach (Transform t in from) if (!joints.Contains(t)) kids.Add(t);
            foreach (var t in kids) { var lp = t.localPosition; var lr = t.localRotation; t.SetParent(to, false); t.localPosition = lp; t.localRotation = lr; }
        }

        static void Skin(GameObject inst, string path, Look look, bool hero)
        {
            if (hero)
            {
                var tex = AssetLib.Tex("Hero/Tex/" + HeroTex(look.a));
                int hat = HatFor(look.tag), glasses = GlassesFor(look.tag);
                foreach (var r in inst.GetComponentsInChildren<Renderer>(true))
                {
                    string n = r.name;
                    if (n.StartsWith("Face_")) r.gameObject.SetActive(n == "Face_0" || n == "Face_00");
                    else if (n.StartsWith("Hat_")) r.gameObject.SetActive(hat > 0 && n == "Hat_" + hat.ToString("00"));
                    else if (n.StartsWith("Glasses_")) r.gameObject.SetActive(glasses > 0 && n == "Glasses_" + glasses.ToString("00"));
                    if (tex != null && (n == "Body" || n.StartsWith("Face_")))
                        foreach (var m in r.materials) if (m.name.StartsWith("Stickman")) { m.mainTexture = tex; m.color = Color.white; }
                }
                return;
            }
            var t2 = AssetLib.Tex(path);
            foreach (var r in inst.GetComponentsInChildren<Renderer>(true))
                foreach (var m in r.materials) if (t2 != null && m.mainTexture == null) { m.mainTexture = t2; m.color = Color.white; }
        }
        static string HeroTex(Color c)
        {
            (string n, Color c)[] all = { ("LightBlue_texture", new Color(0.2f, 0.6f, 0.95f)), ("White_texture", new Color(0.95f, 0.95f, 0.95f)), ("Black_texture", new Color(0.15f, 0.15f, 0.15f)),
                ("Red_texture", new Color(0.85f, 0.25f, 0.25f)), ("Orange_texture", new Color(0.95f, 0.5f, 0.2f)), ("Yellow_texture", new Color(0.95f, 0.85f, 0.25f)),
                ("Green_texture", new Color(0.35f, 0.75f, 0.3f)), ("Purple_texture", new Color(0.4f, 0.35f, 0.8f)), ("Pink_texture", new Color(0.95f, 0.45f, 0.65f)),
                ("Blrown_texture", new Color(0.55f, 0.35f, 0.2f)), ("Skin_texture", new Color(0.88f, 0.7f, 0.56f)) };
            string best = all[0].n; float bd = float.MaxValue;
            foreach (var e in all) { float d = (e.c.r - c.r) * (e.c.r - c.r) + (e.c.g - c.g) * (e.c.g - c.g) + (e.c.b - c.b) * (e.c.b - c.b); if (d < bd) { bd = d; best = e.n; } }
            return best;
        }
        static int SkinIndex(string tag) { string id = tag != null && tag.StartsWith("skin:") ? tag.Substring(5) : tag; int i = 0; foreach (var s in SkinCatalog.All) { if (s.Id == id) return i; i++; } return 0; }
        static int HatFor(string id) { int i = SkinIndex(id); return i == 0 ? 0 : 1 + (i * 7) % 47; }
        static int GlassesFor(string id) { int i = SkinIndex(id); return i % 3 == 2 ? 1 + (i * 5) % 21 : 0; }

        void BuildGraph()
        {
            EnsureClips();
            _graph = PlayableGraph.Create("char_" + name);
            _graph.SetTimeUpdateMode(DirectorUpdateMode.GameTime);
            var output = AnimationPlayableOutput.Create(_graph, "anim", animator);
            foreach (var n in ClipNames) if (_clips.ContainsKey(n)) _names.Add(n);
            _mix = AnimationMixerPlayable.Create(_graph, _names.Count);
            for (int i = 0; i < _names.Count; i++)
            {
                var cp = AnimationClipPlayable.Create(_graph, _clips[_names[i]]);
                cp.SetTime(Random.value * _clips[_names[i]].length);
                _graph.Connect(cp, 0, _mix, i); _mix.SetInputWeight(i, 0);
            }
            _w = new float[_names.Count];
            output.SetSourcePlayable(_mix);
            _graph.Play();
            Apply(true);
        }

        void Update() { Apply(false); }

        void Apply(bool snap)
        {
            if (!_graph.IsValid() || _names.Count == 0) return;
            int t = _names.IndexOf(ClipFor(rig.anim.pose)); if (t < 0) t = Mathf.Max(0, _names.IndexOf("Idle"));
            if (t != _target)
            {
                _target = t;
                var p = _mix.GetInput(t); if (!_clips[_names[t]].isLooping) p.SetTime(0);
            }
            float k = snap ? 1f : 1f - Mathf.Exp(-Time.deltaTime * 12f);
            for (int i = 0; i < _w.Length; i++) { _w[i] = Mathf.Lerp(_w[i], i == t ? 1f : 0f, k); _mix.SetInputWeight(i, _w[i]); }
            var pose = rig.anim.pose;
            float sp = pose == Pose.Run ? Mathf.Lerp(0.85f, 1.2f, rig.anim.speed01) : 1f;
            _mix.GetInput(t).SetSpeed(sp * rig.anim.timeScale);
        }

        void LateUpdate()
        {
            var p = rig.anim.pose;
            if (p == Pose.Hang || p == Pose.PullUp || p == Pose.Climb)
            {
                // вис: обе руки к кромке над головой; при подтягивании локти сгибаются
                float bend = p == Pose.PullUp ? Mathf.Sin(Mathf.Clamp01(rig.anim.PoseTime / 0.7f) * Mathf.PI) : 0f;
                var up = Vector3.up; var fw = rig.transform.forward;
                Point(_lUp, _lLo, Vector3.Slerp(up, -up * 0.2f + fw, bend * 0.6f).normalized);
                Point(_lLo, _lHand, Vector3.Slerp(up, fw, bend * 0.4f).normalized);
                Point(_rUp, _rLo, Vector3.Slerp(up, -up * 0.2f + fw, bend * 0.6f).normalized);
                Point(_rLo, _rHand, Vector3.Slerp(up, fw, bend * 0.4f).normalized);
            }
        }
        static void Point(Transform a, Transform b, Vector3 dir)
        {
            if (a == null || b == null) return;
            var cur = b.position - a.position; if (cur.sqrMagnitude < 1e-6f) return;
            a.rotation = Quaternion.FromToRotation(cur, dir) * a.rotation;
        }

        void OnDestroy() { if (_graph.IsValid()) _graph.Destroy(); }
    }
}
