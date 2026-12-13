using System.Security.Cryptography;

namespace DeFirdausPortal.Helpers
{
    public static class PasswordHelper
    {
        /// <summary>Minimum length enforced everywhere a password is typed, reset or generated.</summary>
        public const int MinLength = 8;

        // Unambiguous alphabet (no 0/O, 1/l/I) so a password read over the phone or
        // printed on paper can't be mistyped. Randomness comes from the OS CSPRNG —
        // never Random.Shared, whose seed can be predicted.
        private const string LettersLower = "abcdefghjkmnpqrstuvwxyz"; // no i, l, o
        private const string LettersUpper = "ABCDEFGHJKLMNPQRSTUVWXYZ"; // no I, O
        private const string Digits       = "23456789";                  // no 0, 1
        private const string Symbols      = "!@#$%&*?";

        /// <summary>
        /// The password handed to a student (or a teacher whose account the office is
        /// setting up) when the office doesn't type one.
        ///
        /// The old version was a 12-character random string full of symbols — strong on
        /// paper, impossible for an 8-year-old (or their parent, reading it over the
        /// phone) to memorise or type, so it got written on exercise-book covers and
        /// shared. This one is short, pronounceable and grouped so it can be dictated:
        /// a simple word, its capitalised twin pattern and two digits, e.g.
        /// <c>Mango-4821</c> shape — actually <c>mango4821!</c>-style.
        /// It still passes the Identity policy (length, upper, lower, digit) and the
        /// account is flagged MustChangePassword, so it's only ever a first-login key.
        /// </summary>
        public static string GenerateMemorablePassword()
        {
            var word = MemorableWords[RandomNumberGenerator.GetInt32(MemorableWords.Length)];
            var suffix = RandomNumberGenerator.GetInt32(1000, 9999);
            // Capitalise the first letter so the uppercase rule is met; digits follow
            // the word, and one symbol at the end is optional flair schools can drop.
            var stem = char.ToUpperInvariant(word[0]) + word[1..];
            return $"{stem}{suffix}!";
        }

        // Short, familiar words a child can spell and remember. No ambiguous letters
        // that look alike (l/I/1, o/0) where avoidable for the memorable path.
        private static readonly string[] MemorableWords =
        {
            "mango", "banana", "orange", "pawpaw", "lemon", "melon", "berry",
            "tiger", "lion", "zebra", "eagle", "falcon", "panda", "koala",
            "river", "ocean", "mountain", "forest", "desert", "valley", "island",
            "sunshine", "rainbow", "thunder", "breeze", "harbour", "garden", "market",
            "school", "future", "dream", "hope", "faith", "star", "moon",
            "happy", "brave", "clever", "gentle", "bright", "proud", "kind"
        };

        /// <summary>Backwards-compatible name: a memorable student password, not a random string.</summary>
        public static string GenerateStudentPassword(string? firstName = null)
            => GenerateMemorablePassword();

        /// <summary>
        /// Strong random password for server-seeded accounts (Admin/Proprietor on a
        /// fresh install, where nobody is waiting to be told it). Never used for
        /// students in the UI any more.
        /// </summary>
        public static string GenerateStaffPassword(int length = 16)
            => GenerateStrongPassword(length);

        private static string GenerateStrongPassword(int length)
        {
            var chars = new List<char>
            {
                Pick(LettersLower),
                Pick(LettersUpper),
                Pick(Digits),
                Pick(Symbols)
            };

            var pool = LettersLower + LettersUpper + Digits + Symbols;
            while (chars.Count < length)
                chars.Add(Pick(pool));

            for (var i = chars.Count - 1; i > 0; i--)
            {
                var j = RandomNumberGenerator.GetInt32(i + 1);
                (chars[i], chars[j]) = (chars[j], chars[i]);
            }

            return string.Concat(chars);
        }

        private static char Pick(string alphabet)
            => alphabet[RandomNumberGenerator.GetInt32(alphabet.Length)];
    }
}
