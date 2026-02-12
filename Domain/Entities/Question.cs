using System;

namespace IndividualTaskQuiz.Domain.Entities
{
    public abstract class Question
    {
        // ====== Properties (інкапсульовані) ======
        public Guid Id { get; private set; }
        public string Text { get; private set; } = string.Empty;
        public Guid CategoryId { get; private set; }
        public int Difficulty { get; private set; }
        public int Points { get; private set; }

        // має бути protected, щоб нащадки могли створюватись
        protected Question() { }

        // захищений “ініціалізатор” для нащадків
        protected void Init(Guid id, string text, Guid categoryId, int difficulty, int points)
        {
            if (id == Guid.Empty)
                throw new ArgumentException("Id cannot be empty.", nameof(id));

            Text = NormalizeText(text);

            if (categoryId == Guid.Empty)
                throw new ArgumentException("CategoryId cannot be empty.", nameof(categoryId));

            CategoryId = categoryId;

            if (difficulty < 1 || difficulty > 5)
                throw new ArgumentException("Difficulty must be between 1 and 5.", nameof(difficulty));

            Difficulty = difficulty;

            if (points <= 0)
                throw new ArgumentException("Points must be positive.", nameof(points));

            Points = points;
            Id = id;
        }

        public abstract bool CheckAnswer(string answer);

        // ====== Private helper methods ======
        protected static string NormalizeText(string text)
        {
            if (text is null)
                throw new ArgumentNullException(nameof(text));

            text = text.Trim();

            if (text.Length < 5)
                throw new ArgumentException("Question text must be at least 5 characters.", nameof(text));

            return text;
        }
    }
}
