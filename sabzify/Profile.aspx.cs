using System;
using System.Web.UI;
using System.Web.UI.WebControls;

namespace sabzify
{
    public partial class Profile : Page
    {
        private const int MaxPhotoBytes = ProfilePhotoUpload.MaxBytes;

        public string CurrentUserName => AuthHelper.GetCurrentUser(Session)?.DisplayName ?? "User";
        public string CurrentUserLocation => AuthHelper.GetCurrentUser(Session)?.Location ?? "Rajkot, Gujarat";

        protected void Page_Load(object sender, EventArgs e)
        {
            // Site.Master's hidden search button is the first submit control in the
            // form, so Enter in any field on this page posted back through it - this
            // page's validators never ran and btnSave_Click never fired.
            Form.DefaultButton = btnSave.UniqueID;

            AuthHelper.RequireAuth(this);

            // Global.asax redirects here with this flag when a photo was too big for
            // ASP.NET to parse at all, so the post never reached this page and
            // cvPhotoSize never ran.
            if (!IsPostBack && Request.QueryString["uploadtoolarge"] == "1")
            {
                phUploadTooLarge.Visible = true;
            }

            if (!IsPostBack)
            {
                var user = AuthHelper.GetCurrentUser(Session);
                if (user != null)
                {
                    txtFirstName.Text = user.FirstName ?? "";
                    txtLastName.Text = user.LastName ?? "";
                    txtEmail.Text = user.Email ?? "";
                    txtPhone.Text = user.Mobile ?? "";
                }
            }
        }

        /// <summary>
        /// Inline style that paints the member's uploaded photo into the avatar
        /// circles, or nothing when they have not uploaded one.
        ///
        /// The upload already worked - the file was saved and its path stored in
        /// dbo.Users.ProfilePhotoPath - but no control ever rendered it, so
        /// .pf-avatar and .pf-photo-avatar stayed empty white circles and the
        /// whole feature looked broken from the outside.
        ///
        /// This page used to own that logic outright, which is why the four
        /// other account pages showed nothing: they had no copy of it. It is
        /// <see cref="AuthHelper.ProfileAvatarStyle"/> now, shared by all five.
        /// </summary>
        protected string AvatarStyle => AuthHelper.ProfileAvatarStyle(Session, this);

        /// <summary>" has-photo" once a photo exists, so the monogram hides.</summary>
        protected string AvatarClass => AuthHelper.ProfileAvatarClass(Session);

        /// <summary>The monogram shown until a photo is uploaded.</summary>
        protected string AvatarInitials => AuthHelper.ProfileAvatarInitials(Session);

        // No photo selected is valid: the member keeps the current photo.
        protected void cvPhotoSize_ServerValidate(object source, ServerValidateEventArgs args)
        {
            args.IsValid = !fuPhoto.HasFile || fuPhoto.PostedFile.ContentLength <= MaxPhotoBytes;
        }

        protected void btnSave_Click(object sender, EventArgs e)
        {
            if (!Page.IsValid)
            {
                return;
            }

            var user = AuthHelper.GetCurrentUser(Session);
            if (user == null)
            {
                return;
            }

            // Resolved into a local first, so a failed upload cannot leave the
            // name changed and the photo half-applied.
            string photoPath = user.ProfilePhotoPath;
            if (fuPhoto.HasFile && !TrySavePhoto(out photoPath))
            {
                return;
            }

            user.FirstName = txtFirstName.Text.Trim();
            user.LastName = txtLastName.Text.Trim();
            user.FullName = $"{user.FirstName} {user.LastName}".Trim();
            user.ProfilePhotoPath = photoPath;

            // This used to call an in-memory dictionary update, so every edit was
            // lost at the next app-pool recycle. It writes to dbo.Users now.
            if (AuthHelper.UpdateUser(user, Session))
            {
                pnlSaved.Visible = true;
            }
            else
            {
                cvSave.Text = "Your changes could not be saved. Please try again.";
                cvSave.IsValid = false;
            }
        }

        /// <summary>
        /// Writes the uploaded photo under Content/Images/Profiles and reports the
        /// relative path to store. The type and content checks and the account-
        /// based file name live in <see cref="ProfilePhotoUpload"/>.
        /// </summary>
        private bool TrySavePhoto(out string relativePath)
        {
            relativePath = null;

            int userId = AuthHelper.GetCurrentUserId(Session);
            if (userId <= 0)
            {
                cvSave.Text = "Your session has expired. Please sign in again.";
                cvSave.IsValid = false;
                return false;
            }

            string error;
            if (!ProfilePhotoUpload.TrySave(fuPhoto.PostedFile, "user-" + userId, "Profile.TrySavePhoto",
                                            out relativePath, out error))
            {
                cvSave.Text = error;
                cvSave.IsValid = false;
                return false;
            }
            return true;
        }
    }
}
