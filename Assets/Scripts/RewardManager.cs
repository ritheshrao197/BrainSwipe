using System;
using BrainSwipe.Core;

namespace BrainSwipe.Managers
{
    /// <summary>
    /// Calculates XP/coin awards and owns the combo multiplier. Combo resets on any
    /// wrong answer in the casual feed but never costs a life - lives only apply in
    /// ranked/competitive modes (see GDD §8 for the rationale). No UnityEngine
    /// dependency, so combo/XP math is directly unit-testable.
    /// </summary>
    public class RewardManager
    {
        private int _comboCount;
        private readonly PlayerProfile _profile;

        public RewardManager(PlayerProfile profile)
        {
            _profile = profile;
        }

        public void ProcessAnswer(AnswerResult result, GameData data)
        {
            if (result.IsCorrect)
            {
                _comboCount++;
                float multiplier = GetComboMultiplier(_comboCount);
                int xpAwarded = (int)Math.Round(data.RewardXP * multiplier);

                _profile.Xp += xpAwarded;
                _profile.Coins += data.RewardCoins;
            }
            else
            {
                _comboCount = 0; // resets the multiplier only - never blocks the feed
            }

            GameEvents.RaiseComboChanged(_comboCount);
            GameEvents.RaiseAnalyticsEvent("answer_submitted", new
            {
                correct = result.IsCorrect,
                response_time_ms = result.ResponseTimeMs,
                combo_count = _comboCount
            });
        }

        private static float GetComboMultiplier(int combo)
        {
            if (combo >= 20) return 5f;
            if (combo >= 10) return 3f;
            if (combo >= 5) return 2f;
            return 1f;
        }
    }
}
