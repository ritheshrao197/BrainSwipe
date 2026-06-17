namespace BrainSwipe.Core
{
    public enum GameType
    {
        Math,
        Logic,
        Memory,
        Reflex,
        Visual,
        Word,
        Color,
        Puzzle
    }

    // Declaration order matters - DifficultyManager and FeedManager both rely on
    // ordinal comparisons (e.g. c.Difficulty <= Difficulty.Easy) to mean "easier than".
    public enum Difficulty
    {
        Beginner,
        Easy,
        Medium,
        Hard,
        Expert,
        Master
    }

    public enum ContentSource
    {
        Procedural,
        Authored,
        AIGenerated
    }

    public enum AgeGate
    {
        Under13,
        Teen,
        Adult
    }
}
