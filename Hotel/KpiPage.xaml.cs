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

        private static bool IsLodgingServiceName(string name)
        {
            if (string.IsNullOrWhiteSpace(name)) return false;

            
            return name.IndexOf("прож", StringComparison.OrdinalIgnoreCase) >= 0
                || name.IndexOf("ноч", StringComparison.OrdinalIgnoreCase) >= 0
                || name.IndexOf("размещ", StringComparison.OrdinalIgnoreCase) >= 0
                || name.IndexOf("room", StringComparison.OrdinalIgnoreCase) >= 0;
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

                    
                    var roomsByStay = db.StayRoom
                        .GroupBy(x => x.StayID)
                        .Select(g => new { StayID = g.Key, Rooms = g.Count() })
                        .ToList()
                        .ToDictionary(x => x.StayID, x => x.Rooms);

                    
                    var stays = db.Stay
                        .Where(s => s.CheckOutDate != null
                                 && s.CheckOutDate > periodStart
                                 && s.CheckInDate < periodEndExclusive)
                        .Select(s => new { s.StayID, s.CheckInDate, s.CheckOutDate })
                        .ToList();

                    var stayIds = stays.Select(s => s.StayID).ToList();

                    
                    var services = db.StayService
                        .Where(x => stayIds.Contains(x.StayID))
                        .Select(x => new
                        {
                            x.StayID,
                            x.UsedAt,
                            LineTotal = (decimal?)(x.LineTotal ?? (x.Quantity * x.UnitPrice)),
                            ServiceName = x.Service.ServiceName
                        })
                        .ToList();

                    
                    var lodgingTotalByStay = services
                        .Where(r => IsLodgingServiceName(r.ServiceName))
                        .GroupBy(r => r.StayID)
                        .ToDictionary(g => g.Key, g => g.Sum(r => r.LineTotal ?? 0m));

                    
                    var otherInPeriodByStay = services
                        .Where(r => !IsLodgingServiceName(r.ServiceName)
                                 && r.UsedAt.Date >= periodStart
                                 && r.UsedAt.Date < periodEndExclusive)
                        .GroupBy(r => r.StayID)
                        .ToDictionary(g => g.Key, g => g.Sum(r => r.LineTotal ?? 0m));

                    decimal revenue = 0m;
                    long soldRoomNights = 0;

                    foreach (var s in stays)
                    {
                        var checkIn = s.CheckInDate.Date;
                        var checkOut = s.CheckOutDate.Value.Date; 

                        
                        var overlapStart = checkIn > periodStart ? checkIn : periodStart;
                        var overlapEnd = checkOut < periodEndExclusive ? checkOut : periodEndExclusive;

                        int overlapNights = (overlapEnd - overlapStart).Days;
                        if (overlapNights <= 0) continue;

                        int stayNightsTotal = (checkOut - checkIn).Days;
                        if (stayNightsTotal <= 0) continue;

                        int roomsCount = roomsByStay.TryGetValue(s.StayID, out var rc) ? rc : 1;
                        long roomNights = (long)overlapNights * roomsCount;
                        soldRoomNights += roomNights;

                        
                        decimal lodgingTotal = lodgingTotalByStay.TryGetValue(s.StayID, out var lt) ? lt : 0m;
                        decimal lodgingAllocated = lodgingTotal * ((decimal)overlapNights / stayNightsTotal);

                        
                        decimal otherInPeriod = otherInPeriodByStay.TryGetValue(s.StayID, out var op) ? op : 0m;

                        revenue += (lodgingAllocated + otherInPeriod);
                    }

                   
                    decimal adr = soldRoomNights > 0 ? (revenue / soldRoomNights) : 0m;

                    
                    decimal capacityRoomNights = (decimal)totalRooms * daysInPeriod;
                    decimal occ = (capacityRoomNights > 0) ? ((decimal)soldRoomNights / capacityRoomNights) : 0m;

                   
                    AdrText.Text = soldRoomNights > 0 ? $"{adr:N2}" : "—";
                    AdrHint.Text = $"Выручка {revenue:N2} / номер-ночи {soldRoomNights:N0}";

                    OccText.Text = totalRooms > 0 ? $"{occ:P1}" : "—";
                    OccHint.Text = $"Номер-ночи {soldRoomNights:N0} / ёмкость {capacityRoomNights:N0}";

                    DetailsLeft.Text =
                        $"Период: {from:dd.MM.yyyy} – {to:dd.MM.yyyy} ({daysInPeriod} дн.)\n" +
                        $"Всего номеров: {totalRooms}\n" +
                        $"Продано номер-ночей: {soldRoomNights:N0}\n" +
                        $"Выручка (проживание пропорционально ночам + услуги по датам): {revenue:N2}";
                }
            }
            catch (Exception ex)
            {
                ShowErr("Ошибка расчёта: " + ex.Message);
            }
        }
    }
}