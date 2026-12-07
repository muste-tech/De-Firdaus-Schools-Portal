namespace DeFirdausPortal.Models
{
    /// <summary>
    /// A class a teacher is assigned to. A teacher can be assigned to more than one class;
    /// <see cref="Teacher.AssignedClass"/> remains the "form class" (class teacher of record).
    /// </summary>
    public class TeacherClass
    {
        public int      Id         { get; set; }
        public int      TeacherId  { get; set; }
        public string   ClassName  { get; set; } = string.Empty;
        public DateTime AssignedAt { get; set; } = DateTime.UtcNow;

        public Teacher? Teacher { get; set; }
    }
}
