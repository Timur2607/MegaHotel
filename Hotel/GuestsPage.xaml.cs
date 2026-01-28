using Hotel;
using System;
using System.Linq;
using System.Windows.Controls;

namespace Hotel
{
    public partial class GuestsPage : Page
    {
        private object[] _all;

        public GuestsPage()
        {
            InitializeComponent();
            LoadData();
        }

        private void LoadData()
        {
            using (var db = new HotelUytEntities())
            {
                // Показ по заселениям (Stay) + суммы из StayPaymentSummary
                var data =
                    from s in db.Stay
                    join g in db.Guest on s.GuestID equals g.GuestID
                    join p in db.StayPaymentSummary on s.StayID equals p.StayID into pay
                    from p in pay.DefaultIfEmpty()
                    orderby s.StayID descending
                    select new
                    {
                        g.FullName,
                        s.CheckInDate,
                        s.CheckOutDate,
                        AmountDue = (decimal?)(p.AmountDue ?? 0),
                        AmountPaid = (decimal?)(p.AmountPaid ?? 0),
                        Balance = (decimal?)((p.AmountDue ?? 0) - (p.AmountPaid ?? 0))
                    };

                _all = data.ToList<object>().ToArray();
                ApplyFilter();
            }
        }

        private void ApplyFilter()
        {
            var s = (SearchBox.Text ?? "").Trim().ToLower();
            var filtered = string.IsNullOrWhiteSpace(s)
                ? _all
                : _all.Where(x => x.ToString().ToLower().Contains(s)).ToArray();

            Grid.ItemsSource = filtered;
        }

        private void SearchBox_TextChanged(object sender, TextChangedEventArgs e) => ApplyFilter();
        private void Refresh_Click(object sender, System.Windows.RoutedEventArgs e) => LoadData();
    }
}