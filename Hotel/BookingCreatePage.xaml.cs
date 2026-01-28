using Hotel;
using System;
using System.Linq;
using System.Windows;
using System.Windows.Controls;

namespace Hotel
{
    public partial class BookingCreatePage : Page
    {
        public BookingCreatePage()
        {
            InitializeComponent();
            LoadGuests();
        }

        private void LoadGuests()
        {
            using (var db = new HotelUytEntities())
            {
                GuestBox.ItemsSource = db.Guest
                    .OrderBy(g => g.FullName)
                    .ToList();
            }

            GuestBox.DisplayMemberPath = "FullName";
            GuestBox.SelectedValuePath = "GuestID";
        }

        private void Save_Click(object sender, RoutedEventArgs e)
        {
            if (GuestBox.SelectedValue == null || InDate.SelectedDate == null || OutDate.SelectedDate == null)
            {
                MessageBox.Show("Заполните клиента и даты.");
                return;
            }

            var inD = InDate.SelectedDate.Value.Date;
            var outD = OutDate.SelectedDate.Value.Date;

            if (inD >= outD)
            {
                MessageBox.Show("Дата выезда должна быть позже даты заезда.");
                return;
            }

            try
            {
                using (var db = new HotelUytEntities())
                {
                    var stay = new Stay
                    {
                        GuestID = (int)GuestBox.SelectedValue,
                        CheckInDate = inD,
                        CheckOutDate = outD
                    };

                    db.Stay.Add(stay);
                    db.SaveChanges();

                    // (опционально) можно добавить StayPaymentSummary = 0, если требуется
                }

                Nav.Go(new BookingsPage());
            }
            catch (Exception ex)
            {
                MessageBox.Show("Ошибка создания: " + ex.Message);
            }
        }

        private void Back_Click(object sender, RoutedEventArgs e) => Nav.Go(new BookingsPage());
    }
}