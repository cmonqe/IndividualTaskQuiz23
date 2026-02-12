using System;
using System.Collections.Generic;
using System.Linq;

namespace IndividualTaskQuiz.Domain.Entities
{
    public class QuizAttempt
    {
        // === ======= PROPERTIES ==========
        public Guid Id { get; private set; }
        public Guid UserId { get; private set; }
        public Guid CategoryId { get; private set; }
        public string CategoryName { get; private set; } = string.Empty;
        public Guid? QuizDefinitionId { get; private set; }
        public string QuizDefinitionTitle { get; private set; } = string.Empty;

        public DateTime StartedAt { get; private set; }
        public DateTime? FinishedAt { get; private set; }

        public int Score { get; private set; }
        public int MaxScore { get; private set; }

        private readonly List<Guid> _questionIds = new();
        public IReadOnlyList<Guid> QuestionIds => _questionIds;

        private readonly List<AttemptAnswer> _answers = new();
        public IReadOnlyList<AttemptAnswer> Answers => _answers;

        public bool IsFinished => FinishedAt != null;

        private QuizAttempt() { }

        // Створення нового проходження вікторини
        public static QuizAttempt Create(
            Guid userId,
            Guid categoryId,
            IEnumerable<Guid> questionIds,
            int maxScore,
            Guid? quizDefinitionId = null,
            string? categoryName = null,
            string? quizDefinitionTitle = null)
        {
            if (userId == Guid.Empty) throw new ArgumentException("UserId cannot be empty.", nameof(userId));
            if (categoryId == Guid.Empty) throw new ArgumentException("CategoryId cannot be empty.", nameof(categoryId));
            if (maxScore < 0) throw new ArgumentException("MaxScore cannot be negative.", nameof(maxScore));

            var ids = questionIds?.ToList() ?? throw new ArgumentNullException(nameof(questionIds));
            if (ids.Count < 1) throw new ArgumentException("Attempt must contain at least 1 question.", nameof(questionIds));
            if (ids.Any(x => x == Guid.Empty)) throw new ArgumentException("QuestionIds cannot contain empty Guid.", nameof(questionIds));
            if (ids.Distinct().Count() != ids.Count) throw new ArgumentException("QuestionIds must be unique.", nameof(questionIds));

            var attempt = new QuizAttempt
            {
                Id = Guid.NewGuid(),
                UserId = userId,
                CategoryId = categoryId,
                QuizDefinitionId = quizDefinitionId,
                StartedAt = DateTime.UtcNow,
                FinishedAt = null,
                Score = 0,
                MaxScore = maxScore,
                CategoryName = (categoryName ?? string.Empty).Trim(),
                QuizDefinitionTitle = (quizDefinitionTitle ?? string.Empty).Trim()
            };

            attempt._questionIds.AddRange(ids);
            return attempt;
        }

        // Restore from persisted storage
        public static QuizAttempt Restore(
            Guid id,
            Guid userId,
            Guid categoryId,
            string categoryName,
            Guid? quizDefinitionId,
            string? quizDefinitionTitle,
            DateTime startedAt,
            DateTime? finishedAt,
            int score,
            int maxScore,
            IEnumerable<Guid> questionIds,
            IEnumerable<AttemptAnswer> answers)
        {
            if (id == Guid.Empty) throw new ArgumentException("Id cannot be empty.", nameof(id));
            if (userId == Guid.Empty) throw new ArgumentException("UserId cannot be empty.", nameof(userId));
            if (categoryId == Guid.Empty) throw new ArgumentException("CategoryId cannot be empty.", nameof(categoryId));
            if (maxScore < 0) throw new ArgumentException("MaxScore cannot be negative.", nameof(maxScore));

            var ids = questionIds?.ToList() ?? throw new ArgumentNullException(nameof(questionIds));

            var attempt = new QuizAttempt
            {
                Id = id,
                UserId = userId,
                CategoryId = categoryId,
                CategoryName = (categoryName ?? string.Empty).Trim(),
                QuizDefinitionId = quizDefinitionId,
                QuizDefinitionTitle = (quizDefinitionTitle ?? string.Empty).Trim(),
                StartedAt = startedAt,
                FinishedAt = finishedAt,
                Score = score,
                MaxScore = maxScore
            };

            attempt._questionIds.AddRange(ids);

            if (answers != null)
            {
                foreach (var a in answers)
                {
                    // ensure answer belongs to this attempt
                    if (a.AttemptId == attempt.Id)
                    {
                        attempt._answers.Add(a);
                    }
                }
            }

            return attempt;
        }

        // Allow setting category name (e.g., at creation time)
        public void SetCategoryName(string name)
        {
            CategoryName = (name ?? string.Empty).Trim();
        }

        public void SetQuizDefinitionTitle(string title)
        {
            QuizDefinitionTitle = (title ?? string.Empty).Trim();
        }

        // Додавання відповіді на питання
        public void AddAnswer(AttemptAnswer answer)
        {
            if (answer is null) throw new ArgumentNullException(nameof(answer));
            if (IsFinished) throw new InvalidOperationException("Attempt is finished. Cannot add new answers.");
            if (answer.AttemptId != Id) throw new InvalidOperationException("AttemptAnswer.AttemptId does not match this attempt.");

            if (!_questionIds.Contains(answer.QuestionId))
                throw new InvalidOperationException("This question does not belong to this attempt.");

            if (_answers.Count >= 10)
                throw new InvalidOperationException("Attempt already has 10 answers.");

            if (_answers.Any(a => a.QuestionId == answer.QuestionId))
                throw new InvalidOperationException("This question is already answered in this attempt.");

            var newScore = Score + answer.EarnedPoints;
            if (newScore > MaxScore)
                throw new InvalidOperationException("Score cannot be greater than MaxScore.");

            _answers.Add(answer);
            Score = newScore;
        }

        // Завершення проходження вікторини
        public void Finish()
        {
            if (IsFinished) throw new InvalidOperationException("Attempt is already finished.");

            FinishedAt = DateTime.UtcNow;
            if (FinishedAt < StartedAt)
                throw new InvalidOperationException("FinishedAt cannot be earlier than StartedAt.");
        }
    }
}
