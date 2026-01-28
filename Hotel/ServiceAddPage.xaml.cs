using System;
using System.Globalization;
using System.Linq;
using System.Windows;
using System.Windows.Controls;

namespace Hotel
{
    public partial class ServiceAddPage : Page
    {
        public ServiceAddPage()
        {
            InitializeComponent();
            UsedAtPicker.SelectedDate = DateTime.Today;

            using (var db = new HotelUytEntities())
            {
                GuestBox.ItemsSource = db.Guest.OrderBy(x => x.FullName).ToList();
                ServiceBox.ItemsSource = db.Service.Where(s => s.IsActive).OrderBy(s => s.ServiceName).ToList();
            }
        }

        private void GuestBox_SelectionChanged(object sender, SelectionChangedEventArgs e)
        {
            if (GuestBox.SelectedValue == null)
            {
                StayBox.ItemsSource = null;
                return;
            }

            int guestId = (int)GuestBox.SelectedValue;

            using (var db = new HotelUytEntities())
            {
                // берём заселения гостя
                var stays = db.Stay
                    .Where(s => s.GuestID == guestId)
                    .OrderByDescending(s => s.CheckInDate)
                    .ToList()
                    .Select(s => new
                    {
                        s.StayID,
                        Caption = $"#{s.StayID} · {s.CheckInDate:dd.MM.yyyy} – {(s.CheckOutDate.HasValue ? s.CheckOutDate.Value.ToString("dd.MM.yyyy") : "—")}"
                    })
                    .ToList();

                StayBox.ItemsSource = stays;
                StayBox.DisplayMemberPath = "Caption";
                StayBox.SelectedValuePath = "StayID";
                StayBox.SelectedIndex = stays.Count > 0 ? 0 : -1;
            }
        }

        private void ServiceBox_SelectionChanged(object sender, SelectionChangedEventArgs e)
        {
            var service = ServiceBox.SelectedItem as Service;
            if (service == null)
            {
                PriceHint.Text = "";
                return;
            }

            PriceHint.Text = $"Цена: {service.Price:N2} за {service.Unit}";
        }

        private void Save_Click(object sender, RoutedEventArgs e)
        {
            if (GuestBox.SelectedValue == null || StayBox.SelectedValue == null || ServiceBox.SelectedValue == null)
            {
                MessageBox.Show("Выберите клиента, заселение и услугу.");
                return;
            }

            if (!decimal.TryParse(QtyBox.Text.Replace(',', '.'),
                NumberStyles.Any, CultureInfo.InvariantCulture, out var qty) || qty <= 0)
            {
                MessageBox.Show("Количество должно быть числом больше 0.");
                return;
            }

            if (UsedAtPicker.SelectedDate == null)
            {
                MessageBox.Show("Выберите дату оказания услуги.");
                return;
            }

            int stayId = (int)StayBox.SelectedValue;
            int serviceId = (int)ServiceBox.SelectedValue;

            try
            {
                using (var db = new HotelUytEntities())
                {
                    var service = db.Service.First(s => s.ServiceID == serviceId);

                    var row = new StayService
                    {
                        StayID = stayId,
                        ServiceID = serviceId,
                        Quantity = qty,
                        UnitPrice = service.Price,
                        UsedAt = UsedAtPicker.SelectedDate.Value
                    };

                    db.StayService.Add(row);
                    db.SaveChanges();
                }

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