using Hotel;
using System.Collections.Generic;
using System.Linq;
using System.Windows;
using System.Windows.Controls;

namespace Hotel
{
    public partial class UsersPage : Page
    {
        private List<UserAccount> _all;

        public UsersPage()
        {
            InitializeComponent();

            if (!Session.IsAdmin)
            {
                MessageBox.Show("Доступ запрещён.");
                Nav.Go(new HomePage());
                return;
            }

            LoadUsers();
        }

        private void LoadUsers()
        {
            using (var db = new HotelUytEntities())
            {
                _all = db.UserAccount.OrderBy(u => u.UserId).ToList();
            }
            ApplyFilter();
        }

        private void ApplyFilter()
        {
            IEnumerable<UserAccount> q = _all;

            var s = SearchBox.Text?.Trim();
            if (!string.IsNullOrWhiteSpace(s))
                q = q.Where(u => u.Login != null && u.Login.ToLower().Contains(s.ToLower()));

            if (OnlyBlockedBox.IsChecked == true)
                q = q.Where(u => u.IsBlocked);

            UsersGrid.ItemsSource = q.ToList();
        }

        private UserAccount SelectedUser => UsersGrid.SelectedItem as UserAccount;

        private void SearchBox_TextChanged(object sender, TextChangedEventArgs e) => ApplyFilter();

        private void OnlyBlockedBox_Changed(object sender, RoutedEventArgs e) => ApplyFilter();

        private void Add_Click(object sender, RoutedEventArgs e) =>
            Nav.Go(new UserEditPage(UserEditMode.Create, null));

        private void Edit_Click(object sender, RoutedEventArgs e)
        {
            var u = SelectedUser;
            if (u == null) { MessageBox.Show("Выберите пользователя."); return; }
            Nav.Go(new UserEditPage(UserEditMode.Edit, u.UserId));
        }

        private void ToggleBlock_Click(object sender, RoutedEventArgs e)
        {
            var u = SelectedUser;
            if (u == null) { MessageBox.Show("Выберите пользователя."); return; }

            using (var db = new HotelUytEntities())
            {
                var entity = db.UserAccount.First(x => x.UserId == u.UserId);
                entity.IsBlocked = !entity.IsBlocked;
                db.SaveChanges();
            }

            LoadUsers();
        }
    }
}