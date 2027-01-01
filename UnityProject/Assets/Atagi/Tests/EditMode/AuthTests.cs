using Atagi.Game.Auth;
using NUnit.Framework;

namespace Atagi.Tests
{
    public sealed class PasswordHasherTests
    {
        [Test]
        public void HashAndVerify()
        {
            string hash = PasswordHasher.Hash("Зима2027!", 10_000);

            StringAssert.StartsWith("pbkdf2-sha256$", hash);
            Assert.AreEqual(4, hash.Split('$').Length);
            Assert.IsTrue(PasswordHasher.Verify("Зима2027!", hash));
            Assert.IsFalse(PasswordHasher.Verify("зима2027!", hash));
            Assert.IsFalse(PasswordHasher.Verify(string.Empty, hash));
        }

        [Test]
        public void SaltIsUnique()
        {
            string a = PasswordHasher.Hash("одинаковый", 10_000);
            string b = PasswordHasher.Hash("одинаковый", 10_000);

            Assert.AreNotEqual(a, b, "Соль должна быть случайной для каждого хеша");
        }

        [Test]
        public void CorruptedHashIsRejected()
        {
            Assert.IsFalse(PasswordHasher.Verify("пароль", "не-хеш"));
            Assert.IsFalse(PasswordHasher.Verify("пароль", "pbkdf2-sha256$10000$***$***"));
            Assert.IsFalse(PasswordHasher.Verify("пароль", null));
        }

        [Test]
        public void NeedsRehashForOldParameters()
        {
            Assert.IsTrue(PasswordHasher.NeedsRehash(PasswordHasher.Hash("пароль", 10_000)));
            Assert.IsFalse(PasswordHasher.NeedsRehash(PasswordHasher.Hash("пароль")));
        }
    }

    public sealed class PasswordPolicyTests
    {
        [TestCase("Зима2027", "Зима2027", "Дени_Закри", PasswordStatus.Ok)]
        [TestCase("", "", "Дени_Закри", PasswordStatus.Empty)]
        [TestCase("12345", "12345", "Дени_Закри", PasswordStatus.TooShort)]
        [TestCase("пароль с пробелом", "пароль с пробелом", "Дени_Закри", PasswordStatus.Whitespace)]
        [TestCase("Дени_Закри", "Дени_Закри", "Дени_Закри", PasswordStatus.SameAsNickname)]
        [TestCase("Зима2027", "Зима2028", "Дени_Закри", PasswordStatus.Mismatch)]
        public void Validate(string password, string confirm, string nickname, PasswordStatus expected)
        {
            Assert.AreEqual(expected, PasswordPolicy.Validate(password, confirm, nickname).Status);
        }
    }

    public sealed class AuthServiceTests
    {
        private AuthService _service;

        [SetUp]
        public void SetUp()
        {
            _service = new AuthService(new InMemoryAccountRepository());
        }

        [Test]
        public void FirstEntryRequiresPasswordCreation()
        {
            Assert.AreEqual(AuthMode.CreateAccount, _service.GetMode("Дени_Закри"));
        }

        [Test]
        public void AccountCreationThenLoginMode()
        {
            AuthResult created = _service.CreateAccount("дени_закри", "Зима2027", "Зима2027");

            Assert.IsTrue(created.Success, created.Message);
            Assert.AreEqual(AuthStatus.Created, created.Status);
            Assert.AreEqual("Дени_Закри", created.Account.nickname, "Ник должен нормализоваться");
            Assert.AreEqual(AuthMode.Login, _service.GetMode("Дени_Закри"));
        }

        [Test]
        public void CreationRejectsWeakInput()
        {
            Assert.AreEqual(AuthStatus.Rejected, _service.CreateAccount("Дени", "Зима2027", "Зима2027").Status);
            Assert.AreEqual(AuthStatus.Rejected, _service.CreateAccount("Дени_Закри", "123", "123").Status);
            Assert.AreEqual(AuthStatus.Rejected, _service.CreateAccount("Дени_Закри", "Зима2027", "Зима2028").Status);
        }

        [Test]
        public void LoginWithCorrectPassword()
        {
            _service.CreateAccount("Дени_Закри", "Зима2027", "Зима2027");

            AuthResult result = _service.Login("Дени_Закри", "Зима2027");

            Assert.IsTrue(result.Success, result.Message);
            Assert.AreEqual(AuthStatus.LoggedIn, result.Status);
            Assert.Greater(result.Account.lastLoginUnix, 0);
        }

        [Test]
        public void WrongPasswordDecreasesAttempts()
        {
            _service.CreateAccount("Дени_Закри", "Зима2027", "Зима2027");

            AuthResult result = _service.Login("Дени_Закри", "неверный");

            Assert.AreEqual(AuthStatus.WrongPassword, result.Status);
            Assert.AreEqual(AuthService.MaxAttempts - 1, result.AttemptsLeft);
        }

        [Test]
        public void FiveWrongAttemptsLockTheAccount()
        {
            _service.CreateAccount("Дени_Закри", "Зима2027", "Зима2027");

            AuthResult result = null;
            for (int i = 0; i < AuthService.MaxAttempts; i++)
                result = _service.Login("Дени_Закри", "неверный");

            Assert.AreEqual(AuthStatus.LockedOut, result.Status);
            Assert.Greater(result.LockoutSecondsLeft, 0);

            // Даже верный пароль не пускает во время блокировки.
            Assert.AreEqual(AuthStatus.LockedOut, _service.Login("Дени_Закри", "Зима2027").Status);
        }

        [Test]
        public void UnknownAccountCannotLogin()
        {
            AuthResult result = _service.Login("Нет_Такого", "Зима2027");

            Assert.AreEqual(AuthStatus.AccountNotFound, result.Status);
        }
    }
}
