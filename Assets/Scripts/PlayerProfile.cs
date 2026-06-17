using System;
using System.Collections.Generic;

namespace BrainSwipe.Core
{
    [Serializable]
    public class StreakData
    {
        public int Current;
        public int Longest;
        public bool FreezeAvailable;
        public long LastPlayedUnix;
    }

    [Serializable]
    public class PlayerProfile
    {
        public string Uid;
        public string DisplayName;
        public AgeGate AgeGate;
        public int Xp;
        public int Coins;
        public StreakData Streak = new();
        public Dictionary<GameType, float> SkillScores = new();
        public List<string> OwnedThemes = new();
        public bool Premium;
        public long LastSyncedAtUnix;

        private const float DEFAULT_SKILL = 1200f; // ELO baseline for a new player/category

        public float GetSkill(GameType type)
            => SkillScores.TryGetValue(type, out var skill) ? skill : DEFAULT_SKILL;

        public void SetSkill(GameType type, float value)
            => SkillScores[type] = value;
    }
}
