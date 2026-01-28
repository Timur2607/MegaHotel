using Hotel;
using System.Linq;
using System.Windows;
using System.Windows.Controls;

namespace Hotel
{
    public partial class LoginWindow : Window
    {
        private readonly AuthService _auth = new AuthService();


        public LoginWindow()
        {
            InitializeComponent();
            ErrorText.Text = "";
            DevInit.EnsureAdmin();
        }

        private void Login_Click(object sender, RoutedEventArgs e)
        {
            ErrorText.Text = "";

            var login = LoginBox.Text?.Trim();
            var pass = PasswordBox.Password;

            if (string.IsNullOrWhiteSpace(login) || string.IsNullOrWhiteSpace(pass))
            {
                ErrorText.Text = "Введите логин и пароль.";
                return;
            }

            var user = _auth.TryLogin(login, pass);
            if (user == null)
            {
                ErrorText.Text = "Неверные данные или пользователь заблокирован.";
                return;
            }

            Session.CurrentUser = user;

            var shell = new ShellWindow();
            shell.Show();
            Close();
        }

        public static class DevInit
        {
            public static void EnsureAdmin()
            {
                using (var db = new HotelUytEntities())
                {
                    if (db.UserAccount.Any(u => u.Login == "admin")) return;


                    PasswordHelper.CreateHash("admin123", out var hash, out var salt);


                    db.UserAccount.Add(new UserAccount
                    {
                        Login = "admin",
                        Role = "Администратор",
                        IsBlocked = false,
                        PasswordHash = hash,
                        PasswordSalt = salt
                    });


                    db.SaveChanges();
                }


                MessageBox.Show("Создан admin / admin123");
            }
        }
    }
}