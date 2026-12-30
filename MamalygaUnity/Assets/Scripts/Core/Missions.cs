using System;

namespace Mamalyga.Core
{
    public enum MissionKind { HugLeft, HugRight, Coins, Wiggle, Freeze, Jump, Stop, Middle, Diet, Shuttle }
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
                case MissionKind.HugLeft: return New(k, Loc.T("левый край!", "hug the LEFT edge!"), 5f, 1.2f, 6);
                case MissionKind.HugRight: return New(k, Loc.T("правый край!", "hug the RIGHT edge!"), 5f, 1.2f, 6);
                case MissionKind.Coins: return New(k, Loc.T("съешь 4 мамалыги!", "eat 4 mamalygas!"), 6f, 4, 8);
                case MissionKind.Wiggle: return New(k, Loc.T("виляй!", "wiggle!"), 4.5f, 5, 8);
                case MissionKind.Jump: return New(k, Loc.T("прыгни 3 раза!", "jump 3 times!"), 6f, 3, 8);
                case MissionKind.Stop: return New(k, Loc.T("замри. совсем", "stop. completely"), 6f, 1.2f, 7);
                case MissionKind.Middle: return New(k, Loc.T("строго посередине!", "stay in the MIDDLE!"), 5f, 1.8f, 7);
                case MissionKind.Diet: return New(k, Loc.T("не ешь мамалыгу 3 секунды", "no mamalyga for 3 seconds"), 7f, 3f, 9);
                case MissionKind.Shuttle: return New(k, Loc.T("от края до края! 3 раза", "edge to edge! 3 times"), 7f, 3, 10);
                default: return New(k, Loc.T("не двигай пальцем!", "don't move your finger!"), 3f, 2.2f, 7);
            }
        }
        static Mission New(MissionKind k, string t, float time, float goal, int rew) => new Mission { Kind = k, Text = t, Time = time, Left = time, Goal = goal, Reward = rew };
        public float Progress01 => Math.Max(0, Math.Min(1, Progress / Goal));

        /// <summary>x — позиция на дороге (−1..1), dx — движение пальца за кадр в ширинах дороги, coins — взято за кадр.</summary>
        public MissionState Tick(float dt, float x, float dx, int coins, int jumps = 0, float speed = 9)
        {
            if (State != MissionState.Active) return State;
            Left -= dt;
            switch (Kind)
            {
                case MissionKind.HugLeft: if (x < -0.55f) Progress += dt; break;
                case MissionKind.HugRight: if (x > 0.55f) Progress += dt; break;
                case MissionKind.Coins: Progress += coins; break;
                case MissionKind.Wiggle: if (Math.Abs(dx) > 0.004f) { float d = Math.Sign(dx); if (_lastDir != 0 && d != _lastDir) Progress++; _lastDir = d; } break;
                case MissionKind.Jump: Progress += jumps; break;
                case MissionKind.Stop: if (speed < 0.6f) Progress += dt; break;
                case MissionKind.Middle: if (Math.Abs(x) < 0.16f) Progress += dt; break;
                case MissionKind.Diet: if (coins > 0) Progress = 0; else Progress += dt; break;
                case MissionKind.Shuttle: if (Math.Abs(x) > 0.55f) { float s = Math.Sign(x); if (_lastDir != 0 && s != _lastDir) Progress++; _lastDir = s; } break;
                case MissionKind.Freeze: if (Math.Abs(dx) > 0.012f) Progress = 0; else Progress += dt; break;
            }
            if (Progress >= Goal) State = MissionState.Done; else if (Left <= 0) State = MissionState.Failed;
            return State;
        }
    }
}
