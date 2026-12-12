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
        public int? ManagerId { get; set; }

        protected User() { }

        protected User(int id, string fname, string lname, string username, string email, string role, string date, int? managerId = null)
            : base(id)
        {
            FName = fname;
            LName = lname;
            Username = username;
            Email = email;
            Role = role;
            RegistrationDate = date;
            ManagerId = managerId;
        }

        // שם תצוגה מלא של המשתמש
        public string FullName => $"{FName} {LName}".Trim();

        public static User CreateFromDatabase(int id, string fname, string lname, string username, string email, string role, string date)
        {
            return role == "Manager"
                ? new Manager(id, fname, lname, username, email, date)
                : new Client(id, fname, lname, username, email, date);
        }
    }
}