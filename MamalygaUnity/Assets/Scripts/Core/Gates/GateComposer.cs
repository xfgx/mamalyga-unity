using System;
using System.Collections.Generic;
using System.Linq;

namespace Mamalyga.Core
{
    public sealed class GatePanel
    {
        public string ThemeId, Title; public List<string> Members = new List<string>();
        public string Label => "+" + Members.Count + " " + Title;
    }

    public sealed class GatePair
    {
        public GatePanel Left, Right; public bool Consumed; public int Index;
        public string Key => PairKey(Left.ThemeId, Right.ThemeId);
        /// <summary>Пара не зависит от сторон, чисел, синонимов и цвета — только от канонических тем.</summary>
        public static string PairKey(string a, string b) => string.CompareOrdinal(a, b) < 0 ? a + "|" + b : b + "|" + a;
    }

    /// <summary>Собирает пары ворот: уникальные личности, антиповторы по истории, LRU по персонажам.</summary>
    public sealed class GateComposer
    {
        readonly SaveData _save; readonly Rng _rng;
        public GateComposer(SaveData save, Rng rng) { _save = save; _rng = rng; }

        /// <param name="excludedArchetypes">Архетипы уже в шлейфе + архетип надетого скина.</param>
        /// <param name="themesUsedThisRun">Темы, уже показанные в этом раунде.</param>
        /// <param name="maxPerPanel">Ограничение по запасу уникальных моделей (1..3).</param>
        public GatePair Compose(bool isFirstGate, ICollection<string> excludedArchetypes, ICollection<string> themesUsedThisRun, int maxPerPanel)
        {
            maxPerPanel = Math.Max(1, Math.Min(3, maxPerPanel));
            var banned = new HashSet<string>(themesUsedThisRun);
            foreach (var t in _save.recentPairThemes) banned.Add(t);
            if (isFirstGate)
            {
                int minRound = _save.roundCounter - SaveData.FirstGateRounds;
                foreach (var r in _save.firstGates)
                    if (r.round >= minRound && r.round != _save.roundCounter) { banned.Add(r.themeA); banned.Add(r.themeB); }
            }
            var recentKeys = new HashSet<string>(_save.recentPairKeys);

            var candidates = new List<(GateTheme t, List<CharacterDef> free, float score)>();
            foreach (var t in GateThemes.All)
            {
                if (banned.Contains(t.Id)) continue;
                var free = FreeMembers(t, excludedArchetypes, null);
                if (free.Count == 0) continue;
                float score = _save.StampOf(_save.themeSeen, t.Id) + _rng.Range(0f, 6f); // меньше — давнее
                candidates.Add((t, free, score));
            }
            candidates.Sort((a, b) => a.score.CompareTo(b.score));

            for (int i = 0; i < candidates.Count; i++)
                for (int j = i + 1; j < candidates.Count; j++)
                {
                    var a = candidates[i]; var b = candidates[j];
                    if (recentKeys.Contains(GatePair.PairKey(a.t.Id, b.t.Id))) continue;
                    var left = BuildPanel(a.t, excludedArchetypes, null, maxPerPanel);
                    if (left == null) continue;
                    var takenArch = new HashSet<string>(left.Members.Select(m => CharacterCatalog.Get(m).Archetype));
                    var right = BuildPanel(b.t, excludedArchetypes, takenArch, maxPerPanel);
                    if (right == null) continue;
                    var pair = _rng.Chance(0.5f) ? new GatePair { Left = left, Right = right } : new GatePair { Left = right, Right = left };
                    if (!Validate(pair, excludedArchetypes)) continue;
                    return pair;
                }
            return null; // честный участок без ворот вместо клонов или дежурной пары
        }

        List<CharacterDef> FreeMembers(GateTheme t, ICollection<string> excluded, ICollection<string> alsoTaken)
        {
            var res = new List<CharacterDef>();
            foreach (var id in t.Pool)
            {
                var c = CharacterCatalog.Get(id);
                if (c == null) continue;
                if (excluded != null && excluded.Contains(c.Archetype)) continue;
                if (alsoTaken != null && alsoTaken.Contains(c.Archetype)) continue;
                res.Add(c);
            }
            return res;
        }

        GatePanel BuildPanel(GateTheme t, ICollection<string> excluded, ICollection<string> taken, int maxPerPanel)
        {
            var free = FreeMembers(t, excluded, taken);
            if (free.Count == 0) return null;
            // Наименее недавно встречавшиеся вперёд; никогда не виденные — самые желанные.
            free = free.OrderBy(c => _save.StampOf(_save.characterSeen, c.Id) + _rng.Range(0f, 2.5f)).ToList();
            int want = 1 + (int)(_rng.Value() * 3f * 0.999f); // 1..3
            int n = Math.Min(Math.Min(want, maxPerPanel), free.Count);
            var p = new GatePanel { ThemeId = t.Id, Title = _rng.Pick(t.Titles) };
            var seenArch = new HashSet<string>();
            foreach (var c in free)
            {
                if (p.Members.Count >= n) break;
                if (!seenArch.Add(c.Archetype)) continue;
                p.Members.Add(c.Id);
            }
            return p.Members.Count > 0 ? p : null;
        }

        /// <summary>Проверка до показа: ни одна личность не повторяется ни внутри панели, ни между панелями, ни со шлейфом/скином.</summary>
        public static bool Validate(GatePair pair, ICollection<string> excludedArchetypes)
        {
            var arch = new HashSet<string>(); var sil = new HashSet<string>();
            foreach (var m in pair.Left.Members.Concat(pair.Right.Members))
            {
                var c = CharacterCatalog.Get(m);
                if (c == null) return false;
                if (excludedArchetypes != null && excludedArchetypes.Contains(c.Archetype)) return false;
                if (!arch.Add(c.Archetype)) return false;
                if (!sil.Add(c.SilhouetteKey)) return false;
            }
            return pair.Left.ThemeId != pair.Right.ThemeId && pair.Left.Members.Count > 0 && pair.Right.Members.Count > 0;
        }

        /// <summary>Вызывается, когда ворота впервые попали в кадр. Учитываем обе панели, даже если игрок пройдёт мимо.</summary>
        public void RecordShown(GatePair pair, bool isFirstGate)
        {
            SaveData.PushCapped(_save.recentPairKeys, pair.Key, SaveData.PairMemory);
            SaveData.PushCapped(_save.recentPairThemes, pair.Left.ThemeId, SaveData.RecentPairsForThemes * 2);
            SaveData.PushCapped(_save.recentPairThemes, pair.Right.ThemeId, SaveData.RecentPairsForThemes * 2);
            _save.Stamp(_save.themeSeen, pair.Left.ThemeId);
            _save.Stamp(_save.themeSeen, pair.Right.ThemeId);
            foreach (var m in pair.Left.Members.Concat(pair.Right.Members)) _save.Stamp(_save.characterSeen, m);
            if (isFirstGate)
            {
                _save.firstGates.RemoveAll(r => r.round == _save.roundCounter);
                _save.firstGates.Add(new FirstGateRecord { round = _save.roundCounter, themeA = pair.Left.ThemeId, themeB = pair.Right.ThemeId });
                while (_save.firstGates.Count > SaveData.FirstGateRounds) _save.firstGates.RemoveAt(0);
            }
        }
    }
}
