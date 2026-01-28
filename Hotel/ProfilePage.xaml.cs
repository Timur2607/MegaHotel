using Hotel;
using System.Linq;
using System.Windows;
using System.Windows.Controls;

namespace Hotel
{
    public partial class ProfilePage : Page
    {
        public ProfilePage()
        {
            InitializeComponent();
            LoginBox.Text = Session.CurrentUser.Login;
            RoleBox.Text = Session.CurrentUser.Role;

            HideAllMessages();
        }

        private void HideAllMessages()
        {
            MsgPanel.Visibility = Visibility.Collapsed;
            ErrPanel.Visibility = Visibility.Collapsed;
            MsgText.Text = "";
            ErrText.Text = "";
        }

        private void ShowOk(string text)
        {
            HideAllMessages();
            MsgText.Text = text;
            MsgPanel.Visibility = Visibility.Visible;
        }

        private void ShowErr(string text)
        {
            HideAllMessages();
            ErrText.Text = text;
            ErrPanel.Visibility = Visibility.Visible;
        }

        private void ChangePassword_Click(object sender, RoutedEventArgs e)
        {
            HideAllMessages();

            var newPass = NewPass.Password;
            if (string.IsNullOrWhiteSpace(newPass))
            {
                ShowErr("Введите новый пароль.");
                return;
            }

            using (var db = new HotelUytEntities())
            {
                var u = db.UserAccount.First(x => x.UserId == Session.CurrentUser.UserId);

                PasswordHelper.CreateHash(newPass, out var hash, out var salt);
                u.PasswordHash = hash;
                u.PasswordSalt = salt;

                db.SaveChanges();
            }

            NewPass.Password = "";
            ShowOk("Пароль успешно обновлён.");
        }

        private void Clear_Click(object sender, RoutedEventArgs e)
        {
            NewPass.Password = "";
            HideAllMessages();
        }
    }
}