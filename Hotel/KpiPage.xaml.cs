using System;
using System.Collections.Generic;
using System.Linq;
using System.Windows;
using System.Windows.Controls;

namespace Hotel
{
    public partial class KpiPage : Page
    {
        public KpiPage()
        {
            InitializeComponent();
            HideErr();

            // дефолт: текущий месяц
            var now = DateTime.Today;
            FromDate.SelectedDate = new DateTime(now.Year, now.Month, 1);
            ToDate.SelectedDate = new DateTime(now.Year, now.Month, DateTime.DaysInMonth(now.Year, now.Month));

            AdrText.Text = "—";
            OccText.Text = "—";
            AdrHint.Text = "";
            OccHint.Text = "";
            DetailsLeft.Text = "Выберите период и нажмите «Рассчитать».";
        }

        private void ShowErr(string s)
        {
            ErrText.Text = s;
            ErrPanel.Visibility = Visibility.Visible;
        }

        private void HideErr()
        {
            ErrText.Text = "";
            ErrPanel.Visibility = Visibility.Collapsed;
        }

        private void Calc_Click(object sender, RoutedEventArgs e)
        {
            HideErr();

            if (FromDate.SelectedDate == null || ToDate.SelectedDate == null)
            {
                ShowErr("Выберите начало и конец периода.");
                return;
            }

            var from = FromDate.SelectedDate.Value.Date;
            var to = ToDate.SelectedDate.Value.Date;
            if (from > to)
            {
                ShowErr("Начало периода не может быть позже конца.");
                return;
            }

            // период для ночей: [from, to+1)
            var periodStart = from;
            var periodEndExclusive = to.AddDays(1);

            int daysInPeriod = (periodEndExclusive - periodStart).Days;
            if (daysInPeriod <= 0)
            {
                ShowErr("Некорректный период.");
                return;
            }

            try
            {
                using (var db = new HotelUytEntities())
                {
                    int totalRooms = db.Room.Count();

                    // Кол-во комнат по Stay (если нет StayRoom, считаем как 1)
                    var roomsByStay = db.StayRoom
                        .GroupBy(x => x.StayID)
                        .Select(g => new { StayID = g.Key, Rooms = g.Count() })
                        .ToList()
                        .ToDictionary(x => x.StayID, x => x.Rooms);

                    // Суммы к оплате по Stay
                    var payByStay = db.StayPaymentSummary
    .Select(p => new { p.StayID, p.AmountDue })
    .ToList()
    .ToDictionary(x => x.StayID, x => x.AmountDue ?? 0m);

                    var stays = db.Stay
    .Where(s => s.CheckOutDate != null
             && s.CheckOutDate > periodStart
             && s.CheckInDate < periodEndExclusive)
    .Select(s => new { s.StayID, s.CheckInDate, s.CheckOutDate })
    .ToList();

                    decimal revenue = 0m;
                    long soldRoomNights = 0;

                    foreach (var s in stays)
                    {
                        var checkIn = s.CheckInDate.Date;
                        var checkOut = s.CheckOutDate.Value.Date; // <-- важно // выезд как конец (не включаем)

                        // пересечение ночей
                        var overlapStart = checkIn > periodStart ? checkIn : periodStart;
                        var overlapEnd = checkOut < periodEndExclusive ? checkOut : periodEndExclusive;

                        int overlapNights = (overlapEnd - overlapStart).Days;
                        if (overlapNights <= 0) continue;

                        int stayNightsTotal = (checkOut - checkIn).Days;
                        if (stayNightsTotal <= 0) continue;

                        int roomsCount = roomsByStay.TryGetValue(s.StayID, out var rc) ? rc : 1;
                        long roomNights = (long)overlapNights * roomsCount;
                        soldRoomNights += roomNights;

                        decimal amountDue = payByStay.TryGetValue(s.StayID, out var due) ? due : 0m;
                        decimal allocated = amountDue * ((decimal)overlapNights / stayNightsTotal);
                        revenue += allocated;
                    }

                    // ADR = revenue / sold room nights
                    decimal adr = soldRoomNights > 0 ? (revenue / soldRoomNights) : 0m;

                    // Occupancy = sold room nights / (rooms * days)
                    decimal capacityRoomNights = (decimal)totalRooms * daysInPeriod;
                    decimal occ = (capacityRoomNights > 0) ? ((decimal)soldRoomNights / capacityRoomNights) : 0m;

                    // UI
                    AdrText.Text = soldRoomNights > 0 ? $"{adr:N2}" : "—";
                    AdrHint.Text = $"Выручка {revenue:N2} / номер-ночи {soldRoomNights:N0}";

                    OccText.Text = totalRooms > 0 ? $"{occ:P1}" : "—";
                    OccHint.Text = $"Номер-ночи {soldRoomNights:N0} / ёмкость {capacityRoomNights:N0}";

                    DetailsLeft.Text =
                        $"Период: {from:dd.MM.yyyy} – {to:dd.MM.yyyy} ({daysInPeriod} дн.)\n" +
                        $"Всего номеров: {totalRooms}\n" +
                        $"Продано номер-ночей: {soldRoomNights:N0}\n" +
                        $"Выручка (пропорционально ночам): {revenue:N2}";
                }
            }
            catch (Exception ex)
            {
                ShowErr("Ошибка расчёта: " + ex.Message);
            }
        }
    }
}