using UnityEngine;

namespace Mamalyga.Game
{
    /// <summary>Мягкое овальное пятно под ногами по нормали ближайшей опоры; в прыжке бледнеет и уменьшается.</summary>
    public sealed class BlobShadow : MonoBehaviour
    {
        static Mesh _quad; static Material _mat;
        Transform _blob; MaterialPropertyBlock _mpb; static readonly RaycastHit[] Hits = new RaycastHit[8];
        public float size = 0.95f;

        void Start()
        {
            if (_mat == null && Mats.BlobShader != null) _mat = new Material(Mats.BlobShader);
            if (_mat == null) { enabled = false; return; }
            _blob = MeshKit.Part(transform.parent ? transform.parent : transform, Shape.Quad, _mat, Vector3.zero, Vector3.one, default, "Blob").transform;
            var mr = _blob.GetComponent<MeshRenderer>(); mr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off; mr.receiveShadows = false;
            _mpb = new MaterialPropertyBlock();
        }

        void LateUpdate()
        {
            if (_blob == null) return;
            bool vis = gameObject.activeInHierarchy && transform.lossyScale.x > 0.2f;
            var origin = transform.position + Vector3.up * 0.6f;
            RaycastHit hit = default; bool found = false;
            if (vis)
            {
                int n = Physics.RaycastNonAlloc(origin, Vector3.down, Hits, 6f, ~0, QueryTriggerInteraction.Ignore);
                float best = float.MaxValue; var owner = transform.parent;
                for (int i = 0; i < n; i++)
                {
                    var col = Hits[i].collider; if (owner != null && (col.transform == owner || col.transform.IsChildOf(owner))) continue;
                    if (Hits[i].distance < best) { best = Hits[i].distance; hit = Hits[i]; found = true; }
                }
            }
            if (found)
            {
                float h = Mathf.Max(0, transform.position.y - hit.point.y);
                float k = Mathf.Clamp01(1f - h / 3f);
                _blob.gameObject.SetActive(k > 0.02f);
                _blob.SetPositionAndRotation(hit.point + hit.normal * 0.02f, Quaternion.FromToRotation(Vector3.up, hit.normal) * Quaternion.Euler(0, transform.eulerAngles.y, 0));
                float s = size * transform.lossyScale.x * Mathf.Lerp(0.6f, 1f, k);
                _blob.localScale = new Vector3(s * 0.85f, 1, s);
                _mpb.SetColor("_Color", new Color(0.12f, 0.18f, 0.32f, 0.38f * k));
                _blob.GetComponent<MeshRenderer>().SetPropertyBlock(_mpb);
            }
            else _blob.gameObject.SetActive(false);
        }
        void OnDisable() { if (_blob) _blob.gameObject.SetActive(false); }
        void OnDestroy() { if (_blob) Destroy(_blob.gameObject); }
    }
}
