using Atagi.Shared;
using NUnit.Framework;

namespace Atagi.Tests
{
    /// <summary>
    /// Правило ника — единственное, что объединяет лаунчер и клиент, поэтому
    /// покрываем кейсами: валидные, «почти валидные» (авто-нормализация) и мусор.
    /// </summary>
    public sealed class NicknameRuleTests
    {
        [TestCase("Дени_Закри")]
        [TestCase("Иван_Петров")]
        [TestCase("Абдул_Хакимов")]
        [TestCase("Ёлка_Ёжиков")]
        public void ValidNicknames(string nickname)
        {
            NicknameCheck check = NicknameRule.Validate(nickname);

            Assert.IsTrue(check.IsValid, "Ожидался валидный ник, ошибка: " + check.Error);
            Assert.AreEqual(nickname, check.Nickname);
            Assert.IsEmpty(check.Error);
        }

        [TestCase("дени_закри", "Дени_Закри")]
        [TestCase("Дени закри", "Дени_Закри")]
        [TestCase("Дени-Закри", "Дени_Закри")]
        [TestCase("Дени__Закри", "Дени_Закри")]
        [TestCase("  Дени_Закри  ", "Дени_Закри")]
        [TestCase("Дени_ЗАКРИ", "Дени_Закри")]
        public void NormalizationFixesTypicalMistakes(string input, string expected)
        {
            NicknameCheck check = NicknameRule.Validate(input);

            Assert.IsTrue(check.IsValid, "Ожидалась авто-нормализация, ошибка: " + check.Error);
            Assert.AreEqual(expected, check.Nickname);
        }

        [TestCase("", NicknameStatus.Empty)]
        [TestCase("   ", NicknameStatus.Empty)]
        [TestCase("Д", NicknameStatus.TooShort)]
        [TestCase("Дени_З", NicknameStatus.TooShort)]
        [TestCase("Дени_Закри_Оглы", NicknameStatus.BadFormat)]
        [TestCase("Дени123_Закри", NicknameStatus.BadFormat)]
        [TestCase("Дени_Закри1", NicknameStatus.BadFormat)]
        [TestCase("Дени_Закри!", NicknameStatus.BadFormat)]
        [TestCase("Deni_Zakri", NicknameStatus.LatinLetters)]
        [TestCase("Админ_Грозный", NicknameStatus.Reserved)]
        [TestCase("Иван_Support", NicknameStatus.LatinLetters)]
        public void InvalidNicknames(string input, NicknameStatus expected)
        {
            NicknameCheck check = NicknameRule.Validate(input);

            Assert.IsFalse(check.IsValid, "Ник «" + input + "» не должен быть валидным");
            Assert.AreEqual(expected, check.Status, "Ошибка: " + check.Error);
            Assert.IsNotEmpty(check.Error);
        }

        [Test]
        public void TooLongNicknameIsRejected()
        {
            string longName = new string('а', 20);
            NicknameCheck check = NicknameRule.Validate("Д" + longName.Substring(0, 19) + "_Закри");

            Assert.IsFalse(check.IsValid);
            Assert.AreEqual(NicknameStatus.TooLong, check.Status);
        }

        [Test]
        public void ValidationIsIdempotent()
        {
            NicknameCheck first = NicknameRule.Validate("дени_закри");
            NicknameCheck second = NicknameRule.Validate(first.Nickname);

            Assert.AreEqual(first.Nickname, second.Nickname);
            Assert.IsTrue(second.IsValid);
        }

        [Test]
        public void SanitizeForLogRemovesDangerousCharacters()
        {
            Assert.AreEqual("Дени_Закри", NicknameRule.SanitizeForLog("Дени_Закри"));
            Assert.AreEqual("<empty>", NicknameRule.SanitizeForLog(string.Empty));
            Assert.AreEqual("Де?_Закри", NicknameRule.SanitizeForLog("Де$_Закри"));
        }
    }
}
