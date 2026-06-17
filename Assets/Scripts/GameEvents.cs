using System;

namespace BrainSwipe.Core
{
    /// <summary>
    /// Lightweight static event bus. Keeps FeedManager, DifficultyManager, RewardManager,
    /// SaveSystem, and Analytics decoupled from each other and from individual game
    /// implementations - new game types or Phase 3 systems can listen in without any
    /// of the existing managers needing to know they exist.
    /// </summary>
    public static class GameEvents
    {
        public static event Action<AnswerResult, GameData> OnAnswerSubmitted;
        public static event Action<GameData> OnCardCompleted;
        public static event Action<GameType, float> OnSkillUpdated;
        public static event Action<int> OnComboChanged;
        public static event Action<string, object> OnAnalyticsEvent;

        public static void RaiseAnswerSubmitted(AnswerResult result, GameData data)
            => OnAnswerSubmitted?.Invoke(result, data);

        public static void RaiseCardCompleted(GameData data)
            => OnCardCompleted?.Invoke(data);

        public static void RaiseSkillUpdated(GameType type, float newSkill)
            => OnSkillUpdated?.Invoke(type, newSkill);

        public static void RaiseComboChanged(int combo)
            => OnComboChanged?.Invoke(combo);

        public static void RaiseAnalyticsEvent(string eventName, object parameters)
            => OnAnalyticsEvent?.Invoke(eventName, parameters);
    }
}
