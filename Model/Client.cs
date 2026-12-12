// Model\Client.cs
using System.Collections.Generic;

namespace Investment_Platform_Project.Model
{
    public class Client : User
    {
        public int ClientRecordId { get; set; } // מזהה רשומה בטבלת Clients (לצורך הצ'אט)
        public List<Portfolio> Portfolios { get; set; } = new List<Portfolio>();

        public Client() { }

        public Client(int userId, string fname, string lname, string username, string email, string registrationDate = "", int? managerId = null, int clientRecordId = 0)
            : base(userId, fname, lname, username, email, "Client", registrationDate, managerId)
        {
            ClientRecordId = clientRecordId;
        }
    }
}