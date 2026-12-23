using System;
using System.Data;
using System.Configuration;
using System.Collections;
using System.Web;
using System.Web.Security;
using System.Web.UI;
using System.Web.UI.WebControls;
using System.Web.UI.WebControls.WebParts;
using System.Web.UI.HtmlControls;

namespace MSI.Web.MSINet
{
    public partial class MainMenu : BaseMSINetPage
    {
        protected static readonly log4net.ILog log = log4net.LogManager.GetLogger(System.Reflection.MethodBase.GetCurrentMethod().DeclaringType);
        protected void Page_Load(object sender, EventArgs e)
        {
            //log.Info("Page_Load");
            if (!this.IsPostBack)
            {
                if (base._clientInfo != null)
                {
                    this.ctlSubHeader.SectionHeader = _clientInfo.ToString();
                    this.ctlSubHeader.ClientInfo = _clientInfo;
                    this.ctlSubHeader.Clients = _clients;
                }
            }
            ShowReason();
        }

        /// <summary>
        /// Says WHY the user landed here and what to do about it. There are only two ways to arrive
        /// (both in BaseMSINetPage.OnLoad): the login has no usable client, or its role does not allow the page.
        /// The query string only chooses between fixed messages; the page name is shown HTML-encoded.
        /// </summary>
        private void ShowReason()
        {
            string reason = (Request.QueryString["reason"] ?? "").ToLower();
            string login = Server.HtmlEncode(Context.User.Identity.Name);
            bool hasClient = (_clientInfo != null);

            if (!hasClient && _clientLoadFailed)
            {
                this.lblUnauthorized.Text = "MSI Web Trax could not load your clients.";
                this.lblDetail.Text = "Something went wrong while reading the list of clients for your login. This is usually temporary.";
                this.lblNextStep.Text = "Wait a minute and try again. If it keeps happening, contact MSI IT and tell them the time it happened.";
            }
            else if (!hasClient)
            {
                this.lblUnauthorized.Text = "Your login is not set up for any client.";
                this.lblDetail.Text = "MSI Web Trax shows information one client at a time, and your login has not been given access to any active client. "
                    + "This can also happen when the only client you had access to has been closed.";
                this.lblNextStep.Text = "Contact MSI IT and ask to be added to the client you need. Nothing is wrong with your password.";
            }
            else
            {
                string page = Request.QueryString["page"];
                string pageText = (reason == "role" && !string.IsNullOrEmpty(page))
                    ? "the <b>" + Server.HtmlEncode(page) + "</b> page"
                    : "that page";
                this.lblUnauthorized.Text = "Your login does not have permission for this page.";
                this.lblDetail.Text = "You are signed in correctly, but your login is not allowed to open " + pageText + ". "
                    + "Each login can only open the parts of MSI Web Trax it has been given.";
                this.lblNextStep.Text = "If you need this page for your work, contact MSI IT and tell them the page name above. "
                    + "Otherwise, use the Main Menu to get back to the pages you can use.";
            }

            this.lblWho.Text = "Signed in as: " + login
                + (hasClient ? " &nbsp;|&nbsp; Client: " + Server.HtmlEncode(_clientInfo.ToString()) : "");

            // The Main Menu needs a client, so only offer it when there is one.
            this.lnkMainMenu.Visible = hasClient;
            this.litSeparator.Visible = hasClient;
        }

        protected override bool IsAuthorizedAccess()
        {
            base._isAuthorized = true;

            return base.IsAuthorizedAccess();
        }
        protected override void OnUnload(EventArgs e)
        {
            base.OnUnload(e);
            //log.Info("OnUnload");
        }
    }
}