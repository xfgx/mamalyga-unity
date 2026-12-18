using System.Collections.Generic;
using UnityEngine;

namespace Mamalyga.Game
{
    /// <summary>Объект, с которым можно взаимодействовать тапом. Выбор — по экранному расстоянию (удобно для пальца), коллайдеры не нужны.</summary>
    public abstract class Interactable : MonoBehaviour
    {
        public static readonly List<Interactable> All = new List<Interactable>();
        public float reach = 1.4f;
        public Vector3 anchorOffset = new Vector3(0, 1.0f, 0);
        /// <summary>Подсказка-название действия для экранного индикатора (например «Сканировать»).</summary>
        public string verb;
        /// <summary>Где должны стоять ноги героя (если отличается от позиции объекта: рабочее место за стойкой и т.п.).</summary>
        public System.Func<Vector3> standPoint;
        /// <summary>Маршрут по проходам от позиции героя до места (без конечной точки). Нужен там, где прямой путь упирается в мебель.</summary>
        public System.Func<Vector3, List<Vector3>> pathFn;
        public virtual Vector3 Anchor => transform.position + anchorOffset;
        public virtual Vector3 ApproachPoint => standPoint != null ? standPoint() : transform.position;
        public virtual bool CanInteract(Hero h) => isActiveAndEnabled;
        public abstract void Interact(Hero h);
        protected virtual void OnEnable() { All.Add(this); }
        protected virtual void OnDisable() { All.Remove(this); }
    }

    /// <summary>Простое взаимодействие через делегат.</summary>
    public sealed class ActionInteractable : Interactable
    {
        public System.Action<Hero> onInteract; public System.Func<Hero, bool> canInteract;
        public override bool CanInteract(Hero h) => base.CanInteract(h) && (canInteract == null || canInteract(h));
        public override void Interact(Hero h) => onInteract?.Invoke(h);
    }

    /// <summary>Кромка, за которую можно зацепиться: край платформы, турник, край крыши.</summary>
    public sealed class Ledge
    {
        public static readonly List<Ledge> All = new List<Ledge>();
        public string id; public Vector3 a, b, outward; public bool bar; // bar — турник: висим под ним
        public int pullupsAwarded;
        public Vector3 Closest(Vector3 p)
        {
            var ab = b - a; float t = Mathf.Clamp01(Vector3.Dot(p - a, ab) / Mathf.Max(1e-4f, ab.sqrMagnitude));
            return a + ab * t;
        }
    }

    /// <summary>Бордюр, у которого нетрезвый герой может удержаться или упасть.</summary>
    public sealed class Curb
    {
        public static readonly List<Curb> All = new List<Curb>();
        public Vector3 a, b;
        public float Distance(Vector3 p)
        {
            var ab = b - a; ab.y = 0; var ap = p - a; ap.y = 0;
            float t = Mathf.Clamp01(Vector3.Dot(ap, ab) / Mathf.Max(1e-4f, ab.sqrMagnitude));
            var q = a + ab * t; q.y = p.y; return Vector3.Distance(p, q);
        }
    }

    /// <summary>Помещение (ПВЗ): внутри — своя камера, компания ждёт снаружи у точек ожидания.</summary>
    public sealed class Interior
    {
        public static readonly List<Interior> All = new List<Interior>();
        public Vector3 center, half; public Quaternion rot = Quaternion.identity;
        public Vector3 camPos, camLook; public List<Vector3> waitSpots = new List<Vector3>();
        public List<Renderer> hideWhenInside = new List<Renderer>();
        public bool Contains(Vector3 p) { var l = Quaternion.Inverse(rot) * (p - center); return Mathf.Abs(l.x) <= half.x && Mathf.Abs(l.y) <= half.y && Mathf.Abs(l.z) <= half.z; }
        public static Interior At(Vector3 p) { foreach (var z in All) if (z.Contains(p)) return z; return null; }
    }

    /// <summary>Зона, куда шлейф за героем не идёт (за стойкой ПВЗ и т.п.): компания ждёт снаружи.</summary>
    public sealed class StaffZone
    {
        public static readonly List<StaffZone> All = new List<StaffZone>();
        public Vector3 center; public Vector3 half; public Quaternion rot = Quaternion.identity;
        public bool Contains(Vector3 p) { var l = Quaternion.Inverse(rot) * (p - center); return Mathf.Abs(l.x) <= half.x && Mathf.Abs(l.y) <= half.y && Mathf.Abs(l.z) <= half.z; }
        public static bool Any(Vector3 p) { foreach (var z in All) if (z.Contains(p)) return true; return false; }
    }

    public static class Registries
    {
        public static void ClearWorld() { Ledge.All.Clear(); Curb.All.Clear(); StaffZone.All.Clear(); Interior.All.Clear(); }
    }
}
