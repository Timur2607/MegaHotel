using Hotel;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Interop;

namespace Hotel
{
    public enum UserEditMode { Create, Edit }

    public partial class UserEditPage : Page
    {
        private readonly UserEditMode _mode;
        private readonly int? _userId;

        public UserEditPage(UserEditMode mode, int? userId)
        {
            InitializeComponent();

            if (!Session.IsAdmin)
            {
                MessageBox.Show("Доступ запрещён.");
                Nav.Go(new HomePage());
                return;
            }

            _mode = mode;
            _userId = userId;

            RoleBox.ItemsSource = new[] { "Администратор", "Менеджер" };
            RoleBox.SelectedIndex = 1;

            if (_mode == UserEditMode.Create)
            {
                TitleText.Text = "Добавление пользователя";
            }
            else
            {
                TitleText.Text = "Редактирование пользователя";
                LoadUser();
            }
        }

        private void LoadUser()
        {
            using (var db = new HotelUytEntities())
            {
                var u = db.UserAccount.First(x => x.UserId == _userId.Value);

                LoginBox.Text = u.Login;
                RoleBox.SelectedItem = u.Role;
                BlockedBox.IsChecked = u.IsBlocked;
            }
        }

        private void Save_Click(object sender, RoutedEventArgs e)
        {
            Msg.Text = "";

            var login = LoginBox.Text?.Trim();
            var role = RoleBox.SelectedItem as string;
            var blocked = BlockedBox.IsChecked == true;
            var password = PasswordBox.Password;

            if (string.IsNullOrWhiteSpace(login))
            {
                Msg.Text = "Логин обязателен.";
                return;
            }

            using (var db = new HotelUytEntities())
            {
                if (_mode == UserEditMode.Create)
                {
                    if (string.IsNullOrWhiteSpace(password))
                    {
                        Msg.Text = "При создании нужен пароль.";
                        return;
                    }

                    if (db.UserAccount.Any(x => x.Login == login))
                    {
                        Msg.Text = "Такой логин уже существует.";
                        return;
                    }

                    PasswordHelper.CreateHash(password, out var hash, out var salt);

                    db.UserAccount.Add(new UserAccount
                    {
                        Login = login,
                        Role = role,
                        IsBlocked = blocked,
                        PasswordHash = hash,
                        PasswordSalt = salt
                    });
                }
                else
                {
                    var u = db.UserAccount.First(x => x.UserId == _userId.Value);

                    // (опционально) запрет редактирования самого себя по роли:
                    // if (u.UserId == Session.CurrentUser.UserId) ...

                    u.Login = login;
                    u.Role = role;
                    u.IsBlocked = blocked;

                    // смена пароля только если ввели
                    if (!string.IsNullOrWhiteSpace(password))
                    {
                        PasswordHelper.CreateHash(password, out var hash, out var salt);
                        u.PasswordHash = hash;
                        u.PasswordSalt = salt;
                    }
                }

                db.SaveChanges();
            }

            Nav.Go(new UsersPage());
        }

        private void Back_Click(object sender, RoutedEventArgs e)
        {
            Nav.Go(new UsersPage());
        }
    }
}