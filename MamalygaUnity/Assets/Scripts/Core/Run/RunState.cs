using System.Collections.Generic;
using System.Linq;

namespace Mamalyga.Core
{
    /// <summary>Состояние одного раунда: собранная мамалыга, шлейф, память о поступках.</summary>
    public sealed class RunState
    {
        public string RoundId; public int RoundNumber; public ulong Seed;
        public string HeroArchetype;
        readonly HashSet<string> _collected = new HashSet<string>();
        readonly HashSet<string> _flags = new HashSet<string>();
        public readonly List<string> Trail = new List<string>();         // id персонажей в порядке присоединения
        public readonly List<string> ThemesShown = new List<string>();
        public readonly List<string> JokesSeen = new List<string>();
        public int Collected { get; private set; }

        public RunState(string roundId, int number, ulong seed, string heroArchetype)
        { RoundId = roundId; RoundNumber = number; Seed = seed; HeroArchetype = heroArchetype; }

        /// <summary>Каждый источник платит один раз: повторное пересечение триггера ничего не даёт.</summary>
        public bool Award(string sourceId, int amount)
        {
            if (amount <= 0 || !_collected.Add(sourceId)) return false;
            Collected += amount; return true;
        }
        public bool WasAwarded(string sourceId) => _collected.Contains(sourceId);

        public void Flag(string f) => _flags.Add(f);
        public bool Has(string f) => _flags.Contains(f);
        public IEnumerable<string> Flags => _flags;

        public HashSet<string> ExcludedArchetypes()
        {
            var s = new HashSet<string>(Trail.Select(id => CharacterCatalog.Get(id).Archetype));
            if (!string.IsNullOrEmpty(HeroArchetype)) s.Add(HeroArchetype);
            return s;
        }

        /// <summary>Присоединить состав ворот. Повторный проход теми же воротами состав не удваивает.</summary>
        public List<string> JoinGate(GatePair gate, bool leftSide)
        {
            var joined = new List<string>();
            if (gate == null || gate.Consumed) return joined;
            gate.Consumed = true;
            var excluded = ExcludedArchetypes();
            foreach (var m in (leftSide ? gate.Left : gate.Right).Members)
            {
                var a = CharacterCatalog.Get(m).Archetype;
                if (excluded.Add(a)) { Trail.Add(m); joined.Add(m); }
            }
            return joined;
        }
        public bool InTrail(string id) => Trail.Contains(id);
    }
}
