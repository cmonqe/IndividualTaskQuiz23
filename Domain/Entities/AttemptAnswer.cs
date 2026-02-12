using System;

namespace IndividualTaskQuiz.Domain.Entities
{
    public class AttemptAnswer
    {
        // === === Properties (інкапсульовані) ======
        public Guid Id { get; private set; }
        public Guid AttemptId { get; private set; }
        public Guid QuestionId { get; private set; }
        public string GivenAnswer { get; private set; } = string.Empty;
        public bool IsCorrect { get; private set; }
        public int EarnedPoints { get; private set; }

        // Опційно (дуже корисно для історії/дебагу)
        public DateTime AnsweredAt { get; private set; }

        private AttemptAnswer() { }

        /// <summary>
        /// Створює "факт відповіді" і гарантує інваріанти:
        /// - GivenAnswer не null
        /// - EarnedPoints = 0 якщо неправильно, або = questionPoints якщо правильно
        /// </summary>
        public static AttemptAnswer Create(
            Guid attemptId,
            Guid questionId,
            string? givenAnswer,
            bool isCorrect,
            int questionPoints)
        {
            if (attemptId == Guid.Empty)
                throw new ArgumentException("AttemptId cannot be empty.", nameof(attemptId));

            if (questionId == Guid.Empty)
                throw new ArgumentException("QuestionId cannot be empty.", nameof(questionId));

            if (questionPoints <= 0)
                throw new ArgumentException("Question points must be positive.", nameof(questionPoints));

            var normalized = NormalizeGivenAnswer(givenAnswer);

            var earned = isCorrect ? questionPoints : 0;

            return new AttemptAnswer
            {
                Id = Guid.NewGuid(),
                AttemptId = attemptId,
                QuestionId = questionId,
                GivenAnswer = normalized,
                IsCorrect = isCorrect,
                EarnedPoints = earned,
                AnsweredAt = DateTime.UtcNow
            };
        }

        // Restore from persisted data
        public static AttemptAnswer Restore(Guid id, Guid attemptId, Guid questionId, string givenAnswer, bool isCorrect, int earnedPoints, DateTime answeredAt)
        {
            if (id == Guid.Empty) throw new ArgumentException("Id cannot be empty.", nameof(id));
            if (attemptId == Guid.Empty) throw new ArgumentException("AttemptId cannot be empty.", nameof(attemptId));
            if (questionId == Guid.Empty) throw new ArgumentException("QuestionId cannot be empty.", nameof(questionId));

            return new AttemptAnswer
            {
                Id = id,
                AttemptId = attemptId,
                QuestionId = questionId,
                GivenAnswer = NormalizeGivenAnswer(givenAnswer),
                IsCorrect = isCorrect,
                EarnedPoints = earnedPoints,
                AnsweredAt = answeredAt
            };
        }

        private static string NormalizeGivenAnswer(string? givenAnswer)
        {
            // інваріант: GivenAnswer ніколи не null
            givenAnswer ??= string.Empty;

            // уніфікуємо пробіли (щоб " 2 " стало "2")
            return givenAnswer.Trim();
        }
    }
}
