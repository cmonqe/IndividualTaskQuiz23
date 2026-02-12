using IndividualTaskQuiz.Domain.Entities;

namespace IndividualTaskQuiz.Services
{
    public interface IAuthenticationService
    {
        User? Login(string login, string password);
        User? Register(string login, string password);
        void Logout(System.Guid userId);
    }
}
