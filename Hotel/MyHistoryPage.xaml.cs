using System;
using System.Collections.Generic;
using System.Linq;
using System.Windows;
using System.Windows.Controls;

namespace Hotel
{
    public partial class MyHistoryPage : Page
    {
        public MyHistoryPage()
        {
            InitializeComponent();


            if (!Session.IsClient)
            {
                HintText.Text = "Эта страница доступна для роли 'Клиент'.";
                BookingsGrid.ItemsSource = new List<object>();
                ServicesGrid.ItemsSource = new List<object>();
                TotalText.Text = "";
                return;
            }



            int? guestId = GetCurrentGuestIdSafe();
            if (!guestId.HasValue)
            {
                HintText.Text = "Для вашего аккаунта не указан клиент (Guest). Обратитесь к администратору.";
                BookingsGrid.ItemsSource = new List<object>();
                ServicesGrid.ItemsSource = new List<object>();
                TotalText.Text = "";
                return;
            }

            LoadBookings(guestId.Value);
            LoadServices(guestId.Value);
        }


        private int? GetCurrentGuestIdSafe()
        {
            try
            {
                var prop = Session.CurrentUser.GetType().GetProperty("GuestID");
                if (prop == null) return null;
                return prop.GetValue(Session.CurrentUser) as int?;
            }
            catch
            {
                return null;
            }
        }

        private void LoadBookings(int guestId)
        {
            using (var db = new HotelUytEntities())
            {
                var stays = db.Stay.Where(s => s.GuestID == guestId)
                    .OrderByDescending(s => s.StayID)
                    .ToList();

                var cats = db.RoomCategory.ToList()
                    .ToDictionary(c => c.RoomCategoryID, c => c.CategoryName);

                var rooms = db.Room.ToList()
                    .ToDictionary(r => r.RoomID, r => r.RoomNumber);

                var stayRooms = db.StayRoom.ToList();

                var data = stays.Select(s =>
                {
                    var roomNums = stayRooms
                        .Where(sr => sr.StayID == s.StayID)
                        .Select(sr => rooms.TryGetValue(sr.RoomID, out var num) ? num.ToString() : null)
                        .Where(x => !string.IsNullOrWhiteSpace(x))
                        .Distinct()
                        .OrderBy(x => x)
                        .ToList();

                    return new
                    {
                        s.StayID,
                        s.CheckInDate,
                        CheckOutDate = (DateTime?)s.CheckOutDate,
                        CategoryName = cats.TryGetValue(s.RoomCategoryKey, out var name) ? name : "—",
                        Rooms = roomNums.Count == 0 ? "—" : string.Join(", ", roomNums)
                    };
                }).ToList();

                BookingsGrid.ItemsSource = data;
            }
        }

        private void LoadServices(int guestId)
        {
            using (var db = new HotelUytEntities())
            {
                var stays = db.Stay.Where(s => s.GuestID == guestId).Select(s => s.StayID).ToList();

                var services = db.Service.ToList()
                    .ToDictionary(s => s.ServiceID, s => s.ServiceName);

                var list = db.StayService
                    .Where(x => stays.Contains(x.StayID))
                    .ToList()
                    .Select(x => new
                    {
                        x.StayID,
                        ServiceName = services.TryGetValue(x.ServiceID, out var n) ? n : "—",
                        x.Quantity,
                        x.UnitPrice,
                        x.UsedAt,
                        x.LineTotal
                    })
                    .OrderByDescending(x => x.UsedAt)
                    .ToList();

                ServicesGrid.ItemsSource = list;
                var total = list.Sum(x => (decimal)x.LineTotal);
                TotalText.Text = $"Итого по услугам: {total:N2}";
            }
        }   
    }
}
