using Microsoft.Data.Sqlite;
using Investment_Platform_Project.Model;

namespace Investment_Platform_Project.ViewModel
{
    // מטפל באימות פרטי ההתחברות של משתמש ויוצר ישות Manager או Client מתאימה
    public class LoginViewModel
    {
        private readonly DataBaseConnector connector = new DataBaseConnector();

        public User AuthenticateUser(string username, string password)
        {
            if (string.IsNullOrEmpty(username) || string.IsNullOrEmpty(password))
                return null;

            using var connection = connector.GetConnection();
            connection.Open();
            const string query = "SELECT User_Id, FName, LName, Username, Email, Role, RegistrationDate FROM Users WHERE Username = @u AND Password = @p";

            using var command = new SqliteCommand(query, connection);
            command.Parameters.AddWithValue("@u", username);
            command.Parameters.AddWithValue("@p", password);

            using var reader = command.ExecuteReader();
            if (!reader.Read()) return null;

            int id = reader.GetInt32(0);
            string fname = reader.IsDBNull(1) ? "" : reader.GetString(1);
            string lname = reader.IsDBNull(2) ? "" : reader.GetString(2);
            string uname = reader.IsDBNull(3) ? "" : reader.GetString(3);
            string email = reader.IsDBNull(4) ? "" : reader.GetString(4);
            string role = reader.IsDBNull(5) ? "" : reader.GetString(5);
            string regDate = reader.IsDBNull(6) ? "" : reader.GetString(6);

            return role == "Manager"
                ? new Manager(id, fname, lname, uname, email, regDate)
                : new Client(id, fname, lname, uname, email, regDate);
        }
    }
}