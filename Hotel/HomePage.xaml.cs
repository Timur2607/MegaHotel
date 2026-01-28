using Hotel;
using System.Windows.Controls;

namespace Hotel
{
    public partial class HomePage : Page
    {
        public HomePage()
        {
            InitializeComponent();
            HelloText.Text = $"Здравствуйте, {Session.CurrentUser.Login}!";

            HintText.Text = Session.IsAdmin
                ? "Откройте раздел «Пользователи», чтобы добавить/изменить пользователей и снять блокировку."
                : "Используйте раздел «Профиль» для просмотра данных и смены пароля.";
        }
    }
}