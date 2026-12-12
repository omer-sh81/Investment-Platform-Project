using System.Collections.Generic;
using Investment_Platform_Project.Model;
using Microsoft.Data.Sqlite;

namespace Investment_Platform_Project.ViewModel
{
    public class ManagerViewModel
    {
        private readonly DataBaseConnector _db = new DataBaseConnector();
        private readonly ChatService _chatService = new ChatService();

        public Manager GetManager(int userId, bool includeClients = true)
        {
            using var conn = _db.GetConnection();
            conn.Open();

            using var cmd = new SqliteCommand(@"
                SELECT u.User_Id, u.FName, u.LName, u.Username, u.Email, u.RegistrationDate
                FROM Users u
                WHERE u.User_Id = @id
                LIMIT 1", conn);
            cmd.Parameters.AddWithValue("@id", userId);

            using var r = cmd.ExecuteReader();
            if (!r.Read()) return null;

            var manager = new Manager(
                userId: r.GetInt32(0),
                fname: r.IsDBNull(1) ? "" : r.GetString(1),
                lname: r.IsDBNull(2) ? "" : r.GetString(2),
                username: r.IsDBNull(3) ? "" : r.GetString(3),
                email: r.IsDBNull(4) ? "" : r.GetString(4),
                registrationDate: r.IsDBNull(5) ? "" : r.GetString(5));

            if (includeClients)
                manager.ManagedClients = GetManagedClients(manager);

            return manager;
        }

        public List<Client> GetManagedClients(Manager manager)
        {
            var list = new List<Client>();
            if (manager == null) return list;

            using var conn = _db.GetConnection();
            conn.Open();

            using var cmd = new SqliteCommand(@"
                SELECT DISTINCT u.User_Id, u.FName, u.LName, u.Username, u.Email, u.RegistrationDate, c.ManagerId
                FROM Clients c
                JOIN Users u ON u.User_Id = c.UserId
                WHERE c.ManagerId = @managerId
                ORDER BY u.FName, u.LName", conn);
            cmd.Parameters.AddWithValue("@managerId", manager.Id);

            using var r = cmd.ExecuteReader();
            while (r.Read())
            {
                list.Add(new Client(
                    userId: r.GetInt32(0),
                    fname: r.IsDBNull(1) ? "" : r.GetString(1),
                    lname: r.IsDBNull(2) ? "" : r.GetString(2),
                    username: r.IsDBNull(3) ? "" : r.GetString(3),
                    email: r.IsDBNull(4) ? "" : r.GetString(4),
                    registrationDate: r.IsDBNull(5) ? "" : r.GetString(5),
                    managerId: r.IsDBNull(6) ? null : r.GetInt32(6)));
            }
            return list;
        }

        public List<ChatMessage> GetClientMessages(Manager manager, Client targetClient = null)
        {
            if (manager == null) return new List<ChatMessage>();
            if (targetClient == null) return _chatService.GetMessagesById(manager.Id, "ManagerId");
            return _chatService.GetMessagesForManagerAndClient(manager.Id, targetClient.Id);
        }

        public ChatMessage SendMessage(Manager manager, Client targetClient, string text)
        {
            if (manager == null || targetClient == null) return null;
            return _chatService.InsertMessage(targetClient.Id, manager.Id, ClientViewModel.GetDisplayName(manager, "מנהל"), text);
        }
    }
}