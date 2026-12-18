using System.Collections.Generic;
using Mamalyga.Core;
using UnityEngine;

namespace Mamalyga.Game
{
    /// <summary>Посылка в ячейке: номер заказа хранится в данных предмета, а не в тексте подписи.</summary>
    public sealed class Parcel : MonoBehaviour { public string orderId; public int cell; public Vector3 home; public Quaternion homeRot; }

    /// <summary>ПВЗ из видео как законченный магазин: фасад с синей вывеской «ПВЗ», витрина, светлый интерьер, стойка с монитором и сканером,
    /// секционный стеллаж с крупными номерами. Сотрудник обходит стойку, берёт сканер, считывает код с телефона, находит коробку, отдаёт.
    /// Каждый шаг можно бросить: вещи остаются в достижимом месте, покупатель ждёт, задание не сбрасывается.</summary>
    public sealed class PvzScene : BranchScene
    {
        public enum Step { TakeScanner, ScanCode, FindParcel, GiveParcel, Done }
        public Step step = Step.TakeScanner;
        public static string TaskText; public static PvzScene Active;
        public string orderId;
        GameObject _scanner; Vector3 _scannerHome; GameObject _phoneScreen, _scanLine; Rig _customer, _forehead;
        readonly List<Parcel> _parcels = new List<Parcel>();
        Interior _interior; bool _saidWait, _courierHint, _leaving; float _scanFx;
        Vector3 StaffPoint => Pt(2.15f, 0, -0.6f);
        Vector3 CustomerSpot => Pt(0.2f, 0, -0.6f);
        Vector3 CounterTop => Pt(1.2f, 1.13f, -0.6f);

        protected override void Build()
        {
            var wall = Mats.Get(Mats.Hex(0xF2F6FB), 0.05f, 0.02f);
            var glass = Mats.Get(new Color(0.75f, 0.88f, 1f, 0.28f));
            var sign = Mats.Get(Mats.Hex(0x1F73D6), 0.2f, 0.05f);
            float H = 3.4f;
            // фасад к трассе: дверь по центру, по бокам витрины (низ стены, стекло, верх стены)
            foreach (float s in new[] { -1f, 1f })
            {
                float zc = s * 3.1f;
                Solid(Shape.Box, 0xF2F6FBu, Pt(-4f, 0.45f, zc), new Vector3(0.3f, 0.9f, 3.8f));
                MeshKit.Solid(transform, Shape.Box, glass, Vector3.zero, new Vector3(0.08f, 1.7f, 3.8f), Quaternion.identity, "Glass").transform.SetPositionAndRotation(Pt(-4f, 1.75f, zc), Along);
                Solid(Shape.Box, 0xF2F6FBu, Pt(-4f, 3.0f, zc), new Vector3(0.3f, 0.8f, 3.8f));
            }
            var lintel = Solid(Shape.Box, 0xF2F6FBu, Pt(-4f, 2.9f, 0), new Vector3(0.3f, 1.0f, 2.4f));
            for (int i = -1; i <= 1; i += 2) Solid(Shape.Box, 0xDDE7F2u, Pt(-4.05f, 1.2f, i * 1.25f), new Vector3(0.4f, 2.4f, 0.16f)); // портал
            Solid(Shape.Box, 0xF2F6FBu, Pt(5f, H / 2, 0), new Vector3(0.3f, H, 10f));
            Solid(Shape.Box, 0xF2F6FBu, Pt(0.5f, H / 2, -5f), new Vector3(9f, H, 0.3f));
            Solid(Shape.Box, 0xF2F6FBu, Pt(0.5f, H / 2, 5f), new Vector3(9f, H, 0.3f));
            var roof = Solid(Shape.Box, 0xE4ECF5u, Pt(0.5f, H + 0.12f, 0), new Vector3(9.4f, 0.24f, 10.4f));
            var canopy = Part(Shape.Box, 0xDDE7F2u, Pt(-4.6f, 2.55f, 0), new Vector3(1.2f, 0.12f, 3.2f));
            MeshKit.Mesh(transform, MeshKit.Get(Shape.Box), Mats.Textured("floor", TexKit.Floor, Color.white, 1, 0.5f), Vector3.zero, Vector3.one, default, "Floor").transform.SetPositionAndRotation(Pt(0.5f, 0.02f, 0), Along);
            transform.Find("Floor").localScale = new Vector3(9f, 0.04f, 10f);
            // вывеска: насыщенный синий, белые буквы
            var sg = MeshKit.Part(transform, Shape.Box, sign, Vector3.zero, new Vector3(0.18f, 0.95f, 2.6f)); sg.transform.SetPositionAndRotation(Pt(-4.22f, 3.0f, 0), Along);
            var t = TextKit.Make(transform, "ПВЗ", Vector3.zero, 0.95f, Color.white); t.transform.SetPositionAndRotation(Pt(-4.33f, 3.0f, 0), Away);
            var icon = MeshKit.Part(transform, Shape.Box, sign, Vector3.zero, new Vector3(0.12f, 0.7f, 0.7f)); icon.transform.SetPositionAndRotation(Pt(-4.2f, 2.2f, 2.3f), Along);
            Part(Shape.Box, 0xC8955Au, Pt(-4.28f, 2.2f, 2.3f), new Vector3(0.04f, 0.36f, 0.36f));
            // свет под потолком
            for (int i = 0; i < 3; i++) for (int k = -1; k <= 1; k += 2) Part(Shape.Box, 0xFFFFFFu, Pt(-2f + i * 2.8f, H - 0.06f, k * 2.2f), new Vector3(1.6f, 0.06f, 0.4f));

            // стойка с монитором и подставкой для сканера: кассовые стойки и терминал Skozy (если скачаны) поверх невидимого коллайдера
            var counter = Solid(Shape.Box, 0xDCE8F5u, Pt(1.2f, 0.55f, -0.8f), new Vector3(0.8f, 1.1f, 5.6f));
            bool props = AssetLib.Has("Props/cvs/SM_CVS_CheckoutCounter_01");
            if (props)
            {
                counter.GetComponent<Renderer>().enabled = false;
                foreach (float z in new[] { -2.6f, -0.6f, 1.4f })
                {
                    var c = AssetLib.Spawn("Props/cvs/SM_CVS_CheckoutCounter_01", transform, Pt(1.2f, 0, z), Quaternion.LookRotation(-Ro), 1f, true, "Counter");
                    AssetLib.FitScale(c, 2.0f, false);
                    var cb = AssetLib.WorldBounds(c); c.transform.localScale *= 1.12f / Mathf.Max(0.3f, cb.size.y); // верх стойки — на высоте 1.12 м, как у коллайдера
                }
                AssetLib.Spawn("Props/cvs/SM_CVS_POSTerminal_01", transform, Pt(1.4f, 1.12f, -1.7f), Quaternion.LookRotation(Ro), 1.2f, true, "Terminal");
                AssetLib.Spawn("Props/cvs/SM_CVS_GondolaShelving_01", transform, Pt(-1.6f, 0, 4.2f), Quaternion.LookRotation(-F), 1f, true, "Gondola");
                AssetLib.Spawn("Props/cvs/SM_CVS_UprightCooler_01", transform, Pt(0.6f, 0, -4.4f), Quaternion.LookRotation(F), 1f, true, "Cooler");
                AssetLib.Spawn("Props/wh/Hand_Trolley", transform, Pt(3.6f, 0, 3.6f), Quaternion.LookRotation(-Ro), 1f, true, "Trolley");
                AssetLib.Spawn("Props/wh/Pallet", transform, Pt(3.0f, 0, 4.2f), Along, 1f, true, "Pallet");
            }
            else
            {
                Part(Shape.Box, 0xF7FAFDu, Pt(1.2f, 1.115f, -0.8f), new Vector3(0.9f, 0.03f, 5.7f));
                Part(Shape.Box, 0x2A2E38u, Pt(1.45f, 1.45f, -1.7f), new Vector3(0.08f, 0.48f, 0.7f)); Part(Shape.Box, 0x7FB9EAu, Pt(1.40f, 1.45f, -1.7f), new Vector3(0.02f, 0.4f, 0.62f));
                Part(Shape.Box, 0x2A2E38u, Pt(1.5f, 1.17f, -1.7f), new Vector3(0.2f, 0.08f, 0.3f));
            }
            _scannerHome = Pt(1.25f, 1.2f, 0.8f);
            Part(Shape.Box, 0x3A3F4Au, Pt(1.25f, 1.14f, 0.8f), new Vector3(0.18f, 0.04f, 0.3f));
            StaffZone.All.Add(new StaffZone { center = Pt(3.1f, 1f, -0.5f), half = new Vector3(1.8f, 2f, 4.4f), rot = Along });

            // секционный стеллаж: 2 ряда × 3 ячейки, крупные номера
            var rack = Solid(Shape.Box, 0xC9D8EAu, Pt(4.55f, 1.3f, -1.0f), new Vector3(0.5f, 2.6f, 6.2f));
            bool shelves = AssetLib.Has("Props/wh/Storage_Shelf");
            if (shelves)
            {
                rack.GetComponent<Renderer>().enabled = false;
                for (int i = 0; i < 3; i++)
                {
                    var sh = AssetLib.Spawn("Props/wh/Storage_Shelf", transform, Pt(4.35f, 0, -3.05f + i * 2.05f), Quaternion.LookRotation(-Ro), 1f, true, "Shelf");
                    AssetLib.FitScale(sh, 2.0f, false);
                }
            }
            else
            {
                for (int i = 0; i <= 3; i++) Part(Shape.Box, 0xB2C4DAu, Pt(4.2f, 1.2f, -4.1f + i * 2.05f), new Vector3(0.6f, 2.4f, 0.06f));
                for (int r = 0; r < 3; r++) Part(Shape.Box, 0xB2C4DAu, Pt(4.2f, 0.25f + r * 1.0f, -1.05f), new Vector3(0.6f, 0.05f, 6.2f));
            }
            string[] nums = { "4517", "0021", "7310", "1984", "3366", "5050" };
            orderId = nums[dir.rng.Range(0, nums.Length)];
            var card = Mats.Textured("cardboard", TexKit.Cardboard, Color.white, 0, 1f);
            for (int i = 0; i < 6; i++)
            {
                int colI = i % 3, rowI = i / 3;
                var p = Pt(4.15f, 0.55f + rowI * 1.0f, -3.05f + colI * 2.05f);
                var box = MeshKit.Mesh(transform, MeshKit.Get(Shape.Box), card, Vector3.zero, new Vector3(0.5f, 0.5f, 0.7f), default, "Parcel");
                box.transform.SetPositionAndRotation(p, Along);
                var par = box.AddComponent<Parcel>(); par.orderId = nums[i]; par.cell = i; par.home = p; par.homeRot = Along; _parcels.Add(par);
                FitModelInto(box, "Props/wh/" + (i % 3 == 1 ? "Box_Tall" : "Box_Medium"));
                var plate = Part(Shape.Box, 0xFFFFFFu, Pt(3.88f, 0.55f + rowI * 1.0f + 0.36f, -3.05f + colI * 2.05f), new Vector3(0.02f, 0.2f, 0.62f));
                var num = TextKit.Make(transform, nums[i], Vector3.zero, 0.2f, new Color(0.08f, 0.1f, 0.16f)); num.transform.SetPositionAndRotation(Pt(3.86f, 0.55f + rowI * 1.0f + 0.36f, -3.05f + colI * 2.05f), FaceTrack);
                var cellPoint = Pt(3.4f, 0, -3.05f + colI * 2.05f);
                var it = Act(box, h => TakeParcel(h, par), h => !(h.carried == box), 1.0f, 0.2f);
                it.standPoint = () => cellPoint; it.pathFn = Route; it.verb = "Взять коробку";
            }

            // сканер
            _scanner = new GameObject("Scanner"); _scanner.transform.SetParent(transform, false); _scanner.transform.SetPositionAndRotation(_scannerHome, Along);
            var scm = AssetLib.Spawn("Props/cvs/SM_CVS_BarcodeScanner_01", _scanner.transform, _scannerHome - Vector3.up * 0.07f, Along, 1.5f, true, "ScannerModel");
            if (scm == null)
            {
                MeshKit.Part(_scanner.transform, Shape.Box, 0x202024u, Vector3.zero, new Vector3(0.1f, 0.12f, 0.26f));
                MeshKit.Part(_scanner.transform, Shape.Box, 0x202024u, new Vector3(0, -0.08f, -0.08f), new Vector3(0.07f, 0.14f, 0.07f));
                MeshKit.Part(_scanner.transform, Shape.Box, 0xFF3030u, new Vector3(0, 0, 0.131f), new Vector3(0.08f, 0.04f, 0.01f));
            }
            var sc = Act(_scanner, h => { if (h.carried != null && h.carried != _scanner) dir.DropCarried(h); h.Carry(_scanner, "scanner"); Sfx.Blip(0.5f); if (step == Step.TakeScanner) step = Step.ScanCode; }, h => h.carriedKind != "scanner", 1.3f, 0.1f);
            sc.standPoint = () => Pt(2.15f, 0, 0.6f); sc.pathFn = Route; sc.verb = "Взять сканер";

            // покупатель (красный, как в видео) с телефоном
            _customer = Npc(Look.Avatar("134_CoolKetchup", Mats.Hex(0xC62F2F)), Pt(-1.6f, 0, -0.6f), Quaternion.LookRotation(Ro), Pose.Idle); _customer.speaker = "Покупатель";
            var phone = RigBuilder.Hold(_customer, Shape.Box, new Color(0.1f, 0.1f, 0.12f), new Vector3(0, -0.04f, 0.08f), new Vector3(0.11f, 0.2f, 0.02f));
            _phoneScreen = MeshKit.Mesh(phone.transform, MeshKit.Get(Shape.Quad), Mats.Textured("barcode", TexKit.Barcode, Color.white * 1.6f, 0, 1f), new Vector3(0, 0, 0.6f), new Vector3(0.85f, 1, 0.9f), new Vector3(-90, 0, 0), "Screen");
            _scanLine = MeshKit.Part(phone.transform, Shape.Box, 0xFF2020u, new Vector3(0, 0, 0.8f), new Vector3(1.0f, 0.06f, 0.2f)); _scanLine.SetActive(false);
            var cu = Act(_customer.gameObject, CustomerTap, null, 1.0f, 1.45f); cu.standPoint = () => StaffPoint; cu.pathFn = Route; cu.verb = "Покупатель";

            // покупатель со штрихкодом на лбу — смешной, не сбрасывает заказ
            _forehead = Npc(Look.Avatar("185_TastySandwich", Mats.Hex(0x4AA060)), Pt(-1.4f, 0, -2.6f), Quaternion.LookRotation(Ro), Pose.Idle); _forehead.speaker = "Покупатель со штрихкодом";
            MeshKit.Mesh(_forehead.head, MeshKit.Get(Shape.Quad), Mats.Textured("barcode", TexKit.Barcode, Color.white * 1.6f, 0, 1f), new Vector3(0, 0.38f, 0.255f), new Vector3(0.28f, 1, 0.12f), new Vector3(-90, 0, 0), "Forehead");
            var fh = Act(_forehead.gameObject, h =>
            {
                if (h.carriedKind != "scanner") { Speech.Say(_forehead.transform, "Я по штрихкоду. Он на лбу.", 2f); return; }
                h.DoBusy(Pose.Scan, 0.7f, () => { Sfx.Beep(); Speech.Say(_forehead.transform, "Пакет не добавляйте, пожалуйста.", 2.6f); dir.Award("pvz_forehead", 1, _forehead.transform.position); });
            }, null, 1.4f, 1.6f);
            fh.standPoint = () => Pt(2.15f, 0, -2.6f); fh.pathFn = Route;

            _interior = new Interior { center = Pt(0.5f, 1.7f, 0), half = new Vector3(4.35f, 1.8f, 4.85f), rot = Along, camPos = Pt(-0.4f, 3.2f, 4.5f), camLook = Pt(1.3f, 1.1f, -0.6f) };
            _interior.hideWhenInside.Add(roof.GetComponent<Renderer>()); _interior.hideWhenInside.Add(lintel.GetComponent<Renderer>());
            foreach (var w in new[] { new Vector3(-5.3f, 0, 2.0f), new Vector3(-5.3f, 0, -2.0f), new Vector3(-6.1f, 0, 2.9f), new Vector3(-6.1f, 0, -2.9f), new Vector3(-6.6f, 0, 1.2f), new Vector3(-6.6f, 0, -1.2f) })
                _interior.waitSpots.Add(Pt(w.x, 0, w.z));
            Interior.All.Add(_interior);
            Active = this;
        }

        /// <summary>Модель коробки со склада (Warehouse Essentials) внутри процедурной коробки-посылки: занимает её габарит,
        /// а сама процедурная коробка становится невидимой (логика, тапы и номера остаются на ней).</summary>
        static void FitModelInto(GameObject box, string path)
        {
            var m = AssetLib.Spawn(path, box.transform, box.transform.position, box.transform.rotation, 1f, false, "BoxModel");
            if (m == null) return;
            var r0 = box.transform.rotation; box.transform.rotation = Quaternion.identity;
            var b = AssetLib.WorldBounds(m); var want = box.transform.lossyScale;
            var ls = m.transform.localScale;
            m.transform.localScale = new Vector3(ls.x * want.x / Mathf.Max(1e-3f, b.size.x), ls.y * want.y / Mathf.Max(1e-3f, b.size.y), ls.z * want.z / Mathf.Max(1e-3f, b.size.z));
            b = AssetLib.WorldBounds(m); m.transform.position += box.transform.position - b.center;
            box.transform.rotation = r0;
            box.GetComponent<Renderer>().enabled = false;
        }

        /// <summary>Маршрут по проходам: улица → дверь → торец стойки → рабочая зона (и обратно).</summary>
        List<Vector3> Route(Vector3 from)
        {
            var path = new List<Vector3>();
            var l = Local(from);
            bool outside = l.x < -3.9f || Mathf.Abs(l.z) > 4.9f || l.x > 4.9f;
            if (outside) { path.Add(Pt(-5f, 0, 0)); path.Add(Pt(-3.2f, 0, 0)); l = new Vector3(-3.2f, 0, 0); }
            bool fromStaff = l.x > 1.65f;
            // все цели здесь — со стороны сотрудника (за стойкой)
            if (!fromStaff) { path.Add(Pt(0.3f, 0, 3.2f)); path.Add(Pt(2.3f, 0, 3.2f)); }
            return path;
        }
        Vector3 Local(Vector3 w) { var d = w - O; return new Vector3(Vector3.Dot(d, Ro), d.y, Vector3.Dot(d, F)); }

        void CustomerTap(Hero h)
        {
            Face(_customer, h.transform.position);
            switch (step)
            {
                case Step.TakeScanner:
                    Speech.Say(_customer.transform, "Здравствуйте! Сканер у вас на подставке.", 2.4f); break;
                case Step.ScanCode:
                    if (h.carriedKind != "scanner") { Speech.Say(_customer.transform, "Сначала сканер — он на подставке.", 2.2f); break; }
                    _customer.anim.Set(Pose.Scan);
                    h.DoBusy(Pose.Scan, 1.0f, () =>
                    {
                        Sfx.Beep(); _scanFx = 0.5f; step = Step.FindParcel; _customer.anim.Set(Pose.Idle);
                        // прибор возвращается на подставку, руки свободны
                        var s = h.ReleaseCarried(); if (s) { s.transform.SetParent(transform, true); s.transform.SetPositionAndRotation(_scannerHome, Along); }
                        Speech.Say(_customer.transform, "Номер " + orderId + ".", 2.2f, Speech.Prio.Action);
                        dir.run.Flag("pvz_scanned");
                    });
                    break;
                case Step.FindParcel:
                case Step.GiveParcel:
                    var par = h.carried != null ? h.carried.GetComponent<Parcel>() : null;
                    if (par == null) { Speech.Say(_customer.transform, "Мой номер " + orderId + ". Коробка на стеллаже.", 2.2f); break; }
                    if (par.orderId != orderId) { Speech.Say(_customer.transform, "Это не моя. Моя — " + orderId + ".", 2.2f, Speech.Prio.Action); break; }
                    var box = h.ReleaseCarried(); box.transform.SetParent(transform, true); box.transform.SetPositionAndRotation(CounterTop + Vector3.up * 0.25f, Along);
                    box.transform.SetParent(_customer.handR, true); box.transform.localPosition = new Vector3(-0.25f, -0.05f, 0.25f); box.transform.localRotation = Quaternion.identity;
                    _customer.anim.Set(Pose.Carry); step = Step.Done; _leaving = true;
                    Speech.Say(_customer.transform, "Спасибо! Наконец-то.", 2.2f, Speech.Prio.Action);
                    dir.Award("deed_pvz", 8, _customer.transform.position, "выдал посылку");
                    dir.run.Flag("pvz_helped");
                    break;
                default: Speech.Say(_customer.transform, "Всё, спасибо.", 1.6f); break;
            }
        }

        void TakeParcel(Hero h, Parcel par)
        {
            if (step == Step.TakeScanner || step == Step.ScanCode) { Speech.Say(h.transform, step == Step.TakeScanner ? "Сначала сканер, потом коробки." : "Нажми на телефон покупателя — узнаешь номер.", 2f, Speech.Prio.Action); return; }
            if (step == Step.Done) return;
            // неверную коробку можно вернуть или заменить одним действием
            if (h.carried != null)
            {
                var held = h.carried.GetComponent<Parcel>();
                if (held != null) { var b = h.ReleaseCarried(); b.transform.SetParent(transform, true); b.transform.SetPositionAndRotation(held.home, held.homeRot); b.transform.localScale = new Vector3(0.5f, 0.5f, 0.7f); }
                else dir.DropCarried(h);
            }
            h.Carry(par.gameObject, "parcel");
            par.transform.localScale = new Vector3(0.5f, 0.45f, 0.55f);
            step = Step.GiveParcel;
            if (par.orderId != orderId) Speech.Say(h.transform, "№" + par.orderId + "… а нужен " + orderId + "?", 1.8f, Speech.Prio.Action);
        }

        void Update()
        {
            if (dir == null || Hero == null) return;
            var hp = Hero.transform.position; bool inside = _interior.Contains(hp);
            // экранный индикатор текущего шага
            if (inside || (Hero.carried != null && (Hero.carriedKind == "scanner" || Hero.carried.GetComponent<Parcel>() != null)))
            {
                switch (step)
                {
                    case Step.TakeScanner: TaskText = "ПВЗ · возьми сканер на подставке у стойки"; break;
                    case Step.ScanCode: TaskText = "ПВЗ · нажми на телефон покупателя"; break;
                    case Step.FindParcel: TaskText = "ПВЗ · заказ №" + orderId + " · найди коробку на стеллаже"; break;
                    case Step.GiveParcel:
                        var p = Hero.carried != null ? Hero.carried.GetComponent<Parcel>() : null;
                        TaskText = p != null ? "ПВЗ · заказ №" + orderId + " · у тебя №" + p.orderId + (p.orderId == orderId ? " — отдай покупателю" : " — не та, поменяй на стеллаже") : "ПВЗ · заказ №" + orderId + " · найди коробку";
                        break;
                    default: TaskText = "ПВЗ · заказ №" + orderId + " выдан ✓"; break;
                }
            }
            else if (TaskText != null && Active == this) TaskText = null;

            // ушёл посреди дела — сканер на подставку, коробка у двери внутри; покупатель ждёт
            if (!inside && Hero.carried != null && HeroDist(O) > 6.5f)
            {
                if (Hero.carriedKind == "scanner") { var s = Hero.ReleaseCarried(); s.transform.SetParent(transform, true); s.transform.SetPositionAndRotation(_scannerHome, Along); }
                else if (Hero.carried.GetComponent<Parcel>() != null) { var b = Hero.ReleaseCarried(); b.transform.SetParent(transform, true); b.transform.SetPositionAndRotation(Pt(-3.2f, 0.26f, 1.8f), Along); var par = b.GetComponent<Parcel>(); par.home = b.transform.position; }
                if (!_saidWait && step != Step.Done && step != Step.TakeScanner) { _saidWait = true; Speech.Say(_customer.transform, "Я подожду.", 2f); dir.run.Flag("pvz_waiting"); }
            }
            // покупатель подходит к стойке, когда герой заходит, и поднимает телефон над ней
            if (!_leaving)
            {
                var target = inside || step != Step.TakeScanner ? CustomerSpot : Pt(-1.6f, 0, -0.6f);
                var mv = target - _customer.transform.position; mv.y = 0;
                if (mv.magnitude > 0.05f) { _customer.transform.position += Vector3.ClampMagnitude(mv, Time.deltaTime * 1.6f); _customer.anim.Set(Pose.Walk); _customer.transform.rotation = Quaternion.LookRotation(mv); }
                else { _customer.transform.rotation = Quaternion.LookRotation(Ro); if (_customer.anim.pose == Pose.Walk) _customer.anim.Set(Pose.Idle); }
                bool showPhone = step == Step.ScanCode && Hero.carriedKind == "scanner" && Vector3.Distance(hp, StaffPoint) < 2.5f;
                if (showPhone && _customer.anim.pose != Pose.Scan) _customer.anim.Set(Pose.Scan);
                else if (!showPhone && _customer.anim.pose == Pose.Scan && Hero.state != HeroState.Busy) _customer.anim.Set(Pose.Idle);
            }
            else
            {
                // уходит через дверь
                var exit = _customer.transform.position.x > -100 ? Pt(-9f, 0, -0.6f) : _customer.transform.position;
                var door = Pt(-3.4f, 0, 0); var tgt = Local(_customer.transform.position).x > -3.2f ? door : exit;
                var mv = tgt - _customer.transform.position; mv.y = 0;
                if (mv.magnitude > 0.1f) { _customer.transform.position += Vector3.ClampMagnitude(mv, Time.deltaTime * 1.8f); _customer.transform.rotation = Quaternion.LookRotation(mv); _customer.anim.Set(Pose.Carry); }
                else if (tgt == exit) _customer.gameObject.SetActive(false);
            }
            _phoneScreen.SetActive(step == Step.ScanCode || _scanFx > 0);
            if (_scanFx > 0) { _scanFx -= Time.deltaTime; _scanLine.SetActive(true); _scanLine.transform.localPosition = new Vector3(0, Mathf.Lerp(-0.4f, 0.4f, Mathf.PingPong(Time.time * 4, 1)), 0.8f); }
            else _scanLine.SetActive(Hero.state == HeroState.Busy && step == Step.ScanCode);
            // курьер — добровольная смешная подсказка, сам ничего не ищет
            if (!_courierHint && step == Step.FindParcel && dir.trail.Has("box_courier"))
            { _courierHint = true; Speech.Say(dir.trail.Get("box_courier").rig.transform, "Коробка шепчет: «Я — " + orderId + ". Второй ряд, наверное».", 2.8f); }
        }

        public override void OnItemDropped(GameObject item)
        {
            if (item == null) return;
            var par = item.GetComponent<Parcel>();
            if (par != null) { item.transform.SetParent(transform, true); par.home = item.transform.position; par.homeRot = item.transform.rotation; }
        }
    }
}
