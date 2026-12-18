using System.Collections.Generic;
using Mamalyga.Core;
using UnityEngine;

namespace Mamalyga.Game
{
    /// <summary>Короткая сцена у трассы. У каждой — путь вниз (прыжок с края), обратный пандус и выход вперёд (в плане трассы).
    /// Каждое действие можно бросить на середине: предметы и состояние остаются на месте.</summary>
    public abstract class BranchScene : MonoBehaviour
    {
        public RunDirector dir; public BranchPlan bp;
        protected Vector3 O, F, Ro;
        /// <summary>Along: локальная ось x смотрит наружу (Ro), z — вдоль трассы. Боксы задаются как (толщина наружу, высота, длина вдоль).</summary>
        protected Quaternion FaceTrack, Along, Away;
        protected Hero Hero => dir.hero;
        public Vector3 OutwardDir => Ro; public Vector3 AlongDir => F;

        public static BranchScene Create(BranchPlan b, RunDirector d)
        {
            var go = new GameObject("Branch_" + b.kind); go.transform.SetParent(d.world, false);
            BranchScene s;
            switch (b.kind)
            {
                case BranchKind.Pvz: s = go.AddComponent<PvzScene>(); break;
                case BranchKind.Kiosk: s = go.AddComponent<KioskScene>(); break;
                case BranchKind.Roof: s = go.AddComponent<RoofScene>(); break;
                case BranchKind.BusStop: s = go.AddComponent<BusStopScene>(); break;
                case BranchKind.Sports: s = go.AddComponent<SportsScene>(); break;
                default: s = go.AddComponent<YardScene>(); break;
            }
            s.dir = d; s.bp = b;
            s.O = V.U(b.origin); s.F = Quaternion.Euler(0, b.heading, 0) * Vector3.forward;
            s.Ro = Quaternion.Euler(0, b.heading, 0) * Vector3.right * b.side;
            s.FaceTrack = Quaternion.LookRotation(-s.Ro); s.Along = Quaternion.LookRotation(Vector3.Cross(s.Ro, Vector3.up)); s.Away = Quaternion.LookRotation(s.Ro);
            s.transform.position = s.O;
            s.Build();
            return s;
        }

        /// <summary>x — от трассы наружу (край трассы при x≈−13), y — вверх, z — вдоль трассы. Начало — центр сцены на земле.</summary>
        protected Vector3 Pt(float x, float y, float z) => O + Ro * x + Vector3.up * y + F * z;
        /// <summary>Точка на полу сцены в её локальных координатах (x — от трассы вглубь, z — вдоль).</summary>
        public Vector3 FloorPoint(float x, float z) => Pt(x, 0, z);
        protected GameObject Part(Shape s, uint c, Vector3 p, Vector3 scale, Quaternion? rot = null)
        { var g = MeshKit.Part(transform, s, c, Vector3.zero, scale); g.transform.SetPositionAndRotation(p, rot ?? Along); return g; }
        protected GameObject Solid(Shape s, uint c, Vector3 p, Vector3 scale, Quaternion? rot = null)
        { var g = MeshKit.Solid(transform, s, c, Vector3.zero, scale, Quaternion.identity); g.transform.SetPositionAndRotation(p, rot ?? Along); return g; }
        protected GameObject Sign(string text, Vector3 p, float size, uint bg = Pal.Panel, float w = 0, float h = 0)
        {
            var root = new GameObject("Sign"); root.transform.SetParent(transform, false); root.transform.SetPositionAndRotation(p, Away);
            if (w > 0) MeshKit.Part(root.transform, Shape.Box, bg, new Vector3(0, 0, 0.06f), new Vector3(w, h, 0.08f));
            TextKit.Outlined(root.transform, text, Vector3.zero, size, Color.white, Mats.Hex(Pal.PanelDark));
            return root;
        }
        protected Rig Npc(Look look, Vector3 p, Quaternion rot, Pose pose, float scale = 1f)
        {
            var r = RigBuilder.Build(look, transform, "Npc"); r.transform.SetPositionAndRotation(p, rot); r.transform.localScale = Vector3.one * scale; r.anim.Set(pose); return r;
        }
        protected ActionInteractable Act(GameObject on, System.Action<Hero> act, System.Func<Hero, bool> can = null, float reach = 1.5f, float anchorY = 1f)
        {
            var a = on.AddComponent<ActionInteractable>(); a.onInteract = act; a.canInteract = can; a.reach = reach; a.anchorOffset = new Vector3(0, anchorY, 0); return a;
        }
        protected float HeroDist(Vector3 p) { var d = Hero.transform.position - p; d.y = 0; return d.magnitude; }
        protected void Face(Rig r, Vector3 target) { var d = target - r.transform.position; d.y = 0; if (d.sqrMagnitude > 0.01f) r.transform.rotation = Quaternion.LookRotation(d); }

        protected abstract void Build();
        public virtual void OnItemDropped(GameObject item) { }
        public virtual void OnHang(Ledge l) { }
        public virtual void OnPullUp(Ledge l) { }

        /// <summary>Поднятый ранее предмет снова можно взять.</summary>
        protected void MakeRetakable(GameObject item, string kind)
        {
            var old = item.GetComponent<ActionInteractable>(); if (old) Destroy(old);
            var a = item.AddComponent<ActionInteractable>(); a.reach = 1.3f; a.anchorOffset = new Vector3(0, 0.3f, 0);
            a.canInteract = h => h.carried == null && item.transform.parent != h.rig.handR;
            a.onInteract = h => { Destroy(a); h.Carry(item, kind); };
        }
    }
}
