using System;
using System.Linq;
using System.Windows;
using System.Windows.Controls;

namespace Hotel
{
    public partial class BookingsPage : Page
    {
        public BookingsPage()
        {
            InitializeComponent();
            LoadAll();
        }

        private void ShowError(string s)
        {
            MsgText.Text = s;
            MsgPanel.Visibility = Visibility.Visible;
        }

        private void HideError()
        {
            MsgText.Text = "";
            MsgPanel.Visibility = Visibility.Collapsed;
        }

        private void LoadAll() => LoadBookings(null, null);

        private void LoadBookings(DateTime? from, DateTime? to)
        {
            HideError();

            using (var db = new HotelUytEntities())
            {
                // 1) Забираем данные ПРОСТО
                var stays = db.Stay.ToList();
                var cats = db.RoomCategory.ToList()
                    .ToDictionary(c => c.RoomCategoryID, c => c.CategoryName);

                // 2) Фильтр по периоду — в памяти (без DbFunctions)
                if (from.HasValue && to.HasValue)
                {
                    var start = from.Value.Date;
                    var endExclusive = to.Value.Date.AddDays(1);

                    stays = stays
                        .Where(s => s.CheckInDate < endExclusive
                                 && (s.CheckOutDate ?? s.CheckInDate.AddDays(1)) > start)
                        .ToList();
                }

                // 3) Проекция для грида
                var data = stays
                    .OrderByDescending(s => s.StayID)
                    .Select(s => new
                    {
                        BookingNo = s.StayID,
                        CheckInDate = s.CheckInDate,
                        CategoryName = cats.TryGetValue(s.RoomCategoryKey, out var name) ? name : "—"
                    })
                    .ToList();

                Grid.ItemsSource = data;
            }
        }

        private void Filter_Click(object sender, RoutedEventArgs e)
        {
            HideError();

            if (FromDate.SelectedDate == null || ToDate.SelectedDate == null)
            {
                ShowError("Выберите начало и конец периода.");
                return;
            }

            var from = FromDate.SelectedDate.Value.Date;
            var to = ToDate.SelectedDate.Value.Date;

            if (from > to)
            {
                ShowError("Начало периода не может быть позже конца.");
                return;
            }

            LoadBookings(from, to);
        }

        private void ShowAll_Click(object sender, RoutedEventArgs e)
        {
            FromDate.SelectedDate = null;
            ToDate.SelectedDate = null;
            LoadAll();
        }

        private void Create_Click(object sender, RoutedEventArgs e)
        {
            Nav.Go(new BookingCreatePage());
        }

        private void Delete_Click(object sender, RoutedEventArgs e)
        {
            HideError();

            if (Grid.SelectedItem == null)
            {
                ShowError("Выберите бронирование для удаления.");
                return;
            }

            // Достаём StayID из анонимного объекта через reflection (самый простой способ)
            var stayIdProp = Grid.SelectedItem.GetType().GetProperty("BookingNo");
            int stayId = (int)stayIdProp.GetValue(Grid.SelectedItem);

            try
            {
                using (var db = new HotelUytEntities())
                {
                    // ВАЖНО: RemoveRange у тебя нет — удаляем через foreach
                    foreach (var x in db.StayRoom.Where(x => x.StayID == stayId).ToList())
                        db.StayRoom.Remove(x);

                    foreach (var x in db.StayPaymentSummary.Where(x => x.StayID == stayId).ToList())
                        db.StayPaymentSummary.Remove(x);

                    var stay = db.Stay.FirstOrDefault(x => x.StayID == stayId);
                    if (stay != null)
                        db.Stay.Remove(stay);

                    db.SaveChanges();
                }

                LoadAll();
            }
            catch (Exception ex)
            {
                ShowError("Ошибка удаления: " + ex.Message);
            }
        }
    }
}