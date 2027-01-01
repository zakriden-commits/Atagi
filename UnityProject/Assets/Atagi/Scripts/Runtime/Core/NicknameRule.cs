// ---------------------------------------------------------------------------
//  Atagi · общий модуль правил ника (используется И лаунчером, И клиентом игры).
//
//  Файл лежит в Unity-проекте, а лаунчер (Launcher/Atagi.Launcher.csproj)
//  подключает его как <Compile Include="..\UnityProject\...\NicknameRule.cs" />,
//  чтобы правило было ровно одно и не могло разъехаться между лаунчером и игрой.
//
//  Формат ника (специфика KRP/CRMP): строго «Имя_Фамилия».
//    · только кириллица (А-Я, а-я, Ё/ё);
//    · каждое слово с большой буквы, остальные — строчные;
//    · ровно одно подчёркивание-разделитель;
//    · 2..16 символов в каждом слове, 5..33 символа всего;
//    · без цифр, пробелов и спецсимволов;
//    · зарезервированные слова (admin, модератор, support…) запрещены.
//
//  Зависимостей от UnityEngine нет — модуль компилируется и в Unity, и в .NET 8.
// ---------------------------------------------------------------------------

using System;
using System.Collections.Generic;
using System.Text;
using System.Text.RegularExpressions;

#if UNITY_5_3_OR_NEWER
// UAL0010/UAL0013 — информационные проверки нового анализатора Unity 6.7 (статическое состояние).
// На игру не влияют; вне Unity (например, в лаунчере) этот блок не компилируется.
#pragma warning disable UAL0010, UAL0013
#endif

namespace Atagi.Shared
{
    /// <summary>Код результата проверки ника.</summary>
    public enum NicknameStatus
    {
        Ok = 0,
        Empty = 1,
        TooShort = 2,
        TooLong = 3,
        BadFormat = 4,
        LatinLetters = 5,
        RepeatedSeparator = 6,
        Reserved = 7
    }

    /// <summary>Неизменяемый результат валидации ника.</summary>
    public readonly struct NicknameCheck
    {
        public readonly NicknameStatus Status;
        /// <summary>Нормализованный ник (то, что реально нужно отправлять в игру/на сервер).</summary>
        public readonly string Nickname;
        /// <summary>Текст ошибки для игрока. Пустая строка, если ник валиден.</summary>
        public readonly string Error;

        public NicknameCheck(NicknameStatus status, string nickname, string error)
        {
            Status = status;
            Nickname = nickname ?? string.Empty;
            Error = error ?? string.Empty;
        }

        public bool IsValid => Status == NicknameStatus.Ok && Nickname.Length > 0;

        public override string ToString() => IsValid ? Nickname : Status + ": " + Error;
    }

    /// <summary>Единое правило ника «Имя_Фамилия» для лаунчера и клиента.</summary>
    public static class NicknameRule
    {
        public const char Separator = '_';
        public const int MinPartLength = 2;
        public const int MaxPartLength = 16;
        public const int MinTotalLength = MinPartLength * 2 + 1; // 5
        public const int MaxTotalLength = MaxPartLength * 2 + 1; // 33

        public const string Example = "Дени_Закри";
        public const string FormatHint =
            "Ник пишется строго как Имя_Фамилия: кириллица, каждое слово с большой буквы, " +
            "одно подчёркивание, без цифр и пробелов. Пример: Дени_Закри";

        // Кириллические диапазоны задаём escape-последовательностями,
        // чтобы файл не зависел от кодировки исходника.
        private const string UpperChars = "\u0410-\u042F\u0401"; // А..Я, Ё
        private const string LowerChars = "\u0430-\u044F\u0451"; // а..я, ё

        private static readonly Regex StrictFormat = new Regex(
            "^[" + UpperChars + "][" + LowerChars + "]{" + (MinPartLength - 1) + "," + (MaxPartLength - 1) + "}" +
            "_[" + UpperChars + "][" + LowerChars + "]{" + (MinPartLength - 1) + "," + (MaxPartLength - 1) + "}$",
            RegexOptions.CultureInvariant);

        private static readonly Regex MultiSeparator = new Regex("_{2,}", RegexOptions.CultureInvariant);
        private static readonly Regex HasLatin = new Regex("[A-Za-z]", RegexOptions.CultureInvariant);

        /// <summary>Фрагменты, которые нельзя использовать в нике (подделка под администрацию).</summary>
        private static readonly string[] ReservedFragments =
        {
            "admin", "админ", "moder", "модер", "support", "саппорт", "system", "систем",
            "atagi", "chechnya", "полици", "police", "судья", "тюрьм", "jail", "gm_", "dev_"
        };

        /// <summary>Латинские гомоглифы → кириллица (частый источник «битых» ников).</summary>
        private static readonly Dictionary<char, char> Homoglyphs = new Dictionary<char, char>(32)
        {
            { 'a', 'а' }, { 'c', 'с' }, { 'e', 'е' }, { 'o', 'о' }, { 'p', 'р' },
            { 'x', 'х' }, { 'y', 'у' }, { 'k', 'к' },
            { 'A', 'А' }, { 'B', 'В' }, { 'C', 'С' }, { 'E', 'Е' }, { 'H', 'Н' },
            { 'K', 'К' }, { 'M', 'М' }, { 'O', 'О' }, { 'P', 'Р' }, { 'T', 'Т' }, { 'X', 'Х' }
        };

        /// <summary>Проверяет ник как есть (без нормализации) и возвращает подробный результат.</summary>
        public static NicknameCheck Validate(string raw)
        {
            if (string.IsNullOrWhiteSpace(raw))
                return new NicknameCheck(NicknameStatus.Empty, string.Empty,
                    "Введите ник в формате Имя_Фамилия. Пример: " + Example);

            string nick = Normalize(raw);

            if (nick.Length == 0)
                return new NicknameCheck(NicknameStatus.Empty, nick,
                    "Ник не может состоять из пробелов и символов. Пример: " + Example);

            if (nick.Length < MinTotalLength)
                return new NicknameCheck(NicknameStatus.TooShort, nick,
                    "Ник слишком короткий: минимум " + MinTotalLength + " символа (Имя_Фамилия). Пример: " + Example);

            if (nick.Length > MaxTotalLength)
                return new NicknameCheck(NicknameStatus.TooLong, nick,
                    "Ник слишком длинный: максимум " + MaxTotalLength + " символа. Пример: " + Example);

            if (StrictFormat.IsMatch(nick))
                return IsReserved(nick)
                    ? new NicknameCheck(NicknameStatus.Reserved, nick,
                        "Этот ник зарезервирован администрацией. Выберите другой.")
                    : new NicknameCheck(NicknameStatus.Ok, nick, string.Empty);

            if (HasLatin.IsMatch(nick))
                return new NicknameCheck(NicknameStatus.LatinLetters, nick,
                    "Ник должен быть на кириллице (без латинских букв). Пример: " + Example);

            string[] parts = nick.Split(Separator);
            if (parts.Length != 2)
                return new NicknameCheck(NicknameStatus.BadFormat, nick,
                    "Нужно ровно два слова: Имя_Фамилия. Пример: " + Example);

            if (parts[0].Length < MinPartLength || parts[1].Length < MinPartLength)
                return new NicknameCheck(NicknameStatus.TooShort, nick,
                    "Имя и фамилия — минимум " + MinPartLength + " символа каждое. Пример: " + Example);

            if (parts[0].Length > MaxPartLength || parts[1].Length > MaxPartLength)
                return new NicknameCheck(NicknameStatus.TooLong, nick,
                    "Имя и фамилия — максимум " + MaxPartLength + " символов каждое.");

            return new NicknameCheck(NicknameStatus.BadFormat, nick,
                "Неверный формат: каждое слово с большой буквы, только буквы. Пример: " + Example);
        }

        /// <summary>Быстрая проверка без разбора причины.</summary>
        public static bool IsValid(string raw) => Validate(raw).IsValid;

        /// <summary>
        /// Приводит ввод к каноническому виду: убирает управляющие/невидимые символы,
        /// заменяет пробелы, дефисы и точки на «_», схлопывает повторные разделители,
        /// чинит регистр и латинские гомоглифы.
        /// </summary>
        public static string Normalize(string raw)
        {
            if (string.IsNullOrEmpty(raw))
                return string.Empty;

            var cleaned = new StringBuilder(raw.Length);
            string trimmed = raw.Trim();
            for (int i = 0; i < trimmed.Length; i++)
            {
                char c = trimmed[i];

                // Невидимые и служебные символы (в т.ч. из буфера обмена) просто выкидываем.
                if (c == '\u00A0' || c == '\u200B' || c == '\u200C' || c == '\u200D' ||
                    c == '\uFEFF' || char.IsControl(c))
                    continue;

                if (c == ' ' || c == '-' || c == '.' || c == '\u2013' || c == '\u2014' || c == '\u00B7')
                    c = Separator;

                cleaned.Append(c);
            }

            string collapsed = MultiSeparator.Replace(cleaned.ToString(), Separator.ToString()).Trim(Separator);
            if (collapsed.Length == 0)
                return string.Empty;

            string mapped = MapHomoglyphs(collapsed);
            string[] parts = mapped.Split(Separator);

            var result = new StringBuilder(mapped.Length);
            for (int i = 0; i < parts.Length; i++)
            {
                string part = parts[i];
                if (part.Length == 0)
                    continue;

                if (result.Length > 0)
                    result.Append(Separator);

                result.Append(char.ToUpperInvariant(part[0]));
                for (int c = 1; c < part.Length; c++)
                    result.Append(char.ToLowerInvariant(part[c]));
            }

            return result.ToString();
        }

        /// <summary>Заменяет латинские буквы-двойники на кириллические.</summary>
        public static string MapHomoglyphs(string value)
        {
            if (string.IsNullOrEmpty(value))
                return string.Empty;

            var sb = new StringBuilder(value.Length);
            for (int i = 0; i < value.Length; i++)
            {
                char c = value[i];
                char mappedChar;
                sb.Append(Homoglyphs.TryGetValue(c, out mappedChar) ? mappedChar : c);
            }

            return sb.ToString();
        }

        /// <summary>Проверка на зарезервированные фрагменты (admin, модератор, support…).</summary>
        public static bool IsReserved(string nickname)
        {
            if (string.IsNullOrEmpty(nickname))
                return false;

            string lower = nickname.ToLowerInvariant();
            for (int i = 0; i < ReservedFragments.Length; i++)
            {
                if (lower.IndexOf(ReservedFragments[i], StringComparison.Ordinal) >= 0)
                    return true;
            }

            return false;
        }

        /// <summary>Безопасное представление ника для логов и имён файлов.</summary>
        public static string SanitizeForLog(string nickname)
        {
            if (string.IsNullOrEmpty(nickname))
                return "<empty>";

            var sb = new StringBuilder(nickname.Length);
            for (int i = 0; i < nickname.Length && i < 64; i++)
            {
                char c = nickname[i];
                sb.Append(char.IsLetter(c) || c == Separator ? c : '?');
            }

            return sb.ToString();
        }
    }
}
