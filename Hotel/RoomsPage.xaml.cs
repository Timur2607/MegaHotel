using Hotel;
using System.Linq;
using System.Windows.Controls;

namespace Hotel
{
    public partial class RoomsPage : Page
    {
        public RoomsPage()
        {
            InitializeComponent();
            LoadData();
        }

        private void LoadData()
        {
            using (var db = new HotelUytEntities())
            {
                var snaps = db.RoomStatusSnapshot.ToList();
                var latest = snaps
                    .GroupBy(s => s.RoomID)
                    .Select(g => g.OrderByDescending(x => x.SnapshotDate).First())
                    .ToList();

                var data =
                    from r in db.Room.ToList()
                    join f in db.Floor.ToList() on r.FloorID equals f.FloorID
                    join c in db.RoomCategory.ToList() on r.RoomCategoryID equals c.RoomCategoryID
                    join ls in latest on r.RoomID equals ls.RoomID into L
                    from ls in L.DefaultIfEmpty()
                    join st in db.RoomStatus.ToList() on (ls == null ? 0 : ls.RoomStatusID) equals st.RoomStatusID into ST
                    from st in ST.DefaultIfEmpty()
                    orderby f.FloorNo, r.RoomNumber
                    select new
                    {
                        f.FloorNo,
                        r.RoomNumber,
                        c.CategoryName,
                        StatusName = st == null ? "—" : st.StatusName,
                        SnapshotDate = ls == null ? (System.DateTime?)null : ls.SnapshotDate
                    };

                Grid.ItemsSource = data.ToList();
            }
        }

        private void Refresh_Click(object sender, System.Windows.RoutedEventArgs e) => LoadData();
    }
}