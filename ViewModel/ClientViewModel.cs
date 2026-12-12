using System.Collections.Generic;
using Investment_Platform_Project.Model;
using Microsoft.Data.Sqlite;

namespace Investment_Platform_Project.ViewModel
{
    // ViewModel המנהל את ישות Client ובונה מופעי Client מלאים מתוך מסד הנתונים
    public class ClientViewModel
    {
        private readonly DataBaseConnector _db = new DataBaseConnector();
        private readonly PortfolioViewModel _portfolioVm = new PortfolioViewModel();
        private readonly ChatService _chatService = new ChatService();

        // שליפת ישות Client מלאה מה-DB כולל פרטי Users, מזהי Clients והתיקים שלה
        public Client GetClient(int userOrClientId, bool includePortfolios = true)
        {
            using var conn = _db.GetConnection();
            conn.Open();

            using var cmd = new SqliteCommand(@"
                SELECT u.User_Id, u.FName, u.LName, u.Username, u.Email, u.RegistrationDate,
                       COALESCE(c.ClientId, u.User_Id), c.ManagerId
                FROM Users u
                LEFT JOIN Clients c ON c.UserId = u.User_Id
                WHERE u.User_Id = @id OR c.ClientId = @id
                ORDER BY CASE WHEN u.User_Id = @id THEN 0 ELSE 1 END
                LIMIT 1", conn);
            cmd.Parameters.AddWithValue("@id", userOrClientId);

            using var r = cmd.ExecuteReader();
            if (!r.Read()) return null;

            int userId = r.GetInt32(0);
            var client = new Client(
                userId: userId,
                fname: r.IsDBNull(1) ? "" : r.GetString(1),
                lname: r.IsDBNull(2) ? "" : r.GetString(2),
                username: r.IsDBNull(3) ? "" : r.GetString(3),
                email: r.IsDBNull(4) ? "" : r.GetString(4),
                registrationDate: r.IsDBNull(5) ? "" : r.GetString(5),
                managerId: r.IsDBNull(7) ? null : r.GetInt32(7),
                clientRecordId: r.GetInt32(6));

            if (includePortfolios)
                client.Portfolios = _portfolioVm.GetUserPortfolios(userId);

            return client;
        }

        // שליפת תיקי ההשקעות של הלקוח
        public List<Portfolio> GetPortfolios(int userId) =>
            _portfolioVm.GetUserPortfolios(userId);

        // בניית סיכום לתיק השקעות נבחר
        public PortfolioSummaryResult BuildPortfolioSummary(int portfolioId, string fallbackName = "תיק השקעות") =>
            _portfolioVm.BuildPortfolioSummary(portfolioId, fallbackName);

        // שליפת הודעות הצ'אט של ישות הלקוח
        public List<ChatMessage> GetMessages(Client client)
        {
            if (client == null) return new List<ChatMessage>();
            int cId = client.ClientRecordId > 0 ? client.ClientRecordId : client.Id;
            return _chatService.GetMessagesByClient(cId);
        }

        // שליחת הודעה חדשה מתוך ישות הלקוח
        public ChatMessage SendMessage(Client client, string text)
        {
            if (client == null) return null;
            int cId = client.ClientRecordId > 0 ? client.ClientRecordId : client.Id;
            string sender = GetDisplayName(client);
            return _chatService.InsertMessage(cId, client.ManagerId ?? 0, sender, text);
        }

        public static string GetDisplayName(User user, string defaultLabel = "לקוח")
        {
            if (user == null) return defaultLabel;
            if (!string.IsNullOrWhiteSpace(user.FullName)) return user.FullName;
            if (!string.IsNullOrWhiteSpace(user.Username)) return user.Username.Trim();
            return defaultLabel;
        }
    }
}