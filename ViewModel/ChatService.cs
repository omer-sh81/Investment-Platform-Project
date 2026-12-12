using System;
using System.Collections.Generic;
using System.Globalization;
using Investment_Platform_Project.Model;
using Microsoft.Data.Sqlite;

namespace Investment_Platform_Project.ViewModel
{
    public class ChatService
    {
        private readonly DataBaseConnector _db = new DataBaseConnector();

        private SqliteConnection OpenConn()
        {
            var conn = _db.GetConnection();
            conn.Open();
            using var pragma = new SqliteCommand("PRAGMA busy_timeout = 3000;", conn);
            pragma.ExecuteNonQuery();
            return conn;
        }

        private static string FormatTime(string raw)
        {
            if (DateTime.TryParse(raw, CultureInfo.InvariantCulture, DateTimeStyles.None, out var dt))
            {
                return dt.ToString("HH:mm");
            }

            return raw;
        }

        public List<ChatMessage> GetMessagesById(int id, string column)
        {
            using var conn = OpenConn();
            using var cmd = new SqliteCommand(@$"
        SELECT Id, ClientId, ManagerId, Sender, MessageText, SentAt
        FROM ChatMessages
        WHERE {column} = @id
        ORDER BY Id ASC", conn);
            cmd.Parameters.AddWithValue("@id", id);
            return ReadAll(cmd);
        }

        public List<ChatMessage> GetMessagesForManagerAndClient(int managerId, int clientId)
        {
            using var conn = OpenConn();
            using var cmd = new SqliteCommand(@"
                SELECT Id, ClientId, ManagerId, Sender, MessageText, SentAt
                FROM ChatMessages
                WHERE ClientId = @cId AND (ManagerId = @mId OR ManagerId = 0)
                ORDER BY Id ASC", conn);
            cmd.Parameters.AddWithValue("@cId", clientId);
            cmd.Parameters.AddWithValue("@mId", managerId);
            return ReadAll(cmd);
        }

        public ChatMessage InsertMessage(int clientId, int managerId, string senderName, string text)
        {
            string clean = text.Trim();
            string nowDisplay = DateTime.Now.ToString("HH:mm");
            string nowDb = DateTime.Now.ToString("yyyy-MM-dd HH:mm");

            using var conn = OpenConn();
            using var cmd = new SqliteCommand(@"
                INSERT INTO ChatMessages (ClientId, ManagerId, Sender, MessageText, SentAt)
                VALUES (@cId, @mId, @sender, @txt, @sentAt);
                SELECT last_insert_rowid();", conn);
            cmd.Parameters.AddWithValue("@cId", clientId);
            cmd.Parameters.AddWithValue("@mId", managerId);
            cmd.Parameters.AddWithValue("@sender", senderName);
            cmd.Parameters.AddWithValue("@txt", clean);
            cmd.Parameters.AddWithValue("@sentAt", nowDb);

            long id = (long)(cmd.ExecuteScalar() ?? 0L);
            return new ChatMessage
            {
                Id = (int)id,
                ClientId = clientId,
                ManagerId = managerId,
                Sender = senderName,
                Text = clean,
                Time = nowDisplay
            };
        }

        private static List<ChatMessage> ReadAll(SqliteCommand cmd)
        {
            var list = new List<ChatMessage>();
            using var r = cmd.ExecuteReader();
            while (r.Read())
            {
                list.Add(new ChatMessage
                {
                    Id = r.GetInt32(0),
                    ClientId = r.GetInt32(1),
                    ManagerId = r.IsDBNull(2) ? 0 : r.GetInt32(2),
                    Sender = r.GetString(3),
                    Text = r.GetString(4),
                    Time = FormatTime(r.GetString(5))
                });
            }
            return list;
        }
    }
}