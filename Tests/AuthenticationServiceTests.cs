using System;
using IndividualTaskQuiz.Repositories.InMemory;
using IndividualTaskQuiz.Services;
using Xunit;

public class AuthenticationServiceTests
{
    [Fact]
    public void Register_NewUser_ReturnsUserAndAllowsLogin()
    {
        var repo = new InMemoryUserRepository();
        var svc = new AuthenticationService(repo);

        var user = svc.Register("testuser", "pass123");
        Assert.NotNull(user);
        Assert.Equal("testuser", user.Login);

        var logged = svc.Login("testuser", "pass123");
        Assert.NotNull(logged);
        Assert.Equal(user.Id, logged.Id);
    }

    [Fact]
    public void Register_DuplicateLogin_ReturnsNull()
    {
        var repo = new InMemoryUserRepository();
        var svc = new AuthenticationService(repo);

        var u1 = svc.Register("same", "p1");
        Assert.NotNull(u1);
        var u2 = svc.Register("same", "p2");
        Assert.Null(u2);
    }

    [Fact]
    public void Login_WrongPassword_ReturnsNull()
    {
        var repo = new InMemoryUserRepository();
        var svc = new AuthenticationService(repo);

        var u = svc.Register("u", "pw");
        Assert.NotNull(u);

        var logged = svc.Login("u", "wrong");
        Assert.Null(logged);
    }
}
