using System;
using System.Web.UI;

namespace sabzify
{
    /// <summary>
    /// Which account page is being shown, so the sidebar can mark its own entry.
    ///
    /// An enum rather than a string: the five pages are a closed set, a typo in
    /// &lt;uc:AccountSidebar ActivePage="Wishlst" /&gt; is caught when the page is
    /// parsed instead of silently highlighting nothing, and adding a sixth
    /// account page forces this list to be updated with it.
    /// </summary>
    public enum AccountPage
    {
        /// <summary>No entry highlighted. The default, so a page that forgets to say is merely unhighlighted.</summary>
        None = 0,
        Profile,
        Orders,
        Wishlist,
        Addresses,
        Payments
    }

    /// <summary>
    /// The account sidebar, shared by the five customer account pages.
    ///
    /// WHAT THIS REPLACED
    /// The same 62 lines of markup, copied into five .aspx files, plus the five
    /// helper properties below duplicated in each of their code-behinds. The
    /// pages had already drifted once: the avatar was an empty circle on four of
    /// them while Profile.aspx showed the member's photo, because only that page
    /// had the logic (fixed earlier by moving it into AuthHelper - this control
    /// is the markup half of the same problem).
    ///
    /// The control reads the signed-in member itself rather than taking them as
    /// a property. Every host page is already behind AuthHelper.RequireAuth, so
    /// there is exactly one possible answer and passing it in would only give a
    /// page the chance to pass the wrong one.
    /// </summary>
    public partial class AccountSidebar : UserControl
    {
        /// <summary>
        /// The entry to mark current. Set from the host page's markup.
        /// </summary>
        public AccountPage ActivePage { get; set; }

        /// <summary>
        /// " is-active" for the entry matching <see cref="ActivePage"/>, and an
        /// empty string for the rest - appended to the class attribute, which is
        /// why it carries its own leading space.
        /// </summary>
        protected string ActiveClass(AccountPage page)
        {
            return ActivePage == page ? " is-active" : string.Empty;
        }

        // The five values the markup binds. These were repeated verbatim in all
        // five host code-behinds; the ones the pages still need for their OWN
        // markup - Profile's photo panel, TrackOrder's header avatar - remain
        // there, because they are not part of this sidebar.

        protected string CurrentUserName
        {
            get
            {
                User user = AuthHelper.GetCurrentUser(Session);
                return user == null ? "User" : user.DisplayName;
            }
        }

        protected string CurrentUserLocation
        {
            get
            {
                User user = AuthHelper.GetCurrentUser(Session);
                return user == null ? "Rajkot, Gujarat" : user.Location;
            }
        }

        /// <summary>
        /// 'this' is passed because AuthHelper needs ResolveUrl to turn the
        /// stored relative photo path into a url - and resolving it against the
        /// CONTROL rather than the page is what makes the same control correct
        /// in a page in a subfolder.
        /// </summary>
        protected string AvatarStyle
        {
            get { return AuthHelper.ProfileAvatarStyle(Session, this); }
        }

        protected string AvatarClass
        {
            get { return AuthHelper.ProfileAvatarClass(Session); }
        }

        protected string AvatarInitials
        {
            get { return AuthHelper.ProfileAvatarInitials(Session); }
        }
    }
}
