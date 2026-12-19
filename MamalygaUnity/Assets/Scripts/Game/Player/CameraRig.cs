using UnityEngine;

namespace Mamalyga.Game
{
    public enum CamMode { Behind, Front, Side, Menu, Hang }

    /// <summary>Камера. В режиме Behind сама выбирает ракурс: трасса (по касательной дороги, герой в нижней трети, впереди место для двух панелей),
    /// сход (на мгновение держит край и низ, показывает высоту), улица (за спиной на уровне улицы), помещение (ракурс на стойку, руки и телефон),
    /// вис, танец (спереди). Обзор защищён SphereCast от героя до камеры: при препятствии камера быстро поджимается и плавно возвращается.</summary>
    public sealed class CameraRig : MonoBehaviour
    {
        public Camera cam; public Transform target; public CamMode mode = CamMode.Behind;
        public float heading; public Vector3 sideOrigin, sideForward; public float sideDistance = 26f, sideFocusX = 18f, sideSpan = 40f, sideHeight = 14f;
        public bool quiet; public string subMode = "";
        Vector3 _vel; float _dropT, _dist = -1; Interior _interior; Renderer[] _hidden;
        static readonly RaycastHit[] Hits = new RaycastHit[16];
        static readonly float[] StreetOffsets = { 0f, 40f, -40f, 80f, -80f, 120f, -120f };
        /// <summary>Декор без коллайдера (кроны, плафоны): если оказался между камерой и героем — рисуется только тенью.</summary>
        public static readonly System.Collections.Generic.List<(Renderer r, float radius, UnityEngine.Rendering.ShadowCastingMode orig)> SoftOccluders = new System.Collections.Generic.List<(Renderer, float, UnityEngine.Rendering.ShadowCastingMode)>();
        /// <summary>Персонажи компании: если оказался между камерой и героем (например, сразу после разворота) — скрывается целиком.</summary>
        public static readonly System.Collections.Generic.List<Transform> SoftCharacters = new System.Collections.Generic.List<Transform>();
        static readonly System.Collections.Generic.HashSet<Transform> _hiddenChars = new System.Collections.Generic.HashSet<Transform>();
        public static void AddSoftOccluder(Renderer r, float radius) { if (r) SoftOccluders.Add((r, radius, r.shadowCastingMode)); }

        public static CameraRig Create()
        {
            var go = new GameObject("Main Camera"); go.tag = "MainCamera";
            var c = go.AddComponent<Camera>(); c.fieldOfView = 55f; c.nearClipPlane = 0.15f; c.farClipPlane = 320f;
            c.clearFlags = CameraClearFlags.SolidColor; c.backgroundColor = new Color(0.84f, 0.92f, 0.99f);
            go.AddComponent<AudioListener>();
            var r = go.AddComponent<CameraRig>(); r.cam = c; return r;
        }

        void LateUpdate()
        {
            if (target == null) return;
            var hero = target.GetComponent<Hero>();
            float dt = Time.deltaTime; Vector3 want, look; float smooth = quiet ? 0.26f : 0.15f; bool protect = true;
            var tp = target.position;
            switch (mode)
            {
                case CamMode.Front:
                    {
                        var f = Quaternion.Euler(0, heading, 0) * Vector3.forward;
                        want = tp + f * 3.8f + Vector3.up * 1.55f; look = tp + Vector3.up * 1.15f; subMode = "front"; break;
                    }
                case CamMode.Side:
                    {
                        // для портрета — ракурс три четверти сзади-сбоку: гора уходит вверх-вдаль и помещается по высоте экрана
                        var right = Vector3.Cross(Vector3.up, sideForward).normalized;
                        var focus = sideOrigin + sideForward * (sideSpan * 0.42f) + Vector3.up * (sideHeight * 0.32f);
                        want = sideOrigin - sideForward * 12f + right * 6f + Vector3.up * 6.5f; // пушка внизу в кадре, гора — вверх-вдаль
                        bool flying = tp.y > sideOrigin.y + 0.5f;
                        look = flying ? Vector3.Lerp(focus, tp + Vector3.up, 0.35f) : Vector3.Lerp(focus, sideOrigin + Vector3.up, 0.22f);
                        smooth = 0.35f; protect = false; subMode = "side"; break;
                    }
                case CamMode.Menu:
                    want = tp + new Vector3(0, 1.3f, 7.4f); look = tp + Vector3.up * 0.2f; protect = false; subMode = "menu"; break;
                default:
                    Auto(hero, tp, dt, out want, out look, ref smooth); break;
            }
            ShowHidden(_interior != null && subMode == "interior");

            // защита обзора: от плеч героя к желаемой точке камеры
            if (protect)
            {
                var from = tp + Vector3.up * 1.4f; var d = want - from; float len = d.magnitude;
                float allowed = len;
                int n = Physics.SphereCastNonAlloc(from, 0.3f, d / Mathf.Max(1e-4f, len), Hits, len, ~0, QueryTriggerInteraction.Ignore);
                for (int i = 0; i < n; i++)
                {
                    var col = Hits[i].collider; if (hero != null && col == hero.cc) continue;
                    if (_interior != null && _hidden != null && System.Array.IndexOf(_hidden, col.GetComponent<Renderer>()) >= 0) continue;
                    if (Hits[i].distance <= 0f) continue; // начальное пересечение — пропускаем
                    var bs = col.bounds.size; if (bs.x < 1.4f && bs.z < 1.4f) continue; // тонкие столбы и стойки не поджимают камеру в затылок
                    allowed = Mathf.Min(allowed, Hits[i].distance - 0.2f);
                }
                allowed = Mathf.Max(1.2f, allowed);
                if (_dist < 0) _dist = allowed;
                _dist = allowed < _dist ? allowed : Mathf.MoveTowards(_dist, allowed, dt * 4f); // поджать быстро, вернуть плавно
                want = from + d.normalized * Mathf.Min(_dist, len);
            }
            transform.position = Vector3.SmoothDamp(transform.position, want, ref _vel, smooth);
            var rot = Quaternion.LookRotation(look - transform.position);
            transform.rotation = Quaternion.Slerp(transform.rotation, rot, 1f - Mathf.Exp(-dt * (quiet ? 6f : 10f)));
            FadeOccluders(transform.position, tp + Vector3.up * 1.1f);
        }

        void Auto(Hero hero, Vector3 tp, float dt, out Vector3 want, out Vector3 look, ref float smooth)
        {
            var interior = hero != null ? Interior.At(tp) : null;
            if (interior != _interior) { ShowHidden(false); _interior = interior; _hidden = interior != null ? interior.hideWhenInside.ToArray() : null; }
            if (interior != null)
            {
                // помещение: ракурс сбоку на стойку — покупатель не загораживает сотрудника, видны руки, сканер и телефон
                subMode = "interior";
                var toHero = tp - interior.camLook; toHero.y = 0;
                want = interior.camPos + toHero * 0.12f; look = Vector3.Lerp(interior.camLook, tp + Vector3.up * 1.1f, 0.7f); smooth = 0.22f; return;
            }
            if (hero != null && (hero.state == HeroState.Hang || hero.state == HeroState.PullUp || hero.state == HeroState.Climb))
            {
                subMode = "hang";
                var f = Quaternion.Euler(0, hero.heading, 0) * Vector3.forward;
                want = tp - f * 4.6f + Vector3.up * 3.2f + Quaternion.Euler(0, hero.heading, 0) * Vector3.right * 2.2f; look = tp + Vector3.up * 1.7f; return;
            }
            bool falling = hero != null && !hero.Grounded && hero.vel.y < -3f && hero.state == HeroState.Move && !hero.OnTrack;
            _dropT = falling ? _dropT + dt : Mathf.Max(0, _dropT - dt * 2f);
            float wantHeading;
            if (hero != null && hero.OnTrack && hero.dir != null)
            {
                // трасса: камера следует касательной дороги, смена полосы не крутит город
                hero.dir.OnMainTrack(tp, out float th); wantHeading = th + (hero.dirSign < 0 ? 180f : 0f);
                heading = Mathf.LerpAngle(heading, wantHeading, 1f - Mathf.Exp(-dt * (quiet ? 2.5f : 3.5f)));
                var f = Quaternion.Euler(0, heading, 0) * Vector3.forward;
                subMode = "track";
                want = tp - f * 6.4f + Vector3.up * 4.7f; look = tp + f * 6.5f + Vector3.up * 0.3f; return;
            }
            if (_dropT > 0.02f)
            {
                // сход: на долю секунды держим край и низ, видна высота
                subMode = "drop";
                var f = Quaternion.Euler(0, heading, 0) * Vector3.forward;
                want = tp - f * 7f + Vector3.up * (6.5f + _dropT * 2f); look = tp + f * 2f - Vector3.up * 1.5f; smooth = 0.3f; return;
            }
            // улица: за спиной, ниже, взгляд на уровне героя; если сзади стена (вышел из двери) — ракурс сбоку, а не камера в затылок
            if (hero != null)
            {
                float best = hero.heading;
                foreach (float off in StreetOffsets)
                {
                    float h = hero.heading + off; var back = Quaternion.Euler(0, h, 0) * Vector3.back * 7f + Vector3.up * 2.9f; var from = tp + Vector3.up * 1.4f;
                    if (!Physics.SphereCast(from, 0.3f, back.normalized, out var hit, back.magnitude, ~0, QueryTriggerInteraction.Ignore) || hit.collider == hero.cc || hit.distance > 5f) { best = h; break; }
                }
                heading = Mathf.LerpAngle(heading, best, 1f - Mathf.Exp(-dt * (hero.measuredSpeed > 0.5f || Mathf.Abs(Mathf.DeltaAngle(best, hero.heading)) > 1f ? 2.2f : 0.6f)));
            }
            var fw = Quaternion.Euler(0, heading, 0) * Vector3.forward;
            subMode = "street";
            want = tp - fw * 7f + Vector3.up * 4.3f; look = tp + fw * 6f + Vector3.up * 1.2f;
        }

        static void FadeOccluders(Vector3 cam, Vector3 hero)
        {
            var seg = hero - cam; float len = seg.magnitude; if (len < 1e-3f) return; seg /= len;
            for (int i = SoftOccluders.Count - 1; i >= 0; i--)
            {
                var (r, rad, orig) = SoftOccluders[i];
                if (!r) { SoftOccluders.RemoveAt(i); continue; }
                var c = r.bounds.center; float t = Mathf.Clamp(Vector3.Dot(c - cam, seg), 0, len);
                bool blocks = (c - (cam + seg * t)).sqrMagnitude < (rad + 0.35f) * (rad + 0.35f) && t < len - 0.3f;
                r.shadowCastingMode = blocks ? UnityEngine.Rendering.ShadowCastingMode.ShadowsOnly : orig;
            }
            for (int i = SoftCharacters.Count - 1; i >= 0; i--)
            {
                var ch = SoftCharacters[i];
                if (!ch) { SoftCharacters.RemoveAt(i); continue; }
                var c = ch.position + Vector3.up; float t = Mathf.Clamp(Vector3.Dot(c - cam, seg), 0, len);
                bool blocks = (c - (cam + seg * t)).sqrMagnitude < 0.9f * 0.9f && t < len - 0.6f;
                if (blocks == _hiddenChars.Contains(ch)) continue;
                if (blocks) _hiddenChars.Add(ch); else _hiddenChars.Remove(ch);
                foreach (var rr in ch.GetComponentsInChildren<Renderer>()) rr.forceRenderingOff = blocks;
            }
        }

        void ShowHidden(bool hide)
        {
            if (_hidden == null) return;
            foreach (var r in _hidden) if (r) r.enabled = !hide; // физика остаётся включённой
        }

        public void Snap()
        {
            if (target == null) return;
            var f = Quaternion.Euler(0, heading, 0) * Vector3.forward;
            transform.position = target.position - f * 6.4f + Vector3.up * 4.7f;
            transform.rotation = Quaternion.LookRotation(target.position + f * 6.5f + Vector3.up * 0.3f - transform.position);
            _vel = Vector3.zero; _dist = -1;
        }
    }
}
