using Mamalyga.Core;
using UnityEngine;

namespace Mamalyga.Game
{
    /// <summary>Киоск: приятели, бутылка, бордюр. Можно выпить, бросить бутылку, пошатнуться, удержаться или упасть и встать.
    /// Рядом — пьяный забор, который держится за трезвого человека.</summary>
    public sealed class KioskScene : BranchScene
    {
        Rig _f1, _f2, _sober; Transform _pair; GameObject _bottle, _fence; bool _fenceGone, _saidDrunk; Vector3 _fenceTarget; float _fenceT;

        protected override void Build()
        {
            // тротуар с бордюром
            Solid(Shape.Box, Pal.Sidewalk, Pt(1f, 0.08f, 0), new Vector3(12f, 0.16f, 16f));
            Part(Shape.Box, 0xB8C8D8u, Pt(-5f, 0.1f, 0), new Vector3(0.25f, 0.2f, 16f));
            Curb.All.Add(new Curb { a = Pt(-5f, 0, -8f), b = Pt(-5f, 0, 8f) });
            // ларёк
            Solid(Shape.Box, 0xE8F0F8u, Pt(4f, 1.5f, 0), new Vector3(3f, 3f, 4.6f));
            Part(Shape.Box, 0x86B4E0u, Pt(2.48f, 1.6f, 0), new Vector3(0.04f, 1.1f, 2.6f));
            Part(Shape.Box, 0xF2F7FCu, Pt(2.2f, 1.0f, 0), new Vector3(0.6f, 0.08f, 3f));
            Sign("ПРОДУКТЫ 24", Pt(2.4f, 3.3f, 0), 0.5f, Pal.Panel, 3.2f, 0.7f);
            for (int i = 0; i < 6; i++) Part(Shape.Cyl, i % 2 == 0 ? 0x5AA060u : 0xC05A5Au, Pt(3.2f, 1.25f, -1f + i * 0.4f), new Vector3(0.12f, 0.36f, 0.12f));
            // столик
            Part(Shape.Cyl6, 0xD8E2EEu, Pt(-1f, 0.6f, 1.6f), new Vector3(0.08f, 1.0f, 0.08f));
            Part(Shape.Cyl, 0xF2F6FAu, Pt(-1f, 1.1f, 1.6f), new Vector3(0.9f, 0.05f, 0.9f));
            _bottle = new GameObject("Bottle"); _bottle.transform.SetParent(transform, false); _bottle.transform.position = Pt(-1f, 1.3f, 1.6f);
            if (AssetLib.Spawn("Props/cvs/SM_CVS_WaterBottle_01", _bottle.transform, _bottle.transform.position - Vector3.up * 0.15f, Along, 1.3f, true, "BottleModel") == null)
            {
                MeshKit.Part(_bottle.transform, Shape.Cyl, 0x4A8A50u, Vector3.zero, new Vector3(0.1f, 0.3f, 0.1f));
                MeshKit.Part(_bottle.transform, Shape.Cyl6, 0x4A8A50u, new Vector3(0, 0.2f, 0), new Vector3(0.04f, 0.12f, 0.04f));
            }
            // холодильник с напитками и пара банок у ларька (Skozy Convenience Store)
            AssetLib.Spawn("Props/cvs/SM_CVS_UprightCooler_01", transform, Pt(2.3f, 0.16f, 3.2f), Quaternion.LookRotation(-Ro), 1f, true, "Cooler");
            AssetLib.Spawn("Props/cvs/SM_CVS_DrinkCan_01", transform, Pt(-0.8f, 1.13f, 1.4f), Along, 1.4f, true, "Can");
            AssetLib.Spawn("Props/wh/Traffic_Cone", transform, Pt(-4.6f, 0.16f, -2.4f), Along, 1f, true, "Cone");
            Act(_bottle, BottleTap, h => h.carried == null || h.carriedKind == "bottle", 1.6f, 0.1f);
            // приятели в обнимку
            // двое приятелей обнялись за плечи и качаются вместе (кадры 18–21)
            _pair = new GameObject("FriendsPair").transform; _pair.SetParent(transform, false); _pair.SetPositionAndRotation(Pt(0.1f, 0.16f, 2.5f), FaceTrack);
            _f1 = Npc(Look.Avatar("159_CoolDrink", Mats.Hex(0x8A4FD0u)), Pt(0.1f, 0.16f, 2.5f), FaceTrack, Pose.HugL); _f1.transform.SetParent(_pair, true); _f1.transform.localPosition = new Vector3(-0.33f, 0, 0);
            _f2 = Npc(Look.Avatar("137_CoolCan", Mats.Hex(0xD8C030u)), Pt(0.1f, 0.16f, 2.5f), FaceTrack, Pose.HugR); _f2.transform.SetParent(_pair, true); _f2.transform.localPosition = new Vector3(0.33f, 0, 0);
            _f1.speaker = "Приятель"; _f2.speaker = "Второй приятель";
            Act(_f1.gameObject, h => Speech.Say(_f1.transform, h.drunk > 0 ? "Ты напился в игре." : "Вот отдыхаю после работы.", 2.2f), null, 2f, 1.6f);
            // пьяный забор держится за трезвого человека
            _fence = new GameObject("DrunkFence"); _fence.transform.SetParent(transform, false); _fence.transform.SetPositionAndRotation(Pt(-2.6f, 0.16f, -4.5f), Along * Quaternion.Euler(0, 0, 12));
            for (int i = 0; i < 5; i++) MeshKit.Part(_fence.transform, Shape.Box, 0xA07848u, new Vector3(0, 0.6f, -0.8f + i * 0.4f), new Vector3(0.08f, 1.2f, 0.14f));
            MeshKit.Part(_fence.transform, Shape.Box, 0x8A6038u, new Vector3(0, 0.85f, 0), new Vector3(0.06f, 0.1f, 2f));
            MeshKit.Part(_fence.transform, Shape.Box, 0x8A6038u, new Vector3(0, 0.35f, 0), new Vector3(0.06f, 0.1f, 2f));
            _sober = Npc(Look.Avatar("141_CoolDrumstick", Mats.Hex(0x3A6FB0u)), Pt(-2.1f, 0.16f, -3.3f), FaceTrack, Pose.Idle);
            Act(_sober.gameObject, h =>
            {
                if (_fenceGone) { Speech.Say(_sober.transform, "Ушёл домой. Зигзагами.", 1.8f); return; }
                _fenceGone = true; _fenceTarget = _fence.transform.position + Ro * 14f + F * 6f;
                Speech.Say(_sober.transform, "Спасибо! Он каждую пятницу так.", 2.4f);
                dir.Award("deed_fence", 4, _sober.transform.position, "помог");
                dir.run.Flag("fence_home");
            }, null, 1.8f, 1.6f);
        }

        void BottleTap(Hero h)
        {
            if (h.carriedKind != "bottle")
            {
                h.Carry(_bottle, "bottle");
                h.DoBusy(Pose.Drink, 1.2f, () => { h.drunk = 14f; if (!_saidDrunk) { _saidDrunk = true; Speech.Say(_f2.transform, "Ты напился в игре.", 2f); } dir.run.Flag("drank"); });
                return;
            }
            // бросить бутылку
            h.DoBusy(Pose.Throw, 0.4f, () =>
            {
                var b = h.ReleaseCarried(); if (b == null) return;
                var fly = b.AddComponent<Thrown>(); fly.vel = h.Forward * 6f + Vector3.up * 4f + Random.insideUnitSphere;
                dir.run.Flag("bottle_thrown"); Destroy(b.GetComponent<ActionInteractable>());
            });
        }

        void Update()
        {
            if (dir == null) return;
            if (_pair) _pair.localRotation = FaceTrack * Quaternion.Euler(0, 0, Mathf.Sin(Time.time * 1.6f) * 7f);
            if (_fenceGone && _fence)
            {
                _fenceT += Time.deltaTime;
                var to = _fenceTarget - _fence.transform.position; to.y = 0;
                if (to.magnitude < 0.3f) { _fence.SetActive(false); return; }
                var zig = Quaternion.Euler(0, Mathf.Sin(_fenceT * 3f) * 50f, 0) * to.normalized;
                _fence.transform.position += zig * Time.deltaTime * 1.4f;
                _fence.transform.rotation = Quaternion.LookRotation(zig) * Quaternion.Euler(0, 90, Mathf.Sin(_fenceT * 5f) * 15f);
            }
        }
    }

    /// <summary>Брошенный предмет: летит, падает и остаётся лежать.</summary>
    public sealed class Thrown : MonoBehaviour
    {
        public Vector3 vel; bool _done;
        void Update()
        {
            if (_done) return;
            vel += Vector3.down * 18f * Time.deltaTime; transform.position += vel * Time.deltaTime; transform.Rotate(400 * Time.deltaTime, 0, 200 * Time.deltaTime);
            if (Physics.Raycast(transform.position + Vector3.up * 0.3f, Vector3.down, out var hit, 0.4f, ~0, QueryTriggerInteraction.Ignore) && vel.y < 0)
            { transform.position = hit.point + Vector3.up * 0.05f; transform.rotation = Quaternion.Euler(0, Random.Range(0, 360), 90); _done = true; Sfx.Thud(); }
            if (transform.position.y < -2) _done = true;
        }
    }
}
