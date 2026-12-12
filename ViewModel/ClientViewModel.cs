// ViewModel\ClientViewModel.cs
using System.Collections.Generic;
using Investment_Platform_Project.Model;
using Microsoft.Data.Sqlite;

namespace Investment_Platform_Project.ViewModel
{
    public class ClientViewModel
    {
        private readonly DataBaseConnector _db = new DataBaseConnector();
        private readonly PortfolioViewModel _portfolioVm = new PortfolioViewModel();
        private readonly ChatService _chatService = new ChatService();

        public Client GetClient(int userId, bool includePortfolios = true)
        {
            using var conn = _db.GetConnection();
            conn.Open();

            using var cmd = new SqliteCommand(@"
                SELECT u.User_Id, u.FName, u.LName, u.Username, u.Email, u.RegistrationDate, c.ManagerId
                FROM Users u
                LEFT JOIN Clients c ON c.UserId = u.User_Id
                WHERE u.User_Id = @id
                LIMIT 1", conn);
            cmd.Parameters.AddWithValue("@id", userId);

            using var r = cmd.ExecuteReader();
            if (!r.Read()) return null;

            var client = new Client(
                userId: r.GetInt32(0),
                fname: r.IsDBNull(1) ? "" : r.GetString(1),
                lname: r.IsDBNull(2) ? "" : r.GetString(2),
                username: r.IsDBNull(3) ? "" : r.GetString(3),
                email: r.IsDBNull(4) ? "" : r.GetString(4),
                registrationDate: r.IsDBNull(5) ? "" : r.GetString(5),
                managerId: r.IsDBNull(6) ? null : r.GetInt32(6));

            if (includePortfolios)
                client.Portfolios = _portfolioVm.GetUserPortfolios(userId);

            return client;
        }

        public List<Portfolio> GetPortfolios(int userId) =>
            _portfolioVm.GetUserPortfolios(userId);

        public PortfolioSummaryResult BuildPortfolioSummary(int portfolioId, string fallbackName = "תיק השקעות") =>
            _portfolioVm.BuildPortfolioSummary(portfolioId, fallbackName);

        public List<ChatMessage> GetMessages(Client client) =>
            client == null ? new List<ChatMessage>() : _chatService.GetMessagesById(client.Id,"ClientId");

        public ChatMessage SendMessage(Client client, string text) =>
            client == null ? null : _chatService.InsertMessage(client.Id, client.ManagerId ?? 0, GetDisplayName(client), text);

        public static string GetDisplayName(User user, string defaultLabel = "לקוח")
        {
            if (user == null) return defaultLabel;
            if (!string.IsNullOrWhiteSpace(user.FullName)) return user.FullName;
            if (!string.IsNullOrWhiteSpace(user.Username)) return user.Username.Trim();
            return defaultLabel;
        }
    }
}