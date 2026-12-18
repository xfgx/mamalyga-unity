using Mamalyga.Core;
using UnityEngine;

namespace Mamalyga.Game
{
    /// <summary>Остановка «Автобус через 2 метра». Ровно через два метра — автобус размером с ботинок.</summary>
    public sealed class BusStopScene : BranchScene
    {
        GameObject _bus, _bench; bool _left, _waited; float _sitT;

        protected override void Build()
        {
            Solid(Shape.Box, Pal.Sidewalk, Pt(0, 0.08f, 0), new Vector3(8f, 0.16f, 12f));
            Part(Shape.Box, 0xA9C6E6u, Pt(2.2f, 1.5f, 0), new Vector3(0.1f, 2.8f, 4f));
            Part(Shape.Box, 0x86B4E0u, Pt(1.2f, 2.95f, 0), new Vector3(2.4f, 0.1f, 4.2f));
            _bench = Solid(Shape.Box, 0xC8A070u, Pt(1.6f, 0.5f, 0), new Vector3(0.6f, 0.12f, 2.6f));
            Sign("Автобус через 2 метра", Pt(0.0f, 3.3f, -1.5f), 0.34f, Pal.Panel, 2.8f, 0.6f);
            // «2 метра» — линейка на асфальте
            for (int i = 0; i <= 4; i++) Part(Shape.Box, 0xFFFFFFu, Pt(-0.8f, 0.17f, 2.2f + i * 0.5f), new Vector3(0.6f, 0.01f, 0.06f));
            _bus = new GameObject("TinyBus"); _bus.transform.SetParent(transform, false); _bus.transform.SetPositionAndRotation(Pt(-0.8f, 0.17f, 4.4f), Quaternion.LookRotation(F));
            MeshKit.Part(_bus.transform, Shape.Box, 0xF0C030u, new Vector3(0, 0.1f, 0), new Vector3(0.14f, 0.14f, 0.34f));
            MeshKit.Part(_bus.transform, Shape.Box, 0x86B4E0u, new Vector3(0, 0.13f, 0), new Vector3(0.145f, 0.05f, 0.3f));
            for (int i = 0; i < 4; i++) MeshKit.Part(_bus.transform, Shape.Cyl, 0x202020u, new Vector3((i % 2 == 0 ? -0.07f : 0.07f), 0.03f, i < 2 ? -0.1f : 0.1f), new Vector3(0.05f, 0.02f, 0.05f), new Vector3(0, 0, 90));
            TextKit.Make(_bus.transform, "2", new Vector3(0, 0.2f, 0.18f), 0.08f, Color.black);
            Act(_bus, h =>
            {
                if (_left) return; _left = true; Sfx.Honk(); Speech.Say(_bus.transform, "би-бип", 1.2f, 0.4f, 0.2f);
                dir.run.Flag("tiny_bus_left");
            }, null, 1.2f, 0.3f);
            Act(_bench, h =>
            {
                h.heading = Quaternion.LookRotation(-Ro).eulerAngles.y;
                h.DoBusy(Pose.Sit, 2.4f, () =>
                {
                    if (_waited) return; _waited = true; Sfx.Honk();
                    Speech.Say(_bus.transform, "Садитесь. Только целиком не влезете.", 2.4f, 0.4f, 0.22f);
                    dir.Award("deed_bus", 2, h.transform.position, "дождался");
                });
            }, null, 1.4f, 0.6f);
        }

        void Update()
        {
            if (_left && _bus) { _bus.transform.position += F * Time.deltaTime * 0.9f; if (Vector3.Distance(_bus.transform.position, O) > 14f) _bus.SetActive(false); }
        }
    }
}
