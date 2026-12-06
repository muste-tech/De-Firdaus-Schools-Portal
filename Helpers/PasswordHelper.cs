namespace DeFirdausPortal.Helpers
{
    public static class PasswordHelper
    {
        /// <summary>
        /// Generate a strong password for students
        /// Format: FirstName (Capitalized) + Year
        /// Example: John2025 ✅ Has uppercase, lowercase, digits
        /// </summary>
        public static string GenerateStudentPassword(string firstName)
        {
            if (string.IsNullOrWhiteSpace(firstName))
                return $"Student{DateTime.Now.Year}";

            var capitalized = char.ToUpper(firstName[0]) + firstName.Substring(1).ToLower();
            return $"{capitalized}{DateTime.Now.Year}";
        }
    }
}
