using System;
using System.Collections.Generic;
using System.Linq;

namespace IndividualTaskQuiz.Domain.Entities
{
    public class MultipleChoiceQuestion : Question
    {
        // == == Properties (інкапсульовані) ======
        public Guid CorrectOptionId { get; private set; }

        private readonly List<AnswerOption> _options = new();
        public IReadOnlyList<AnswerOption> Options => _options;

        private MultipleChoiceQuestion() { }

        // ====== Restore from persisted state ======
        public static MultipleChoiceQuestion Restore(
            Guid id,
            string text,
            Guid categoryId,
            int difficulty,
            int points,
            IEnumerable<AnswerOption> options,
            Guid correctOptionId)
        {
            var q = new MultipleChoiceQuestion();
            q.Init(id, text, categoryId, difficulty, points);
            q._options.AddRange(options);
            q.CorrectOptionId = correctOptionId;
            return q;
        }

        // ====== Factory method ======
        public static MultipleChoiceQuestion Create(
            string text,
            Guid categoryId,
            int difficulty,
            int points,
            IEnumerable<string> optionTexts,
            int correctOptionNumber,
            Guid? id = null)
        {
            var list = optionTexts?.ToList() ?? throw new ArgumentNullException(nameof(optionTexts));
            if (list.Count < 2) throw new ArgumentException("At least 2 options required.", nameof(optionTexts));

            var q = new MultipleChoiceQuestion();
            q.Init(id ?? Guid.NewGuid(), text, categoryId, difficulty, points);

            foreach (var t in list)
                q._options.Add(AnswerOption.Create(t));

            if (correctOptionNumber < 1 || correctOptionNumber > q._options.Count)
                throw new ArgumentException("Correct option number is out of range.", nameof(correctOptionNumber));

            q.CorrectOptionId = q._options[correctOptionNumber - 1].Id;
            return q;
        }

        // ===== Public domain methods ======
        public override bool CheckAnswer(string answer)
        {
            if (string.IsNullOrWhiteSpace(answer))
                return false;

            if (!int.TryParse(answer.Trim(), out int optionNumber))
                return false;

            if (optionNumber < 1 || optionNumber > _options.Count)
                return false;

            return _options[optionNumber - 1].Id == CorrectOptionId;
        }
    }
}
