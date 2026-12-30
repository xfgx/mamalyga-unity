using UnityEngine;

namespace Mamalyga.Game
{
    public enum Clip { Idle, Run, Walk, Leap, Fall, Land, HandsFace, DanceA, DanceB, Hang, PullUp, Climb, Stand, Sit, Fly, Tuck, Stumble, Lie, Cheer, Thrown, Drink, Push, Sad, Sneak }

    /// <summary>Все движения — функции времени. Дуги и асимметрия заданы вручную, без сторонних клипов.</summary>
    public static class Clips
    {
        static float S(float t) => Mathf.Sin(t); static float P(float x) => Mathf.Max(0, x);
        public const float RunRate = 12.2f; // рад/с: два шага за цикл

        public static void Eval(Clip c, float t, Pose p)
        {
            p.Clear();
            switch (c)
            {
                case Clip.Idle:
                    p.Torso(2 + S(t * 2) * 1.5f, S(t * 1.1f) * 3); p.Neck(S(t * 2 - 0.6f) * 2, S(t * 0.7f) * 12, S(t * 0.9f) * 3); p.ArmP(0, 3 + S(t * 2) * 3, 13, 14); p.ArmP(1, 3 + S(t * 2 + 0.4f) * 3, 13, 14);
                    p.Leg(0, 1, 3, 0, 3); p.Leg(1, 1, 3, 0, 3); p.Hip = new Vector3(S(t * 1.1f) * 0.012f, S(t * 2) * 0.006f, 0); break;
                case Clip.Run: Run(p, t * RunRate, 1); break;
                case Clip.Sneak: case Clip.Walk: Walk(p, t * 8.2f); break;
                case Clip.Leap: // шпагат в воздухе, как в момент прыжка с трассы
                {
                    float k = Mathf.Min(1, t * 5), w = S(t * 9) * 6; p.Torso(8 * k, -14 * k); p.Neck(-6, 10); p.Leg(1, 82 * k, 14 + w, 20, 6); p.Leg(0, -58 * k, 38 - w, 30, 6);
                    p.ArmP(0, 78 * k + w, 32 * k, 14); p.ArmP(1, -62 * k - w, 42 * k, 22); p.Spin = Quaternion.Euler(8, 0, 0); break;
                }
                case Clip.Fall:
                {
                    float f = t * 15; p.Torso(6, S(f * 0.5f) * 8); p.Neck(12, 0); p.ArmP(0, 20 + 40 * S(f), 105, 25); p.ArmP(1, 20 - 40 * S(f), 105, 25); p.Leg(0, 28 + 22 * S(f), 50, 15, 8); p.Leg(1, 28 - 22 * S(f), 50, 15, 8); break;
                }
                case Clip.Land:
                {
                    float k = Mathf.Exp(-t * 6); p.Torso(38 * k, 0); p.Neck(-20 * k, 0); p.Leg(0, 62 * k, 96 * k, -30 * k, 14 * k); p.Leg(1, 62 * k, 96 * k, -30 * k, 14 * k); p.ArmP(0, -28 * k, 12 + 45 * k, 20); p.ArmP(1, -28 * k, 12 + 45 * k, 20); p.Hip = new Vector3(0, -0.24f * k, 0); break;
                }
                case Clip.HandsFace: // «не снимай»: бёдра качаются, ладони ставит IK (см. Moves.Shame)
                {
                    float f = t * Mathf.PI * 2; p.Torso(-4, S(f) * 9, S(f) * 5); p.Neck(8 + S(f * 2) * 3, S(f) * -12, S(f) * 7); p.ArmP(0, 100, 10, 100); p.ArmP(1, 100, 10, 100);
                    p.Leg(0, 8 + 7 * S(f), 14 + 10 * S(f), 0, 5); p.Leg(1, 8 - 7 * S(f), 14 - 10 * S(f), 0, 5); p.Hip = new Vector3(S(f) * 0.05f, -0.02f - 0.02f * Mathf.Abs(S(f)), 0); break;
                }
                case Clip.DanceA: // «моряк»: прыжки с локтями
                {
                    float f = t * Mathf.PI * 2, u = Mathf.Abs(S(f)); p.Torso(6, S(f) * 22, 0); p.Neck(4 - 10 * u, -S(f) * 18); p.ArmP(0, 60 + 40 * S(f), 35, 95, 20); p.ArmP(1, 60 - 40 * S(f), 35, 95, 20);
                    p.Leg(0, 12 + 55 * P(S(f)), 12 + 80 * P(S(f)), 10, 6); p.Leg(1, 12 + 55 * P(-S(f)), 12 + 80 * P(-S(f)), 10, 6); p.Hip = new Vector3(S(f) * 0.05f, 0.09f * u, 0); break;
                }
                case Clip.DanceB: // «волна руками вверх»
                {
                    float f = t * Mathf.PI * 2; p.Torso(-3, S(f * 0.5f) * 14, S(f) * 12); p.Neck(-6, 0, S(f) * 10); p.ArmP(0, 10, 150 + 18 * S(f), 25 + 20 * S(f), 0, 0); p.ArmP(1, 10, 150 - 18 * S(f), 25 - 20 * S(f), 0, 0);
                    p.Leg(0, 8, 16 + 10 * S(f), 0, 9); p.Leg(1, 8, 16 - 10 * S(f), 0, 9); p.Hip = new Vector3(S(f) * 0.08f, -0.03f, 0); break;
                }
                case Clip.Hang: { float f = t * 3.1f; p.Torso(-4, 0, S(f) * 4); p.Neck(-24, S(t) * 8); p.ArmP(0, 172, 6, 6); p.ArmP(1, 172, 6, 6); p.Leg(0, 6 + 10 * S(f), 18, 30, 4); p.Leg(1, 6 - 10 * S(f), 22, 30, 4); break; }
                case Clip.PullUp: { float k = S(Mathf.Min(t * 7, Mathf.PI)); p.Torso(8 * k, 0); p.Neck(-24 + 30 * k, 0); p.ArmP(0, 172 - 40 * k, 6 + 24 * k, 6 + 100 * k); p.ArmP(1, 172 - 40 * k, 6 + 24 * k, 6 + 100 * k); p.Leg(0, 6 + 50 * k, 20 + 70 * k, 20, 6); p.Leg(1, 6 + 50 * k, 20 + 70 * k, 20, 6); break; }
                case Clip.Climb: { float k = Mathf.Min(1, t * 2.5f); p.Torso(50 * (1 - k), 0); p.ArmP(0, 100 * (1 - k), 25, 70 * (1 - k)); p.ArmP(1, 100 * (1 - k), 25, 70 * (1 - k)); p.Leg(0, 95 * (1 - k), 110 * (1 - k), 0, 10); p.Leg(1, 10 * (1 - k), 50 * (1 - k), 0, 4); break; }
                case Clip.Stand: p.Torso(2 + S(t * 2) * 1.2f, 0); p.Neck(4, S(t * 0.8f) * 8); p.ArmP(0, 4, 12, 16); p.ArmP(1, 4, 12, 16); p.Leg(0, 0, 0, 0, 3); p.Leg(1, 0, 0, 0, 3); break;
                case Clip.Sit: { float f = t * 3; p.Hip = new Vector3(0, -0.20f, -0.05f); p.Torso(4 + S(t * 2) * 1.5f, 0); p.Neck(2, S(t * 0.8f) * 24); p.ArmP(0, 38, 8, 40); p.ArmP(1, 38, 8, 40); p.Leg(0, 86, 84 + 14 * S(f), 0, 6); p.Leg(1, 86, 84 - 14 * S(f), 0, 6); break; }
                case Clip.Fly: { float w = S(t * 11) * 4; p.Torso(-8, 0); p.Neck(-38, 0); p.ArmP(0, 168 + w, 16, 6, 0, 0); p.ArmP(1, 168 - w, 16, 6, 0, 0); p.Leg(0, -8 + w, 10, 40, 5); p.Leg(1, -8 - w, 14, 40, 5); p.Spin = Quaternion.Euler(76, 0, 0); break; }
                case Clip.Tuck: p.Torso(48, 0); p.Neck(26, 0); p.ArmP(0, 62, 12, 60); p.ArmP(1, 62, 12, 60); p.Leg(0, 122, 128, 20, 6); p.Leg(1, 122, 128, 20, 6); break;
                case Clip.Stumble: { float k = Mathf.Exp(-t * 3.2f), f = t * 20; Run(p, t * RunRate, 1); p.Torso(12 + 34 * k, 20 * k * S(f)); p.Neck(-18 * k, 0); p.ArmP(0, 40 * S(f), 30 + 75 * k, 30); p.ArmP(1, -40 * S(f), 30 + 75 * k, 30); break; }
                case Clip.Lie: { float k = Mathf.Min(1, t * 4); k *= k; p.Spin = Quaternion.Euler(88 * k, 0, 0); p.Hip = new Vector3(0, 0, 0.68f * k); p.ArmP(0, 150 * k, 38, 14, 0, 5); p.ArmP(1, 150 * k, 38, 14, 0, 5); p.Leg(0, 0, 6, 40 * k, 14); p.Leg(1, 0, 6 + 34 * P(S(t * 5)) * P(1 - t * 0.5f), 40 * k, 14); p.Neck(-10, 24 * k); break; }
                case Clip.Cheer: { float f = t * Mathf.PI * 2, u = Mathf.Abs(S(f)); p.Torso(-6, 0); p.Neck(-16, S(f) * 8); p.ArmP(0, 8, 152 + 12 * S(f * 2), 18, 0, 0); p.ArmP(1, 8, 152 - 12 * S(f * 2), 18, 0, 0); p.Leg(0, 10, 26 * (1 - u), 20 * u, 8); p.Leg(1, 10, 26 * (1 - u), 20 * u, 8); p.Hip = new Vector3(0, 0.20f * u, 0); break; }
                case Clip.Thrown: { float f = t * 12; p.Torso(-26, S(f) * 14); p.Neck(-24, 0); p.ArmP(0, 90 + 45 * S(f), 62, 18, 0, 0); p.ArmP(1, 90 - 45 * S(f), 62, 18, 0, 0); p.Leg(0, 40 + 34 * S(f), 40, 20, 22); p.Leg(1, 40 - 34 * S(f), 40, 20, 22); break; }
                case Clip.Drink: { float k = Mathf.Min(1, t * 4); p.Torso(-14 * k, 0); p.Neck(-34 * k, 0); p.ArmP(0, 6, 34, 72, -30); p.ArmP(1, 104 * k, 14, 88 * k, 10); p.Leg(0, 2, 4, 0, 6); p.Leg(1, 2, 4, 0, 6); break; }
                case Clip.Push: p.Torso(24, 0); p.ArmP(0, 78, 10, 22); p.ArmP(1, 78, 10, 22); Legs(p, t * 7, 0.8f); break;
                case Clip.Sad: p.Torso(26, S(t * 1.5f) * 4); p.Neck(30, S(t * 2) * 10); p.ArmP(0, 10, 4, 6); p.ArmP(1, 10, 4, 6); p.Leg(0, 4, 10, 0, 2); p.Leg(1, 4, 10, 0, 2); p.Hip = new Vector3(0, -0.02f, 0); break;
            }
        }

        static void Legs(Pose p, float f, float a)
        {
            for (int s = 0; s < 2; s++)
            {
                float q = f + (s == 0 ? Mathf.PI : 0), sw = S(q), fw = Mathf.Cos(q); // sw — вперёд/назад, fw > 0 — перенос
                p.Leg(s, (14 + 46 * sw) * a, 16 * a + 88 * a * Mathf.Pow(P(Mathf.Cos(q + 0.55f)), 1.3f) + 10 * P(-sw), (fw < 0 ? 6 * sw : 22) * a, 2);
            }
        }
        static void Run(Pose p, float f, float a)
        {
            Legs(p, f, a); float s = S(f); p.Torso(13, s * 15, 0); p.Q[B.Hips] = Quaternion.Euler(4, -s * 10, Mathf.Cos(f) * 3); p.Neck(-9, -s * 5, 0);
            p.ArmP(1, -8 - 50 * s, 15, 88 - 16 * s, 12, 55); p.ArmP(0, -8 + 50 * s, 15, 88 + 16 * s, 12, 55); p.Hip = new Vector3(0, 0.055f * Mathf.Cos(2 * f + 0.6f) + 0.01f, 0);
        }
        static void Walk(Pose p, float f)
        {
            for (int s = 0; s < 2; s++) { float q = f + (s == 0 ? Mathf.PI : 0); p.Leg(s, 4 + 27 * S(q), 8 + 38 * P(Mathf.Cos(q + 0.4f)), Mathf.Cos(q) > 0 ? 10 : -4, 2); }
            float w = S(f); p.Torso(4, w * 7, Mathf.Cos(f) * 2); p.Q[B.Hips] = Quaternion.Euler(0, -w * 6, Mathf.Cos(f) * 3); p.Neck(0, -w * 3); p.ArmP(1, 4 - 26 * w, 11, 22 - 8 * w); p.ArmP(0, 4 + 26 * w, 11, 22 + 8 * w); p.Hip = new Vector3(0, 0.018f * Mathf.Cos(2 * f), 0);
        }
    }

    /// <summary>Движения, где важны точные ладони.</summary>
    public static class Moves
    {
        /// <summary>Танец из ролика: растопыренные ладони перед лицом, скрещиваются и расходятся. front — куда «смотрит» камера от героя.</summary>
        public static void Shame(Body b, float t)
        {
            var r = b.tr; float s = b.Scale, x = Mathf.Sin(t * Mathf.PI * 2) * 0.5f + 0.5f, up = Mathf.Sin(t * Mathf.PI) * 0.05f; Vector3 fw = r.forward, rt = r.right, c = b.HeadPos - r.up * (0.14f * s);
            for (int i = 0; i < 2; i++)
            {
                float k = i == 0 ? -1 : 1; var pos = c + fw * ((0.37f + 0.05f * i) * s) + rt * (k * Mathf.Lerp(0.24f, -0.03f, x) * s) + r.up * ((up * k - 0.10f) * s);
                b.ReachTo(i, pos, -r.up + rt * (k * 0.9f), (r.up + rt * (k * Mathf.Lerp(0.55f, 0.15f, x))).normalized, fw, 1);
            }
        }
        /// <summary>Двумя руками держит предмет перед собой.</summary>
        public static void Hold(Body b, Vector3 center, float halfWidth, float w = 1) { var r = b.tr; for (int i = 0; i < 2; i++) { float k = i == 0 ? -1 : 1; b.ReachTo(i, center + r.right * (k * halfWidth) - r.up * 0.03f, -r.up + r.right * (k * 0.8f), (r.forward + r.up * 0.2f).normalized, -r.right * k, w); } }
    }
}
