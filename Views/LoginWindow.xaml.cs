using System.Windows;
using Investment_Platform_Project.ViewModel;
using Investment_Platform_Project.Model;

namespace Investment_Platform_Project.Views
{
    public partial class LoginWindow : Window
    {
        private LoginViewModel viewModel = new LoginViewModel();

        public LoginWindow()
        {
            InitializeComponent();
        }

        private void LoginButton_Click(object sender, RoutedEventArgs e)
        {
            string username = UsernameBox.Text;
            string password = UserPasswordBox.Password;

            User loggedInUser = viewModel.AuthenticateUser(username, password);

            if (loggedInUser != null)
            {
                ErrorTextBlock.Text = "";
                MessageBox.Show($"התחברת בהצלחה!  {loggedInUser.FName}", "התחברות");
                if (loggedInUser is Manager)
                {
                    ManagerWindow managerWindow = new ManagerWindow();
                    managerWindow.Show();
                }
                else
                {
                    ClientWindow clientWindow = new ClientWindow(loggedInUser); // <-- השינוי כאן!
                    clientWindow.Show();
                }
                this.Close();
            }
            else
            {
                ErrorTextBlock.Text = "שם משתמש או סיסמה שגויים.";
            }
        }

        private void ShowRegisterWin(object sender, RoutedEventArgs e)
        {
            RegisterWindow registerWindow = new RegisterWindow();
            registerWindow.Show();
            this.Close();
        }
    }
}