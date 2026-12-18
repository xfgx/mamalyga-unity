using System.Collections.Generic;
using Mamalyga.Core;
using UnityEngine;

namespace Mamalyga.Game
{
    public static class RigBuilder
    {
        static readonly Color Black = new Color(0.08f, 0.08f, 0.1f), White = new Color(0.96f, 0.96f, 0.96f), Skin = Mats.Hex(0xE6B894u),
            Gold = Mats.Hex(0xE8B830u), Orange = Mats.Hex(0xF08030u), Gray = Mats.Hex(0x8A8F99u), Red = Mats.Hex(0xD83A3Au);

        public static Rig Build(Look look, Transform parent, string name = "Rig")
        {
            var root = new GameObject(name); root.transform.SetParent(parent, false);
            var rig = root.AddComponent<Rig>(); rig.look = look;
            var model = new GameObject("model").transform; model.SetParent(root.transform, false); rig.model = model;
            rig.hips = Node("hips", model, new Vector3(0, 0.95f, 0));
            rig.spine = Node("spine", rig.hips, new Vector3(0, 0.05f, 0));
            rig.head = Node("head", rig.spine, new Vector3(0, 0.72f, 0));
            rig.shoulderL = Node("shL", rig.spine, new Vector3(-0.27f, 0.6f, 0));
            rig.shoulderR = Node("shR", rig.spine, new Vector3(0.27f, 0.6f, 0));
            rig.elbowL = Node("elL", rig.shoulderL, new Vector3(0, -0.32f, 0));
            rig.elbowR = Node("elR", rig.shoulderR, new Vector3(0, -0.32f, 0));
            rig.handL = Node("handL", rig.elbowL, new Vector3(0, -0.3f, 0));
            rig.handR = Node("handR", rig.elbowR, new Vector3(0, -0.3f, 0));
            rig.hipL = Node("hipL", rig.hips, new Vector3(-0.12f, 0, 0));
            rig.hipR = Node("hipR", rig.hips, new Vector3(0.12f, 0, 0));
            rig.kneeL = Node("knL", rig.hipL, new Vector3(0, -0.45f, 0));
            rig.kneeR = Node("knR", rig.hipR, new Vector3(0, -0.45f, 0));

            // модель из сторонних ассетов (стикмен / 100 Avatars), если они скачаны; иначе — процедурное тело
            bool special = look.head == HeadKind.None && look.body == BodyKind.Tiny; // «одни ноги» в шутках остаются процедурными
            string path = special ? null : CharModel.PathFor(look);
            bool asset = path != null && AssetLib.Has(path);
            if (!asset) { Limbs(rig, look); Body(rig, look); Head(rig, look); }
            Prop(rig, look);
            rig.anim = root.AddComponent<ProcAnimator>(); rig.anim.Init(rig);
            if (asset && CharModel.Attach(rig, path, look) == null) { Limbs(rig, look); Body(rig, look); Head(rig, look); }
            root.AddComponent<BlobShadow>();
            return rig;
        }

        static Transform Node(string n, Transform p, Vector3 pos) { var t = new GameObject(n).transform; t.SetParent(p, false); t.localPosition = pos; return t; }
        static GameObject P(Transform t, Shape s, Color c, float x, float y, float z, float sx, float sy, float sz, float ex = 0, float ey = 0, float ez = 0)
            => MeshKit.Part(t, s, Mats.Char(c), new Vector3(x, y, z), new Vector3(sx, sy, sz), new Vector3(ex, ey, ez));
        static GameObject Limb(Transform t, Color c, float r, float len, float y = 0)
            => MeshKit.Mesh(t, MeshKit.Capsule(r, len), Mats.Char(c), new Vector3(0, y, 0), Vector3.one, default, "Limb");
        static readonly List<Vector2> TorsoProfile = new List<Vector2>
        {
            new Vector2(0.001f, -0.06f), new Vector2(0.13f, -0.04f), new Vector2(0.19f, 0.04f), new Vector2(0.205f, 0.2f), new Vector2(0.215f, 0.42f),
            new Vector2(0.23f, 0.56f), new Vector2(0.2f, 0.66f), new Vector2(0.12f, 0.72f), new Vector2(0.001f, 0.74f)
        };
        static void Eyes(Transform h, float y, float z, float spread = 0.09f, float size = 0.07f)
        {
            P(h, Shape.SphereS, White, -spread, y, z, size * 1.4f, size * 1.4f, size * 0.6f);
            P(h, Shape.SphereS, White, spread, y, z, size * 1.4f, size * 1.4f, size * 0.6f);
            P(h, Shape.SphereS, Black, -spread, y, z + 0.02f, size * 0.7f, size * 0.7f, size * 0.5f);
            P(h, Shape.SphereS, Black, spread, y, z + 0.02f, size * 0.7f, size * 0.7f, size * 0.5f);
        }
        static void Face(Transform h, float y, float z, bool mouth = true) { Eyes(h, y, z); if (mouth) P(h, Shape.Box, Black * 1.5f, 0, y - 0.12f, z - 0.01f, 0.12f, 0.025f, 0.02f); }

        static void Limbs(Rig r, Look l)
        {
            bool bird = l.body == BodyKind.PigeonMuscle || l.body == BodyKind.Sparrow;
            bool plain = l.body == BodyKind.Human && l.head == HeadKind.Bald; // синий человечек из видео: всё одного цвета
            Color arm = l.body == BodyKind.Suit || l.body == BodyKind.Coat || l.body == BodyKind.Tracksuit || l.body == BodyKind.Robe ? l.b : l.a;
            Color leg = bird ? Orange : (l.body == BodyKind.Human || l.body == BodyKind.Muscle || l.body == BodyKind.Bubble ? l.a : l.b);
            Color hand = bird ? Gray : (plain ? l.a : Skin);
            Color shoe = plain ? l.a : bird ? Orange : Black * 2.2f;
            float ar = l.body == BodyKind.Muscle || l.body == BodyKind.PigeonMuscle ? 0.1f : 0.068f;
            float lr = bird ? 0.04f : 0.078f;
            foreach (var (sh, el, hd) in new[] { (r.shoulderL, r.elbowL, r.handL), (r.shoulderR, r.elbowR, r.handR) })
            {
                P(sh, Shape.SphereS, arm, 0, 0, 0, ar * 2.3f, ar * 2.3f, ar * 2.3f);
                Limb(sh, arm, ar, 0.34f);
                Limb(el, arm, ar * 0.9f, 0.32f);
                P(hd, Shape.SphereS, hand, 0, -0.03f, 0.01f, 0.13f, 0.15f, 0.11f);
                P(hd, Shape.SphereS, hand, 0, -0.02f, 0.06f, 0.05f, 0.07f, 0.05f, 30, 0, 0); // большой палец
            }
            foreach (var (hip, knee) in new[] { (r.hipL, r.kneeL), (r.hipR, r.kneeR) })
            {
                Limb(hip, leg, lr, 0.47f);
                Limb(knee, leg, lr * 0.92f, 0.47f);
                P(knee, Shape.SphereS, shoe, 0, -0.45f, 0.06f, 0.15f, 0.1f, 0.27f); // округлая стопа
            }
            // таз закрывает стык ног и корпуса в крайних позах
            Color pelvis = bird ? l.a : (l.body == BodyKind.Human || l.body == BodyKind.Muscle || l.body == BodyKind.Bubble ? l.a : l.b);
            P(r.hips, Shape.SphereS, pelvis, 0, 0.02f, 0, 0.36f, 0.24f, 0.26f);
        }

        static void Body(Rig r, Look l)
        {
            var s = r.spine; Color a = l.a, b = l.b;
            switch (l.body)
            {
                case BodyKind.Human: MeshKit.Mesh(s, MeshKit.LatheCached("torso", TorsoProfile, 18), Mats.Char(a), new Vector3(0, 0, 0), new Vector3(1f, 1f, 0.78f), default, "Torso"); break;
                case BodyKind.Suit:
                    P(s, Shape.Box, b, 0, 0.32f, 0, 0.5f, 0.66f, 0.3f); P(s, Shape.Box, White, 0, 0.45f, 0.13f, 0.14f, 0.36f, 0.06f);
                    P(s, Shape.Box, Red, 0, 0.42f, 0.165f, 0.05f, 0.3f, 0.02f); break;
                case BodyKind.Muscle:
                    P(s, Shape.Box, a, 0, 0.32f, 0, 0.62f, 0.66f, 0.34f); P(s, Shape.SphereS, a, -0.17f, 0.5f, 0.12f, 0.3f, 0.24f, 0.18f); P(s, Shape.SphereS, a, 0.17f, 0.5f, 0.12f, 0.3f, 0.24f, 0.18f);
                    P(s, Shape.SphereS, a, -0.34f, 0.6f, 0, 0.26f, 0.26f, 0.26f); P(s, Shape.SphereS, a, 0.34f, 0.6f, 0, 0.26f, 0.26f, 0.26f); break;
                case BodyKind.PigeonMuscle:
                    P(s, Shape.Box, a, 0, 0.3f, 0, 0.66f, 0.62f, 0.38f);
                    P(s, Shape.SphereS, Mats.Hex(0xB9BFD0u), -0.17f, 0.48f, 0.15f, 0.34f, 0.28f, 0.2f); P(s, Shape.SphereS, Mats.Hex(0xB9BFD0u), 0.17f, 0.48f, 0.15f, 0.34f, 0.28f, 0.2f);
                    for (int i = 0; i < 3; i++) { P(s, Shape.Box, Mats.Hex(0xA9AFC0u), -0.07f, 0.26f - i * 0.1f, 0.19f, 0.1f, 0.08f, 0.04f); P(s, Shape.Box, Mats.Hex(0xA9AFC0u), 0.07f, 0.26f - i * 0.1f, 0.19f, 0.1f, 0.08f, 0.04f); }
                    P(s, Shape.SphereS, Mats.Hex(0x6E9A7Au), 0, 0.68f, 0.05f, 0.4f, 0.16f, 0.32f); // переливчатая шея
                    P(s, Shape.SphereS, b, -0.22f, 0.45f, -0.22f, 0.12f, 0.3f, 0.06f, 0, 0, 25); P(s, Shape.SphereS, b, 0.22f, 0.45f, -0.22f, 0.12f, 0.3f, 0.06f, 0, 0, -25); // крошечные крылья
                    break;
                case BodyKind.Sparrow:
                    P(s, Shape.SphereS, a, 0, 0.3f, 0, 0.56f, 0.6f, 0.5f); P(s, Shape.SphereS, Mats.Hex(0xE8D8B8u), 0, 0.28f, 0.12f, 0.36f, 0.4f, 0.3f);
                    P(s, Shape.SphereS, b, -0.28f, 0.32f, -0.05f, 0.1f, 0.3f, 0.2f); P(s, Shape.SphereS, b, 0.28f, 0.32f, -0.05f, 0.1f, 0.3f, 0.2f);
                    P(s, Shape.Box, b, 0, 0.1f, -0.3f, 0.2f, 0.05f, 0.25f, 30, 0, 0); break;
                case BodyKind.Coat:
                    P(s, Shape.Cone, b, 0, 0.05f, 0, 0.7f, 1.2f, 0.52f); P(s, Shape.CylS, b, 0, 0.42f, 0, 0.5f, 0.5f, 0.34f);
                    P(s, Shape.Box, Black, 0, 0.1f, 0.2f, 0.4f, 0.06f, 0.06f); break;
                case BodyKind.Paper:
                    for (int i = 0; i < 4; i++) P(s, Shape.Box, White * (0.95f + i * 0.01f), (i - 1.5f) * 0.02f, 0.32f + i * 0.02f, (i - 1.5f) * 0.05f, 0.52f, 0.7f, 0.03f, 0, 0, (i - 1.5f) * 5f);
                    for (int i = 0; i < 5; i++) P(s, Shape.Box, Black, -0.05f + (i % 2) * 0.06f, 0.2f + i * 0.09f, 0.11f, 0.3f, 0.05f, 0.01f);
                    TextKit.Make(s, "Страница 1 из 1", new Vector3(0, 0.36f, -0.2f), 0.09f, Black); break; // читается со спины — камера обычно сзади
                case BodyKind.Bubble:
                    P(s, Shape.CylS, a, 0, 0.32f, 0, 0.5f, 0.66f, 0.36f);
                    for (int i = 0; i < 14; i++) { float ang = i * 2.4f; P(s, Shape.SphereS, new Color(0.85f, 0.95f, 1f), Mathf.Cos(ang) * 0.26f, 0.08f + (i % 7) * 0.09f, Mathf.Sin(ang) * 0.2f, 0.12f, 0.12f, 0.12f); }
                    break;
                case BodyKind.Fridge:
                    P(s, Shape.Box, a, 0, 0.55f, 0, 0.7f, 1.25f, 0.6f); P(s, Shape.Box, b, 0, 0.62f, 0.305f, 0.68f, 0.02f, 0.01f);
                    P(s, Shape.Box, Gray, 0.27f, 0.85f, 0.32f, 0.04f, 0.3f, 0.04f); P(s, Shape.Box, Gray, 0.27f, 0.3f, 0.32f, 0.04f, 0.3f, 0.04f);
                    P(s, Shape.Disc, Red, -0.15f, 0.95f, 0.31f, 0.1f, 1, 0.1f, 90, 0, 0); P(s, Shape.Disc, Gold, 0.05f, 1.0f, 0.31f, 0.08f, 1, 0.08f, 90, 0, 0);
                    Eyes(s, 0.98f, 0.31f, 0.12f, 0.06f); r.headTop = 2.1f; break;
                case BodyKind.Cabinet:
                    P(s, Shape.Box, a, 0, 0.45f, 0, 0.66f, 0.95f, 0.5f);
                    for (int i = 0; i < 3; i++) { P(s, Shape.Box, b, 0, 0.17f + i * 0.29f, 0.255f, 0.6f, 0.25f, 0.02f); P(s, Shape.Box, Gold, 0, 0.17f + i * 0.29f, 0.27f, 0.12f, 0.03f, 0.03f); }
                    var n = TextKit.Make(s, "Окно 4", new Vector3(0, 0.98f, 0.26f), 0.1f, Black); n.transform.localEulerAngles = new Vector3(0, 180, 0); Eyes(s, 0.78f, 0.27f, 0.12f, 0.05f); r.headTop = 1.95f; break;
                case BodyKind.Robe:
                    P(s, Shape.Cone, a == b ? b * 0.8f : b, 0, -0.1f, 0, 0.75f, 1.4f, 0.6f); P(s, Shape.CylS, b, 0, 0.42f, 0, 0.46f, 0.5f, 0.34f); break;
                case BodyKind.Tracksuit:
                    P(s, Shape.CylS, b, 0, 0.32f, 0, 0.48f, 0.66f, 0.34f); P(s, Shape.Box, White, -0.2f, 0.32f, 0.08f, 0.03f, 0.62f, 0.2f); P(s, Shape.Box, White, 0.2f, 0.32f, 0.08f, 0.03f, 0.62f, 0.2f);
                    P(s, Shape.Box, Gold, 0, 0.58f, 0.17f, 0.06f, 0.06f, 0.02f); break;
                case BodyKind.Wide: P(s, Shape.SphereS, a, 0, 0.3f, 0.05f, 0.75f, 0.78f, 0.62f); break;
                case BodyKind.Tiny: MeshKit.Mesh(s, MeshKit.LatheCached("torso", TorsoProfile, 18), Mats.Char(a), new Vector3(0, -0.02f, 0), new Vector3(0.8f, 0.82f, 0.66f), default, "Torso"); break;
                case BodyKind.Passport:
                    P(s, Shape.Box, a, 0, 0.34f, 0, 0.54f, 0.72f, 0.3f); P(s, Shape.Disc, Gold, 0, 0.42f, 0.152f, 0.22f, 1, 0.22f, 90, 0, 0);
                    TextKit.Make(s, "ПАСПОРТ", new Vector3(0, 0.18f, 0.16f), 0.08f, Gold).transform.localEulerAngles = new Vector3(0, 180, 0); break;
                case BodyKind.Vest:
                    P(s, Shape.CylS, a, 0, 0.32f, 0, 0.46f, 0.66f, 0.32f); P(s, Shape.CylS, b, 0, 0.36f, 0, 0.5f, 0.5f, 0.36f);
                    P(s, Shape.Box, Gold, 0, 0.3f, 0.18f, 0.48f, 0.05f, 0.02f); break;
            }
        }

        static void Head(Rig r, Look l)
        {
            var h = r.head; Color a = l.a, b = l.b;
            if (l.body == BodyKind.Fridge || l.body == BodyKind.Cabinet) { r.headTop = l.body == BodyKind.Fridge ? 2.1f : 1.95f; return; }
            switch (l.head)
            {
                case HeadKind.Bald:
                    {
                        bool hero = l.body == BodyKind.Human && a.b > 0.8f && a.r < 0.4f;
                        Color hc = l.body == BodyKind.Human ? a : Skin;
                        Limb(h, hc, 0.07f, 0.16f, 0.1f); // шея
                        P(h, Shape.SphereS, hc, 0, hero ? 0.3f : 0.26f, 0, hero ? 0.6f : 0.52f, hero ? 0.62f : 0.56f, hero ? 0.58f : 0.5f);
                        if (!hero) Face(h, 0.28f, 0.22f);
                        break;
                    }
                case HeadKind.Intercom:
                    P(h, Shape.Box, a, 0, 0.26f, 0, 0.42f, 0.56f, 0.24f); P(h, Shape.Box, Black, 0, 0.4f, 0.12f, 0.3f, 0.14f, 0.02f);
                    for (int i = 0; i < 9; i++) P(h, Shape.Box, Gray * 1.3f, -0.1f + (i % 3) * 0.1f, 0.24f - (i / 3) * 0.08f, 0.125f, 0.06f, 0.05f, 0.02f);
                    P(h, Shape.Disc, Red, 0.13f, 0.42f, 0.125f, 0.05f, 1, 0.05f, 90, 0, 0); break;
                case HeadKind.TapeRoll:
                    P(h, Shape.CylS, a, 0, 0.26f, 0, 0.5f, 0.42f, 0.5f, 0, 0, 90); P(h, Shape.CylS, Gray, 0, 0.26f, 0, 0.16f, 0.44f, 0.16f, 0, 0, 90);
                    Eyes(h, 0.34f, 0.25f); break;
                case HeadKind.Pigeon:
                    P(h, Shape.SphereS, Gray, 0, 0.24f, 0, 0.46f, 0.48f, 0.5f); P(h, Shape.SphereS, Skin, 0, 0.22f, 0.15f, 0.32f, 0.36f, 0.2f); // взрослое человеческое лицо
                    Face(h, 0.26f, 0.25f); P(h, Shape.Cone, Mats.Hex(0x3A3A40u), 0, 0.17f, 0.29f, 0.07f, 0.12f, 0.07f, 90, 0, 0); break;
                case HeadKind.Sparrow:
                    P(h, Shape.SphereS, a, 0, 0.2f, 0, 0.4f, 0.4f, 0.42f); P(h, Shape.SphereS, Mats.Hex(0x5A3A2Au), 0, 0.32f, -0.02f, 0.36f, 0.18f, 0.36f);
                    Eyes(h, 0.24f, 0.18f, 0.08f, 0.06f); P(h, Shape.Cone, Mats.Hex(0x303030u), 0, 0.16f, 0.24f, 0.06f, 0.12f, 0.06f, 90, 0, 0); break;
                case HeadKind.Router:
                    P(h, Shape.Box, a, 0, 0.14f, 0, 0.52f, 0.14f, 0.36f);
                    for (int i = 0; i < 3; i++) P(h, Shape.Cyl6, a, -0.18f + i * 0.18f, 0.38f, -0.1f, 0.03f, 0.36f, 0.03f, 0, 0, (i - 1) * 15f);
                    for (int i = 0; i < 4; i++) P(h, Shape.SphereS, i == 3 ? Red : Mats.Hex(0x30E060u), -0.15f + i * 0.1f, 0.14f, 0.18f, 0.04f, 0.04f, 0.03f); break;
                case HeadKind.Camcorder:
                    P(h, Shape.Box, a, 0, 0.24f, -0.02f, 0.3f, 0.32f, 0.5f); P(h, Shape.CylS, Black, 0, 0.26f, 0.27f, 0.22f, 0.16f, 0.22f, 90, 0, 0);
                    P(h, Shape.SphereS, Red, 0.1f, 0.42f, 0.1f, 0.05f, 0.05f, 0.05f); break;
                case HeadKind.Peephole:
                    P(h, Shape.CylS, Mats.Hex(0xC8A040u), 0, 0.26f, 0, 0.44f, 0.3f, 0.44f, 90, 0, 0); P(h, Shape.SphereS, Mats.Hex(0x9AC8E8u), 0, 0.26f, 0.15f, 0.26f, 0.26f, 0.12f);
                    P(h, Shape.SphereS, Black, 0, 0.26f, 0.2f, 0.09f, 0.09f, 0.05f); break;
                case HeadKind.PhotoCam:
                    P(h, Shape.Box, a, 0, 0.24f, 0, 0.5f, 0.32f, 0.26f); P(h, Shape.CylS, Black, 0, 0.22f, 0.18f, 0.2f, 0.14f, 0.2f, 90, 0, 0);
                    P(h, Shape.Box, White, 0.16f, 0.43f, 0, 0.12f, 0.06f, 0.08f); break;
                case HeadKind.AlarmClock:
                    P(h, Shape.CylS, a, 0, 0.26f, 0, 0.5f, 0.2f, 0.5f, 90, 0, 0); P(h, Shape.Disc, White, 0, 0.26f, 0.105f, 0.42f, 1, 0.42f, 90, 0, 0);
                    P(h, Shape.Box, Black, 0, 0.32f, 0.11f, 0.02f, 0.14f, 0.01f); P(h, Shape.Box, Black, 0.04f, 0.26f, 0.11f, 0.1f, 0.02f, 0.01f);
                    P(h, Shape.SphereS, b, -0.16f, 0.52f, 0, 0.16f, 0.12f, 0.16f); P(h, Shape.SphereS, b, 0.16f, 0.52f, 0, 0.16f, 0.12f, 0.16f); break;
                case HeadKind.CalendarPage:
                    P(h, Shape.Box, a, 0, 0.26f, 0, 0.46f, 0.52f, 0.06f); P(h, Shape.Box, Red, 0, 0.47f, 0.01f, 0.46f, 0.1f, 0.07f);
                    TextKit.Make(h, "ПН", new Vector3(0, 0.22f, 0.04f), 0.16f, Black).transform.localEulerAngles = new Vector3(0, 180, 0); break;
                case HeadKind.Spring:
                    for (int i = 0; i < 6; i++) P(h, Shape.CylS, Gold, 0, 0.06f + i * 0.08f, 0, 0.42f - i * 0.02f, 0.04f, 0.42f - i * 0.02f, 0, i * 30f, 8);
                    P(h, Shape.SphereS, Gold, 0, 0.56f, 0, 0.34f, 0.12f, 0.34f); break;
                case HeadKind.DocStack:
                    for (int i = 0; i < 5; i++) P(h, Shape.Box, White, 0, 0.08f + i * 0.09f, 0, 0.42f, 0.07f, 0.32f, 0, i * 7f, 0);
                    P(h, Shape.Box, Black, 0, 0.32f, 0.165f, 0.3f, 0.06f, 0.01f); P(h, Shape.Box, Black, 0.05f, 0.2f, 0.165f, 0.22f, 0.05f, 0.01f); break;
                case HeadKind.Kettle:
                    P(h, Shape.SphereS, a, 0, 0.24f, 0, 0.52f, 0.46f, 0.52f); P(h, Shape.Cyl6, Black, 0, 0.5f, 0, 0.14f, 0.06f, 0.14f);
                    P(h, Shape.Cyl6, a, 0, 0.22f, 0.3f, 0.07f, 0.24f, 0.07f, 60, 0, 0); P(h, Shape.Box, Black, 0, 0.34f, -0.28f, 0.06f, 0.24f, 0.06f);
                    P(h, Shape.Box, Black, -0.1f, 0.33f, 0.24f, 0.12f, 0.03f, 0.02f, 0, 0, -20); P(h, Shape.Box, Black, 0.1f, 0.33f, 0.24f, 0.12f, 0.03f, 0.02f, 0, 0, 20); Eyes(h, 0.27f, 0.23f); break;
                case HeadKind.Shrimp:
                    P(h, Shape.SphereS, a, 0, 0.24f, 0, 0.4f, 0.5f, 0.44f); for (int i = 0; i < 3; i++) P(h, Shape.Cyl6, a * 0.9f, 0, 0.42f - i * 0.1f, -0.1f, 0.42f, 0.04f, 0.42f);
                    P(h, Shape.Cyl6, Red, -0.08f, 0.6f, 0.08f, 0.015f, 0.4f, 0.015f, 30, 0, 20); P(h, Shape.Cyl6, Red, 0.08f, 0.6f, 0.08f, 0.015f, 0.4f, 0.015f, 30, 0, -20); Eyes(h, 0.3f, 0.2f); break;
                case HeadKind.Capybara:
                    P(h, Shape.Box, a, 0, 0.24f, 0.05f, 0.44f, 0.38f, 0.6f); P(h, Shape.Box, a * 0.8f, 0, 0.2f, 0.36f, 0.34f, 0.24f, 0.08f);
                    P(h, Shape.SphereS, a, -0.16f, 0.45f, -0.12f, 0.1f, 0.1f, 0.06f); P(h, Shape.SphereS, a, 0.16f, 0.45f, -0.12f, 0.1f, 0.1f, 0.06f);
                    P(h, Shape.SphereS, Black, -0.13f, 0.32f, 0.22f, 0.05f, 0.05f, 0.05f); P(h, Shape.SphereS, Black, 0.13f, 0.32f, 0.22f, 0.05f, 0.05f, 0.05f); break;
                case HeadKind.BagHead:
                    P(h, Shape.Box, a, 0, 0.28f, 0, 0.5f, 0.6f, 0.36f); P(h, Shape.Box, a, -0.14f, 0.64f, 0, 0.06f, 0.18f, 0.2f); P(h, Shape.Box, a, 0.14f, 0.64f, 0, 0.06f, 0.18f, 0.2f);
                    P(h, Shape.Box, b, 0, 0.2f, 0.185f, 0.3f, 0.2f, 0.01f); Eyes(h, 0.38f, 0.19f); break;
                case HeadKind.Box:
                    P(h, Shape.Box, Mats.Hex(0xC8955Au), 0, 0.26f, 0, 0.5f, 0.5f, 0.5f); P(h, Shape.Box, Mats.Hex(0xE8D8A0u), 0, 0.52f, 0, 0.5f, 0.02f, 0.12f); Face(h, 0.3f, 0.255f); break;
                case HeadKind.Tv:
                    P(h, Shape.Box, a, 0, 0.26f, -0.05f, 0.62f, 0.5f, 0.4f); P(h, Shape.Box, Mats.Hex(0x7AB8E0u), 0, 0.26f, 0.155f, 0.5f, 0.38f, 0.01f);
                    Face(h, 0.3f, 0.165f); P(h, Shape.Cyl6, Black, -0.1f, 0.6f, -0.05f, 0.015f, 0.3f, 0.015f, 0, 0, 25); P(h, Shape.Cyl6, Black, 0.1f, 0.6f, -0.05f, 0.015f, 0.3f, 0.015f, 0, 0, -25); break;
                case HeadKind.Microwave:
                    P(h, Shape.Box, a, 0, 0.24f, 0, 0.62f, 0.4f, 0.42f); P(h, Shape.Box, Black, -0.08f, 0.24f, 0.21f, 0.36f, 0.3f, 0.01f); P(h, Shape.Box, Mats.Hex(0x40E080u), 0.22f, 0.32f, 0.21f, 0.1f, 0.05f, 0.01f);
                    Eyes(h, 0.26f, 0.22f, 0.08f, 0.05f); break;
                case HeadKind.TrafficLight:
                    P(h, Shape.Box, a, 0, 0.36f, 0, 0.28f, 0.74f, 0.26f);
                    P(h, Shape.SphereS, Red, 0, 0.6f, 0.13f, 0.17f, 0.17f, 0.08f); P(h, Shape.SphereS, Gold, 0, 0.38f, 0.13f, 0.17f, 0.17f, 0.08f); P(h, Shape.SphereS, Mats.Hex(0x30C050u), 0, 0.16f, 0.13f, 0.17f, 0.17f, 0.08f); break;
                case HeadKind.Cone:
                    P(h, Shape.Cone, a, 0, 0.32f, 0, 0.46f, 0.66f, 0.46f); P(h, Shape.CylS, White, 0, 0.36f, 0, 0.32f, 0.08f, 0.32f); P(h, Shape.Box, a * 0.8f, 0, 0.02f, 0, 0.5f, 0.04f, 0.5f); Eyes(h, 0.2f, 0.18f); break;
                case HeadKind.Brick:
                    P(h, Shape.Box, a, 0, 0.24f, 0, 0.5f, 0.36f, 0.3f); P(h, Shape.Box, b, 0, 0.24f, 0.155f, 0.5f, 0.02f, 0.01f); Face(h, 0.3f, 0.16f); break;
                case HeadKind.Cabbage:
                    for (int i = 0; i < 5; i++) P(h, Shape.SphereS, a * (0.85f + i * 0.04f), 0, 0.26f, 0, 0.56f - i * 0.04f, 0.5f - i * 0.03f, 0.56f - i * 0.04f, 0, i * 40f, i * 9f);
                    Face(h, 0.28f, 0.27f); break;
                case HeadKind.Pelmen:
                    P(h, Shape.SphereS, a, 0, 0.22f, 0, 0.6f, 0.36f, 0.44f); P(h, Shape.Box, a * 0.92f, 0, 0.4f, 0, 0.5f, 0.06f, 0.06f); Face(h, 0.24f, 0.21f); break;
                case HeadKind.Bucket:
                    P(h, Shape.Cone, a, 0, 0.26f, 0, 0.48f, 0.46f, 0.48f, 180, 0, 0); P(h, Shape.CylS, Gray, 0, 0.45f, 0, 0.5f, 0.02f, 0.5f); Face(h, 0.24f, 0.2f); break;
                case HeadKind.Mailbox:
                    P(h, Shape.Box, a, 0, 0.26f, 0, 0.46f, 0.5f, 0.3f); P(h, Shape.Box, Black, 0, 0.42f, 0.155f, 0.3f, 0.04f, 0.01f); TextKit.Make(h, "ПОЧТА", new Vector3(0, 0.16f, 0.16f), 0.07f, White).transform.localEulerAngles = new Vector3(0, 180, 0); Eyes(h, 0.3f, 0.16f); break;
                case HeadKind.WallClock:
                    P(h, Shape.CylS, a, 0, 0.26f, 0, 0.52f, 0.1f, 0.52f, 90, 0, 0); P(h, Shape.Box, Black, 0, 0.32f, 0.06f, 0.02f, 0.15f, 0.01f); P(h, Shape.Box, Black, 0.05f, 0.26f, 0.06f, 0.12f, 0.02f, 0.01f); break;
                case HeadKind.Cactus:
                    P(h, Shape.CylS, a, 0, 0.3f, 0, 0.36f, 0.6f, 0.36f); P(h, Shape.Cyl6, a, -0.24f, 0.36f, 0, 0.12f, 0.24f, 0.12f, 0, 0, 30); P(h, Shape.SphereS, Mats.Hex(0xF070A0u), 0, 0.62f, 0, 0.14f, 0.1f, 0.14f); Face(h, 0.32f, 0.18f); break;
                case HeadKind.Fish:
                    P(h, Shape.SphereS, a, 0, 0.26f, 0.05f, 0.32f, 0.42f, 0.66f); P(h, Shape.Cone, a, 0, 0.26f, -0.38f, 0.34f, 0.2f, 0.06f, -90, 0, 0);
                    Eyes(h, 0.3f, 0.2f, 0.12f, 0.06f); P(h, Shape.SphereS, Black, 0, 0.18f, 0.36f, 0.12f, 0.06f, 0.04f); break;
                case HeadKind.Stamp:
                    P(h, Shape.CylS, a, 0, 0.12f, 0, 0.5f, 0.16f, 0.5f); P(h, Shape.Cyl6, Mats.Hex(0x6A4A2Au), 0, 0.36f, 0, 0.16f, 0.34f, 0.16f); P(h, Shape.SphereS, Mats.Hex(0x6A4A2Au), 0, 0.56f, 0, 0.24f, 0.18f, 0.24f); Eyes(h, 0.14f, 0.24f); break;
                case HeadKind.Loaf:
                    P(h, Shape.SphereS, a, 0, 0.24f, 0, 0.5f, 0.36f, 0.72f); for (int i = 0; i < 4; i++) P(h, Shape.Box, a * 0.75f, 0, 0.42f, -0.24f + i * 0.16f, 0.36f, 0.03f, 0.04f, 0, 20, 0); Face(h, 0.26f, 0.34f); break;
                case HeadKind.Cutlet:
                    P(h, Shape.SphereS, a, 0, 0.22f, 0, 0.56f, 0.32f, 0.46f); Face(h, 0.24f, 0.21f); break;
                case HeadKind.Sock:
                    P(h, Shape.CylS, a, 0, 0.32f, 0, 0.36f, 0.6f, 0.36f); P(h, Shape.CylS, Red, 0, 0.58f, 0, 0.37f, 0.08f, 0.37f); P(h, Shape.SphereS, a, 0, 0.04f, 0.12f, 0.36f, 0.26f, 0.5f); Eyes(h, 0.38f, 0.18f); break;
                case HeadKind.Calculator:
                    P(h, Shape.Box, a, 0, 0.28f, 0, 0.42f, 0.56f, 0.12f); P(h, Shape.Box, Mats.Hex(0xA8C8A0u), 0, 0.46f, 0.065f, 0.34f, 0.12f, 0.01f);
                    for (int i = 0; i < 12; i++) P(h, Shape.Box, Gray * 1.4f, -0.12f + (i % 3) * 0.12f, 0.32f - (i / 3) * 0.08f, 0.065f, 0.08f, 0.05f, 0.01f); break;
                case HeadKind.Dice:
                    P(h, Shape.Box, a, 0, 0.26f, 0, 0.48f, 0.48f, 0.48f, 0, 20, 0);
                    for (int i = 0; i < 6; i++) P(h, Shape.SphereS, Black, -0.12f + (i % 2) * 0.24f, 0.4f - (i / 2) * 0.13f, 0.24f, 0.08f, 0.08f, 0.03f).transform.RotateAround(h.position, Vector3.up, 20f); break;
                case HeadKind.Speaker:
                    P(h, Shape.Box, a, 0, 0.3f, 0, 0.46f, 0.6f, 0.36f); P(h, Shape.CylS, Gray, 0, 0.2f, 0.18f, 0.32f, 0.04f, 0.32f, 90, 0, 0); P(h, Shape.CylS, Gray, 0, 0.47f, 0.18f, 0.16f, 0.04f, 0.16f, 90, 0, 0); break;
                case HeadKind.Fan:
                    P(h, Shape.CylS, Gray, 0, 0.3f, 0, 0.56f, 0.06f, 0.56f, 90, 0, 0);
                    for (int i = 0; i < 3; i++) P(h, Shape.SphereS, a, 0, 0.3f, 0.05f, 0.14f, 0.24f, 0.02f, 0, 0, i * 120f).transform.localPosition += Quaternion.Euler(0, 0, i * 120f) * new Vector3(0, 0.12f, 0);
                    Eyes(h, 0.3f, 0.08f, 0.04f, 0.04f); break;
                case HeadKind.Lamp:
                    P(h, Shape.Cone, a, 0, 0.36f, 0, 0.6f, 0.4f, 0.6f); P(h, Shape.Cyl6, Gray, 0, 0.06f, 0, 0.05f, 0.2f, 0.05f); P(h, Shape.SphereS, Gold * 1.2f, 0, 0.18f, 0, 0.16f, 0.16f, 0.16f); break;
                case HeadKind.Mannequin:
                    P(h, Shape.SphereS, a, 0, 0.26f, 0, 0.42f, 0.56f, 0.44f); P(h, Shape.Box, a * 0.9f, 0, 0.26f, 0.21f, 0.04f, 0.14f, 0.06f); break;
                case HeadKind.Granny:
                    P(h, Shape.SphereS, Skin, 0, 0.24f, 0, 0.46f, 0.5f, 0.46f); Face(h, 0.26f, 0.21f);
                    P(h, Shape.SphereS, b, 0, 0.36f, -0.04f, 0.56f, 0.4f, 0.56f); P(h, Shape.Cone, b, 0, 0.12f, 0.2f, 0.14f, 0.14f, 0.04f, 180, 0, 0); break;
                case HeadKind.Moustache:
                    P(h, Shape.SphereS, Skin, 0, 0.24f, 0, 0.5f, 0.54f, 0.48f); Face(h, 0.3f, 0.22f, false);
                    P(h, Shape.Box, Mats.Hex(0x4A3020u), 0, 0.17f, 0.23f, 0.26f, 0.06f, 0.05f); P(h, Shape.SphereS, Mats.Hex(0x4A3020u), 0, 0.48f, -0.02f, 0.5f, 0.14f, 0.46f); break;
                case HeadKind.Helmet:
                    P(h, Shape.SphereS, Skin, 0, 0.22f, 0, 0.46f, 0.5f, 0.46f); Face(h, 0.24f, 0.21f); P(h, Shape.SphereS, a, 0, 0.34f, 0, 0.54f, 0.36f, 0.54f); P(h, Shape.Box, a, 0, 0.33f, 0.24f, 0.5f, 0.04f, 0.12f); break;
                case HeadKind.Crown:
                    P(h, Shape.SphereS, Skin, 0, 0.24f, 0, 0.46f, 0.5f, 0.46f); Face(h, 0.26f, 0.21f);
                    for (int i = 0; i < 5; i++) { float an = i * Mathf.PI * 2 / 5; P(h, Shape.Cone, Gold, Mathf.Cos(an) * 0.15f, 0.56f, Mathf.Sin(an) * 0.15f, 0.1f, 0.16f, 0.1f); } P(h, Shape.CylS, Gold, 0, 0.48f, 0, 0.36f, 0.06f, 0.36f); break;
                case HeadKind.Bun:
                    P(h, Shape.SphereS, Skin, 0, 0.24f, 0, 0.46f, 0.5f, 0.46f); Face(h, 0.26f, 0.21f); P(h, Shape.SphereS, a, 0, 0.38f, -0.04f, 0.5f, 0.3f, 0.5f); P(h, Shape.SphereS, a, 0, 0.58f, -0.06f, 0.24f, 0.2f, 0.24f); break;
                case HeadKind.Headphones:
                    P(h, Shape.SphereS, Skin, 0, 0.24f, 0, 0.46f, 0.5f, 0.46f); Face(h, 0.26f, 0.21f); P(h, Shape.CylS, b, -0.24f, 0.26f, 0, 0.18f, 0.08f, 0.18f, 0, 0, 90); P(h, Shape.CylS, b, 0.24f, 0.26f, 0, 0.18f, 0.08f, 0.18f, 0, 0, 90);
                    P(h, Shape.Box, b, 0, 0.52f, 0, 0.5f, 0.05f, 0.06f); break;
                case HeadKind.Snail:
                    P(h, Shape.SphereS, a, 0, 0.22f, 0.08f, 0.36f, 0.36f, 0.36f); Face(h, 0.24f, 0.25f); P(h, Shape.SphereS, b, 0, 0.36f, -0.2f, 0.5f, 0.5f, 0.32f, 0, 90, 0);
                    P(h, Shape.Cyl6, a, -0.08f, 0.44f, 0.12f, 0.03f, 0.24f, 0.03f, 0, 0, 15); P(h, Shape.Cyl6, a, 0.08f, 0.44f, 0.12f, 0.03f, 0.24f, 0.03f, 0, 0, -15); break;
                case HeadKind.Mitten:
                    P(h, Shape.SphereS, a, 0, 0.28f, 0, 0.42f, 0.6f, 0.26f); P(h, Shape.SphereS, a, -0.22f, 0.22f, 0, 0.16f, 0.26f, 0.16f, 0, 0, 30); P(h, Shape.CylS, b, 0, 0.0f, 0, 0.44f, 0.1f, 0.3f); Eyes(h, 0.32f, 0.12f); break;
                case HeadKind.Onion:
                    P(h, Shape.SphereS, a, 0, 0.24f, 0, 0.52f, 0.52f, 0.52f); P(h, Shape.Cone, a, 0, 0.58f, 0, 0.14f, 0.26f, 0.14f); Face(h, 0.26f, 0.24f);
                    P(h, Shape.SphereS, Mats.Hex(0x80C0F0u), -0.1f, 0.18f, 0.25f, 0.04f, 0.08f, 0.03f); break;
                case HeadKind.Toaster:
                    P(h, Shape.Box, a, 0, 0.26f, 0, 0.5f, 0.42f, 0.32f); P(h, Shape.Box, Black, -0.1f, 0.47f, 0, 0.06f, 0.02f, 0.24f); P(h, Shape.Box, Black, 0.1f, 0.47f, 0, 0.06f, 0.02f, 0.24f);
                    P(h, Shape.Box, Mats.Hex(0xD9A55Au), 0.1f, 0.55f, 0, 0.05f, 0.14f, 0.2f); Eyes(h, 0.28f, 0.165f); break;
                case HeadKind.None: break;
            }
        }

        static void Prop(Rig r, Look l)
        {
            var h = r.handR; var s = r.spine; Color b = l.b;
            switch (l.prop)
            {
                case PropKind.Gavel: P(h, Shape.Cyl6, Mats.Hex(0x7A4A2Au), 0, -0.1f, 0.1f, 0.04f, 0.3f, 0.04f, 90, 0, 0); P(h, Shape.CylS, Mats.Hex(0x7A4A2Au), 0, -0.1f, 0.25f, 0.12f, 0.2f, 0.12f, 0, 0, 90); break;
                case PropKind.Drill: P(h, Shape.Box, Mats.Hex(0xE0C020u), 0, -0.08f, 0.12f, 0.12f, 0.2f, 0.3f); P(h, Shape.Cyl6, Gray, 0, -0.02f, 0.34f, 0.03f, 0.2f, 0.03f, 90, 0, 0); break;
                case PropKind.ReceiptTail: for (int i = 0; i < 6; i++) P(s, Shape.Box, White, 0, 0.5f - i * 0.12f, -0.2f - i * 0.18f, 0.22f, 0.01f, 0.2f, 30, 0, 0); break;
                case PropKind.Barsetka: P(s, Shape.Box, Black * 2, 0.22f, 0.05f, 0.12f, 0.36f, 0.3f, 0.16f); P(s, Shape.Box, Black * 2, 0, 0.38f, 0.12f, 0.6f, 0.03f, 0.02f, 0, 0, 45); break;
                case PropKind.Phone: P(r.handL, Shape.Box, Black, 0, -0.05f, 0.04f, 0.06f, 0.14f, 0.02f); break;
                case PropKind.BigBox: P(r.model, Shape.Box, Mats.Hex(0xC8955Au), 0, 2.05f, 0.1f, 1.1f, 0.85f, 0.9f); P(r.model, Shape.Box, Mats.Hex(0xE8D8A0u), 0, 2.48f, 0.1f, 1.1f, 0.02f, 0.2f); break;
                case PropKind.Podium:
                    P(r.model, Shape.Box, Mats.Hex(0x7A4A2Au), 0, 0.75f, 0.6f, 0.7f, 1.1f, 0.4f); P(r.model, Shape.Disc, Gold, 0, 1.0f, 0.81f, 0.3f, 1, 0.3f, 90, 0, 0);
                    P(r.model, Shape.CylS, Black, -0.3f, 0.12f, 0.6f, 0.2f, 0.06f, 0.2f, 0, 0, 90); P(r.model, Shape.CylS, Black, 0.3f, 0.12f, 0.6f, 0.2f, 0.06f, 0.2f, 0, 0, 90); break;
                case PropKind.OfficeChair:
                    P(r.model, Shape.Box, Black * 2, 0, 0.55f, -0.1f, 0.55f, 0.08f, 0.5f); P(r.model, Shape.Box, Black * 2, 0, 0.95f, -0.38f, 0.5f, 0.7f, 0.08f);
                    P(r.model, Shape.Cyl6, Gray, 0, 0.3f, -0.1f, 0.06f, 0.5f, 0.06f); P(r.model, Shape.Disc, Gray, 0, 0.06f, -0.1f, 0.6f, 1, 0.6f); break;
                case PropKind.Briefcase: P(h, Shape.Box, Mats.Hex(0x4A2A1Au), 0, -0.2f, 0, 0.1f, 0.3f, 0.4f); break;
                case PropKind.Broom: P(h, Shape.Cyl6, Mats.Hex(0xA07040u), 0, -0.2f, 0, 0.04f, 1.2f, 0.04f); P(h, Shape.Cone, Mats.Hex(0xD0B060u), 0, -0.85f, 0, 0.3f, 0.3f, 0.3f, 180, 0, 0); break;
                case PropKind.Umbrella: P(h, Shape.Cyl6, Black, 0, 0.3f, 0, 0.03f, 0.9f, 0.03f); P(h, Shape.Cone, b, 0, 0.8f, 0, 1.0f, 0.3f, 1.0f); break;
                case PropKind.Leash: P(h, Shape.Cyl6, Red, 0, -0.45f, 0.4f, 0.015f, 1.0f, 0.015f, 50, 0, 0); break;
                case PropKind.Balloon: P(h, Shape.Cyl6, White, 0, 0.45f, 0, 0.01f, 0.9f, 0.01f); P(h, Shape.SphereS, Red, 0, 1.05f, 0, 0.45f, 0.55f, 0.45f); break;
                case PropKind.Flag: P(h, Shape.Cyl6, Gray, 0, 0.3f, 0, 0.03f, 0.8f, 0.03f); P(h, Shape.Box, Red, 0.18f, 0.6f, 0, 0.36f, 0.22f, 0.01f); break;
                case PropKind.Clipboard: P(h, Shape.Box, Mats.Hex(0x8A6A3Au), 0, -0.08f, 0.12f, 0.24f, 0.32f, 0.02f, 70, 0, 0); P(h, Shape.Box, White, 0, -0.08f, 0.125f, 0.2f, 0.26f, 0.025f, 70, 0, 0); break;
                case PropKind.Ladle: P(h, Shape.Cyl6, Gray, 0, 0.1f, 0, 0.03f, 0.5f, 0.03f); P(h, Shape.SphereS, Gray, 0, 0.38f, 0.06f, 0.18f, 0.1f, 0.18f); break;
                case PropKind.Plunger: P(h, Shape.Cyl6, Mats.Hex(0xA07040u), 0, 0.1f, 0, 0.04f, 0.6f, 0.04f); P(h, Shape.SphereS, Red, 0, 0.42f, 0, 0.24f, 0.16f, 0.24f); break;
                case PropKind.Megaphone: P(h, Shape.Cone, White, 0, -0.05f, 0.2f, 0.24f, 0.36f, 0.24f, 90, 0, 0); break;
                case PropKind.Bouquet: P(h, Shape.Cone, Mats.Hex(0x40A050u), 0, 0.05f, 0, 0.14f, 0.3f, 0.14f, 180, 0, 0); for (int i = 0; i < 4; i++) P(h, Shape.SphereS, Mats.Hex(0xF05080u), -0.07f + (i % 2) * 0.14f, 0.24f + (i / 2) * 0.08f, 0, 0.1f, 0.1f, 0.1f); break;
                case PropKind.Stopwatch: P(h, Shape.CylS, Gray, 0, -0.06f, 0.06f, 0.16f, 0.04f, 0.16f, 90, 0, 0); break;
                case PropKind.Scanner: P(h, Shape.Box, Black, 0, -0.06f, 0.12f, 0.08f, 0.1f, 0.22f); P(h, Shape.Box, Red, 0, -0.06f, 0.24f, 0.07f, 0.04f, 0.01f); break;
                case PropKind.Tie: P(s, Shape.Box, Red, 0, 0.4f, 0.2f, 0.07f, 0.36f, 0.02f); break;
                case PropKind.Shawarma: P(h, Shape.CylS, Mats.Hex(0xE8C890u), 0, 0.05f, 0.05f, 0.14f, 0.36f, 0.14f); P(h, Shape.SphereS, Mats.Hex(0x60A040u), 0, 0.24f, 0.05f, 0.14f, 0.08f, 0.14f); break;
                case PropKind.Paddle: P(h, Shape.Cyl6, Mats.Hex(0xA07040u), 0, 0.3f, 0, 0.03f, 1.0f, 0.03f); P(h, Shape.Box, Mats.Hex(0xA07040u), 0, 0.85f, 0, 0.2f, 0.3f, 0.03f); break;
                case PropKind.Trophy: P(h, Shape.Cone, Gold, 0, 0.12f, 0, 0.24f, 0.24f, 0.24f, 180, 0, 0); P(h, Shape.Cyl6, Gold, 0, -0.04f, 0, 0.06f, 0.12f, 0.06f); break;
                case PropKind.Lantern: P(h, Shape.Cyl6, Gray, 0, -0.12f, 0.1f, 0.08f, 0.24f, 0.08f, 90, 0, 0); P(h, Shape.SphereS, Gold * 1.2f, 0, -0.12f, 0.24f, 0.08f, 0.08f, 0.04f); break;
                case PropKind.Selfie: P(h, Shape.Cyl6, Black, 0, 0.4f, 0.15f, 0.02f, 0.9f, 0.02f, -20, 0, 0); P(h, Shape.Box, Black, 0, 0.85f, 0.3f, 0.08f, 0.14f, 0.02f); break;
                case PropKind.Bag: P(h, Shape.Box, White, 0, -0.18f, 0, 0.22f, 0.3f, 0.14f); P(h, Shape.Box, Red, 0, -0.18f, 0.075f, 0.12f, 0.12f, 0.01f); break;
                case PropKind.Rake: P(h, Shape.Cyl6, Mats.Hex(0xA07040u), 0, -0.2f, 0, 0.04f, 1.2f, 0.04f); P(h, Shape.Box, Gray, 0, -0.82f, 0, 0.5f, 0.05f, 0.06f); break;
                case PropKind.Pillow: P(h, Shape.SphereS, White, 0, -0.1f, 0.1f, 0.4f, 0.14f, 0.3f); break;
                case PropKind.Accordion: P(r.spine, Shape.Box, Red, 0, 0.32f, 0.32f, 0.6f, 0.32f, 0.2f); for (int i = 0; i < 5; i++) P(r.spine, Shape.Box, White, -0.2f + i * 0.1f, 0.32f, 0.42f, 0.02f, 0.3f, 0.02f); break;
                case PropKind.Kebab: P(h, Shape.Cyl6, Gray, 0, 0.2f, 0, 0.015f, 0.6f, 0.015f); for (int i = 0; i < 4; i++) P(h, Shape.Box, i % 2 == 0 ? Mats.Hex(0x8A4A2Au) : Mats.Hex(0x60A040u), 0, 0.12f + i * 0.08f, 0, 0.1f, 0.07f, 0.1f); break;
                case PropKind.Spoon: P(h, Shape.Cyl6, Gray, 0, 0.1f, 0, 0.025f, 0.4f, 0.025f); P(h, Shape.SphereS, Gray, 0, 0.32f, 0, 0.1f, 0.14f, 0.04f); break;
            }
        }

        /// <summary>Скопировать предмет-реквизит в руку (сканер, бутылка, посылка).</summary>
        public static GameObject Hold(Rig r, Shape s, Color c, Vector3 pos, Vector3 scale, bool leftHand = false)
            => MeshKit.Part(leftHand ? r.handL : r.handR, s, c, pos, scale);
    }
}
