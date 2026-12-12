using System;
using System.Collections.Generic;

namespace Investment_Platform_Project.ViewModel
{
    // מטפל בוולידציה ורישום משתמש חדש למסד הנתונים
    public class RegisterViewModel
    {
        private DataBaseConnector connector = new DataBaseConnector();

        // מבצע בדיקת תקינות שדות, בודק כפילות שם משתמש ושומר רשומה חדשה; מחזיר מחרוזת ריקה בהצלחה או הודעת שגיאה
        public string RegisterNewUser(string fname, string lname, string username, string email, string password, string role)
        {
            if (string.IsNullOrEmpty(fname) || string.IsNullOrEmpty(lname) ||
                string.IsNullOrEmpty(username) || string.IsNullOrEmpty(email) ||
                string.IsNullOrEmpty(password) || string.IsNullOrEmpty(role))
            {
                return "נא למלא את כל השדות ולבחור תפקיד.";
            }

            string checkQuery = "SELECT COUNT(*) FROM Users WHERE Username = @u";
            var checkParams = new Dictionary<string, object> { { "@u", username } };

            int count = Convert.ToInt32(connector.ExecuteScalar(checkQuery, checkParams));
            if (count > 0)
            {
                return "שם המשתמש כבר קיים במערכת.";
            }

            string insertQuery = "INSERT INTO Users (FName, LName, Username, Email, Password, Role) VALUES (@f, @l, @u, @e, @p, @r)";
            var insertParams = new Dictionary<string, object>
            {
                { "@f", fname },
                { "@l", lname },
                { "@u", username },
                { "@e", email },
                { "@p", password },
                { "@r", role }
            };

            connector.ExecuteNonQuery(insertQuery, insertParams);
            return "";
        }
    }
}