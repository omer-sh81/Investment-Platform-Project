// Model\User.cs
namespace Investment_Platform_Project.Model
{
    public abstract class User : BaseEntity
    {
        public string FName { get; set; }
        public string LName { get; set; }
        public string Username { get; set; }
        public string Email { get; set; }
        public string Role { get; set; }
        public string RegistrationDate { get; set; }

        protected User() { }

        protected User(int id, string fname, string lname, string username, string email, string role, string date)
            : base(id)
        {
            FName = fname;
            LName = lname;
            Username = username;
            Email = email;
            Role = role;
            RegistrationDate = date;
        }

        public string FullName => $"{FName} {LName}".Trim();
    }
}