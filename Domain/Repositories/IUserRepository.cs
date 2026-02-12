using System.Collections.Generic;
using IndividualTaskQuiz.Domain.Entities;

namespace IndividualTaskQuiz.Domain.Repositories
{
    public interface IUserRepository
    {
        User? GetByLogin(string login);
        User? GetById(System.Guid id);
        void Add(User user);
        void Update(User user);
        List<User> GetAll();
        void Remove(System.Guid id);
    }
}
