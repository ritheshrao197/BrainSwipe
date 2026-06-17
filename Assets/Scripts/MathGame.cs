using System;
using BrainSwipe.Core;

namespace BrainSwipe.Games
{
    /// <summary>
    /// Procedural math card - generates its own questions, so it needs no authored
    /// content bank. Good first vertical-slice candidate for exactly that reason.
    /// </summary>
    public class MathGame : GameCard
    {
        public override GameType Type => GameType.Math;

        private int _correctAnswer;
        private static readonly Random _rng = new();

        public override void Initialize(GameData data)
        {
            base.Initialize(data);
            GenerateQuestion(data.Difficulty);
        }

        private void GenerateQuestion(Difficulty difficulty)
        {
            var (a, b, op) = RollOperands(difficulty);
            _correctAnswer = op switch
            {
                '+' => a + b,
                '-' => a - b,
                '*' => a * b,
                '/' => a / b, // RollOperands guarantees clean integer division for '/'
                _ => 0
            };

            // UI binding for "{a} {op} {b} = ?" happens in the paired prefab's view
            // script, which reads DisplayQuestion - kept out of this class so MathGame
            // stays UI-agnostic and unit-testable on its own.
            DisplayQuestion($"{a} {op} {b}");
        }

        private (int a, int b, char op) RollOperands(Difficulty difficulty)
        {
            int range = difficulty switch
            {
                Difficulty.Beginner => 10,
                Difficulty.Easy => 25,
                Difficulty.Medium => 100,
                Difficulty.Hard => 500,
                Difficulty.Expert => 1000,
                Difficulty.Master => 5000,
                _ => 10
            };

            char[] ops = { '+', '-', '*', '/' };
            char op = ops[_rng.Next(ops.Length)];

            int a = _rng.Next(1, range);
            int b = _rng.Next(1, range);

            if (op == '/')
            {
                b = _rng.Next(1, Math.Max(2, range / 10));
                int k = _rng.Next(1, Math.Max(2, range / b));
                a = b * k; // force a clean integer result
            }

            return (a, b, op);
        }

        public override AnswerResult Validate(object playerAnswer)
        {
            int submitted = Convert.ToInt32(playerAnswer);
            bool correct = submitted == _correctAnswer;

            var result = new AnswerResult
            {
                IsCorrect = correct,
                ResponseTimeMs = ElapsedMs(),
                QuestionDifficulty = Data.Difficulty,
                Type = Type
            };

            GameEvents.RaiseAnswerSubmitted(result, Data);
            return result;
        }

        // Override in the paired prefab subclass (or wire a UnityEvent here) to push
        // the question text into the actual TextMeshPro/UI element.
        protected virtual void DisplayQuestion(string text) { }
    }
}
