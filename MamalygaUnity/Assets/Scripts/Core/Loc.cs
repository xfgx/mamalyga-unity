namespace Mamalyga.Core
{
    /// <summary>Два языка без таблиц: русская и английская фраза стоят рядом в коде, перевод нельзя забыть (проверяет тест).</summary>
    public static class Loc
    {
        public static bool En;
        public static string T(string ru, string en) => En ? en : ru;
        /// <summary>Список вариантов через «|».</summary>
        public static string[] A(string ru, string en) => (En ? en : ru).Split('|');
        public const string Mama = "\ue000"; // свой значок валюты в шрифте: круглая мамалыга с вынутым куском
    }

    /// <summary>Пара строк, которую можно хранить в таблицах.</summary>
    public struct Tx { public string Ru, En; public Tx(string ru, string en) { Ru = ru; En = en; } public override string ToString() => Loc.En ? En : Ru; public static implicit operator string(Tx t) => t.ToString(); }
}
