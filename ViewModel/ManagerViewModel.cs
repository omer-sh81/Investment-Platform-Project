using System.Collections.Generic;
using Investment_Platform_Project.Model;
using Microsoft.Data.Sqlite;

namespace Investment_Platform_Project.ViewModel
{
    // ViewModel המנהל את ישות Manager ובונה מופעי Manager ו-Client מלאים מתוך מסד הנתונים
    public class ManagerViewModel
    {
        private readonly DataBaseConnector _db = new DataBaseConnector();
        private readonly ChatService _chatService = new ChatService();

        // חילוץ מזהה משתמש/מנהל מתוך אובייקט ההקשר שהועבר לחלון
        public int? ExtractManagerId(object ctxObj)
        {
            if (ctxObj == null) return null;
            if (ctxObj is int i && i > 0) return i;
            if (ctxObj is User u) return u.Id;

            foreach (string prop in new[] { "Id", "UserId", "User_Id", "ManagerId" })
                if (int.TryParse(ctxObj.GetType().GetProperty(prop)?.GetValue(ctxObj)?.ToString(), out int id) && id > 0)
                    return id;

            return null;
        }

        // שליפת ישות Manager מלאה מה-DB כולל פרטי Users, מזהה Managers ורשימת הלקוחות המנוהלים
        public Manager GetManager(int userOrManagerId, bool includeClients = true)
        {
            using var conn = _db.GetConnection();
            conn.Open();

            using var cmd = new SqliteCommand(@"
                SELECT u.User_Id, u.FName, u.LName, u.Username, u.Email, u.RegistrationDate,
                       COALESCE(m.ManagerId, u.User_Id)
                FROM Users u
                LEFT JOIN Managers m ON m.UserId = u.User_Id
                WHERE u.User_Id = @id OR m.ManagerId = @id
                ORDER BY CASE WHEN u.User_Id = @id THEN 0 ELSE 1 END
                LIMIT 1", conn);
            cmd.Parameters.AddWithValue("@id", userOrManagerId);

            using var r = cmd.ExecuteReader();
            if (!r.Read()) return null;

            var manager = new Manager(
                userId: r.GetInt32(0),
                fname: r.IsDBNull(1) ? "" : r.GetString(1),
                lname: r.IsDBNull(2) ? "" : r.GetString(2),
                username: r.IsDBNull(3) ? "" : r.GetString(3),
                email: r.IsDBNull(4) ? "" : r.GetString(4),
                registrationDate: r.IsDBNull(5) ? "" : r.GetString(5),
                managerRecordId: r.GetInt32(6));

            if (includeClients)
                manager.ManagedClients = GetManagedClients(manager);

            return manager;
        }

        // שליפת כל ישויות Client המשויכות למנהל (כולל User_Id ו-ClientRecordId)
        public List<Client> GetManagedClients(Manager manager)
        {
            var list = new List<Client>();
            if (manager == null) return list;

            using var conn = _db.GetConnection();
            conn.Open();

            using var cmd = new SqliteCommand(@"
                SELECT DISTINCT u.User_Id, u.FName, u.LName, u.Username, u.Email, u.RegistrationDate,
                                c.ClientId, c.ManagerId
                FROM Clients c
                JOIN Users u ON u.User_Id = c.UserId
                LEFT JOIN Managers m ON m.ManagerId = c.ManagerId
                WHERE c.ManagerId = @mId OR c.ManagerId = @rawId OR m.UserId = @rawId
                ORDER BY u.FName, u.LName", conn);
            cmd.Parameters.AddWithValue("@mId", manager.ManagerRecordId);
            cmd.Parameters.AddWithValue("@rawId", manager.Id);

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
                    managerId: r.IsDBNull(7) ? null : r.GetInt32(7),
                    clientRecordId: r.GetInt32(6)));
            }
            return list;
        }

        // שליפת הודעות הצ'אט של ישות המנהל מול ישות לקוח ספציפית
        public List<ChatMessage> GetClientMessages(Manager manager, Client targetClient = null)
        {
            if (manager == null) return new List<ChatMessage>();
            if (targetClient == null)
                return _chatService.GetMessagesByManager(manager.ManagerRecordId);

            int cId = targetClient.ClientRecordId > 0 ? targetClient.ClientRecordId : targetClient.Id;
            return _chatService.GetMessagesForManagerAndClient(manager.ManagerRecordId, cId);
        }

        // שליחת הודעה חדשה מישות Manager אל ישות Client
        public ChatMessage SendMessage(Manager manager, Client targetClient, string text)
        {
            if (manager == null || targetClient == null) return null;
            int cId = targetClient.ClientRecordId > 0 ? targetClient.ClientRecordId : targetClient.Id;
            string sender = ClientViewModel.GetDisplayName(manager, "מנהל");
            return _chatService.InsertMessage(cId, manager.ManagerRecordId, sender, text);
        }
    }
}