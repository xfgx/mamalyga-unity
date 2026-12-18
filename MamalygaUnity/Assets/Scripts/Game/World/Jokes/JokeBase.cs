using Mamalyga.Core;
using UnityEngine;

namespace Mamalyga.Game
{
    /// <summary>Самостоятельная шутка на трассе. Большинство считываются по поведению без звука; часть отвечает на остановку или тап.</summary>
    public abstract class JokeBase : MonoBehaviour
    {
        public RunDirector dir; public JokeSlot slot; public bool seen;
        protected Vector3 P0, F, Out; protected Quaternion Along, FaceTrack, Away;
        protected Hero Hero => dir.hero;
        float _still;

        public void Setup(RunDirector d, JokeSlot s)
        {
            dir = d; slot = s; P0 = V.U(s.pos); F = Quaternion.Euler(0, s.heading, 0) * Vector3.forward;
            Out = Quaternion.Euler(0, s.heading, 0) * Vector3.right * s.side;
            Along = Quaternion.LookRotation(F); FaceTrack = Quaternion.LookRotation(-Out); Away = Quaternion.LookRotation(Out);
            transform.position = P0;
            if (s.place == JokePlace.TrackSide) Balcony();
            Build();
        }

        void Balcony()
        {
            // площадка у края трассы на её высоте: к шутке можно подойти
            var c = P0 + Out * 0.4f;
            MeshKit.Solid(transform, Shape.Box, Pal.Track, Vector3.zero, new Vector3(4.6f, 0.6f, 5.2f), Quaternion.identity, "Balcony").transform.SetPositionAndRotation(c - Vector3.up * 0.3f, Quaternion.LookRotation(Vector3.Cross(Out, Vector3.up)));
            for (float t = -2f; t <= 2f; t += 4f) MeshKit.Part(transform, Shape.Cyl6, Pal.Pillar, Vector3.zero, new Vector3(0.5f, P0.y, 0.5f)).transform.position = new Vector3(c.x, P0.y / 2 - 0.3f, c.z) + F * t + Out * 1.6f;
            var e = P0 + Out * 2.7f;
            Ledge.All.Add(new Ledge { id = "balc_" + slot.jokeId, a = e - F * 2.4f, b = e + F * 2.4f, outward = Out });
        }

        protected Vector3 L(float x, float y, float z) => P0 + Out * x + Vector3.up * y + F * z;
        protected GameObject Part(Shape s, uint c, Vector3 p, Vector3 scale, Quaternion? rot = null)
        { var g = MeshKit.Part(transform, s, c, Vector3.zero, scale); g.transform.SetPositionAndRotation(p, rot ?? Along); return g; }
        protected GameObject Part(Shape s, Color c, Vector3 p, Vector3 scale, Quaternion? rot = null)
        { var g = MeshKit.Part(transform, s, c, Vector3.zero, scale); g.transform.SetPositionAndRotation(p, rot ?? Along); return g; }
        protected Rig Npc(Look look, Vector3 p, Quaternion rot, Pose pose, float scale = 1f)
        { var r = RigBuilder.Build(look, transform, "JNpc"); r.transform.SetPositionAndRotation(p, rot); r.transform.localScale = Vector3.one * scale; r.anim.Set(pose); return r; }
        protected Rig Npc(string characterId, Vector3 p, Quaternion rot, Pose pose, float scale = 1f) => Npc(Look.Of(CharacterCatalog.Get(characterId)), p, rot, pose, scale);
        protected GameObject Label(string text, Vector3 p, float size, Quaternion? rot = null)
        { var t = TextKit.Outlined(transform, text, Vector3.zero, size, Color.white, Mats.Hex(Pal.PanelDark)); t.transform.SetPositionAndRotation(p, rot ?? Away); return t; }
        protected float HeroDist(Vector3 p) { if (Hero == null) return 999; var d = Hero.transform.position - p; d.y = 0; return d.magnitude; }
        protected bool HeroStopped => Hero != null && Hero.speed < 0.4f && (Hero.state == HeroState.Move || Hero.state == HeroState.Busy || Hero.state == HeroState.Dance);
        /// <summary>Сколько секунд герой стоит в радиусе r.</summary>
        protected float StillNear(Vector3 p, float r) { _still = HeroStopped && HeroDist(p) < r ? _still + Time.deltaTime : 0; return _still; }
        protected ActionInteractable Act(GameObject on, System.Action<Hero> act, float reach = 1.6f, float anchorY = 1f)
        { var a = on.AddComponent<ActionInteractable>(); a.onInteract = act; a.reach = reach; a.anchorOffset = new Vector3(0, anchorY, 0); return a; }
        protected static void Face(Transform t, Vector3 target) { var d = target - t.position; d.y = 0; if (d.sqrMagnitude > 0.01f) t.rotation = Quaternion.LookRotation(d); }
        protected float HeroD => dir.HeroD;

        protected abstract void Build();
        public virtual void OnPullUp() { }
    }
}
