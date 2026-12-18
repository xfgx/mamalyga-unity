using System.Collections.Generic;
using System.Linq;
using Mamalyga.Core;
using UnityEngine;

namespace Mamalyga.Game
{
    /// <summary>Режиссёр раунда: план трассы, ворота, мамалыга, шутки, ветки, память о поступках, финал.</summary>
    public sealed class RunDirector : MonoBehaviour
    {
        public bool Active;
        public GameRoot game; public SaveService saves; public RunState run; public TrackPlan plan; public Rng rng; public GateComposer composer;
        public Hero hero; public CameraRig cam; public TrailManager trail; public Transform world; public CannonStage cannon;
        public readonly List<GateView> gates = new List<GateView>();
        readonly List<(string id, GameObject go, Vector3 pos)> _pickups = new List<(string, GameObject, Vector3)>();
        public readonly List<JokeBase> jokes = new List<JokeBase>();
        public readonly List<BranchScene> branches = new List<BranchScene>();
        public readonly List<string> log = new List<string>();
        Vector3 _lastHeroPos; int _composed; float _lastD, _gagT = 8f, _exesT = -1f; bool _edgeAwarded, _exesDone;
        public float stopTime, speedTime, offTime, playTime;
        public float HeroD { get; private set; } public float HeroLateral { get; private set; }
        public bool Quiet => saves.Data.quietMode;

        /// <summary>Параметры воспроизводимого прогона (автотесты): фиксированный seed, старт и набор веток.</summary>
        public sealed class Options { public ulong? seed; public string layout; public BranchKind[] branches; }
        public Options options;
        public ulong Seed { get; private set; }

        public void Begin(GameRoot g, SaveService s, IStorefront store, Options opt = null)
        {
            game = g; saves = s; var d = s.Data; options = opt;
            d.roundCounter++;
            ulong seed = opt?.seed ?? Rng.Mix((ulong)System.DateTime.UtcNow.Ticks, (ulong)d.roundCounter); Seed = seed;
            rng = new Rng(seed);
            var skin = SkinCatalog.Get(d.equippedSkin);
            run = new RunState("R" + d.roundCounter + "-" + seed.ToString("x"), d.roundCounter, seed, skin.Archetype);
            var layout = opt?.layout ?? LayoutPlanner.PickStartLayout(d, rng);
            SaveData.PushCapped(d.recentLayouts, layout, SaveData.LayoutMemory);
            plan = LayoutPlanner.Build(layout, rng, 470f, opt?.branches);
            JokeDirector.Fill(plan, d, rng, d.quietMode);
            composer = new GateComposer(d, rng);
            s.Save();

            Registries.ClearWorld(); Speech.ClearAll();
            world = WorldBuilder.Build(plan, rng, transform);

            var heroGo = new GameObject("Hero"); heroGo.transform.SetParent(transform, false);
            hero = heroGo.AddComponent<Hero>(); hero.Init(Look.Of(skin), this); hero.autorun = d.autorun; hero.running = d.autorun;
            hero.Teleport(V.U(plan.Start), plan.StartHeading); _lastHeroPos = hero.transform.position;
            hero.onFell = h => { trail.OnHeroFell(); run.Flag("fell"); };
            hero.onLanded = h => { trail.OnHeroLanded(h.lastFallHeight); if (h.lastFallHeight > 2.2f && !_edgeAwarded && h.transform.position.y < 1f) { _edgeAwarded = true; Award("trick_edge", 3, h.transform.position, "Смелый шаг"); } };

            trail = new GameObject("Trail").AddComponent<TrailManager>(); trail.transform.SetParent(transform, false); trail.hero = hero; trail.dir = this;
            cam = g.camRig; cam.target = hero.transform; cam.mode = CamMode.Behind; cam.heading = plan.StartHeading; cam.quiet = d.quietMode; cam.Snap();

            foreach (var p in plan.Pickups) AddPickup(p.id, V.U(p.pos));
            foreach (var b in plan.Branches) { var bs = BranchScene.Create(b, this); if (bs) branches.Add(bs); }
            foreach (var j in plan.Jokes) { var jb = JokeFactory.Create(j, this); if (jb) jokes.Add(jb); }
            if (plan.PanicReceipt) JokeFactory.CreatePanicReceipt(this);
            cannon = CannonStage.Build(this);
            Active = true;
            Log("Seed " + seed + ". Старт: " + layout + ", ветки: " + string.Join(", ", plan.Branches.Select(b => b.kind)) + ", шуток: " + plan.Jokes.Count);
        }

        public void Log(string s) { log.Add(s); Debug.Log("[Мамалыга] " + s); }

        void Update()
        {
            if (!Active || hero == null) return;
            float dt = Time.deltaTime; playTime += dt;
            var hp = hero.transform.position;
            float lat; float dNow = plan.Project(V.C(hp), out lat); HeroD = dNow; HeroLateral = lat;

            // стиль игрока
            if (hero.state == HeroState.Move && hero.speed < 0.5f) stopTime += dt;
            else if (hero.speed > Hero.RunSpeed * 0.9f) speedTime += dt;
            if (hp.y < plan.Height - 1.5f) offTime += dt;

            Gates(dNow, lat, hp);
            Pickups(hp);
            foreach (var j in jokes) if (j && !j.seen && (j.transform.position - hp).sqrMagnitude < 28f * 28f) { j.seen = true; JokeDirector.RecordSeen(saves.Data, run, j.slot.jokeId); }
            FollowerGags(dt, dNow);
            _lastD = dNow; _lastHeroPos = hp;
        }

        // ——— ворота
        void Gates(float dNow, float lat, Vector3 hp)
        {
            float maxD = Mathf.Max(dNow, _lastD);
            while (_composed < plan.Gates.Count && maxD > plan.Gates[_composed].d - 85f)
            {
                var slot = plan.Gates[_composed];
                var excluded = run.ExcludedArchetypes();
                foreach (var g in gates) if (!g.pair.Consumed) foreach (var m in g.pair.Left.Members.Concat(g.pair.Right.Members)) excluded.Add(CharacterCatalog.Get(m).Archetype);
                int remainingGates = plan.Gates.Count - _composed;
                int freeChars = CharacterCatalog.All.Count - excluded.Count;
                int maxPer = Mathf.Clamp(freeChars / Mathf.Max(1, remainingGates * 2), 1, 3);
                var pair = composer.Compose(gates.Count == 0, excluded, run.ThemesShown, maxPer);
                if (pair != null)
                {
                    pair.Index = slot.index;
                    var gv = GateView.Build(world, plan, pair, slot.d, gates.Count == 0);
                    gates.Add(gv); run.ThemesShown.Add(pair.Left.ThemeId); run.ThemesShown.Add(pair.Right.ThemeId);
                }
                else Log("Участок без ворот у " + (int)slot.d + " м: не хватило уникальных составов");
                _composed++;
            }
            foreach (var g in gates)
            {
                if (!g.revealed && (g.transform.position - hp).sqrMagnitude < 60f * 60f)
                {
                    g.revealed = true; composer.RecordShown(g.pair, g.firstGate); saves.Save();
                    Log("Ворота: «" + g.pair.Left.Label + "» / «" + g.pair.Right.Label + "»");
                }
                // пересечение плоскости ворот в их локальных координатах: стойка, проход мимо, снизу и прыжок над — без выбора
                var lp0 = g.transform.InverseTransformPoint(_lastHeroPos); var lp1 = g.transform.InverseTransformPoint(hp);
                bool crossed = (lp0.z < 0 && lp1.z >= 0) || (lp0.z > 0 && lp1.z <= 0);
                if (!crossed || g.pair.Consumed) continue;
                float tz = Mathf.Abs(lp1.z - lp0.z) < 1e-4f ? 0 : -lp0.z / (lp1.z - lp0.z);
                var cp = Vector3.Lerp(lp0, lp1, tz);
                if (cp.y < -0.4f || cp.y > 2.4f) { Log("Прошёл ворота не на уровне панелей"); continue; }
                float ax = Mathf.Abs(cp.x);
                if (ax < GateView.PanelInner) { Log("Упёрся в стойку — выбора нет"); continue; }
                if (ax > GateView.PanelInner + GateView.PanelHalf * 2) { Log("Прошёл мимо обеих панелей"); continue; }
                bool left = cp.x < 0;
                var joined = run.JoinGate(g.pair, left);
                g.Fade(left);
                var at = left ? g.leftCenter : g.rightCenter;
                foreach (var id in joined) trail.Add(id, at + Random.insideUnitSphere * 0.4f);
                if (joined.Count > 0)
                {
                    var first = trail.Get(joined[0]); if (first != null) _delayedGag = (first, 1.2f); // реакция — позже, отдельно от присоединения
                    if (joined.Contains("ex_alarm") || joined.Contains("ex_monday")) _exesT = 18f;
                }
                Log("Взял «" + (left ? g.pair.Left : g.pair.Right).Label + "»: " + string.Join(", ", joined));
            }
        }

        // ——— мамалыга
        public void AddPickup(string id, Vector3 pos)
        {
            var go = WorldBuilder.Mamalyga(world, pos);
            _pickups.Add((id, go, pos));
        }
        void Pickups(Vector3 hp)
        {
            var c = hp + Vector3.up * 0.8f;
            for (int i = 0; i < _pickups.Count; i++)
            {
                var p = _pickups[i]; if (p.go == null || !p.go.activeSelf) continue;
                if ((p.pos - c).sqrMagnitude < 1.15f * 1.15f)
                {
                    if (run.Award(p.id, 1)) { Sfx.Pickup(); Popup.At(p.pos + Vector3.up * 0.4f, "+1", Pal.Mamalyga, 0.4f); }
                    p.go.SetActive(false); // собранная порция остаётся собранной
                }
            }
        }

        /// <summary>Награда за трюк или доброе дело — один раз на источник.</summary>
        public bool Award(string id, int amount, Vector3 at, string label = null)
        {
            if (!run.Award(id, amount)) return false;
            Sfx.Pickup(); Popup.At(at + Vector3.up * 2.2f, "+" + amount + (label != null ? "  " + label : ""), Pal.Mamalyga, 0.42f);
            return true;
        }

        (TrailManager.Follower f, float t) _delayedGag;
        void FollowerGags(float dt, float dNow)
        {
            if (_delayedGag.f != null) { _delayedGag.t -= dt; if (_delayedGag.t <= 0) { Speech.Say(_delayedGag.f.rig.transform, _delayedGag.f.def.Gag, 2.6f); _delayedGag.f = null; } }
            if (trail.followers.Count == 0) return;
            _gagT -= dt;
            bool gateAhead = gates.Any(g => g.d - dNow > 0 && g.d - dNow < 22f);
            if (_gagT <= 0 && !gateAhead && hero.state == HeroState.Move)
            {
                _gagT = Quiet ? Random.Range(16f, 24f) : Random.Range(7f, 12f);
                var f = trail.followers[Random.Range(0, trail.followers.Count)];
                Speech.Say(f.rig.transform, f.def.Gag, 2.4f, Speech.Prio.Chatter);
            }
            if (_exesT > 0 && !_exesDone)
            {
                _exesT -= dt;
                if (_exesT <= 0)
                {
                    _exesDone = true;
                    var a = trail.Get("ex_alarm"); var m = trail.Get("ex_monday");
                    if (a != null) { Sfx.Ding(); Speech.Say(a.rig.transform, "Дзынь! Дзынь! Ты обещал встать в шесть!", 2.6f); }
                    if (m != null) Speech.Say(m.rig.transform, "Давай перенесём забег на завтра?", 3f);
                }
            }
        }

        // ——— вспомогательное
        public bool OnMainTrack(Vector3 p, out float trackHeading)
        {
            float lat; float d = plan.Project(V.C(p), out lat); trackHeading = plan.HeadingAt(d);
            return Mathf.Abs(lat) < plan.Width / 2 + 0.6f && p.y > plan.Height - 0.8f && p.y < plan.Height + 2.5f && !plan.InGap(d);
        }
        public bool WideAt(Vector3 p)
        {
            float lat; float d = plan.Project(V.C(p), out lat);
            if (p.y < plan.Height - 1.5f) return true; // внизу просторно
            if (plan.LayoutId == "early_fork" && d > 14 && d < 52) return false;
            if (plan.LayoutId == "narrow_wide" && d < 32) return false;
            return true;
        }

        public void DropCarried(Hero h)
        {
            var item = h.ReleaseCarried(); if (item == null) return;
            item.transform.position = h.transform.position + h.Forward * 0.5f + Vector3.up * 0.15f;
            item.transform.rotation = Quaternion.Euler(0, Random.Range(0, 360), 0);
            foreach (var b in branches) b.OnItemDropped(item);
        }

        // ——— события героя
        public void OnJump() { }
        public void OnTurnAround() { run.Flag("turned"); }
        public void OnHang(Ledge l) { foreach (var b in branches) b.OnHang(l); }
        public void OnPullUp(Ledge l)
        {
            if (l.pullupsAwarded < 3) { l.pullupsAwarded++; Award("pullup_" + l.id + "_" + l.pullupsAwarded, 1, hero.transform.position + Vector3.up, "подтягивание"); }
            foreach (var b in branches) b.OnPullUp(l);
            foreach (var j in jokes) if (j) j.OnPullUp();
        }
        public void OnClimbed() { Award("climb_" + (hero.CurrentLedge != null ? hero.CurrentLedge.id : "x"), 1, hero.transform.position); }
        public void OnLetGo() { }
        public void OnDanceStart() { cam.mode = CamMode.Front; cam.heading = hero.heading; }
        public void OnDanceEnd(float danced) { cam.mode = CamMode.Behind; if (danced > 1.5f) Award("trick_dance", 2, hero.transform.position, "танец"); }
        public Vector3 RespawnPoint() { float d = Mathf.Max(0, HeroD); return V.U(plan.PointAt(d)) + Vector3.up * 0.2f; }

        RoundResult _result; string _explain; Flight.Outcome _outcome;

        /// <summary>Зачисление в момент приземления — ровно один раз, до смешной позы и экрана итогов.</summary>
        public void Commit(Flight.Outcome o, MountainVariant m)
        {
            if (_result != null) return;
            int mult = FinalScoring.Multiplier(o);
            PlayerStyle.Update(saves.Data, stopTime, speedTime, offTime);
            _result = Economy.Commit(saves, run, mult);
            _explain = FinalScoring.Explain(o, m); _outcome = o;
            Log("Итог: " + run.Collected + " × " + mult + " = " + _result.payout);
        }
        public void ShowFinal() { if (_result != null) game.ShowResults(_result, _explain, _outcome); }

        public void Teardown()
        {
            Active = false; Speech.ClearAll(); Registries.ClearWorld();
            Destroy(gameObject);
        }
    }
}
