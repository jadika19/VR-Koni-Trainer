#if UNITY_EDITOR
using System;
using System.Security.Cryptography;
using System.Text;
using NUnit.Framework;
using VR_Koni.Domain;
using VR_Koni.Infrastructure.Services;

namespace VR_Koni.Tests.Authentication
{
    [TestFixture]
    public class SessionServiceTests
    {
        private MockUserRepository repo;
        private SessionService service;

        private static string Hash(string s)
        {
            using SHA256 sha = SHA256.Create();
            byte[] bytes = sha.ComputeHash(Encoding.UTF8.GetBytes(s));
            StringBuilder sb = new StringBuilder();
            foreach (byte b in bytes)
                sb.Append(b.ToString("x2"));
            return sb.ToString();
        }

        [SetUp]
        public void SetUp()
        {
            repo    = new MockUserRepository();
            service = new SessionService(repo, new MockPreferencesRepository());
        }

        // ─── Happy path ──────────────────────────────────────────────────────────

        [Test]
        public void LoginAsync_ValidCredentials_ReturnsOk()
        {
            repo.Seed("alice", Hash("secret"));

            LoginResult result = service.LoginAsync("alice", "secret").GetAwaiter().GetResult();

            Assert.IsTrue(result.Success);
            Assert.IsNotNull(result.User);
        }

        [Test]
        public void LoginAsync_ValidCredentials_SetsCurrentUser()
        {
            repo.Seed("alice", Hash("secret"));

            service.LoginAsync("alice", "secret").GetAwaiter().GetResult();

            Assert.IsNotNull(service.CurrentUser);
            Assert.AreEqual("alice", service.CurrentUser.Username);
        }

        [Test]
        public void LoginAsync_ValidCredentials_FiresOnLoggedIn()
        {
            repo.Seed("alice", Hash("secret"));
            User fired = null;
            service.OnLoggedIn += u => fired = u;

            service.LoginAsync("alice", "secret").GetAwaiter().GetResult();

            Assert.IsNotNull(fired);
            Assert.AreEqual("alice", fired.Username);
        }

        [Test]
        public void LoginAsync_GetByUsernameReturnsNull_FallsBackToNewUser()
        {
            // FindCredentials returns data but GetByUsername returns null (credentials-only row).
            // MockUserRepository.SeedCredentialsOnly lets us simulate this edge case.
            repo.SeedCredentialsOnly("bob", Hash("pass"), User.UserPrivileges.Participant);

            LoginResult result = service.LoginAsync("bob", "pass").GetAwaiter().GetResult();

            Assert.IsTrue(result.Success);
            Assert.AreEqual("bob", result.User.Username);
        }

        // ─── Failure paths ───────────────────────────────────────────────────────

        [Test]
        public void LoginAsync_UnknownUser_ReturnsInvalidCredentials()
        {
            LoginResult result = service.LoginAsync("nobody", "pass").GetAwaiter().GetResult();

            Assert.IsFalse(result.Success);
            Assert.AreEqual("InvalidCredentials", result.Error);
        }

        [Test]
        public void LoginAsync_WrongPassword_ReturnsInvalidCredentials()
        {
            repo.Seed("alice", Hash("correct"));

            LoginResult result = service.LoginAsync("alice", "wrong").GetAwaiter().GetResult();

            Assert.IsFalse(result.Success);
            Assert.AreEqual("InvalidCredentials", result.Error);
        }

        [Test]
        public void LoginAsync_RepositoryThrows_ReturnsServerError()
        {
            repo.ShouldThrow = new Exception("db error");

            LoginResult result = service.LoginAsync("alice", "pass").GetAwaiter().GetResult();

            Assert.IsFalse(result.Success);
            Assert.AreEqual("ServerError", result.Error);
        }

        // ─── Legacy hashed-username migration ────────────────────────────────────

        [Test]
        public void LoginAsync_HashedUsernameLegacy_MigratesAndSucceeds()
        {
            // Legacy: stored username is the SHA256 hash of the plain username
            string hashedUsername = Hash("alice");
            repo.Seed(hashedUsername, Hash("secret"));

            LoginResult result = service.LoginAsync("alice", "secret").GetAwaiter().GetResult();

            Assert.IsTrue(result.Success);
            Assert.AreEqual(hashedUsername, repo.MigratedFrom);
            Assert.AreEqual("alice", repo.MigratedTo);
        }

        [Test]
        public void LoginAsync_PlainUsernameMatches_SkipsMigration()
        {
            repo.Seed("alice", Hash("secret"));

            service.LoginAsync("alice", "secret").GetAwaiter().GetResult();

            // No migration should have occurred
            Assert.IsNull(repo.MigratedFrom);
        }

        // ─── Logout ──────────────────────────────────────────────────────────────

        [Test]
        public void Logout_ClearsCurrentUser()
        {
            repo.Seed("alice", Hash("secret"));
            service.LoginAsync("alice", "secret").GetAwaiter().GetResult();

            service.Logout();

            Assert.IsNull(service.CurrentUser);
        }

        [Test]
        public void Logout_FiresOnLoggedOut()
        {
            repo.Seed("alice", Hash("secret"));
            service.LoginAsync("alice", "secret").GetAwaiter().GetResult();
            bool fired = false;
            service.OnLoggedOut += () => fired = true;

            service.Logout();

            Assert.IsTrue(fired);
        }
    }
}
#endif
