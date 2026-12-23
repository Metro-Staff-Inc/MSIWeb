<%@ WebHandler Language="C#" Class="SG360ExportHandler" %>

using System;
using System.Web;
using System.Configuration;
using MSI.Web.MSINet.BusinessLogic;

// Endpoint that runs the SG360 daily roster export.
// Protected by a shared secret: /SG360Export.ashx?key=<Sg360ExportKey from Web.config>
// Intended to be called once each morning by Windows Task Scheduler on the web server.
public class SG360ExportHandler : IHttpHandler
{
    public void ProcessRequest(HttpContext context)
    {
        context.Response.ContentType = "text/plain";

        string expected = ConfigurationManager.AppSettings["Sg360ExportKey"];
        string provided = context.Request["key"];
        if (string.IsNullOrEmpty(expected) || provided != expected)
        {
            context.Response.StatusCode = 403;
            context.Response.Write("Forbidden");
            return;
        }

        try
        {
            string result = new SG360ExportBL().Run();
            context.Response.Write(result);
        }
        catch (Exception ex)
        {
            context.Response.StatusCode = 500;
            // Without this, IIS swaps the text below for its generic "500 - Internal server error" page
            // on any request that does not come from the server itself, hiding the reason.
            context.Response.TrySkipIisCustomErrors = true;
            context.Response.Write("SG360 export FAILED: " + ex.Message);
        }
    }

    public bool IsReusable { get { return false; } }
}
