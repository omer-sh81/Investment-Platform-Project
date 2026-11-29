using System;
using System.Collections.Generic;

namespace Investment_Platform_Project.ViewModel
{
    public class RegisterViewModel
    {
        private DataBaseConnector connector = new DataBaseConnector();

        public string RegisterNewUser(string fname, string lname, string username, string email, string password, string role)
        {
            // בדיקה שכל השדות מלאים כולל התפקיד (role)
            if (string.IsNullOrEmpty(fname) || string.IsNullOrEmpty(lname) ||
                string.IsNullOrEmpty(username) || string.IsNullOrEmpty(email) ||
                string.IsNullOrEmpty(password) || string.IsNullOrEmpty(role))
            {
                return "נא למלא את כל השדות ולבחור תפקיד.";
            }

            string checkQuery = "SELECT COUNT(*) FROM Users WHERE Username = @u";
            Dictionary<string, object> checkParams = new Dictionary<string, object>();
            checkParams.Add("@u", username);

            int count = Convert.ToInt32(connector.ExecuteScalar(checkQuery, checkParams));
            if (count > 0)
            {
                return "שם המשתמש כבר קיים במערכת.";
            }

            string insertQuery = "INSERT INTO Users (FName, LName, Username, Email, Password, Role) VALUES (@f, @l, @u, @e, @p, @r)";
            Dictionary<string, object> insertParams = new Dictionary<string, object>();
            insertParams.Add("@f", fname);
            insertParams.Add("@l", lname);
            insertParams.Add("@u", username);
            insertParams.Add("@e", email);
            insertParams.Add("@p", password);
            insertParams.Add("@r", role);

            connector.ExecuteNonQuery(insertQuery, insertParams);

            return "";
        }
    }
}