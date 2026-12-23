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
using MSI.Web.MSINet.BusinessEntities;
using WebServicesLocation;

namespace MSI.Web.Controls
{
    public partial class MastHead : BaseMSINetControl
    {
        private bool _displayPrinterFriendly;
        protected Client _clientInfo;
        private ArrayList _clients = new ArrayList();
        private ClientPreferences _clientPrefs;

        public bool DisplayPrinterFriendly
        {
            get
            {
                return _displayPrinterFriendly;
            }
            set
            {
                _displayPrinterFriendly = value;
            }
        }

        /// <summary>
        /// Adds the "you have been logged out" notice to every page that shows the masthead.
        /// The script asks anon/AuthStatus.ashx when the login runs out, waits until then, and asks again.
        /// If the login really has ended it covers the page with a message and a "Log in again" button.
        /// Asking does not keep the login alive (see AuthStatus.ashx).
        /// </summary>
        private void RegisterLoggedOutNotice()
        {
            if (!Context.User.Identity.IsAuthenticated)
            {
                return;   // the login page itself, or anyone not signed in
            }

            string statusUrl = ResolveUrl("~/anon/AuthStatus.ashx");
            string loginUrl = ResolveUrl("~/" + FormsAuthentication.LoginUrl.TrimStart('~', '/'));
            if (FormsAuthentication.LoginUrl.StartsWith("/"))
            {
                loginUrl = FormsAuthentication.LoginUrl;   // already an absolute path
            }
            int minutes = (int)FormsAuthentication.Timeout.TotalMinutes;

            string script =
                "(function(){" +
                "if(window.__msiLoginWatch){return;}window.__msiLoginWatch=true;" +
                "var statusUrl='" + statusUrl + "',loginUrl='" + loginUrl + "',minutes=" + minutes.ToString() + ",timer=null,box=null;" +
                "function schedule(s){if(timer){clearTimeout(timer);}timer=setTimeout(check,s*1000);}" +
                "function hide(){if(box){box.style.display='none';}}" +
                "function show(){" +
                  "if(!box){" +
                    "box=document.createElement('div');" +
                    "box.style.cssText='position:fixed;top:0;left:0;width:100%;height:100%;background:rgba(0,0,0,0.55);z-index:100000;';" +
                    "var inner=document.createElement('div');" +
                    "inner.style.cssText='position:fixed;top:50%;left:50%;-ms-transform:translate(-50%,-50%);transform:translate(-50%,-50%);" +
                      "max-width:460px;background:#fff;border:2px solid #003366;padding:24px 30px;text-align:center;" +
                      "font-family:Verdana,Arial,sans-serif;font-size:10pt;color:#000;box-shadow:0 4px 18px rgba(0,0,0,0.4);';" +
                    "var title=document.createElement('div');title.style.cssText='font-weight:bold;font-size:12pt;color:#aa0000;margin-bottom:10px;';" +
                    "title.appendChild(document.createTextNode('You have been logged out'));" +
                    "var text=document.createElement('div');" +
                    "text.appendChild(document.createTextNode('WebTrax logs you out after '+minutes+' minutes without activity. Anything on this page that was not saved has not been saved.'));" +
                    "var btn=document.createElement('input');btn.type='button';btn.value='Log in again';btn.style.cssText='margin-top:16px;padding:5px 14px;';" +
                    "btn.onclick=function(){window.location.href=loginUrl+'?ReturnUrl='+encodeURIComponent(window.location.pathname+window.location.search);};" +
                    "inner.appendChild(title);inner.appendChild(text);inner.appendChild(btn);box.appendChild(inner);document.body.appendChild(box);" +
                  "}" +
                  "box.style.display='block';" +
                "}" +
                "function check(){" +
                  "var x=new XMLHttpRequest();" +
                  "x.open('GET',statusUrl+'?t='+new Date().getTime(),true);" +
                  "x.onreadystatechange=function(){" +
                    "if(x.readyState!==4){return;}" +
                    "var d=null;if(x.status===200){try{d=JSON.parse(x.responseText);}catch(e){d=null;}}" +
                    "if(!d){schedule(60);return;}" +                                   // could not tell; ask again in a minute
                    "if(d.authenticated){hide();schedule(Math.max(5,d.secondsLeft+2));}" +   // still in; ask again when it should run out
                    "else{show();schedule(30);}" +                                     // out; keep asking in case they log in on another tab
                  "};" +
                  "x.send(null);" +
                "}" +
                "check();" +
                "if(document.addEventListener){document.addEventListener('visibilitychange',function(){if(!document.hidden){check();}});}" +
                "})();";

            Page.ClientScript.RegisterStartupScript(typeof(MastHead), "msiLoggedOutNotice", script, true);
        }

        protected void Page_Load(object sender, EventArgs e)
        {
            RegisterLoggedOutNotice();

            if (base._isPDA || _displayPrinterFriendly)
            {
                this.pnlMastHeadMobile.Visible = true;
                this.pnlMastHead.Visible = false;
            }
            else
            {
                this.pnlMastHeadMobile.Visible = false;
                this.pnlMastHead.Visible = true;
            }
            if (_clientInfo == null)
            {
                _clientInfo = (Client)Session["ClientInfo"];
            }
            if (_clientInfo != null)
            {
                string clientDir = WebServiceLocation.GetClient(_clientInfo.ClientID.ToString());
                this.clientDir.Value = clientDir;
                this.clientID.Value = _clientInfo.ClientID.ToString();
                this.userID.Value = this.Context.User.Identity.Name.ToLower().Trim();
                this.multiplier.Value = this._clientInfo.Multiplier.ToString();
            }
            if (_clientPrefs == null)
                _clientPrefs = (ClientPreferences)Session["ClientPrefs"];
            if (_clientPrefs != null)
            {
                if (this._clientPrefs.DisplayWeeklyReportsSundayToSaturday == false &&
                    this._clientPrefs.DisplayWeeklyReportsWednesdayToTuesday == false &&
                    this._clientPrefs.DisplayWeeklyReportsSaturdayToFriday == false &&
                    this._clientPrefs.DisplayWeeklyReportsFridayToThursday == false)
                    this.weekEnd.Value = "7";
                else if (this._clientPrefs.DisplayWeeklyReportsSundayToSaturday == true)
                    this.weekEnd.Value = "6";
                else if (this._clientPrefs.DisplayWeeklyReportsWednesdayToTuesday == true)
                    this.weekEnd.Value = "3";
                else if (this._clientPrefs.DisplayWeeklyReportsSaturdayToFriday == true)
                    this.weekEnd.Value = "5";
                else if (this._clientPrefs.DisplayWeeklyReportsFridayToThursday == true)
                    this.weekEnd.Value = "4";
            }
        }
    }
}