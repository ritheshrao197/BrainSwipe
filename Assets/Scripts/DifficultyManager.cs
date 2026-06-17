using System;
using System.Collections.Generic;
using BrainSwipe.Core;

namespace BrainSwipe.Managers
{
    /// <summary>
    /// ELO-style rolling adaptive difficulty per GameType. Intentionally simpler than
    /// full Item Response Theory - that's the Phase 3 upgrade, once there's enough
    /// data volume to calibrate it. Deliberately has no UnityEngine dependency so it
    /// can be covered by plain Edit Mode unit tests.
    /// </summary>
    public class DifficultyManager
    {
        private const float K_FACTOR = 20f;
        private const int ROLLING_WINDOW = 20;

        private readonly PlayerProfile _profile;
        private readonly Dictionary<GameType, Queue<float>> _recentDeltas = new();

        public DifficultyManager(PlayerProfile profile)
        {
            _profile = profile;
        }

        public void RecordAnswer(AnswerResult result, float questionDifficultyRating, float timeLimitMs)
        {
            float playerSkill = _profile.GetSkill(result.Type);
            float delta = ComputeSkillDelta(result.IsCorrect, result.ResponseTimeMs, questionDifficultyRating, playerSkill, timeLimitMs);

            float newSkill = playerSkill + delta;
            _profile.SetSkill(result.Type, newSkill);
            TrackRollingDelta(result.Type, delta);

            GameEvents.RaiseSkillUpdated(result.Type, newSkill);
        }

        private static float ComputeSkillDelta(bool correct, float responseTimeMs, float questionDifficultyRating, float playerSkill, float timeLimitMs)
        {
            float expected = 1f / (1f + (float)Math.Pow(10, (questionDifficultyRating - playerSkill) / 400f));
            float actual = correct ? 1f : 0f;

            float speedFactor = Clamp01(1f - (responseTimeMs / Math.Max(timeLimitMs, 1f)));
            speedFactor = Math.Max(speedFactor, 0.2f); // floor so a correct-but-slow answer still counts meaningfully

            return K_FACTOR * speedFactor * (actual - expected);
        }

        private static float Clamp01(float v) => v < 0f ? 0f : (v > 1f ? 1f : v);

        private void TrackRollingDelta(GameType type, float delta)
        {
            if (!_recentDeltas.TryGetValue(type, out var queue))
            {
                queue = new Queue<float>();
                _recentDeltas[type] = queue;
            }

            queue.Enqueue(delta);
            if (queue.Count > ROLLING_WINDOW)
            {
                queue.Dequeue();
            }
        }

        public Difficulty GetCurrentTier(GameType type)
        {
            float skill = _profile.GetSkill(type);
            return skill switch
            {
                < 1000f => Difficulty.Beginner,
                < 1150f => Difficulty.Easy,
                < 1300f => Difficulty.Medium,
                < 1450f => Difficulty.Hard,
                < 1600f => Difficulty.Expert,
                _ => Difficulty.Master
            };
        }
    }
}
