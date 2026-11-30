using System;
using System.Linq;
using System.Web.UI;
using System.Web.UI.WebControls;

namespace sabzify.Admin
{
    /// <summary>
    /// The administrator's own profile.
    ///
    /// Every field on this page was fiction before: btnSave_Click was
    /// "if (!Page.IsValid) return; Response.Redirect(...)", the name box carried
    /// a hardcoded "Priyanshu kateshiya", the avatar was the literal "PK", and
    /// AuthHelper.Admins was a dictionary of email to plaintext password with
    /// nowhere to put a name, a photo or a preference. The fields now load from
    /// and save to dbo.AdminUsers.
    /// </summary>
    public partial class EditProfile : System.Web.UI.Page
    {
        private const int MaxPhotoBytes = ProfilePhotoUpload.MaxBytes;

        protected void Page_Load(object sender, EventArgs e)
        {
            AuthHelper.RequireAdminAuth(this);

            // Mobile is required only once one is on file, so it cannot be
            // cleared. Seeded admins have none (dbo.AdminUsers.Mobile is NULL),
            // and requiring it outright blocked every save on their profile -
            // even a photo-only change. revMobile still checks any value typed,
            // and an empty box is stored as NULL, exactly what was there before.
            // Set on every request, before validation runs.
            AdminUser current = AuthHelper.GetCurrentAdmin(Session);
            rfvMobile.Enabled = current != null && !string.IsNullOrWhiteSpace(current.Mobile);

            // Global.asax redirects here with this flag when an upload was too big
            // for ASP.NET to parse at all, so the post never reached this page.
            if (!IsPostBack && Request.QueryString["uploadtoolarge"] == "1")
            {
                phUploadTooLarge.Visible = true;
            }

            if (!IsPostBack)
            {
                LoadProfile();
            }
        }

        private void LoadProfile()
        {
            AdminUser admin = AuthHelper.GetCurrentAdmin(Session);
            if (admin == null)
            {
                return;
            }

            txtFullName.Text = admin.FullName;
            txtEmail.Text = admin.Email;
            txtMobile.Text = admin.Mobile;
            chkEmailNotifications.Checked = admin.EmailNotifications;
            chkSmsAlerts.Checked = admin.SmsAlerts;
            litInitials.Text = Server.HtmlEncode(admin.Initials);

            if (!string.IsNullOrWhiteSpace(admin.Language) &&
                ddlLanguage.Items.FindByValue(admin.Language) != null)
            {
                ddlLanguage.SelectedValue = admin.Language;
            }
        }

        /// <summary>
        /// The <c>src="..."</c> attribute for the avatar image, or an empty
        /// string when this administrator has no photo. Written as a whole
        /// attribute rather than a bare URL so that "no photo" means no src at
        /// all - an empty src makes the browser re-request the page as an image.
        ///
        /// WHY THIS EXISTS
        /// #imgPreview is a plain &lt;img&gt; with no runat="server", and the only
        /// thing that ever set its src was the client-side FileReader showing a
        /// local preview while a file is being picked. The upload saved the file
        /// and stored the path in dbo.AdminUsers.ProfilePhotoPath, and the page
        /// said "Your profile has been updated." - but nothing put the stored
        /// photo back on screen when the page re-rendered, so the avatar fell
        /// through to the initials and the photo looked lost.
        /// </summary>
        protected string CurrentPhotoSrcAttribute
        {
            get
            {
                string url = CurrentPhotoUrl;
                return url.Length == 0 ? string.Empty : " src=\"" + url + "\"";
            }
        }

        /// <summary>
        /// "has-photo" when there is one. The existing CSS hides the initials
        /// only when that class is present, so a missing photo still falls back
        /// to the initials avatar exactly as before.
        /// </summary>
        protected string CurrentPhotoClass
        {
            get { return CurrentPhotoUrl.Length == 0 ? string.Empty : " has-photo"; }
        }

        /// <summary>
        /// This administrator's photo URL, taken from the session copy - which
        /// AuthHelper.UpdateAdmin refreshes from the database after a save and
        /// AdminUserRepository.Verify populates at login, so it is right both
        /// immediately after an upload and on a fresh sign-in.
        ///
        /// The resolving, the ?v= write-time stamp and the encoding used to be
        /// written out here, duplicating what AuthHelper already did for the
        /// customer avatar. Both account types implement IAccountIdentity now,
        /// so there is one implementation and this is a call to it. (The stamp
        /// is what makes a REPLACEMENT photo appear at all: TrySavePhoto names
        /// the file admin-&lt;id&gt;.&lt;ext&gt;, so an upload overwrites the same name
        /// and without a changing url the browser keeps serving the cached old
        /// one.)
        /// </summary>
        private string CurrentPhotoUrl
        {
            get { return AuthHelper.AdminAvatarPhotoUrl(Session, this); }
        }

        // No photo selected is valid: the admin keeps the current photo.
        protected void cvPhotoSize_ServerValidate(object source, ServerValidateEventArgs args)
        {
            args.IsValid = !fuPhoto.HasFile || fuPhoto.PostedFile.ContentLength <= MaxPhotoBytes;
        }

        // The current password is only needed when a new one is being set.
        protected void cvOldPassword_ServerValidate(object source, ServerValidateEventArgs args)
        {
            args.IsValid = txtNewPassword.Text.Length == 0 || txtOldPassword.Text.Length > 0;
        }

        // The confirmation is only needed when a new password is being set.
        protected void cvConfirmRequired_ServerValidate(object source, ServerValidateEventArgs args)
        {
            args.IsValid = txtNewPassword.Text.Length == 0 || txtConfirmPassword.Text.Length > 0;
        }

        protected void btnSave_Click(object sender, EventArgs e)
        {
            if (!Page.IsValid)
            {
                return;
            }

            AdminUser admin = AuthHelper.GetCurrentAdmin(Session);
            if (admin == null)
            {
                Response.Redirect("~/Admin/Login.aspx", false);
                Context.ApplicationInstance.CompleteRequest();
                return;
            }

            // A password change is checked before anything is written, so a wrong
            // current password cannot leave the name and photo already saved.
            bool changingPassword = txtNewPassword.Text.Length > 0;
            if (changingPassword &&
                !AdminUserRepository.CheckPassword(admin.AdminUserId, txtOldPassword.Text))
            {
                cvSave.Text = "Your current password is not correct.";
                cvSave.IsValid = false;
                return;
            }

            string photoPath = admin.ProfilePhotoPath;
            if (fuPhoto.HasFile && !TrySavePhoto(admin.AdminUserId, out photoPath))
            {
                return;
            }

            admin.FullName = txtFullName.Text.Trim();
            admin.Mobile = txtMobile.Text.Trim();
            admin.ProfilePhotoPath = photoPath;
            admin.Language = ddlLanguage.SelectedValue;
            admin.EmailNotifications = chkEmailNotifications.Checked;
            admin.SmsAlerts = chkSmsAlerts.Checked;

            if (!AuthHelper.UpdateAdmin(admin, Session))
            {
                cvSave.Text = "Your changes could not be saved. Please try again.";
                cvSave.IsValid = false;
                return;
            }

            if (changingPassword &&
                !AdminUserRepository.SetPassword(admin.AdminUserId, txtNewPassword.Text))
            {
                cvSave.Text = "Your details were saved, but the password could not be changed.";
                cvSave.IsValid = false;
                return;
            }

            // Clear the password boxes so a correct password is not left sitting
            // in the form after a successful change.
            txtOldPassword.Text = string.Empty;
            txtNewPassword.Text = string.Empty;
            txtConfirmPassword.Text = string.Empty;

            litInitials.Text = Server.HtmlEncode(admin.Initials);
            pnlSaved.Visible = true;
        }

        /// <summary>
        /// Writes the uploaded avatar. The type and content checks and the
        /// account-based file name live in <see cref="ProfilePhotoUpload"/>.
        /// </summary>
        private bool TrySavePhoto(int adminUserId, out string relativePath)
        {
            string error;
            if (!ProfilePhotoUpload.TrySave(fuPhoto.PostedFile, "admin-" + adminUserId,
                                            "Admin.EditProfile.TrySavePhoto", out relativePath, out error))
            {
                cvSave.Text = error;
                cvSave.IsValid = false;
                return false;
            }
            return true;
        }
    }
}
