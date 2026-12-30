using UnityEngine;

namespace Mamalyga.Game
{
    /// <summary>Камера: цель (точка, взгляд, угол) задаётся каждый кадр, переход сглаживается. Тряска и «вдох» на ударах.</summary>
    public sealed class Cam
    {
        public readonly Camera C; Vector3 _pos, _look; float _fov = 60, _shake, _punch; public float Rate = 7; public bool Calm; Vector3 _tp, _tl; float _tf = 60; /// <summary>Наклон вниз: герой поднимается по экрану, снизу освобождается место под телефон.</summary>
        public float Lift;
        public Cam(Transform parent) { var g = new GameObject("camera"); g.transform.SetParent(parent, false); C = g.AddComponent<Camera>(); C.clearFlags = CameraClearFlags.SolidColor; C.nearClipPlane = 0.5f; C.farClipPlane = 230; C.cullingMask = ~(1 << Ui.Layer); C.depth = 0; C.allowHDR = false; C.allowMSAA = true; }
        /// <summary>Вертикальный угол для портретного экрана: на узких телефонах дорога всё равно помещается целиком.</summary>
        static float Fit(float fov) { float a = C2(); return a < 0.5f ? 2 * Mathf.Atan(Mathf.Tan(fov * 0.5f * Mathf.Deg2Rad) * Mathf.Min(1.22f, 0.5f / a)) * Mathf.Rad2Deg : fov; }
        static float C2() => Screen.width / (float)Mathf.Max(1, Screen.height);
        public void Set(Vector3 pos, Vector3 look, float fov = 56, float rate = 7) { _tp = pos; _tl = look; _tf = Fit(fov); Rate = rate; }
        public void Snap() { _pos = _tp; _look = _tl; _fov = _tf; }
        public void Shake(float a) { if (!Calm) _shake = Mathf.Max(_shake, a); } public void Punch(float f) { if (!Calm) _punch += f; }
        public void Tick()
        {
            float dt = Clock.Paused ? 0 : Mathf.Max(Clock.Dt, Clock.Udt * 0.5f), k = Ease.K(Rate, dt); _pos = Vector3.Lerp(_pos, _tp, k); _look = Vector3.Lerp(_look, _tl, k); _fov = Mathf.Lerp(_fov, _tf, k); _shake = Mathf.MoveTowards(_shake, 0, Clock.Udt * 1.6f); _punch = Mathf.Lerp(_punch, 0, Ease.K(7, Clock.Udt));
            var j = new Vector3(Fx.R(-1, 1), Fx.R(-1, 1), 0) * (_shake * _shake * 0.8f); var t = C.transform; t.position = _pos; var d = _look - _pos; if (d.sqrMagnitude > 1e-4f) t.rotation = Quaternion.LookRotation(d, Vector3.up) * Quaternion.Euler(Lift, 0, 0); t.position += t.rotation * j; C.fieldOfView = _fov + _punch;
        }
    }
}
