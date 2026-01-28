using Hotel;
using System.Linq;

namespace Hotel
{
    public class AuthService
    {
        public UserAccount TryLogin(string login, string password)
        {
            using (var db = new HotelUytEntities())
            {
                var user = db.UserAccount.FirstOrDefault(u => u.Login == login);
                if (user == null) return null;
                if (user.IsBlocked) return null;

                return PasswordHelper.Verify(password, user.PasswordSalt, user.PasswordHash)
                    ? user
                    : null;
            }
        }
    }
}