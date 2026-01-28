using System;
using System.Linq;
using System.Windows;
using System.Windows.Controls;

namespace Hotel
{
    public partial class ClientEditPage : Page
    {
        private readonly int _guestId;

        public ClientEditPage(int guestId)
        {
            InitializeComponent();
            _guestId = guestId;
            LoadGuest();
        }

        private void LoadGuest()
        {
            using (var db = new HotelUytEntities())
            {
                var g = db.Guest.FirstOrDefault(x => x.GuestID == _guestId);
                if (g == null)
                {
                    MessageBox.Show("Клиент не найден.");
                    Nav.Go(new ClientServicesPage());
                    return;
                }

                SubText.Text = $"ID клиента: {_guestId}";
                NameBox.Text = g.FullName;
                 
            }
        }

        private void Save_Click(object sender, RoutedEventArgs e)
        {
            if (string.IsNullOrWhiteSpace(NameBox.Text))
            {
                MessageBox.Show("ФИО не может быть пустым.");
                return;
            }

            try
            {
                using (var db = new HotelUytEntities())
                {
                    var g = db.Guest.First(x => x.GuestID == _guestId);
                    g.FullName = NameBox.Text.Trim();
                    
                    db.SaveChanges();
                }

                MessageBox.Show("Сохранено.");
                Nav.Go(new ClientServicesPage());
            }
            catch (Exception ex)
            {
                MessageBox.Show("Ошибка сохранения: " + ex.Message);
            }
        }

        private void Back_Click(object sender, RoutedEventArgs e) => Nav.Go(new ClientServicesPage());
    }
}