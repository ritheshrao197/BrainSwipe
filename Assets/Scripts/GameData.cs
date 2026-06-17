using System;

namespace BrainSwipe.Core
{
    [Serializable]
    public class GameData
    {
        public string Id;
        public GameType Type;
        public Difficulty Difficulty;
        public string QuestionPayloadJson; // type-specific payload, deserialized by the concrete game
        public string CorrectAnswerJson;   // never sent to client for ranked modes - server validates instead
        public int RewardXP;
        public int RewardCoins;
        public float TimeLimitMs;
        public ContentSource Source;
        public int ContentBankVersion;
        public long CreatedAtUnix;
    }
}
