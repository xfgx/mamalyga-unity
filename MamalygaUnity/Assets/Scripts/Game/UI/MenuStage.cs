using Mamalyga.Core;
using UnityEngine;

namespace Mamalyga.Game
{
    /// <summary>Фон меню: подиум с героем, который бежит на месте в выбранном образе. Здесь же — эффекты платных шуток.</summary>
    public sealed class MenuStage : MonoBehaviour
    {
        GameRoot _g; Rig _preview; string _shown; Transform _podium; Rig _pigeon; float _pigeonUntil = -1; Transform _bag; float _bagT = -1;

        public void Init(GameRoot g)
        {
            _g = g;
            _podium = new GameObject("Podium").transform; _podium.SetParent(transform, false); _podium.position = new Vector3(0, -50, 0);
            MeshKit.Part(_podium, Shape.CylS, 0xDCEBFAu, new Vector3(0, -0.15f, 0), new Vector3(2.4f, 0.3f, 2.4f));
            MeshKit.Part(_podium, Shape.Box, 0xC4D6E8u, new Vector3(0, -0.5f, -3f), new Vector3(30, 0.2f, 30));
            for (int i = 0; i < 5; i++) WorldBuilder.Mamalyga(_podium, _podium.position + new Vector3(-2.2f + i * 1.1f, 0.2f, -1.8f), 0.8f);
        }

        public void Show(string skinId)
        {
            gameObject.SetActive(true); Preview(skinId);
            RenderSettings.fog = false;
            _g.camRig.target = _preview.transform; _g.camRig.mode = CamMode.Menu;
            _g.camRig.transform.position = _preview.transform.position + new Vector3(0, 1.6f, 4.2f);
        }
        public void Hide() { gameObject.SetActive(false); }
        /// <summary>Модель видна только в главном меню и скинах; в магазине и настройках фоновая модель не мешает тексту.</summary>
        public void ShowModel(bool on) { if (_preview && _preview.gameObject.activeSelf != on) _preview.gameObject.SetActive(on); }

        public void Preview(string skinId)
        {
            if (_shown == skinId && _preview) return;
            if (_preview) Destroy(_preview.gameObject);
            _preview = RigBuilder.Build(Look.Of(SkinCatalog.Get(skinId)), _podium, "Preview");
            _preview.transform.localPosition = Vector3.zero; _preview.anim.Set(Pose.Run); _preview.anim.speed01 = 0.8f; _shown = skinId;
            if (_g.camRig.mode == CamMode.Menu) _g.camRig.target = _preview.transform;
        }

        /// <summary>«Аренда голубя на 0,7 секунды»: ровно 0,7 с молча смотрит на покупателя.</summary>
        public void RentPigeon()
        {
            if (_pigeon == null)
            {
                _pigeon = RigBuilder.Build(Look.Of(CharacterCatalog.Get("muscle_pigeon")), _podium, "RentedPigeon");
                MeshKit.Part(_pigeon.spine, Shape.Box, 0xD83A3Au, new Vector3(0, 0.42f, 0.2f), new Vector3(0.07f, 0.34f, 0.02f)); // галстук
            }
            _pigeon.transform.localPosition = new Vector3(1.3f, 0, 1.2f); _pigeon.anim.Set(Pose.Idle);
            _pigeon.gameObject.SetActive(true); _pigeonUntil = Time.unscaledTime + 0.7f;
        }
        /// <summary>«VIP-воздух»: прозрачный пакет, который уносит ветер.</summary>
        public void VipAir()
        {
            if (_bag == null) { _bag = MeshKit.Part(_podium, Shape.Box, Mats.Get(0xFFFFFFu, 0.35f).color, Vector3.zero, new Vector3(0.5f, 0.6f, 0.2f)).transform; }
            _bag.gameObject.SetActive(true); _bag.localPosition = new Vector3(-0.6f, 1.3f, 1.2f); _bagT = 0;
        }

        void Update()
        {
            if (_preview) _preview.transform.localRotation = Quaternion.Euler(0, Time.unscaledTime * 35f + 180f, 0);
            if (_pigeon && _pigeon.gameObject.activeSelf)
            {
                var d = _g.camRig.transform.position - _pigeon.transform.position; d.y = 0; _pigeon.transform.rotation = Quaternion.LookRotation(d);
                if (Time.unscaledTime >= _pigeonUntil) _pigeon.gameObject.SetActive(false);
            }
            if (_bagT >= 0 && _bag)
            {
                _bagT += Time.unscaledDeltaTime; _bag.localPosition += new Vector3(2.2f, 1.2f + Mathf.Sin(_bagT * 6) * 0.6f, -0.3f) * Time.unscaledDeltaTime; _bag.Rotate(90 * Time.unscaledDeltaTime, 140 * Time.unscaledDeltaTime, 0);
                if (_bagT > 3f) { _bag.gameObject.SetActive(false); _bagT = -1; }
            }
        }
    }
}
