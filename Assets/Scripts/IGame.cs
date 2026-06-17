namespace BrainSwipe.Core
{
    public struct AnswerResult
    {
        public bool IsCorrect;
        public float ResponseTimeMs;
        public Difficulty QuestionDifficulty;
        public GameType Type;
    }

    /// <summary>
    /// Every playable card type implements this. FeedManager and RewardManager only
    /// ever talk to this interface, never a concrete game class - new game types
    /// (including Phase 3 creator/AI-generated ones) plug in without touching feed
    /// or reward logic.
    /// </summary>
    public interface IGame
    {
        GameType Type { get; }

        /// Called once when rented from the pool and populated with fresh data.
        void Initialize(GameData data);

        /// Called when the card becomes the active/visible card in the feed.
        void StartGame();

        /// Called by the concrete game when the player submits an answer.
        AnswerResult Validate(object playerAnswer);

        /// Called when the card is finished (correct, timed out, or skipped).
        void Complete();

        /// Called by the pool on recycle - runs instead of Destroy(), so any
        /// leftover state here is a memory/logic leak waiting to happen.
        void ResetCard();
    }
}
