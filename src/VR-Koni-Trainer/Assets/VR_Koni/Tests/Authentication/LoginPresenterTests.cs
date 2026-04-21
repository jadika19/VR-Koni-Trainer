#if UNITY_EDITOR
using NUnit.Framework;
using VR_Koni.Domain;
using VR_Koni.Features.Authentication;

namespace VR_Koni.Tests.Authentication
{
    [TestFixture]
    public class LoginPresenterTests
    {
        private MockSessionService mockSession;
        private LoginViewModel viewModel;
        private LoginPresenter presenter;

        private static string Hash(string s)
        {
            using var sha = System.Security.Cryptography.SHA256.Create();
            byte[] bytes = sha.ComputeHash(System.Text.Encoding.UTF8.GetBytes(s));
            var sb = new System.Text.StringBuilder();
            foreach (byte b in bytes)
                sb.Append(b.ToString("x2"));
            return sb.ToString();
        }

        [SetUp]
        public void SetUp()
        {
            mockSession = new MockSessionService();
            viewModel   = new LoginViewModel();
            presenter   = new LoginPresenter(mockSession, viewModel);
        }

        [Test]
        public void SubmitAsync_ValidCredentials_ReturnsOk()
        {
            var user = new User("alice", User.UserPrivileges.Participant);
            mockSession.ResultToReturn = LoginResult.Ok(user);

            LoginResult result = presenter.SubmitAsync("alice", "secret").GetAwaiter().GetResult();

            Assert.IsTrue(result.Success);
        }

        [Test]
        public void SubmitAsync_InvalidCredentials_ReturnsFail()
        {
            mockSession.ResultToReturn = LoginResult.Fail("InvalidCredentials");

            LoginResult result = presenter.SubmitAsync("alice", "wrong").GetAwaiter().GetResult();

            Assert.IsFalse(result.Success);
            Assert.AreEqual("InvalidCredentials", result.Error);
        }

        [Test]
        public void SubmitAsync_ForwardsUsernameAndPassword()
        {
            mockSession.ResultToReturn = LoginResult.Fail("InvalidCredentials");

            presenter.SubmitAsync("testuser", "testpass").GetAwaiter().GetResult();

            Assert.AreEqual("testuser", mockSession.LastUsername);
            Assert.AreEqual("testpass", mockSession.LastPassword);
        }
    }
}
#endif
