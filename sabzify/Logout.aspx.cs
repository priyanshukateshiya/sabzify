using System;
using System.Web.UI;

namespace sabzify
{
    public partial class Logout : Page
    {
        protected void Page_Load(object sender, EventArgs e)
        {
            AuthHelper.Logout(Session, Response);
            Response.Redirect("~/Login.aspx", true);
        }
    }
}
