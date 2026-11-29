using System.Collections.Generic;

namespace Investment_Platform_Project.Model
{
    public abstract class User
    {
        public int Id { get; set; }
        public string FName { get; set; }
        public string LName { get; set; }
        public string Username { get; set; }
        public string Email { get; set; }
        public string Role { get; set; }
        public string RegistrationDate { get; set; }

        public static User CreateFromDatabase(int id, string fname, string lname, string username, string email, string role, string date)
        {
            User newUser;

            if (role == "Manager")
            {
                newUser = new Manager();
            }
            else
            {
                newUser = new Client();
            }

            newUser.Id = id;
            newUser.FName = fname;
            newUser.LName = lname;
            newUser.Username = username;
            newUser.Email = email;
            newUser.Role = role;
            newUser.RegistrationDate = date;

            return newUser;
        }
    }
}