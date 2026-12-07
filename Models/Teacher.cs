namespace DeFirdausPortal.Models
{
    /// <summary>A member of teaching staff.</summary>
    public class Teacher
    {
        public int      Id            { get; set; }
        public string   UserId        { get; set; } = string.Empty;
        public string   StaffNo       { get; set; } = string.Empty;
        public string   FirstName     { get; set; } = string.Empty;
        public string   LastName      { get; set; } = string.Empty;
        public string   MiddleName    { get; set; } = string.Empty;
        public string   Gender        { get; set; } = string.Empty;
        public string   Department    { get; set; } = string.Empty;
        public string   Designation   { get; set; } = string.Empty;
        public string   PhoneNumber   { get; set; } = string.Empty;
        public string   Address       { get; set; } = string.Empty;
        public DateTime DateJoined    { get; set; }
        public bool     IsActive      { get; set; } = true;

        /// <summary>The "form class" this teacher is class teacher of. Legacy single-class link.</summary>
        public string?  AssignedClass { get; set; }

        public string? Subjects { get; set; }

        public ApplicationUser?          User     { get; set; }
        public ICollection<Salary>       Salaries { get; set; } = new List<Salary>();
        public ICollection<TeacherClass> Classes  { get; set; } = new List<TeacherClass>();
    }
}
