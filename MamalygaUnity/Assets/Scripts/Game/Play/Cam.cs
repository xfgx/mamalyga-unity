using UnityEngine;

namespace Mamalyga.Game
{
    /// <summary>Камера: цель (точка, взгляд, угол) задаётся каждый кадр, переход сглаживается. Тряска и «вдох» на ударах.</summary>
    public sealed class Cam
    {
        public readonly Camera C; Vector3 _pos, _look; float _fov = 60, _shake, _punch; public float Rate = 7; public bool Calm; Vector3 _tp, _tl; float _tf = 60; /// <summary>Наклон вниз: герой поднимается по экрану, снизу освобождается место под телефон.</summary>
        public float Lift; /// <summary>Крен в поворотах, градусы.</summary>
        public float Roll; float _roll;
        public Cam(Transform parent) { var g = new GameObject("camera"); g.transform.SetParent(parent, false); C = g.AddComponent<Camera>(); C.clearFlags = CameraClearFlags.SolidColor; C.nearClipPlane = 0.5f; C.farClipPlane = 230; C.cullingMask = ~(1 << Ui.Layer); C.depth = 0; C.allowHDR = false; C.allowMSAA = true; }
        /// <summary>Вертикальный угол для портретного экрана: на узких телефонах дорога всё равно помещается целиком.</summary>
        static float Fit(float fov) { float a = C2(); return a < 0.5f ? 2 * Mathf.Atan(Mathf.Tan(fov * 0.5f * Mathf.Deg2Rad) * Mathf.Min(1.22f, 0.5f / a)) * Mathf.Rad2Deg : fov; }
        static float C2() => Screen.width / (float)Mathf.Max(1, Screen.height);
        public void Set(Vector3 pos, Vector3 look, float fov = 56, float rate = 7) { _dur = 0; _tp = pos; _tl = look; _tf = Fit(fov); Rate = rate; }
        public void Snap() { _pos = _tp; _look = _tl; _fov = _tf; }
        Vector3 _p0, _p1, _l0, _l1; float _f0, _f1, _dur, _st; /// <summary>Живая рука оператора, 0..1.</summary>
        public float Sway; float _sway;
        /// <summary>План из кино: камера сама едет от одной точки к другой. cut — склейка, иначе подплывает из текущего положения. Любой Set его отменяет.</summary>
        public void Shot(Vector3 p0, Vector3 l0, Vector3 p1, Vector3 l1, float f0, float f1, float dur, bool cut = true, float rate = 4) { Set(p0, l0, f0, cut ? 12 : rate); _p0 = p0; _p1 = p1; _l0 = l0; _l1 = l1; _f0 = _tf; _f1 = Fit(f1); _dur = Mathf.Max(0.01f, dur); _st = 0; if (cut) Snap(); }
        public void Shake(float a) { if (!Calm) _shake = Mathf.Max(_shake, a); } public void Punch(float f) { if (!Calm) _punch += f; }
        public void Tick()
        {
            float dt = Clock.Paused ? 0 : Mathf.Max(Clock.Dt, Clock.Udt * 0.5f), k = Ease.K(Rate, dt); if (_dur > 0) { _st = Mathf.Min(1, _st + dt / _dur); float e = Mathf.Lerp(_st, Ease.InOut(_st), 0.7f); _tp = Vector3.Lerp(_p0, _p1, e); _tl = Vector3.Lerp(_l0, _l1, e); _tf = Mathf.Lerp(_f0, _f1, e); } _pos = Vector3.Lerp(_pos, _tp, k); _look = Vector3.Lerp(_look, _tl, k); _fov = Mathf.Lerp(_fov, _tf, k); _shake = Mathf.MoveTowards(_shake, 0, Clock.Udt * 1.6f); _punch = Mathf.Lerp(_punch, 0, Ease.K(7, Clock.Udt));
            var j = new Vector3(Fx.R(-1, 1), Fx.R(-1, 1), 0) * (_shake * _shake * 0.8f); var t = C.transform; t.position = _pos; var d = _look - _pos; if (d.sqrMagnitude > 1e-4f) t.rotation = Quaternion.LookRotation(d, Vector3.up) * Quaternion.Euler(Lift, 0, 0); _roll = Mathf.Lerp(_roll, Calm ? 0 : Roll, Ease.K(5, dt)); Roll = 0; t.rotation *= Quaternion.Euler(0, 0, _roll); _sway = Mathf.MoveTowards(_sway, Calm ? 0 : Sway, Clock.Udt * 1.5f); if (_sway > 0) { float n = Clock.Now; t.rotation *= Quaternion.Euler((Mathf.Sin(n * 0.9f) + 0.6f * Mathf.Sin(n * 2.1f + 1)) * 0.42f * _sway, (Mathf.Sin(n * 0.7f + 2) + 0.6f * Mathf.Sin(n * 1.7f)) * 0.42f * _sway, Mathf.Sin(n * 0.6f + 4) * 0.5f * _sway); } t.position += t.rotation * j; C.fieldOfView = _fov + _punch;
        }
    }
}
