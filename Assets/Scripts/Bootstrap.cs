using System.Collections.Generic;
using UnityEngine;
using BrainSwipe.Managers;

namespace BrainSwipe.Core
{
    /// <summary>
    /// Wires up the manager pipeline from the TDD: Profile -> Difficulty -> Reward ->
    /// Feed -> Pool -> Save. Attach to a single persistent GameObject in the first scene.
    /// </summary>
    public class Bootstrap : MonoBehaviour
    {
        [SerializeField] private GameCardPool _cardPool;
        [SerializeField] private List<GameData> _contentCache; // populate from a loaded JSON/Addressables bundle

        private PlayerProfile _profile;
        private DifficultyManager _difficultyManager;
        private RewardManager _rewardManager;
        private FeedManager _feedManager;
        private SaveSystem _saveSystem;

        private void Awake()
        {
            _saveSystem = new SaveSystem();
            _profile = _saveSystem.LoadLocal() ?? new PlayerProfile { Uid = SystemInfo.deviceUniqueIdentifier };

            _difficultyManager = new DifficultyManager(_profile);
            _rewardManager = new RewardManager(_profile);
            _feedManager = new FeedManager(_contentCache, _difficultyManager);

            GameEvents.OnAnswerSubmitted += HandleAnswerSubmitted;
        }

        private void HandleAnswerSubmitted(AnswerResult result, GameData data)
        {
            // Difficulty rating approximated from the enum ordinal for now (0-5 -> 0-1000);
            // swap for a stored per-question difficultyRating once content is authored.
            float questionRating = (float)result.QuestionDifficulty * 200f;

            _difficultyManager.RecordAnswer(result, questionRating, data.TimeLimitMs);
            _rewardManager.ProcessAnswer(result, data);
            _feedManager.NotifyAnswerResult(result.IsCorrect);
            _saveSystem.SaveLocal(_profile);
        }

        public GameData RequestNextCard()
        {
            // Replace with profile-derived favorites once category engagement is tracked.
            var favorites = new[] { GameType.Math };
            return _feedManager.GetNextCard(favorites);
        }

        public GameCard RentCard(GameType type) => _cardPool.Rent(type);
        public void ReturnCard(GameCard card) => _cardPool.Return(card);

        private void Update()
        {
            _saveSystem.Tick(Time.deltaTime, _profile);
        }

        private void OnDestroy()
        {
            GameEvents.OnAnswerSubmitted -= HandleAnswerSubmitted;
        }
    }
}
