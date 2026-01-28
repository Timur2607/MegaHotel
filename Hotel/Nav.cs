using System.Windows.Controls;

namespace Hotel
{
    public static class Nav
    {
        public static Frame Frame { get; set; }
        public static void Go(Page page) => Frame?.Navigate(page);
    }
}