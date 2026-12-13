namespace DeFirdausPortal.Models
{
    /// <summary>
    /// The ONE student form used for both creating and editing a student, whoever is
    /// signed in (Admin, Proprietor or Secretary). It replaces the three near-identical
    /// forms that used to live under Admin, Secretary and Users — those had drifted
    /// apart (different class lists, different fields, a photo only on one of them).
    /// </summary>
    public class StudentFormModel
    {
        public int      Id           { get; set; }
        public string   FirstName    { get; set; } = "";
        public string   MiddleName   { get; set; } = "";
        public string   LastName     { get; set; } = "";
        public string   Gender       { get; set; } = "";
        public DateTime DateOfBirth  { get; set; } = DateTime.Today.AddYears(-10);
        public string   ClassName    { get; set; } = "";
        public string   Section      { get; set; } = "A";

        /// <summary>SS arm (Science/Arts/Commercial); only relevant for SS 1–3 classes.</summary>
        public string   Arm          { get; set; } = "";
        public string   Session      { get; set; } = "";
        public string   PhoneNumber  { get; set; } = "";
        public string   Religion     { get; set; } = "";
        public string   Address      { get; set; } = "";
        public string   ParentName   { get; set; } = "";
        public string   ParentPhone  { get; set; } = "";

        /// <summary>Login email. Optional on create — blank means "build one from the admission number".</summary>
        public string   Email        { get; set; } = "";

        /// <summary>
        /// The password the office sets for the student. Required on create unless the
        /// office deliberately leaves it blank (then a short memorable one is generated
        /// and shown once). Optional on edit — blank means "leave the current password".
        /// </summary>
        public string?  Password        { get; set; }
        public string?  ConfirmPassword { get; set; }

        public bool     IsEdit => Id > 0;

        public static StudentFormModel FromStudent(Student s) => new()
        {
            Id          = s.Id,
            FirstName   = s.FirstName,
            MiddleName  = s.MiddleName,
            LastName    = s.LastName,
            Gender      = s.Gender,
            DateOfBirth = s.DateOfBirth,
            ClassName   = s.ClassName,
            Section     = s.Section,
            Arm         = s.Arm,
            Session     = s.Session,
            PhoneNumber = s.PhoneNumber,
            Religion    = s.Religion,
            Address     = s.Address,
            ParentName  = s.ParentName,
            ParentPhone = s.ParentPhone
        };
    }
}
