using UnityEngine;

namespace BrainSwipe.Core
{
    /// <summary>
    /// Base MonoBehaviour for any pooled game card. Concrete games (MathGame, LogicGame, ...)
    /// inherit this and implement the remaining IGame methods. The pool only ever calls
    /// Initialize/ResetCard - never Instantiate/Destroy - on the swipe path.
    /// </summary>
    public abstract class GameCard : MonoBehaviour, IGame
    {
        public abstract GameType Type { get; }
        protected GameData Data { get; private set; }
        private float _startTimeMs;

        public virtual void Initialize(GameData data)
        {
            Data = data;
        }

        public virtual void StartGame()
        {
            _startTimeMs = Time.realtimeSinceStartup * 1000f;
            gameObject.SetActive(true);
        }

        public abstract AnswerResult Validate(object playerAnswer);

        public virtual void Complete()
        {
            GameEvents.RaiseCardCompleted(Data);
        }

        public virtual void ResetCard()
        {
            Data = null;
            _startTimeMs = 0f;
        }

        protected float ElapsedMs() => (Time.realtimeSinceStartup * 1000f) - _startTimeMs;
    }
}
