using System;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using System.Reflection;

namespace Hotel
{
    public partial class ClientServicesPage : Page
    {
        private bool _isBinding; // чтобы не открывало редактор при ItemsSource = list

        public ClientServicesPage()
        {
            InitializeComponent();
            LoadGuests();
            LoadData(null, null, null);
        }

        private void LoadGuests()
        {
            using (var db = new HotelUytEntities())
            {
                var guests = db.Guest.OrderBy(g => g.FullName).ToList();
                GuestBox.ItemsSource = guests;
                GuestBox.DisplayMemberPath = "FullName";
                GuestBox.SelectedValuePath = "GuestID";
                GuestBox.SelectedIndex = -1;
            }
        }

        private void LoadData(int? guestId, DateTime? from, DateTime? to)
        {
            using (var db = new HotelUytEntities())
            {
                var guests = db.Guest.ToList();
                var stays = db.Stay.ToList();
                var services = db.Service.ToList();
                var uses = db.StayService.ToList();

                var query =
                    from u in uses
                    join st in stays on u.StayID equals st.StayID
                    join g in guests on st.GuestID equals g.GuestID
                    join s in services on u.ServiceID equals s.ServiceID
                    select new
                    {
                        u.StayServiceID,
                        u.StayID,
                        GuestID = g.GuestID,
                        GuestName = g.FullName,
                        ServiceName = s.ServiceName,
                        UnitPrice = u.UnitPrice,
                        Quantity = u.Quantity,
                        UsedAt = u.UsedAt,
                        LineTotal = u.LineTotal
                    };

                if (guestId.HasValue)
                    query = query.Where(x => x.GuestID == guestId.Value);

                if (from.HasValue && to.HasValue)
                {
                    var start = from.Value.Date;
                    var endExclusive = to.Value.Date.AddDays(1);
                    query = query.Where(x => x.UsedAt >= start && x.UsedAt < endExclusive);
                }

                var list = query.OrderByDescending(x => x.UsedAt).ToList();

                _isBinding = true;
                Grid.ItemsSource = list;
                Grid.SelectedItem = null;
                _isBinding = false;

                var total = list.Sum(x => (decimal)x.LineTotal);
                TotalText.Text = $"Итого: {total:N2}";
            }
        }

        private void Filter_Click(object sender, RoutedEventArgs e)
        {
            int? guestId = GuestBox.SelectedValue as int?;

            var from = FromDate.SelectedDate;
            var to = ToDate.SelectedDate;

            if ((from.HasValue && !to.HasValue) || (!from.HasValue && to.HasValue))
            {
                MessageBox.Show("Выберите обе даты периода или очистите обе.");
                return;
            }
            if (from.HasValue && to.HasValue && from.Value.Date > to.Value.Date)
            {
                MessageBox.Show("Начало периода не может быть позже конца.");
                return;
            }

            LoadData(guestId, from, to);
        }

        private void ShowAll_Click(object sender, RoutedEventArgs e)
        {
            GuestBox.SelectedIndex = -1;
            FromDate.SelectedDate = null;
            ToDate.SelectedDate = null;
            LoadData(null, null, null);
        }

        private void GuestName_Click(object sender, System.Windows.Input.MouseButtonEventArgs e)
        {
            // Внутри DataGridTemplateColumn DataContext = текущая строка
            if (sender is TextBlock tb && tb.DataContext != null)
            {
                var prop = tb.DataContext.GetType().GetProperty("GuestID", BindingFlags.Public | BindingFlags.Instance);
                if (prop == null) return;

                int guestId = (int)prop.GetValue(tb.DataContext);
                Nav.Go(new ClientEditPage(guestId));

                e.Handled = true; // чтобы не мешать выделению/другим событиям
            }
        }

        private void Add_Click(object sender, RoutedEventArgs e)
        {
            Nav.Go(new ServiceAddPage());
        }

        private void Delete_Click(object sender, RoutedEventArgs e)
        {
            if (Grid.SelectedItem == null)
            {
                MessageBox.Show("Выберите строку для удаления.");
                return;
            }

            var prop = Grid.SelectedItem.GetType().GetProperty("StayServiceID");
            int id = (int)prop.GetValue(Grid.SelectedItem);

            try
            {
                using (var db = new HotelUytEntities())
                {
                    var row = db.StayService.FirstOrDefault(x => x.StayServiceID == id);
                    if (row != null)
                    {
                        db.StayService.Remove(row);
                        db.SaveChanges();
                    }
                }

                // обновить текущий фильтр
                Filter_Click(null, null);
            }
            catch (Exception ex)
            {
                MessageBox.Show("Ошибка удаления: " + ex.Message);
            }
        }

        // ====== ВОТ ТА САМАЯ ФИЧА ======
        // Одинарный клик по колонке "Клиент" -> открыть редактирование клиента
        private void Grid_MouseLeftButtonUp(object sender, MouseButtonEventArgs e)
        {
            if (_isBinding) return;

            // Находим DataGridCell, по которой кликнули
            var cell = FindVisualParent<DataGridCell>(e.OriginalSource as DependencyObject);
            if (cell == null) return;

            // Интересует только колонка "Клиент" (2-я: индекс 1)
            if (cell.Column == null || cell.Column.DisplayIndex != 1) return;

            if (Grid.SelectedItem == null) return;

            var prop = Grid.SelectedItem.GetType().GetProperty("GuestID");
            if (prop == null) return;

            int guestId = (int)prop.GetValue(Grid.SelectedItem);

            Nav.Go(new ClientEditPage(guestId));
        }

        private static T FindVisualParent<T>(DependencyObject child) where T : DependencyObject
        {
            while (child != null)
            {
                if (child is T typed) return typed;
                child = VisualTreeHelper.GetParent(child);
            }
            return null;
        }
    }
}   