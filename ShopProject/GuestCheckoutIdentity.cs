using System;
using System.Linq;
using System.Security.Cryptography;

namespace ShopProject
{
    // Orders.UserID is required by the existing database. This internal record
    // represents anonymous purchases only and is never permitted to sign in.
    internal static class GuestCheckoutIdentity
    {
        internal const string ReservedLogin = "__guest_checkout__";

        internal static bool IsReservedLogin(string login)
        {
            return string.Equals(login, ReservedLogin, StringComparison.OrdinalIgnoreCase);
        }

        // Call within the checkout transaction.
        internal static int GetOrCreate(BuildShopDBEntities db)
        {
            var account = db.Users.FirstOrDefault(u => u.Login == ReservedLogin);
            if (account != null)
            {
                if (account.Roles == null || account.Roles.RoleName != "Гость")
                    throw new InvalidOperationException("Служебное имя гостя уже занято.");
                return account.UserID;
            }

            var role = db.Roles.FirstOrDefault(r => r.RoleName == "Гость");
            if (role == null)
            {
                role = new Roles { RoleName = "Гость" };
                db.Roles.Add(role);
                db.SaveChanges();
            }

            account = new Users
            {
                Login = ReservedLogin,
                LastName = "Гость",
                FirstName = "Без регистрации",
                RoleID = role.RoleID
            };
            account.PasswordHash = RandomBytes(32);
            account.PasswordSalt = RandomBytes(16);
            db.Users.Add(account);
            db.SaveChanges();
            return account.UserID;
        }

        private static byte[] RandomBytes(int length)
        {
            var bytes = new byte[length];
            using (var random = RandomNumberGenerator.Create())
                random.GetBytes(bytes);
            return bytes;
        }
    }
}
