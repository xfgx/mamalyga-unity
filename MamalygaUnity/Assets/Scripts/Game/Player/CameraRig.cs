using UnityEngine;

namespace Mamalyga.Game
{
    public enum CamMode { Behind, Front, Side, Menu, Hang }

    /// <summary>Камера «из рекламы мобильной игры»: за спиной сверху; при падении с высоты отъезжает и показывает высоту;
    /// на танце — спереди; у пушки — читаемый боковой ракурс.</summary>
    public sealed class CameraRig : MonoBehaviour
    {
        public Camera cam; public Transform target; public CamMode mode = CamMode.Behind;
        public float heading; public Vector3 sideOrigin, sideForward; public float sideDistance = 26f, sideFocusX = 18f, sideSpan = 40f, sideHeight = 14f;
        public bool quiet;
        Vector3 _vel; float _reveal;

        public static CameraRig Create()
        {
            var go = new GameObject("Main Camera"); go.tag = "MainCamera";
            var c = go.AddComponent<Camera>(); c.fieldOfView = 58f; c.nearClipPlane = 0.2f; c.farClipPlane = 260f;
            c.clearFlags = CameraClearFlags.SolidColor; c.backgroundColor = new Color(0.78f, 0.88f, 0.97f);
            go.AddComponent<AudioListener>();
            var r = go.AddComponent<CameraRig>(); r.cam = c; return r;
        }

        void LateUpdate()
        {
            if (target == null) return;
            var hero = target.GetComponent<Hero>();
            float dt = Time.deltaTime; Vector3 want, look;
            switch (mode)
            {
                case CamMode.Front:
                    {
                        var f = Quaternion.Euler(0, heading, 0) * Vector3.forward;
                        want = target.position + f * 3.6f + Vector3.up * 1.7f; look = target.position + Vector3.up * 1.2f; break;
                    }
                case CamMode.Side:
                    {
                        var right = Vector3.Cross(Vector3.up, sideForward).normalized;
                        // в портрете горизонтальный угол обзора узкий: отодвигаем камеру, чтобы влезли и пушка, и вершина
                        float hfov = 2f * Mathf.Atan(Mathf.Tan(cam.fieldOfView * Mathf.Deg2Rad / 2f) * cam.aspect);
                        float dist = Mathf.Max(sideDistance, (sideSpan / 2f + 2f) / Mathf.Tan(hfov / 2f));
                        var focus = sideOrigin + sideForward * (sideSpan / 2f - 2f) + Vector3.up * (sideHeight * 0.45f);
                        want = focus + right * dist + Vector3.up * 3f; look = focus; break; // камера справа: полёт идёт слева направо
                    }
                case CamMode.Menu:
                    want = target.position + new Vector3(0, 1.5f, 6.8f); look = target.position + Vector3.up * -0.6f; break;
                case CamMode.Hang:
                    {
                        var f = Quaternion.Euler(0, heading, 0) * Vector3.forward;
                        want = target.position - f * 4.6f + Vector3.up * 3.4f + Quaternion.Euler(0, heading, 0) * Vector3.right * 2.4f; look = target.position + Vector3.up * 1.6f; break;
                    }
                default:
                    {
                        // отъезд при падении: показываем, какая высота
                        bool falling = hero != null && !hero.Grounded && hero.vel.y < -4f;
                        _reveal = Mathf.MoveTowards(_reveal, falling ? 1f : 0f, dt * (falling ? 1.6f : 0.8f));
                        var f = Quaternion.Euler(0, heading, 0) * Vector3.forward;
                        float back = Mathf.Lerp(7.2f, 9f, _reveal), up = Mathf.Lerp(6.4f, 10f, _reveal); // выше, чтобы шлейф не закрывал героя
                        want = target.position - f * back + Vector3.up * up; look = target.position + f * Mathf.Lerp(5.5f, 1f, _reveal) + Vector3.up * 0.4f; break;
                    }
            }
            float smooth = mode == CamMode.Side ? 0.35f : quiet ? 0.28f : 0.16f;
            transform.position = Vector3.SmoothDamp(transform.position, want, ref _vel, smooth);
            var rot = Quaternion.LookRotation(look - transform.position);
            transform.rotation = Quaternion.Slerp(transform.rotation, rot, 1f - Mathf.Exp(-dt * (quiet ? 6f : 10f)));
            // плавно поворачиваем «спину» за курсом героя
            if (hero != null && (mode == CamMode.Behind || mode == CamMode.Hang)) heading = Mathf.LerpAngle(heading, hero.heading, 1f - Mathf.Exp(-dt * (quiet ? 2.5f : 4f)));
        }

        public void Snap()
        {
            if (target == null) return;
            var f = Quaternion.Euler(0, heading, 0) * Vector3.forward;
            transform.position = target.position - f * 7.2f + Vector3.up * 6.4f;
            transform.rotation = Quaternion.LookRotation(target.position + f * 5.5f - transform.position);
            _vel = Vector3.zero;
        }
    }
}
