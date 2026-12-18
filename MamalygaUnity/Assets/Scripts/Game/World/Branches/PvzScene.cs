using Mamalyga.Core;
using UnityEngine;

namespace Mamalyga.Game
{
    /// <summary>ПВЗ из видео: зайти за стойку, взять сканер, считать линейный штрихкод с телефона, найти посылку, вручить.
    /// Можно уйти посреди дела — сканер/посылка останутся там, где их бросили, покупатель подождёт.</summary>
    public sealed class PvzScene : BranchScene
    {
        enum St { Waiting, Scanned, Done }
        St _st; GameObject _scanner, _phone, _parcelWanted; Rig _customer, _forehead; Vector3 _counterTop; string _number;
        GameObject _shyBox; Vector3 _shyHome; bool _shyScanned, _saidWait, _courierHelped, _foreheadDone;
        readonly System.Collections.Generic.List<GameObject> _parcels = new System.Collections.Generic.List<GameObject>();

        protected override void Build()
        {
            // стены (без крыши — камера смотрит сверху-сзади)
            uint wall = 0xEEF5FCu;
            Solid(Shape.Box, wall, Pt(-4f, 1.6f, -3.2f), new Vector3(0.3f, 3.2f, 3.6f));   // фасад слева от двери
            Solid(Shape.Box, wall, Pt(-4f, 1.6f, 3.2f), new Vector3(0.3f, 3.2f, 3.6f));    // фасад справа от двери
            Solid(Shape.Box, wall, Pt(-4f, 2.9f, 0f), new Vector3(0.3f, 0.6f, 2.8f));      // над дверью
            Solid(Shape.Box, wall, Pt(5f, 1.6f, 0f), new Vector3(0.3f, 3.2f, 10f));        // задняя
            Solid(Shape.Box, wall, Pt(0.5f, 1.6f, -5f), new Vector3(9f, 3.2f, 0.3f));
            Solid(Shape.Box, wall, Pt(0.5f, 1.6f, 5f), new Vector3(9f, 3.2f, 0.3f));
            Part(Shape.Box, 0xF4F8FCu, Pt(0.5f, 0.02f, 0), new Vector3(9f, 0.04f, 10f));
            Sign("ПВЗ", Pt(-4.25f, 3.9f, 0), 1.1f, Pal.Panel, 2.6f, 1.2f);
            var pict = Part(Shape.Box, 0xC8955Au, Pt(-4.3f, 2.2f, 2.2f), new Vector3(0.1f, 0.6f, 0.6f)); Part(Shape.Box, 0xE8D8A0u, Pt(-4.36f, 2.2f, 2.2f), new Vector3(0.02f, 0.6f, 0.12f));

            // стойка, монитор, стеллаж
            Solid(Shape.Box, 0xD6E6F6u, Pt(1.2f, 0.55f, -0.8f), new Vector3(0.8f, 1.1f, 5.6f));
            _counterTop = Pt(1.2f, 1.12f, 0.4f);
            Part(Shape.Box, 0x2A2E38u, Pt(1.4f, 1.45f, -1.6f), new Vector3(0.1f, 0.5f, 0.7f)); Part(Shape.Box, 0x6FB0E8u, Pt(1.34f, 1.45f, -1.6f), new Vector3(0.02f, 0.42f, 0.62f));
            StaffZone.All.Add(new StaffZone { center = Pt(3.1f, 1f, -0.5f), half = new Vector3(1.8f, 2f, 4.4f), rot = Along });
            Solid(Shape.Box, 0xBFD3E8u, Pt(4.5f, 1.3f, 0), new Vector3(0.6f, 2.6f, 7f));
            string[] nums = { "4517", "0021", "7310", "1984", "3366", "5050" };
            _number = nums[dir.rng.Range(0, nums.Length)];
            for (int i = 0; i < 6; i++)
            {
                var p = Pt(4.1f, 0.6f + (i / 3) * 0.95f, -2.2f + (i % 3) * 1.6f);
                var box = Part(Shape.Box, 0xC8955Au, p, new Vector3(0.55f, 0.5f, 0.6f));
                TextKit.Make(box.transform, nums[i], new Vector3(-0.51f, 0.0f, 0), 0.3f, Color.black).transform.localRotation = Quaternion.Euler(0, 90, 0);
                _parcels.Add(box);
                string n = nums[i]; var b = box;
                Act(box, h => TakeParcel(h, b, n), h => h.carriedKind != "parcel", 1.6f, 0.2f);
            }
            // стеснительная коробка
            _shyHome = Pt(4.1f, 2.5f, 1.8f);
            _shyBox = Part(Shape.Box, 0xB8854Au, _shyHome, new Vector3(0.4f, 0.36f, 0.4f));
            MeshKit.Part(_shyBox.transform, Shape.Sphere, Color.white, new Vector3(-0.51f, 0.1f, -0.15f), new Vector3(0.12f, 0.12f, 0.1f));
            MeshKit.Part(_shyBox.transform, Shape.Sphere, Color.white, new Vector3(-0.51f, 0.1f, 0.15f), new Vector3(0.12f, 0.12f, 0.1f));

            // сканер на стойке
            _scanner = new GameObject("Scanner"); _scanner.transform.SetParent(transform, false); _scanner.transform.position = _counterTop;
            MeshKit.Part(_scanner.transform, Shape.Box, 0x202024u, Vector3.zero, new Vector3(0.1f, 0.12f, 0.26f));
            MeshKit.Part(_scanner.transform, Shape.Box, 0xD83A3Au, new Vector3(0, 0, 0.13f), new Vector3(0.08f, 0.05f, 0.01f));
            Act(_scanner, h => { if (h.carried != null) dir.DropCarried(h); h.Carry(_scanner, "scanner"); Speech.Say(h.transform, "Пик?", 1f); }, h => h.carriedKind != "scanner", 1.7f, 0.1f);

            // покупатель (красный, как в видео) с телефоном
            _customer = Npc(Look.Plain(Mats.Hex(0xB02A2Au)), Pt(-0.4f, 0, -0.6f), Quaternion.LookRotation(Ro), Pose.Idle);
            _phone = RigBuilder.Hold(_customer, Shape.Box, new Color(0.1f, 0.1f, 0.12f), new Vector3(0, -0.05f, 0.08f), new Vector3(0.1f, 0.18f, 0.02f));
            var bc = TextKit.Make(_phone.transform, "▌▌ ▌▌▌ ▌ ▌▌", new Vector3(0, 0, 0.6f), 0.06f, Color.white); bc.transform.localRotation = Quaternion.Euler(0, 180, 0); bc.transform.localScale = new Vector3(10, 5, 1);
            Act(_customer.gameObject, CustomerTap, null, 1.9f, 1.4f);

            // покупатель со штрихкодом на лбу
            _forehead = Npc(Look.Plain(Mats.Hex(0x4AA060u)), Pt(-1.8f, 0, -2.6f), Quaternion.LookRotation(Ro), Pose.Idle);
            var tag = TextKit.Make(_forehead.head, "▌▌▌ ▌ ▌▌", new Vector3(0, 0.36f, -0.26f), 0.12f, Color.black); tag.transform.localRotation = Quaternion.Euler(0, 180, 0);
            MeshKit.Part(_forehead.head, Shape.Box, Color.white, new Vector3(0, 0.36f, 0.24f), new Vector3(0.26f, 0.1f, 0.01f));
            TextKit.Make(_forehead.head, "▌▌▌ ▌ ▌▌", new Vector3(0, 0.36f, 0.25f), 0.1f, Color.black);
            Act(_forehead.gameObject, h =>
            {
                if (h.carriedKind != "scanner") { Speech.Say(_forehead.transform, "Я по штрихкоду. Он на лбу.", 2f); return; }
                h.DoBusy(Pose.Scan, 0.7f, () => { Sfx.Beep(); Speech.Say(_forehead.transform, "Пакет не добавляйте, пожалуйста.", 2.6f); if (!_foreheadDone) { _foreheadDone = true; dir.Award("pvz_forehead", 1, _forehead.transform.position); } });
            }, null, 1.9f, 1.6f);
        }

        void CustomerTap(Hero h)
        {
            Face(_customer, h.transform.position);
            switch (_st)
            {
                case St.Waiting:
                    if (h.carriedKind != "scanner") { Speech.Say(_customer.transform, "Скажите, пожалуйста… сканер у вас на стойке.", 2.4f); return; }
                    _customer.anim.Set(Pose.Scan);
                    h.DoBusy(Pose.Scan, 0.9f, () =>
                    {
                        Sfx.Beep(); _st = St.Scanned; _customer.anim.Set(Pose.Idle);
                        foreach (var p in _parcels) if (p.GetComponentInChildren<TextMesh>().text == _number) { _parcelWanted = p; MeshKit.Recolor(p, Mats.Hex(0xF0B860u)); }
                        Speech.Say(_customer.transform, "Номер " + _number + ". Коробка где-то там.", 2.6f);
                        dir.run.Flag("pvz_scanned");
                    });
                    break;
                case St.Scanned:
                    if (h.carriedKind == "parcel" && h.carried != null && h.carried.name == "parcel_" + _number)
                    {
                        var parcel = h.ReleaseCarried();
                        parcel.transform.SetParent(_customer.handR, false); parcel.transform.localPosition = new Vector3(-0.25f, -0.05f, 0.25f);
                        _customer.anim.Set(Pose.Carry); _st = St.Done;
                        Speech.Say(_customer.transform, "Спасибо! Наконец-то.", 2.2f);
                        dir.Award("deed_pvz", 8, _customer.transform.position, "выдал посылку");
                        dir.run.Flag("pvz_helped");
                    }
                    else if (h.carriedKind == "parcel") Speech.Say(_customer.transform, "Это не моя. Моя — " + _number + ".", 2.2f);
                    else Speech.Say(_customer.transform, "Номер " + _number + ". Я подожду.", 2f);
                    break;
                default: Speech.Say(_customer.transform, "Всё, спасибо. Иду распаковывать на камеру.", 2f); break;
            }
        }

        void TakeParcel(Hero h, GameObject box, string num)
        {
            if (_st != St.Scanned) { Speech.Say(h.transform, "Сначала сканер, потом коробки. Порядок.", 1.8f); return; }
            if (h.carriedKind == "scanner") { var s = h.ReleaseCarried(); s.transform.SetParent(transform, true); s.transform.position = _counterTop; s.transform.rotation = Along; }
            var copy = Instantiate(box); copy.name = "parcel_" + num; Destroy(copy.GetComponent<ActionInteractable>());
            box.SetActive(false);
            h.Carry(copy, "parcel");
            if (num != _number) Speech.Say(_customer.transform, "Не та. Моя — " + _number + ".", 2f);
        }

        void Update()
        {
            if (dir == null || Hero == null) return;
            var hp = Hero.transform.position;
            // ушёл посреди дела — предмет остаётся на месте, покупатель ждёт
            if (Hero.carried != null && (Hero.carriedKind == "scanner" || Hero.carriedKind == "parcel") && HeroDist(O) > 11f)
            {
                var item = Hero.carried; dir.DropCarried(Hero);
                if (!_saidWait && _st != St.Done) { _saidWait = true; Speech.Say(_customer.transform, "Я подожду.", 2f); dir.run.Flag("pvz_waiting"); }
            }
            // стеснительная коробка отъезжает и возвращается
            if (_shyBox)
            {
                float d = Vector3.Distance(hp, _shyHome);
                var target = d < 1.8f ? _shyHome + F * 0.7f : _shyHome;
                _shyBox.transform.position = Vector3.MoveTowards(_shyBox.transform.position, target, Time.deltaTime * 0.8f);
                if (!_shyScanned && d > 2.4f && d < 4f && Hero.carriedKind == "scanner" && Vector3.Distance(_shyBox.transform.position, _shyHome) < 0.05f && dir.run.Has("shy_moved"))
                { _shyScanned = true; Sfx.Beep(); Speech.Say(_shyBox.transform, "Пик. Сканер просканирован.", 2f); }
                if (d < 1.8f) dir.run.Flag("shy_moved");
            }
            // курьер с огромной коробкой сам предъявляет штрихкод
            if (!_courierHelped && _st == St.Scanned && Hero.carriedKind == "scanner" && dir.trail.Has("box_courier") && HeroDist(O) < 9f)
            {
                var c = dir.trail.Get("box_courier"); _courierHelped = true; Sfx.Beep();
                Speech.Say(c.rig.transform, "Коробка: «Я " + _number + ". Просканировалась сама».", 2.8f);
                foreach (var p in _parcels) if (p == _parcelWanted) { TakeParcel(Hero, p, _number); }
                dir.run.Flag("courier_shortcut");
            }
            if (_st == St.Waiting || _st == St.Scanned) Face(_customer, hp);
        }

        public override void OnItemDropped(GameObject item)
        {
            if (item == null) return;
            // сканер остаётся с собственным действием «взять»; у копии посылки — добавляем
            if (item != _scanner && item.name.StartsWith("parcel_")) MakeRetakable(item, "parcel");
        }
    }
}
