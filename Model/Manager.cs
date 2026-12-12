// Model\Manager.cs
using System.Collections.Generic;

namespace Investment_Platform_Project.Model
{
    public class Manager : User
    {
        public int ManagerRecordId { get; set; } // מזהה רשומה בטבלת Managers (לצורך הצ'אט)
        public List<Client> ManagedClients { get; set; } = new List<Client>();

        public Manager() { }

        public Manager(int userId, string fname, string lname, string username, string email, string registrationDate = "", int managerRecordId = 0)
            : base(userId, fname, lname, username, email, "Manager", registrationDate)
        {
            ManagerRecordId = managerRecordId;
        }
    }
}