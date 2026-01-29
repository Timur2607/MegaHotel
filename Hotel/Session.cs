using Hotel;

namespace Hotel
{
    public static class Session
    {
        public static UserAccount CurrentUser { get; set; }

        public static bool IsAdmin =>
            CurrentUser != null && CurrentUser.Role == "Администратор";

        public static bool IsClient =>
            CurrentUser != null && CurrentUser.Role == "Клиент";
    }
}