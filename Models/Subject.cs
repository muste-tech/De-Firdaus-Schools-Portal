using System.ComponentModel.DataAnnotations;

namespace DeFirdausPortal.Models
{
    /// <summary>
    /// A subject the school teaches, seeded from the curriculum files into the database.
    ///
    /// A subject row is the offer for one class. <see cref="Name"/> + <see cref="ClassName"/> is
    /// unique, so "Mathematics" exists once per class rather than once per school.
    /// </summary>
    public class Subject
    {
        public int    Id { get; set; }

        /// <summary>Subject name, e.g. "Mathematics".</summary>
        [Required]
        [StringLength(120)]
        public string Name { get; set; } = string.Empty;

        /// <summary>The class that offers this subject, e.g. "JSS 2".</summary>
        [Required]
        [StringLength(40)]
        public string ClassName { get; set; } = string.Empty;

        /// <summary>Login id of the teacher who handles this subject, if any.</summary>
        [StringLength(450)]
        public string TeacherUserId { get; set; } = string.Empty;

        public bool IsActive { get; set; } = true;
    }
}
