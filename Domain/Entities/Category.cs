using System;

namespace IndividualTaskQuiz.Domain.Entities
{
    public class Category
    {
        // ====== Properties (інкапсульовані) ======
        public Guid Id { get; private set; }
        public string Name { get; private set; } = string.Empty;
        public string Description { get; private set; } = string.Empty;

        // Приватний конструктор, щоб змусити створювати Category через Create(...)
        private Category() { }

        public static Category Create(string name, string? description = null, Guid? id = null)
        {
            name = NormalizeName(name);

            return new Category
            {
                Id = id ?? Guid.NewGuid(),
                Name = name,
                Description = (description ?? string.Empty).Trim()
            };
        }

        // ====== Public domain methods ======
        public void Rename(string newName)
        {
            Name = NormalizeName(newName);
        }

        public void UpdateDescription(string? newDescription)
        {
            Description = (newDescription ?? string.Empty).Trim();
        }

        // ====== Private helper methods ======
        private static string NormalizeName(string name)
        {
            // Нормалізація і валідація назви категорії
            if (name is null)
                throw new ArgumentNullException(nameof(name));

            name = name.Trim();

            if (name.Length < 2)
                throw new ArgumentException("Category name must be at least 2 characters.", nameof(name));

            return name;
        }
    }
}
