// Model\Manager.cs
using System.Collections.Generic;

namespace Investment_Platform_Project.Model
{
    public class Manager : User
    {
        public List<Client> ManagedClients { get; set; } = new List<Client>();

        public Manager() { }

        public Manager(int userId, string fname, string lname, string username, string email,
            string registrationDate = "")
            : base(userId, fname, lname, username, email, "Manager", registrationDate)
        {
        }
    }
}