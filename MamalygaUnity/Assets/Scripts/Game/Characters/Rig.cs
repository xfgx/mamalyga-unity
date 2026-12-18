using Mamalyga.Core;
using UnityEngine;

namespace Mamalyga.Game
{
    public struct Look
    {
        public HeadKind head; public BodyKind body; public PropKind prop; public Color a, b; public bool flies; public string tag;
        public static Look Of(CharacterDef c) => new Look { head = c.Head, body = c.Body, prop = c.Prop, a = Mats.Hex(c.ColorA), b = Mats.Hex(c.ColorB), flies = c.Flies, tag = c.Id };
        public static Look Of(SkinDef s) => new Look { head = s.Head, body = s.Body, prop = s.Prop, a = Mats.Hex(s.ColorA), b = Mats.Hex(s.ColorB), tag = "skin:" + s.Id };
        /// <summary>Массовка конкретным аватаром 100 Avatars (имя файла без расширения), c — цвет процедурной замены.</summary>
        public static Look Avatar(string avatar, Color c) => new Look { head = HeadKind.Bald, body = BodyKind.Human, prop = PropKind.None, a = c, b = c * 0.85f, tag = "av:" + avatar };
        public static Look Plain(Color c) => new Look { head = HeadKind.Bald, body = BodyKind.Human, prop = PropKind.None, a = c, b = c * 0.85f };
    }

    /// <summary>Общий скелет для всех: героя, попутчиков, массовки. Даже тумбочка из МФЦ бежит на тех же двух ногах.</summary>
    public sealed class Rig : MonoBehaviour
    {
        public Transform model, hips, spine, head, shoulderL, shoulderR, elbowL, elbowR, handL, handR, hipL, hipR, kneeL, kneeR;
        public Look look;
        public ProcAnimator anim;
        public Transform propRoot;
        public float headTop = 1.9f;
        public string speaker;
    }
}
