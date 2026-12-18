using System;
using System.Collections.Generic;
using System.Linq;

namespace Mamalyga.Core
{
    /// <summary>Раскладывает самостоятельные шутки по трассе: без повторов в раунде, без шести последних увиденных, с учётом стиля игрока.</summary>
    public static class JokeDirector
    {
        public static void Fill(TrackPlan plan, SaveData save, Rng rng, bool quiet)
        {
            plan.Jokes.Clear();
            var used = new HashSet<string>(save.recentJokes);
            float d = rng.Range(16f, 24f);
            float spacingMul = quiet ? 1.9f : 1f;
            while (d < plan.Length - 30f)
            {
                bool nearGate = plan.Gates.Any(g => g.d - d < 14f && g.d - d > -4f);
                bool nearGap = plan.Gaps.Any(g => Math.Abs(g.d0 - d) < 10f);
                var options = JokeCatalog.All.Where(j => !used.Contains(j.Id)).ToList();
                if (nearGate || nearGap) options = options.Where(j => j.Place == JokePlace.Background).ToList(); // центр кадра свободен
                if (options.Count == 0) break;
                var pick = Choose(options, save, rng);
                used.Add(pick.Id);
                int side = rng.Chance(0.5f) ? 1 : -1;
                float hd = plan.HeadingAt(d);
                float off = pick.Place == JokePlace.TrackSide ? plan.Width / 2 + 2.2f : plan.Width / 2 + rng.Range(9f, 16f);
                var pos = plan.PointAt(d) + V3.RightOf(hd) * (side * off);
                if (pick.Place == JokePlace.Background) pos.y = 0;
                plan.Jokes.Add(new JokeSlot { d = d, side = side, jokeId = pick.Id, place = pick.Place, pos = pos, heading = hd });
                d += rng.Range(14f, 34f) * spacingMul; // 2–4 с на обычной скорости, с нерегулярными паузами
            }
        }

        static JokeDef Choose(List<JokeDef> options, SaveData save, Rng rng)
        {
            if (rng.Chance(0.2f)) return rng.Pick(options); // иногда что-то вне привычек
            float total = 0; var w = new float[options.Count];
            for (int i = 0; i < options.Count; i++)
            {
                var k = options[i].Kind;
                float s = 0.5f + (k == JokeKind.OnTheGo ? save.styleSpeed * 2f : save.styleStop * 2f);
                if (k == JokeKind.Interact) s += save.styleOffTrack;
                w[i] = s; total += s;
            }
            float r = rng.Range(0f, total);
            for (int i = 0; i < w.Length; i++) { r -= w[i]; if (r <= 0) return options[i]; }
            return options[options.Count - 1];
        }

        public static void RecordSeen(SaveData save, RunState run, string jokeId)
        {
            if (run.JokesSeen.Contains(jokeId)) return;
            run.JokesSeen.Add(jokeId);
            save.recentJokes.Remove(jokeId);
            SaveData.PushCapped(save.recentJokes, jokeId, SaveData.JokeMemory);
        }
    }

    /// <summary>Скользящая оценка привычек по последним осознанным действиям. Без наказаний — только меняет предложения мира.</summary>
    public static class PlayerStyle
    {
        public static void Update(SaveData save, float stopSeconds, float fullSpeedSeconds, float offTrackSeconds)
        {
            float total = Math.Max(1f, stopSeconds + fullSpeedSeconds + offTrackSeconds);
            const float k = 0.35f;
            save.styleStop = Lerp(save.styleStop, stopSeconds / total, k);
            save.styleSpeed = Lerp(save.styleSpeed, fullSpeedSeconds / total, k);
            save.styleOffTrack = Lerp(save.styleOffTrack, offTrackSeconds / total, k);
        }
        static float Lerp(float a, float b, float t) => a + (b - a) * t;
    }
}
