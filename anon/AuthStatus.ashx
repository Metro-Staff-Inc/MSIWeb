<%@ WebHandler Language="C#" Class="AuthStatusHandler" %>

using System;
using System.Globalization;
using System.Web;
using System.Web.Security;

// Tells the page whether the browser's WebTrax login is still valid, and for how many more seconds.
// Used by the "you have been logged out" notice (script registered in Controls/MastHead.ascx.cs).
//
// It lives in /anon so it answers even after the login has expired (a page under /auth would redirect).
// Asking must NOT keep the login alive: ASP.NET renews a sliding login on any request, so this handler
// reads the ORIGINAL cookie from the request header and throws away any renewed cookie before replying.
// It does not use session state, so it does not extend the session either.
public class AuthStatusHandler : IHttpHandler
{
    public void ProcessRequest(HttpContext context)
    {
        bool authenticated = false;
        int secondsLeft = 0;

        try
        {
            string encrypted = ReadRawCookie(context.Request.Headers["Cookie"], FormsAuthentication.FormsCookieName);
            if (!string.IsNullOrEmpty(encrypted))
            {
                FormsAuthenticationTicket ticket = FormsAuthentication.Decrypt(encrypted);
                if (ticket != null && !ticket.Expired)
                {
                    authenticated = true;
                    secondsLeft = (int)Math.Max(0, (ticket.Expiration - DateTime.Now).TotalSeconds);
                }
            }
        }
        catch (Exception)
        {
            // A cookie that cannot be read is the same as not being logged in.
            authenticated = false;
        }

        // Drop the renewed login cookie, if ASP.NET queued one, so that checking never extends the login.
        context.Response.Cookies.Remove(FormsAuthentication.FormsCookieName);

        context.Response.ContentType = "application/json";
        context.Response.Cache.SetCacheability(HttpCacheability.NoCache);
        context.Response.Cache.SetNoStore();
        context.Response.Write("{\"authenticated\":" + (authenticated ? "true" : "false")
            + ",\"secondsLeft\":" + secondsLeft.ToString(CultureInfo.InvariantCulture) + "}");
    }

    // The value of one cookie from the raw "Cookie:" header (Request.Cookies can already hold the renewed one).
    private static string ReadRawCookie(string header, string name)
    {
        if (string.IsNullOrEmpty(header))
        {
            return null;
        }

        foreach (string part in header.Split(';'))
        {
            string pair = part.Trim();
            int equals = pair.IndexOf('=');
            if (equals > 0 && pair.Substring(0, equals).Equals(name, StringComparison.OrdinalIgnoreCase))
            {
                return pair.Substring(equals + 1);
            }
        }
        return null;
    }

    public bool IsReusable { get { return true; } }
}
