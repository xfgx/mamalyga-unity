using System;

namespace Mamalyga.Core
{
    public enum MissionKind { HugLeft, HugRight, Coins, Wiggle, Freeze }
    public enum MissionState { Active, Done, Failed }

    /// <summary>Микрозадания на 3–6 секунд: «СРОЧНО: беги по левому краю!»</summary>
    public sealed class Mission
    {
        public MissionKind Kind; public string Text; public float Time, Left, Progress, Goal; public int Reward; public MissionState State;
        float _lastDir;

        public static Mission Make(MissionKind k)
        {
            switch (k)
            {
                case MissionKind.HugLeft: return New(k, "Беги по ЛЕВОМУ краю!", 5f, 1.2f, 6);
                case MissionKind.HugRight: return New(k, "Беги по ПРАВОМУ краю!", 5f, 1.2f, 6);
                case MissionKind.Coins: return New(k, "Съешь 4 мамалыги!", 6f, 4, 8);
                case MissionKind.Wiggle: return New(k, "ВИЛЯЙ!", 4.5f, 5, 8);
                default: return New(k, "НЕ ДВИГАЙ пальцем!", 3f, 2.2f, 7);
            }
        }
        static Mission New(MissionKind k, string t, float time, float goal, int rew) => new Mission { Kind = k, Text = t, Time = time, Left = time, Goal = goal, Reward = rew };
        public float Progress01 => Math.Max(0, Math.Min(1, Progress / Goal));

        /// <summary>x — позиция на дороге (−1..1), dx — движение пальца за кадр в ширинах дороги, coins — взято за кадр.</summary>
        public MissionState Tick(float dt, float x, float dx, int coins)
        {
            if (State != MissionState.Active) return State;
            Left -= dt;
            switch (Kind)
            {
                case MissionKind.HugLeft: if (x < -0.55f) Progress += dt; break;
                case MissionKind.HugRight: if (x > 0.55f) Progress += dt; break;
                case MissionKind.Coins: Progress += coins; break;
                case MissionKind.Wiggle: if (Math.Abs(dx) > 0.004f) { float d = Math.Sign(dx); if (_lastDir != 0 && d != _lastDir) Progress++; _lastDir = d; } break;
                case MissionKind.Freeze: if (Math.Abs(dx) > 0.012f) Progress = 0; else Progress += dt; break;
            }
            if (Progress >= Goal) State = MissionState.Done; else if (Left <= 0) State = MissionState.Failed;
            return State;
        }
    }
}
