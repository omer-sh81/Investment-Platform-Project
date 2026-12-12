using Microsoft.Data.Sqlite;
using System.Collections.Generic;

namespace Investment_Platform_Project.ViewModel
{
    // שכבת הגישה למסד הנתונים SQLite — מספקת חיבורים והרצת שאילתות פרמטריות
    public class DataBaseConnector
    {
        // מחרוזת החיבור לקובץ מסד הנתונים המקומי
        private string connectionString = @"Data Source=C:\Users\Kobi Shemer\Documents\Investment Project DB\Investment Project DataBase Updated.db;";

        // הרצת שאילתות שינוי נתונים (INSERT / UPDATE / DELETE)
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

        // הרצת שאילתה שמחזירה ערך בודד (כגון COUNT או מזהה שנוצר)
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

        // יצירת אובייקט חיבור חדש לשימוש בשאילתות קריאה מורכבות
        public SqliteConnection GetConnection()
        {
            return new SqliteConnection(connectionString);
        }
    }
}