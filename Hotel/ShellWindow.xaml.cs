using System.Windows;

namespace Hotel
{
    public partial class ShellWindow : Window
    {
        public ShellWindow()
        {
            InitializeComponent();

            Nav.Frame = MainFrame;

            UserText.Text = $"{Session.CurrentUser.Login} · {Session.CurrentUser.Role}";
            UsersBtn.Visibility = Session.IsAdmin ? Visibility.Visible : Visibility.Collapsed;

            Nav.Go(new HomePage());
        }

        private void Home_Click(object sender, RoutedEventArgs e) => Nav.Go(new HomePage());
        private void Profile_Click(object sender, RoutedEventArgs e) => Nav.Go(new ProfilePage());

        // Новые пункты меню по документам
        private void Bookings_Click(object sender, RoutedEventArgs e) => Nav.Go(new BookingsPage());
        private void Clients_Click(object sender, RoutedEventArgs e) => Nav.Go(new ClientsDuePage());
        private void Kpi_Click(object sender, RoutedEventArgs e) => Nav.Go(new KpiPage());
        private void Services_Click(object sender, RoutedEventArgs e) => Nav.Go(new ClientServicesPage());

        // Админка
        private void Users_Click(object sender, RoutedEventArgs e)
        {
            if (!Session.IsAdmin) return;
            Nav.Go(new UsersPage());
        }

        private void Logout_Click(object sender, RoutedEventArgs e)
        {
            Session.CurrentUser = null;
            new LoginWindow().Show();
            Close();
        }
    }
}