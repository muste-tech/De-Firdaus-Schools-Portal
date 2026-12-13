using System.Security.Cryptography;

namespace DeFirdausPortal.Helpers
{
    /// <summary>
    /// The one place uploads are validated and written. Every upload in the portal goes
    /// through here so the rules can't drift:
    ///
    ///  • Allow-list of extensions per purpose — anything else (html, svg, exe, …) is
    ///    rejected outright, whatever the browser claims its content type is.
    ///  • Hard size caps.
    ///  • The stored filename is generated here (random GUID + validated extension).
    ///    The user's filename is never used, so path tricks ("../../x") and collisions
    ///    are impossible by construction.
    ///
    /// Returns (Error, StoredFileName): Error is null on success; StoredFileName is null
    /// when no file was supplied (uploads are optional).
    /// </summary>
    public static class FileUploadHelper
    {
        public const long MaxImageBytes  = 5 * 1024 * 1024;   // 5 MB photos
        public const long MaxProofBytes  = 10 * 1024 * 1024;  // 10 MB payment proofs (scans/PDFs)

        private static readonly HashSet<string> ImageExtensions =
            new(StringComparer.OrdinalIgnoreCase) { ".jpg", ".jpeg", ".png", ".webp" };

        private static readonly HashSet<string> ProofExtensions =
            new(StringComparer.OrdinalIgnoreCase) { ".jpg", ".jpeg", ".png", ".webp", ".pdf" };

        /// <summary>Student/staff photo (image only).</summary>
        public static async Task<(string? Error, string? StoredFileName)> SaveImageAsync(
            IFormFile? file, string absoluteDirectory)
            => await SaveAsync(file, absoluteDirectory, ImageExtensions, MaxImageBytes);

        /// <summary>Payment proof (image or PDF).</summary>
        public static async Task<(string? Error, string? StoredFileName)> SaveProofAsync(
            IFormFile? file, string absoluteDirectory)
            => await SaveAsync(file, absoluteDirectory, ProofExtensions, MaxProofBytes);

        private static async Task<(string? Error, string? StoredFileName)> SaveAsync(
            IFormFile? file, string absoluteDirectory, HashSet<string> allowedExtensions, long maxBytes)
        {
            if (file == null || file.Length == 0) return (null, null); // optional upload — nothing to do

            if (file.Length > maxBytes)
                return ($"That file is too large ({file.Length / (1024 * 1024)} MB). The maximum is {maxBytes / (1024 * 1024)} MB.", null);

            var extension = Path.GetExtension(file.FileName).ToLowerInvariant();
            if (!allowedExtensions.Contains(extension))
                return ("Files of type '" + (string.IsNullOrEmpty(extension) ? "(none)" : extension) +
                        "' are not accepted. Please upload a JPG, PNG or WebP image" +
                        (allowedExtensions.Contains(".pdf") ? " (or a PDF)." : "."), null);

            Directory.CreateDirectory(absoluteDirectory);

            // Random name: original filename discarded, only the validated extension kept.
            var storedFileName = $"{Guid.NewGuid():N}{extension}";
            var path = Path.Combine(absoluteDirectory, storedFileName);

            await using var stream = new FileStream(path, FileMode.CreateNew);
            await file.CopyToAsync(stream);
            return (null, storedFileName);
        }

        /// <summary>A short unguessable token, used to prefix stored proof filenames.</summary>
        public static string ShortToken(int bytes = 6)
        {
            var raw = RandomNumberGenerator.GetBytes(bytes);
            return Convert.ToHexString(raw).ToLowerInvariant();
        }
    }
}
