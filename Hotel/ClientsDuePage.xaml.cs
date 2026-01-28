using Hotel;
using System.Linq;
using System.Windows.Controls;

namespace Hotel
{
    public partial class ClientsDuePage : Page
    {
        public ClientsDuePage()
        {
            InitializeComponent();
            using (var db = new HotelUytEntities())
            {
                var data =
                from s in db.Stay
                join g in db.Guest on s.GuestID equals g.GuestID
                join p in db.StayPaymentSummary on s.StayID equals p.StayID into pay
                from p in pay.DefaultIfEmpty()
                orderby s.StayID descending
                select new ClientDueRow
                {
                    GuestID = g.GuestID,
                    FullName = g.FullName,
                    CheckInDate = s.CheckInDate,
                    CheckOutDate = s.CheckOutDate,
                    AmountDue = (p == null ? 0 : (p.AmountDue ?? 0)),
                    AmountPaid = (p == null ? 0 : (p.AmountPaid ?? 0)),
                    Balance = (p == null ? 0 : ((p.AmountDue ?? 0) - (p.AmountPaid ?? 0)))
                };

                Grid.ItemsSource = data.ToList();
            }
        }   

            private void Grid_MouseDoubleClick(object sender, System.Windows.Input.MouseButtonEventArgs e)
            {
            if (Grid.SelectedItem is ClientDueRow row)
                NavigationService?.Navigate(new ClientEditPage(row.GuestID));
            }
    }
    
}
