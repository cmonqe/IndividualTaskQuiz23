using System;
using System.Collections.Generic;
using System.Linq;
using IndividualTaskQuiz.Domain.Entities;
using IndividualTaskQuiz.Domain.Repositories;

namespace IndividualTaskQuiz.Repositories.InMemory
{
    public class InMemoryCategoryRepository : ICategoryRepository
    {
        private readonly List<Category> _categories = new();

        public Category? GetById(Guid id) => _categories.FirstOrDefault(c => c.Id == id);

        public List<Category> GetAll() => _categories.ToList();

        // ƒл€ seed / тест≥в (не в ≥нтерфейс≥ Ч але зручно)
        public void Add(Category category)
        {
            if (category is null) throw new ArgumentNullException(nameof(category));
            if (_categories.Any(c => c.Id == category.Id))
                throw new InvalidOperationException("Category with same Id already exists.");
            _categories.Add(category);
        }

        public void Update(Category category)
        {
            if (category is null) throw new ArgumentNullException(nameof(category));
            var idx = _categories.FindIndex(c => c.Id == category.Id);
            if (idx < 0) throw new InvalidOperationException("Category not found.");
            _categories[idx] = category;
        }

        public void Remove(Guid id)
        {
            var idx = _categories.FindIndex(c => c.Id == id);
            if (idx >= 0) _categories.RemoveAt(idx);
        }
    }
}
