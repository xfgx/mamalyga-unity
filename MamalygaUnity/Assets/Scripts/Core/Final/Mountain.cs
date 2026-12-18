using System;
using System.Collections.Generic;

namespace Mamalyga.Core
{
    /// <summary>Площадка горы в плоскости полёта: x — вперёд от дула, y — вверх. Зона 1..3 — террасы, 4 — вершина.</summary>
    public sealed class Terrace { public int zone; public float x0, x1, y; public int Multiplier => zone + 1; public float Center => (x0 + x1) / 2; }

    public sealed class MountainVariant
    {
        public string Id; public readonly List<Terrace> Terraces = new List<Terrace>();
        public float MuzzleY = 1.6f;
        public Terrace Zone(int z) => Terraces.Find(t => t.zone == z);
    }

    public static class Mountain
    {
        public static MountainVariant Generate(Rng rng)
        {
            var m = new MountainVariant();
            float x = rng.Range(11f, 14f), y = rng.Range(1.5f, 2.8f);
            for (int z = 1; z <= 4; z++)
            {
                float w = z == 4 ? rng.Range(2.6f, 3.4f) : rng.Range(4.6f, 6.2f); // террасы широкие, вершина уже
                m.Terraces.Add(new Terrace { zone = z, x0 = x, x1 = x + w, y = y });
                x += w + rng.Range(1.2f, 2.8f);
                y += rng.Range(2.4f, 3.6f);
            }
            m.Id = string.Join("_", m.Terraces.ConvertAll(t => ((int)(t.x0 * 10)).ToString() + "-" + ((int)(t.y * 10)).ToString()));
            return m;
        }

        /// <summary>Генерирует вариант горы, на котором для каждой из 4 зон найден достижимый выстрел с полным сальто.</summary>
        public static MountainVariant GenerateVerified(Rng rng, out Dictionary<int, ShotSolution> solutions, int attempts = 40)
        {
            for (int i = 0; i < attempts; i++)
            {
                var m = Generate(rng);
                if (ShotVerifier.VerifyAll(m, out solutions)) return m;
            }
            // Запасной проверенный эталон (тоже проходит проверку в тестах).
            var safe = new MountainVariant { Id = "safe" };
            safe.Terraces.Add(new Terrace { zone = 1, x0 = 13f, x1 = 19f, y = 2f });
            safe.Terraces.Add(new Terrace { zone = 2, x0 = 21f, x1 = 26.5f, y = 5f });
            safe.Terraces.Add(new Terrace { zone = 3, x0 = 28.5f, x1 = 33.5f, y = 8f });
            safe.Terraces.Add(new Terrace { zone = 4, x0 = 35.5f, x1 = 38.5f, y = 11f });
            ShotVerifier.VerifyAll(safe, out solutions);
            return safe;
        }
    }

    public sealed class ShotSolution { public float angleDeg, power01, releaseAtDeg; public Flight.Outcome outcome; }

    /// <summary>Кинематика полёта. Одна и та же модель используется в игре (FixedUpdate) и в проверке достижимости.</summary>
    public sealed class Flight
    {
        public const float Gravity = 18f, MinSpeed = 9f, MaxSpeed = 33f, Dt = 1f / 60f;
        public const float TuckOmega = 620f, TuckResponse = 9f, OpenOmegaFloor = 150f, OpenResponse = 7f;
        public const float UprightTolerance = 70f, EdgeGrace = 0.45f, AirControlAccel = 5f, AirControlMax = 2.5f;

        public enum Result { Flying, Landed, HitWall, Ground }
        public sealed class Outcome
        {
            public Result result; public Terrace terrace; public float rotation; public bool tucked, upright, fullFlip; public int flips;
            public float x, y, time;
        }

        public float X, Y, Vx, Vy, Rotation, Omega, Time, AirDv;
        public bool Tucked, EverTucked;
        public readonly MountainVariant M;
        public Flight(MountainVariant m, float angleDeg, float power01)
        {
            M = m; X = 0; Y = m.MuzzleY;
            float sp = MinSpeed + (MaxSpeed - MinSpeed) * Clamp01(power01);
            double r = angleDeg * Math.PI / 180; Vx = (float)(Math.Cos(r) * sp); Vy = (float)(Math.Sin(r) * sp);
        }
        public static float SpeedFor(float p) => MinSpeed + (MaxSpeed - MinSpeed) * Clamp01(p);
        static float Clamp01(float v) => v < 0 ? 0 : v > 1 ? 1 : v;

        /// <summary>Один шаг. tuck — палец удерживается; steer −1..1 — горизонтальная подправка.</summary>
        public Outcome Step(bool tuck, float steer)
        {
            Tucked = tuck; if (tuck) EverTucked = true;
            // вращение: группировка раскручивает вперёд, раскрытие тормозит
            if (tuck) Omega += (TuckOmega - Omega) * Math.Min(1f, TuckResponse * Dt);
            else if (EverTucked)
            {
                float mod = Mod360(Rotation);
                bool settled = Rotation >= 360f - 0.01f && (mod <= UprightTolerance || mod >= 360f - 20f);
                float target = settled ? 0f : OpenOmegaFloor;
                if (Omega > target) Omega += (target - Omega) * Math.Min(1f, OpenResponse * Dt);
            }
            Rotation += Omega * Dt;

            // небольшая подправка посадки
            float dv = steer * AirControlAccel * Dt;
            if (Math.Abs(AirDv + dv) <= AirControlMax) { AirDv += dv; Vx += dv; }

            float px = X, py = Y;
            Vy -= Gravity * Dt; X += Vx * Dt; Y += Vy * Dt; Time += Dt;

            foreach (var t in M.Terraces)
            {
                // посадка сверху на площадку с небольшой погрешностью по краям
                if (Vy < 0 && py >= t.y && Y <= t.y && X >= t.x0 - EdgeGrace && X <= t.x1 + EdgeGrace)
                    return Finish(Result.Landed, t, t.y);
                // удар в вертикальную стенку уступа
                if (px < t.x0 - EdgeGrace && X >= t.x0 - EdgeGrace && Y < t.y) return Finish(Result.HitWall, null, Y);
            }
            if (Y <= 0) return Finish(Result.Ground, null, 0);
            return null;
        }

        Outcome Finish(Result r, Terrace t, float y)
        {
            Y = y;
            float mod = Mod360(Rotation);
            bool upright = !Tucked && (mod <= UprightTolerance || mod >= 360f - UprightTolerance);
            return new Outcome
            {
                result = r, terrace = t, rotation = Rotation, tucked = Tucked, upright = upright,
                fullFlip = Rotation >= 360f, flips = (int)(Rotation / 360f), x = X, y = Y, time = Time
            };
        }
        public static float Mod360(float a) { a %= 360f; return a < 0 ? a + 360f : a; }

        /// <summary>Пунктир начала траектории для прицела (без вращения и подправки).</summary>
        public static List<(float x, float y)> Preview(MountainVariant m, float angleDeg, float power01, float seconds)
        {
            var f = new Flight(m, angleDeg, power01); var pts = new List<(float, float)>();
            for (float t = 0; t < seconds; t += Dt) { pts.Add((f.X, f.Y)); if (f.Step(false, 0) != null) break; }
            return pts;
        }
        /// <summary>Предполагаемая область падения без подправки — для подсветки на горе.</summary>
        public static float PredictLandingX(MountainVariant m, float angleDeg, float power01)
        {
            var f = new Flight(m, angleDeg, power01);
            for (int i = 0; i < 2000; i++) { var o = f.Step(false, 0); if (o != null) return o.x; }
            return f.X;
        }
    }

    public static class ShotVerifier
    {
        static readonly float[] Releases = { 180f, 210f, 240f, 270f, 300f, 330f };

        public static bool VerifyAll(MountainVariant m, out Dictionary<int, ShotSolution> sol)
        {
            sol = new Dictionary<int, ShotSolution>();
            for (int z = 1; z <= 4; z++)
            {
                var s = FindShot(m, z);
                if (s == null) return false;
                sol[z] = s;
            }
            return true;
        }

        /// <summary>Перебор угла, силы и момента раскрытия. Без подправки в воздухе — то есть честно с любым скином и без попутчиков.</summary>
        public static ShotSolution FindShot(MountainVariant m, int zone)
        {
            var target = m.Zone(zone); if (target == null) return null;
            for (float a = 20f; a <= 75f; a += 2.5f)
                for (float p = 0f; p <= 1.0001f; p += 0.025f)
                {
                    float lx = Flight.PredictLandingX(m, a, p);
                    if (lx < target.x0 - 1f || lx > target.x1 + 1f) continue;
                    foreach (var rel in Releases)
                    {
                        var o = Simulate(m, a, p, rel);
                        if (o != null && o.result == Flight.Result.Landed && o.terrace == target && o.upright && o.fullFlip
                            && o.x >= target.x0 + 0.2f && o.x <= target.x1 - 0.2f)
                            return new ShotSolution { angleDeg = a, power01 = p, releaseAtDeg = rel, outcome = o };
                    }
                }
            return null;
        }

        public static Flight.Outcome Simulate(MountainVariant m, float angle, float power, float releaseAtDeg, float tuckStart = 0.12f)
        {
            var f = new Flight(m, angle, power);
            bool released = false;
            for (int i = 0; i < 3000; i++)
            {
                bool tuck = !released && f.Time >= tuckStart;
                if (tuck && f.Rotation >= releaseAtDeg) { released = true; tuck = false; }
                var o = f.Step(tuck, 0); if (o != null) return o;
            }
            return null;
        }
    }

    public static class FinalScoring
    {
        public static int Multiplier(Flight.Outcome o)
        {
            if (o == null || o.result != Flight.Result.Landed || !o.upright || !o.fullFlip || o.terrace == null) return 1;
            return Math.Min(5, o.terrace.Multiplier);
        }

        /// <summary>Объяснение, чего не хватило (или что получилось).</summary>
        public static string Explain(Flight.Outcome o, MountainVariant m)
        {
            int mult = Multiplier(o);
            if (mult > 1)
            {
                string where = o.terrace.zone == 4 ? "Точно на вершину!" : o.terrace.zone == 3 ? "Верхняя терраса." : o.terrace.zone == 2 ? "Средняя терраса." : "Нижняя терраса.";
                return o.flips >= 2 ? where + " И " + o.flips + " сальто — публика в шоке." : where + " Сальто засчитано.";
            }
            if (o.result == Flight.Result.HitWall) return "Гора оказалась ближе, чем казалось. Не хватило высоты.";
            if (o.result == Flight.Result.Ground) return "Траектория смелая. Площадки с ней не согласились.";
            if (o.tucked) return "Сальто было. Раскрыться — не успел.";
            if (!o.fullFlip && o.upright) return o.rotation < 30f ? "Встал красиво. Без сальто гора не считает." : "Не докрутил: " + (int)o.rotation + "° из 360°.";
            float mod = Flight.Mod360(o.rotation);
            if (mod > 120f && mod < 240f) return "Высота идеальная. Ноги оказались сверху.";
            return o.fullFlip ? "Сальто есть. Приземлился боком — посадка не устойчивая." : "Не докрутил: " + (int)o.rotation + "° из 360°.";
        }
    }
}
