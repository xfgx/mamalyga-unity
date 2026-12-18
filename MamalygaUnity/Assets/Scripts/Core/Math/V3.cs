using System;

namespace Mamalyga.Core
{
    [Serializable]
    public struct V3
    {
        public float x, y, z;
        public V3(float x, float y, float z) { this.x = x; this.y = y; this.z = z; }
        public static V3 operator +(V3 a, V3 b) => new V3(a.x + b.x, a.y + b.y, a.z + b.z);
        public static V3 operator -(V3 a, V3 b) => new V3(a.x - b.x, a.y - b.y, a.z - b.z);
        public static V3 operator *(V3 a, float k) => new V3(a.x * k, a.y * k, a.z * k);
        public float Length => (float)Math.Sqrt(x * x + y * y + z * z);
        public static V3 FromHeading(float deg) { double r = deg * Math.PI / 180.0; return new V3((float)Math.Sin(r), 0, (float)Math.Cos(r)); }
        public static V3 RightOf(float deg) => FromHeading(deg + 90f);
        public override string ToString() => $"({x:0.0},{y:0.0},{z:0.0})";
    }
}
