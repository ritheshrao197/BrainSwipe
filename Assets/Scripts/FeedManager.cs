using System;
using System.Collections.Generic;
using System.Linq;
using BrainSwipe.Core;

namespace BrainSwipe.Managers
{
    /// <summary>
    /// Selects the next card from a locally cached content slice. Runs entirely
    /// client-side against cached data - never a network round-trip per swipe, or the
    /// "no waiting" principle from GDD §4 breaks.
    /// </summary>
    public class FeedManager
    {
        private const int DIVERSITY_WINDOW = 10;
        private const int MAX_SAME_CATEGORY_IN_WINDOW = 2;
        private const float EXPLORATION_RATE = 0.2f;
        private const int FRESHNESS_DECAY_DAYS = 7;

        private readonly List<GameData> _contentCache;
        private readonly Queue<GameType> _recentCategories = new();
        private readonly Dictionary<string, long> _recentlySeen = new(); // questionId -> unix seen time
        private readonly DifficultyManager _difficultyManager;
        private readonly Random _rng = new();

        private int _consecutiveWrong;

        public FeedManager(List<GameData> contentCache, DifficultyManager difficultyManager)
        {
            _contentCache = contentCache;
            _difficultyManager = difficultyManager;
        }

        public GameData GetNextCard(GameType[] favoriteCategories)
        {
            var candidates = FilterCandidates();
            var chosen = WeightedSelect(candidates, favoriteCategories);
            TrackSelection(chosen);
            return chosen;
        }

        /// Call after every answer so the anti-frustration rule can react.
        public void NotifyAnswerResult(bool wasCorrect)
        {
            _consecutiveWrong = wasCorrect ? 0 : _consecutiveWrong + 1;
        }

        private List<GameData> FilterCandidates()
        {
            long nowUnix = DateTimeOffset.UtcNow.ToUnixTimeSeconds();
            long freshnessThresholdSeconds = FRESHNESS_DECAY_DAYS * 86400L;

            var pool = _contentCache.Where(c =>
            {
                if (_recentlySeen.TryGetValue(c.Id, out var seenAt) &&
                    (nowUnix - seenAt) < freshnessThresholdSeconds)
                {
                    return false; // freshness decay - don't repeat a question seen recently
                }

                int countInWindow = _recentCategories.Count(t => t == c.Type);
                if (countInWindow >= MAX_SAME_CATEGORY_IN_WINDOW)
                {
                    return false; // category diversity cap
                }

                return true;
            }).ToList();

            // Anti-frustration: after 2 consecutive wrong answers, force in an easier card
            if (_consecutiveWrong >= 2)
            {
                var easier = pool.Where(c => c.Difficulty <= Difficulty.Easy).ToList();
                if (easier.Count > 0) return easier;
            }

            return pool.Count > 0 ? pool : _contentCache; // never return an empty pool - that would stall the feed
        }

        private GameData WeightedSelect(List<GameData> candidates, GameType[] favoriteCategories)
        {
            bool explore = _rng.NextDouble() < EXPLORATION_RATE;

            var pool = explore
                ? candidates.Where(c => !favoriteCategories.Contains(c.Type)).ToList()
                : candidates.Where(c => favoriteCategories.Contains(c.Type)).ToList();

            if (pool.Count == 0) pool = candidates;

            // Prefer cards whose difficulty is closest to the player's current tier for that category
            var tieredPool = pool
                .Select(c => new { Card = c, TierMatch = Math.Abs((int)c.Difficulty - (int)_difficultyManager.GetCurrentTier(c.Type)) })
                .OrderBy(x => x.TierMatch)
                .Take(Math.Max(1, pool.Count / 2))
                .ToList();

            return tieredPool[_rng.Next(tieredPool.Count)].Card;
        }

        private void TrackSelection(GameData card)
        {
            _recentCategories.Enqueue(card.Type);
            if (_recentCategories.Count > DIVERSITY_WINDOW)
            {
                _recentCategories.Dequeue();
            }
            _recentlySeen[card.Id] = DateTimeOffset.UtcNow.ToUnixTimeSeconds();
        }
    }
}
