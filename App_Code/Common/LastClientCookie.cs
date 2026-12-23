using System;
using System.Web;

namespace MSI.Web.MSINet.Common
{
    /// <summary>
    /// Remembers, per browser, the client a user last switched to, so WebTrax can put them back there
    /// when they log in again or when their session is rebuilt.
    ///
    /// The cookie is only a hint. The caller must still check the client against the list the user
    /// is allowed to see, so editing the cookie cannot open a client the user has no membership in.
    /// The user name is stored with it so a second person using the same browser does not inherit it.
    /// </summary>
    public static class LastClientCookie
    {
        private const string CookieName = "wtLastClient";
        private const int DaysToKeep = 180;

        public static void Save(HttpContext context, int clientId)
        {
            if (context == null || !context.User.Identity.IsAuthenticated)
            {
                return;
            }

            HttpCookie cookie = new HttpCookie(CookieName);
            cookie.Value = HttpUtility.UrlEncode(UserKey(context)) + "|" + clientId.ToString();
            cookie.Expires = DateTime.Now.AddDays(DaysToKeep);
            cookie.HttpOnly = true;
            cookie.Path = "/";
            context.Response.Cookies.Set(cookie);
        }

        /// <summary>The remembered client id for the signed-in user, or -1 when there is none.</summary>
        public static int Read(HttpContext context)
        {
            try
            {
                if (context == null || !context.User.Identity.IsAuthenticated)
                {
                    return -1;
                }

                HttpCookie cookie = context.Request.Cookies[CookieName];
                if (cookie == null || string.IsNullOrEmpty(cookie.Value))
                {
                    return -1;
                }

                int bar = cookie.Value.LastIndexOf('|');
                if (bar <= 0)
                {
                    return -1;
                }

                string user = HttpUtility.UrlDecode(cookie.Value.Substring(0, bar));
                if (!string.Equals(user, UserKey(context), StringComparison.Ordinal))
                {
                    return -1;   // remembered for a different login
                }

                int clientId;
                if (int.TryParse(cookie.Value.Substring(bar + 1), out clientId))
                {
                    return clientId;
                }
            }
            catch (Exception)
            {
                // A cookie that cannot be read just means nothing is remembered.
            }
            return -1;
        }

        private static string UserKey(HttpContext context)
        {
            return context.User.Identity.Name.Trim().ToLowerInvariant();
        }
    }
}
