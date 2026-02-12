using System;

namespace IndividualTaskQuiz.Domain.Entities
{
    public class QuizDefinition
    {
        // ====== Properties (інкапсульовані) ======
        public Guid Id { get; private set; }
        public string Title { get; private set; } = string.Empty;
        public Guid CategoryId { get; private set; }
        public Guid CreatedByUserId { get; private set; }
        public DateTime CreatedAt { get; private set; }
        public bool IsActive { get; private set; }

        private QuizDefinition() { }

        public static QuizDefinition Restore(Guid id, string title, Guid categoryId, Guid createdByUserId, DateTime createdAt, bool isActive)
        {
            if (id == Guid.Empty) throw new ArgumentException("Id cannot be empty.", nameof(id));
            if (string.IsNullOrWhiteSpace(title)) throw new ArgumentException("Title cannot be empty.", nameof(title));
            if (categoryId == Guid.Empty) throw new ArgumentException("CategoryId cannot be empty.", nameof(categoryId));
            if (createdByUserId == Guid.Empty) throw new ArgumentException("CreatedByUserId cannot be empty.", nameof(createdByUserId));

            return new QuizDefinition
            {
                Id = id,
                Title = title,
                CategoryId = categoryId,
                CreatedByUserId = createdByUserId,
                CreatedAt = createdAt,
                IsActive = isActive
            };
        }

        // Створення шаблону вікторини (адмін створює)
        public static QuizDefinition Create(string title, Guid categoryId, Guid createdByUserId, Guid? id = null)
        {
            title = NormalizeTitle(title);

            if (categoryId == Guid.Empty)
                throw new ArgumentException("CategoryId cannot be empty.", nameof(categoryId));

            if (createdByUserId == Guid.Empty)
                throw new ArgumentException("CreatedByUserId cannot be empty.", nameof(createdByUserId));

            return new QuizDefinition
            {
                Id = id ?? Guid.NewGuid(),
                Title = title,
                CategoryId = categoryId,
                CreatedByUserId = createdByUserId,
                CreatedAt = DateTime.UtcNow,
                IsActive = true
            };
        }

        // Перейменування (редагування)
        public void Rename(string title)
        {
            Title = NormalizeTitle(title);
        }

        // Увімкнути / вимкнути доступність
        public void Activate() => IsActive = true;
        public void Deactivate() => IsActive = false;

        // ====== Private helper methods ====== 
        private static string NormalizeTitle(string title)
        {
            // Нормалізація і валідація назви вікторини
            if (title is null)
                throw new ArgumentNullException(nameof(title));

            title = title.Trim();

            if (title.Length < 3)
                throw new ArgumentException("Title must be at least 3 characters.", nameof(title));

            return title;
        }
    }
}
