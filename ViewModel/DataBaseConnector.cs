using Microsoft.Data.Sqlite;
using System.Collections.Generic;

namespace Investment_Platform_Project.ViewModel
{
    public class DataBaseConnector
    {

        private string connectionString = @"Data Source=C:\Users\Kobi Shemer\Documents\Investment Project DB\Investment Project DataBase Updated.db;";

        public void ExecuteNonQuery(string query, Dictionary<string, object> parameters)
        {
            using (SqliteConnection connection = new SqliteConnection(connectionString))
            {
                connection.Open();
                using (SqliteCommand command = new SqliteCommand(query, connection))
                {
                    foreach (KeyValuePair<string, object> param in parameters)
                    {
                        command.Parameters.AddWithValue(param.Key, param.Value);
                    }
                    command.ExecuteNonQuery();
                }
            }
        }

        public object ExecuteScalar(string query, Dictionary<string, object> parameters)
        {
            using (SqliteConnection connection = new SqliteConnection(connectionString))
            {
                connection.Open();
                using (SqliteCommand command = new SqliteCommand(query, connection))
                {
                    foreach (KeyValuePair<string, object> param in parameters)
                    {
                        command.Parameters.AddWithValue(param.Key, param.Value);
                    }
                    return command.ExecuteScalar();
                }
            }
        }

        public SqliteConnection GetConnection()
        {
            return new SqliteConnection(connectionString);
        }
    }
}