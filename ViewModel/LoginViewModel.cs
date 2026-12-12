using Microsoft.Data.Sqlite;
using Investment_Platform_Project.Model;

namespace Investment_Platform_Project.ViewModel
{
    // מטפל באימות פרטי ההתחברות של משתמש מול טבלת Users
    public class LoginViewModel
    {
        private DataBaseConnector connector = new DataBaseConnector();

        // בודק שם משתמש וסיסמה ומחזיר מופע User מתאים (Client או Manager), או null אם נכשל
        public User AuthenticateUser(string username, string password)
        {
            if (string.IsNullOrEmpty(username) || string.IsNullOrEmpty(password))
                return null;

            using (SqliteConnection connection = connector.GetConnection())
            {
                connection.Open();
                string query = "SELECT User_Id, FName, LName, Username, Email, Role, RegistrationDate FROM Users WHERE Username = @u AND Password = @p";

                using (SqliteCommand command = new SqliteCommand(query, connection))
                {
                    command.Parameters.AddWithValue("@u", username);
                    command.Parameters.AddWithValue("@p", password);

                    using (SqliteDataReader reader = command.ExecuteReader())
                    {
                        if (reader.Read())
                        {
                            return User.CreateFromDatabase(
                                reader.GetInt32(0),
                                reader.GetString(1),
                                reader.GetString(2),
                                reader.GetString(3),
                                reader.GetString(4),
                                reader.GetString(5),
                                reader.GetString(6)
                            );
                        }
                    }
                }
            }

            return null;
        }
    }
}