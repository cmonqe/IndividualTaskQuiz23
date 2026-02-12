using System.Collections.Generic;
using IndividualTaskQuiz.Domain.Entities;

namespace IndividualTaskQuiz.Domain.Repositories
{
    public interface ICategoryRepository
    {
        Category? GetById(System.Guid id);
        List<Category> GetAll();
        void Add(Category category);
        void Update(Category category);
        void Remove(System.Guid id);
    }
}
