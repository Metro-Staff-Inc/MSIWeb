using System;
using System.Collections.Generic;
using System.Configuration;
using System.IO;
using System.Net;
using System.Net.Mail;
using System.Net.Mime;
using System.Text;

namespace MSI.Web.MSINet.Common
{
    /// <summary>
    /// Simple text/binary attachment spec for MailService.
    /// Provide either TextContent (encoded UTF-8) or Bytes.
    /// </summary>
    public class MailAttachment
    {
        public string FileName;
        public string TextContent;
        public byte[] Bytes;
        public string MediaType; // optional; defaults to application/octet-stream
    }

    /// <summary>
    /// Central outbound email sender. ALL application email goes through Resend
    /// (SMTP relay). Configure via Web.config &lt;appSettings&gt;:
    ///   ResendApiKey (required) - used as the SMTP password; SMTP username is "resend"
    ///   ResendFrom   (required) - default From, e.g. noreply@msistaff.com  (must be a Resend-verified domain)
    ///   ResendHost   (optional) - defaults to smtp.resend.com
    ///   ResendPort   (optional) - defaults to 587 (STARTTLS)
    /// </summary>
    public static class MailService
    {
        static MailService()
        {
            // App targets .NET 4.0 but runs on the 4.8 runtime; force TLS 1.2 (Resend requires it).
            try { ServicePointManager.SecurityProtocol = (SecurityProtocolType)3072; }
            catch { /* older runtime without TLS 1.2 - nothing we can do in code */ }
        }

        private static string Cfg(string key, string fallback = null)
        {
            string v = ConfigurationManager.AppSettings[key];
            return string.IsNullOrEmpty(v) ? fallback : v;
        }

        /// <summary>Send an email through Resend. Throws on failure (callers decide how to handle/log).</summary>
        public static void Send(
            string subject,
            string body,
            IEnumerable<string> to,
            string from = null,
            IEnumerable<string> bcc = null,
            bool isHtml = true,
            IEnumerable<MailAttachment> attachments = null)
        {
            string host = Cfg("ResendHost", "smtp.resend.com");
            int port;
            if (!int.TryParse(Cfg("ResendPort", "587"), out port)) port = 587;
            string apiKey = Cfg("ResendApiKey");
            string fromAddr = string.IsNullOrEmpty(from) ? Cfg("ResendFrom") : from;

            if (string.IsNullOrEmpty(apiKey))
                throw new ConfigurationErrorsException("ResendApiKey is not set in Web.config appSettings.");
            if (string.IsNullOrEmpty(fromAddr))
                throw new ConfigurationErrorsException("ResendFrom is not set in Web.config appSettings and no 'from' was supplied.");

            List<MemoryStream> streams = new List<MemoryStream>();
            try
            {
                using (MailMessage msg = new MailMessage())
                using (SmtpClient client = new SmtpClient(host, port))
                {
                    client.EnableSsl = true; // STARTTLS on 587
                    client.DeliveryMethod = SmtpDeliveryMethod.Network;
                    client.UseDefaultCredentials = false;
                    client.Credentials = new NetworkCredential("resend", apiKey);

                    msg.From = new MailAddress(fromAddr);

                    if (to != null)
                        foreach (string a in to)
                            if (!string.IsNullOrWhiteSpace(a)) msg.To.Add(a.Trim());

                    if (msg.To.Count == 0)
                        throw new ArgumentException("MailService.Send: no valid recipients.");

                    if (bcc != null)
                        foreach (string a in bcc)
                            if (!string.IsNullOrWhiteSpace(a)) msg.Bcc.Add(a.Trim());

                    if (attachments != null)
                    {
                        foreach (MailAttachment a in attachments)
                        {
                            if (a == null || string.IsNullOrEmpty(a.FileName)) continue;
                            byte[] data = a.Bytes ?? Encoding.UTF8.GetBytes(a.TextContent ?? "");
                            MemoryStream ms = new MemoryStream(data);
                            streams.Add(ms);
                            ContentType ct = new ContentType(
                                string.IsNullOrEmpty(a.MediaType) ? MediaTypeNames.Application.Octet : a.MediaType);
                            ct.Name = a.FileName;
                            Attachment att = new Attachment(ms, ct);
                            att.ContentDisposition.FileName = a.FileName;
                            msg.Attachments.Add(att);
                        }
                    }

                    msg.Subject = subject ?? "";
                    msg.Body = body ?? "";
                    msg.IsBodyHtml = isHtml;

                    client.Send(msg);
                }
            }
            finally
            {
                foreach (MemoryStream s in streams) s.Dispose();
            }
        }

        /// <summary>Convenience overload for a single recipient.</summary>
        public static void Send(string subject, string body, string to, string from = null, bool isHtml = true)
        {
            Send(subject, body, new List<string> { to }, from, null, isHtml, null);
        }
    }
}
