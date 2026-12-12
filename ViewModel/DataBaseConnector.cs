using System.Collections.Generic;
using System.IO;
using Microsoft.Data.Sqlite;

namespace Investment_Platform_Project.ViewModel
{
    public class DataBaseConnector
    {
        private readonly string _connectionString =
            $"Data Source={Path.Combine(System.AppContext.BaseDirectory, "Data", "Investment Project DataBase Updated.db")};";

        public void ExecuteNonQuery(string query, Dictionary<string, object> parameters)
        {
            using var connection = new SqliteConnection(_connectionString);
            connection.Open();
            using var command = new SqliteCommand(query, connection);
            foreach (var param in parameters)
                command.Parameters.AddWithValue(param.Key, param.Value);
            command.ExecuteNonQuery();
        }

        public object ExecuteScalar(string query, Dictionary<string, object> parameters)
        {
            using var connection = new SqliteConnection(_connectionString);
            connection.Open();
            using var command = new SqliteCommand(query, connection);
            foreach (var param in parameters)
                command.Parameters.AddWithValue(param.Key, param.Value);
            return command.ExecuteScalar();
        }

        public SqliteConnection GetConnection() => new SqliteConnection(_connectionString);
    }
}