using System;
using System.Collections.Generic;
using System.Configuration;
using System.Data;
using System.Data.SqlClient;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Net;
using System.Net.Mail;
using System.Net.Mime;
using System.Net.Sockets;
using System.Security.Authentication;
using System.Security.Cryptography;
using System.Text;
using System.Web;
using System.Web.Caching;
using System.Web.Hosting;
using System.Web.SessionState;
using System.Web.UI;

namespace sabzify
{
    public partial class Home : Page
    {
        /// <summary>
        /// How many cards the "Fresh Today" strip shows. Layout, not business
        /// data - the products themselves come from the catalogue.
        /// </summary>
        private const int FeaturedCount = 5;

        protected void Page_Load(object sender, EventArgs e)
        {
            // Home page is public landing page; protected actions redirect to login.
            if (!IsPostBack)
            {
                BindCategories();
                BindFeatured();
            }
        }

        /// <summary>
        /// The "Shop by Category" strip. Read through <see cref="CategoryCache"/>
        /// rather than the repository directly: this runs on every home-page
        /// render and the four rows behind it change twice a year.
        /// </summary>
        private void BindCategories()
        {
            List<Category> categories = CategoryCache.GetActive();

            rptCategories.DataSource = categories;
            rptCategories.DataBind();

            phNoCategories.Visible = categories.Count == 0;
        }

        private void BindFeatured()
        {
            List<Product> featured = ProductRepository.GetFeatured(FeaturedCount);

            rptFeatured.DataSource = featured;
            rptFeatured.DataBind();

            // An empty catalogue, or an unreachable database, shows a message
            // rather than a silently empty grid.
            phNoProducts.Visible = featured.Count == 0;
        }

        /// <summary>
        /// The deep link into the catalogue for one category.
        ///
        /// Vegetables.aspx matches ?cat= against its own filter checkboxes,
        /// whose values are the category names from dbo.Categories, so the name
        /// is passed through verbatim - url-encoded, since "Leafy Greens" and
        /// "Root Vegetables" both contain a space.
        /// </summary>
        protected string CategoryUrl(object name)
        {
            string text = Convert.ToString(name);
            if (string.IsNullOrWhiteSpace(text))
            {
                return "Vegetables.aspx";
            }

            // Encoded for a query string, then HTML-encoded because the result
            // lands in an href attribute.
            return "Vegetables.aspx?cat=" +
                   Server.HtmlEncode(Server.UrlEncode(text.Trim()));
        }

        /// <summary>
        /// The SVG path for a category's icon.
        ///
        /// Icons cannot come from the database - there is no column for one, and
        /// adding a table of SVG path data to store four strings would be worse
        /// than this - so they are matched by name here with a leaf as the
        /// fallback. A category added by an administrator therefore gets a card
        /// with a generic icon rather than no card, which is the behaviour that
        /// matters: the list stays correct, only the picture is approximate.
        /// </summary>
        protected string CategoryIconPath(object name)
        {
            string key = Convert.ToString(name).Trim().ToLowerInvariant();

            if (key.IndexOf("leaf", StringComparison.Ordinal) >= 0 ||
                key.IndexOf("green", StringComparison.Ordinal) >= 0 ||
                key.IndexOf("spinach", StringComparison.Ordinal) >= 0)
            {
                return "M12 22c0-5 2-9 6-11-1 5-3 8-6 11zm0 0C9 19 7 16 6 11c4 2 6 6 6 11zM12 9C10.5 6 11 3 13 1c1 2.5.5 5.5-1 8z";
            }

            if (key.IndexOf("root", StringComparison.Ordinal) >= 0 ||
                key.IndexOf("tuber", StringComparison.Ordinal) >= 0)
            {
                return "M14.5 3.5 17 6l-1.8 1.8 1.4 1.4L18.4 7.4 21 10l-9.5 9.5a5 5 0 0 1-7-7L14.5 3.5z";
            }

            if (key.IndexOf("marrow", StringComparison.Ordinal) >= 0 ||
                key.IndexOf("gourd", StringComparison.Ordinal) >= 0 ||
                key.IndexOf("season", StringComparison.Ordinal) >= 0)
            {
                return "M7 2h10v2h3v4a4 4 0 0 1-4 4h-.3A5 5 0 0 1 13 14.9V18h4v3H7v-3h4v-3.1a5 5 0 0 1-2.7-2.9H8a4 4 0 0 1-4-4V4h3V2zm-1 4v2a2 2 0 0 0 2 2V6H6zm12 0h-2v4a2 2 0 0 0 2-2V6z";
            }

            // The leaf, which is also what "Vegetables" itself used.
            return "M20 3C10 3 4 8 4 15c0 2.2.7 4.1 1.9 5.5L4 22.4 5.4 21l1.9-1.9C8.7 20.3 10.6 21 12.8 21 19.8 21 21 12 20 3zm-8.3 13.6c-.9 0-1.7-.2-2.4-.6 2.6-3.6 6-6.2 9.6-7.6-1.2 4.9-3.6 8.2-7.2 8.2z";
        }

        /// <summary>
        /// The discount or organic pill. Returns an empty string for a product
        /// with neither, so no empty span is rendered.
        /// </summary>
        protected string BadgeMarkup(object dataItem)
        {
            Product product = dataItem as Product;
            if (product == null || string.IsNullOrEmpty(product.Badge))
            {
                return string.Empty;
            }

            return "<span class=\"prod-badge\">" + Server.HtmlEncode(product.Badge) + "</span>";
        }

        /// <summary>The struck-through previous price, when there is one.</summary>
        protected string OldPriceMarkup(object oldPrice)
        {
            if (oldPrice == null || oldPrice == DBNull.Value)
            {
                return string.Empty;
            }

            decimal value = Convert.ToDecimal(oldPrice, CultureInfo.InvariantCulture);
            if (value <= 0)
            {
                return string.Empty;
            }

            return "<span class=\"price-old\">&#8377;" +
                   value.ToString("0.##", CultureInfo.InvariantCulture) + "</span>";
        }

        /// <summary>
        /// Turns the stored unit code into the wording the cards used: "1 kg" or
        /// "500 g". The old markup wrote these by hand per card, which is how
        /// "1 pc (~400g)" ended up on a product sold by the kilo.
        /// </summary>
        protected string UnitLabel(object unit)
        {
            string code = (unit == null ? string.Empty : unit.ToString()).Trim();
            return string.Equals(code, "GM", StringComparison.OrdinalIgnoreCase) ? "500 g" : "1 kg";
        }
    }

    // =====================================================================
    // Data access
    // =====================================================================

    // ----- was Db.cs -----
    /// <summary>
    /// Builds one object out of the row the reader is currently positioned on.
    /// Never call Read() inside a mapper - Db drives the reader.
    /// </summary>
    /// <remarks>
    /// This is the delegate that earns its place: without it every repository
    /// method would repeat the same twelve lines of open / command / reader /
    /// dispose around two interesting ones. With it, a repository method is the
    /// SQL, the parameters and the projection, and nothing else.
    /// </remarks>
    public delegate T RowMapper<out T>(SqlDataReader reader);

    /// <summary>
    /// Adds the parameters a statement needs. Passed as a delegate rather than a
    /// dictionary so the call site keeps the exact SqlDbType and size, which is
    /// what stops implicit conversions from wrecking an index seek.
    /// Pass null for a statement with no parameters.
    /// </summary>
    public delegate void ParameterBinder(SqlParameterCollection parameters);

    /// <summary>
    /// Central ADO.NET access. Every database call in the application goes through
    /// here, so connection handling, parameterisation, disposal and error policy
    /// exist exactly once.
    ///
    /// Nothing in this class knows what a product or an order is: callers supply
    /// the SQL, a ParameterBinder and a RowMapper. That keeps the SQL next to the
    /// repository method it belongs to while the plumbing stays here.
    /// </summary>
    public static class Db
    {
        private const string ConnectionStringName = "SabzifyDb";

        /// <summary>
        /// Command timeout in seconds. Technical configuration, not business data.
        /// </summary>
        private const int CommandTimeoutSeconds = 30;

        private static readonly object ConnectionStringLock = new object();
        private static string _connectionString;

        /// <summary>
        /// Called for every exception that escapes a database call, before it is
        /// rethrown or swallowed. Assigned once at startup (Global.asax) so the
        /// data layer never has to know how this application logs.
        /// </summary>
        public static Action<Exception, string> OnError { get; set; }

        /// <summary>
        /// The one connection string, read from Web.config. Pages and repositories
        /// must never build their own.
        /// </summary>
        public static string ConnectionString
        {
            get
            {
                if (_connectionString != null)
                {
                    return _connectionString;
                }

                lock (ConnectionStringLock)
                {
                    if (_connectionString == null)
                    {
                        ConnectionStringSettings settings =
                            ConfigurationManager.ConnectionStrings[ConnectionStringName];

                        if (settings == null || string.IsNullOrWhiteSpace(settings.ConnectionString))
                        {
                            throw new ConfigurationErrorsException(
                                "Connection string '" + ConnectionStringName +
                                "' is missing from Web.config. The application cannot start without it.");
                        }

                        _connectionString = settings.ConnectionString;
                    }
                }

                return _connectionString;
            }
        }

        /// <summary>
        /// True when the database can be reached. Used by pages that would rather
        /// show an empty state than an error page.
        /// </summary>
        public static bool CanConnect()
        {
            try
            {
                using (SqlConnection connection = new SqlConnection(ConnectionString))
                {
                    connection.Open();
                    return true;
                }
            }
            catch (Exception ex)
            {
                Report(ex, "CanConnect");
                return false;
            }
        }

        // -----------------------------------------------------------------
        // Connection and transaction scopes
        // -----------------------------------------------------------------

        /// <summary>
        /// Opens a connection, runs <paramref name="work"/> and closes it again.
        /// The Func is what makes this reusable: callers that need several
        /// statements on one connection get it without reimplementing the using
        /// block or leaking a connection on the error path.
        /// </summary>
        public static T WithConnection<T>(Func<SqlConnection, T> work)
        {
            if (work == null)
            {
                throw new ArgumentNullException("work");
            }

            using (SqlConnection connection = new SqlConnection(ConnectionString))
            {
                connection.Open();
                return work(connection);
            }
        }

        /// <summary>Action overload of <see cref="WithConnection{T}"/>.</summary>
        public static void WithConnection(Action<SqlConnection> work)
        {
            if (work == null)
            {
                throw new ArgumentNullException("work");
            }

            WithConnection<object>(connection =>
            {
                work(connection);
                return null;
            });
        }

        /// <summary>
        /// Runs <paramref name="work"/> inside a transaction: committed if it
        /// returns, rolled back if it throws. Used wherever two or more writes
        /// have to succeed or fail together - placing an order and its items,
        /// verifying an OTP and setting the new password, issuing a replacement
        /// OTP while retiring the previous one.
        /// </summary>
        public static T WithTransaction<T>(Func<SqlConnection, SqlTransaction, T> work)
        {
            return WithTransaction(IsolationLevel.ReadCommitted, work);
        }

        /// <summary>
        /// Transaction scope with an explicit isolation level. The OTP flow asks
        /// for Serializable so two concurrent resend posts cannot both pass the
        /// cooldown check.
        /// </summary>
        public static T WithTransaction<T>(IsolationLevel isolation, Func<SqlConnection, SqlTransaction, T> work)
        {
            if (work == null)
            {
                throw new ArgumentNullException("work");
            }

            using (SqlConnection connection = new SqlConnection(ConnectionString))
            {
                connection.Open();

                using (SqlTransaction transaction = connection.BeginTransaction(isolation))
                {
                    try
                    {
                        T result = work(connection, transaction);
                        transaction.Commit();
                        return result;
                    }
                    catch
                    {
                        TryRollback(transaction);
                        throw;
                    }
                }
            }
        }

        // A rollback can itself fail - the connection may already be gone - and
        // that must not replace the original exception with a less useful one.
        private static void TryRollback(SqlTransaction transaction)
        {
            try
            {
                if (transaction != null && transaction.Connection != null)
                {
                    transaction.Rollback();
                }
            }
            catch (Exception ex)
            {
                Report(ex, "Transaction rollback");
            }
        }

        // -----------------------------------------------------------------
        // Reads
        // -----------------------------------------------------------------

        /// <summary>Every matching row, mapped.</summary>
        public static List<T> Query<T>(string sql, ParameterBinder bind, RowMapper<T> map)
        {
            return WithConnection(connection => Query(connection, null, sql, bind, map));
        }

        /// <summary>Every matching row, on a connection the caller already owns.</summary>
        public static List<T> Query<T>(SqlConnection connection, SqlTransaction transaction,
                                       string sql, ParameterBinder bind, RowMapper<T> map)
        {
            if (map == null)
            {
                throw new ArgumentNullException("map");
            }

            List<T> results = new List<T>();

            using (SqlCommand command = CreateCommand(connection, transaction, sql, bind))
            using (SqlDataReader reader = command.ExecuteReader())
            {
                while (reader.Read())
                {
                    results.Add(map(reader));
                }
            }

            return results;
        }

        /// <summary>
        /// The first matching row, or default(T) when there is none. Adds
        /// SingleRow so the server can stop looking after one.
        /// </summary>
        public static T QuerySingle<T>(string sql, ParameterBinder bind, RowMapper<T> map)
        {
            return WithConnection(connection => QuerySingle(connection, null, sql, bind, map));
        }

        /// <summary>The first matching row, on a caller-owned connection.</summary>
        public static T QuerySingle<T>(SqlConnection connection, SqlTransaction transaction,
                                       string sql, ParameterBinder bind, RowMapper<T> map)
        {
            if (map == null)
            {
                throw new ArgumentNullException("map");
            }

            using (SqlCommand command = CreateCommand(connection, transaction, sql, bind))
            using (SqlDataReader reader = command.ExecuteReader(CommandBehavior.SingleRow))
            {
                return reader.Read() ? map(reader) : default(T);
            }
        }

        /// <summary>
        /// First column of the first row, converted to T;
        /// <paramref name="fallback"/> for no rows or NULL.
        /// </summary>
        public static T Scalar<T>(string sql, ParameterBinder bind, T fallback)
        {
            return WithConnection(connection => Scalar(connection, null, sql, bind, fallback));
        }

        /// <summary>Scalar on a caller-owned connection.</summary>
        public static T Scalar<T>(SqlConnection connection, SqlTransaction transaction,
                                  string sql, ParameterBinder bind, T fallback)
        {
            using (SqlCommand command = CreateCommand(connection, transaction, sql, bind))
            {
                object value = command.ExecuteScalar();
                if (value == null || value == DBNull.Value)
                {
                    return fallback;
                }

                return (T)Convert.ChangeType(value, typeof(T));
            }
        }

        /// <summary>
        /// Fills a DataTable with SqlDataAdapter. Used where a page binds a grid
        /// straight to tabular data and no typed object would be read back.
        /// </summary>
        public static DataTable Fill(string sql, ParameterBinder bind)
        {
            DataTable table = new DataTable();
            table.Locale = CultureInfo.InvariantCulture;

            WithConnection(connection =>
            {
                using (SqlCommand command = CreateCommand(connection, null, sql, bind))
                using (SqlDataAdapter adapter = new SqlDataAdapter(command))
                {
                    adapter.Fill(table);
                }
            });

            return table;
        }

        /// <summary>
        /// Fills a DataSet from one command that returns SEVERAL result sets, and
        /// names the tables in the order they come back.
        ///
        /// WHY THIS EXISTS
        /// This is the disconnected half of ADO.NET, and it is here for the case
        /// a DataReader handles badly: a parent collection and its children.
        /// Reading them with a reader means either one query per parent - which
        /// is what OrderRepository did, 19 round trips to show 18 orders - or a
        /// single flat join whose parent columns repeat on every child row and
        /// have to be de-duplicated by hand.
        ///
        /// A DataSet holds both result sets as they are, a DataRelation expresses
        /// the key between them, and DataRow.GetChildRows then walks it. One
        /// round trip, no repeated columns, and the relationship stated once.
        ///
        /// The caller names the tables rather than taking "Table", "Table1" so
        /// that the projection reads as Tables["Orders"] and a change to the
        /// statement order fails loudly instead of silently swapping them.
        /// </summary>
        public static DataSet FillSet(string sql, ParameterBinder bind, params string[] tableNames)
        {
            if (tableNames == null || tableNames.Length == 0)
            {
                throw new ArgumentException("At least one table name is required.", "tableNames");
            }

            DataSet set = new DataSet();

            // Without this the DataSet picks up the thread's culture, and a
            // DataColumn.Expression or a RowFilter written against it would then
            // parse numbers and dates differently on a machine with a different
            // locale.
            set.Locale = CultureInfo.InvariantCulture;

            WithConnection(connection =>
            {
                using (SqlCommand command = CreateCommand(connection, null, sql, bind))
                using (SqlDataAdapter adapter = new SqlDataAdapter(command))
                {
                    // Maps the adapter's default names onto the caller's: the
                    // first result set is "Table", the rest "Table1", "Table2".
                    adapter.TableMappings.Add("Table", tableNames[0]);
                    for (int i = 1; i < tableNames.Length; i++)
                    {
                        adapter.TableMappings.Add(
                            "Table" + i.ToString(CultureInfo.InvariantCulture), tableNames[i]);
                    }

                    adapter.Fill(set);
                }
            });

            return set;
        }

        // -----------------------------------------------------------------
        // DataRow helpers
        //
        // The same job as the SqlDataReader helpers further down, for the
        // disconnected path: a DataRow holds DBNull.Value for a NULL column, so
        // a direct cast throws exactly as it would from a reader.
        // -----------------------------------------------------------------

        public static string GetString(DataRow row, string column)
        {
            object value = row[column];
            return value == DBNull.Value ? null : Convert.ToString(value, CultureInfo.InvariantCulture);
        }

        public static int GetInt32(DataRow row, string column, int fallback = 0)
        {
            object value = row[column];
            return value == DBNull.Value ? fallback : Convert.ToInt32(value, CultureInfo.InvariantCulture);
        }

        public static int? GetNullableInt32(DataRow row, string column)
        {
            object value = row[column];
            return value == DBNull.Value
                ? (int?)null
                : Convert.ToInt32(value, CultureInfo.InvariantCulture);
        }

        public static decimal GetDecimal(DataRow row, string column, decimal fallback = 0m)
        {
            object value = row[column];
            return value == DBNull.Value
                ? fallback
                : Convert.ToDecimal(value, CultureInfo.InvariantCulture);
        }

        public static DateTime GetDateTime(DataRow row, string column)
        {
            object value = row[column];
            return value == DBNull.Value
                ? DateTime.MinValue
                : Convert.ToDateTime(value, CultureInfo.InvariantCulture);
        }

        // -----------------------------------------------------------------
        // Writes
        // -----------------------------------------------------------------

        /// <summary>Runs an INSERT/UPDATE/DELETE and returns the rows affected.</summary>
        public static int Execute(string sql, ParameterBinder bind)
        {
            return WithConnection(connection => Execute(connection, null, sql, bind));
        }

        /// <summary>Non-query on a caller-owned connection or transaction.</summary>
        public static int Execute(SqlConnection connection, SqlTransaction transaction,
                                  string sql, ParameterBinder bind)
        {
            using (SqlCommand command = CreateCommand(connection, transaction, sql, bind))
            {
                return command.ExecuteNonQuery();
            }
        }

        /// <summary>
        /// Runs an INSERT and returns the identity it generated. The SQL must end
        /// in an OUTPUT clause or SELECT of the new id - SCOPE_IDENTITY() is left
        /// to the caller so the statement stays visible at the call site.
        /// </summary>
        public static int ExecuteInsert(string sql, ParameterBinder bind)
        {
            return WithConnection(connection => ExecuteInsert(connection, null, sql, bind));
        }

        /// <summary>Identity INSERT on a caller-owned connection or transaction.</summary>
        public static int ExecuteInsert(SqlConnection connection, SqlTransaction transaction,
                                        string sql, ParameterBinder bind)
        {
            return Scalar(connection, transaction, sql, bind, 0);
        }

        // -----------------------------------------------------------------
        // Command construction
        // -----------------------------------------------------------------

        /// <summary>
        /// The single place a SqlCommand is built. Parameters only ever arrive
        /// through the binder, so no caller can concatenate a value into SQL even
        /// by accident - that is what keeps this application free of injection.
        /// </summary>
        private static SqlCommand CreateCommand(SqlConnection connection, SqlTransaction transaction,
                                                string sql, ParameterBinder bind)
        {
            if (connection == null)
            {
                throw new ArgumentNullException("connection");
            }

            if (string.IsNullOrWhiteSpace(sql))
            {
                throw new ArgumentException("SQL text is required.", "sql");
            }

            SqlCommand command = new SqlCommand(sql, connection);
            try
            {
                command.CommandType = CommandType.Text;
                command.CommandTimeout = CommandTimeoutSeconds;

                if (transaction != null)
                {
                    command.Transaction = transaction;
                }

                if (bind != null)
                {
                    bind(command.Parameters);
                }

                return command;
            }
            catch
            {
                // The caller never sees this command, so it has to be disposed here
                // or the binder throwing would leak it.
                command.Dispose();
                throw;
            }
        }

        // -----------------------------------------------------------------
        // Error policy
        // -----------------------------------------------------------------

        /// <summary>
        /// Routes an exception to <see cref="OnError"/>. Reporting must never be
        /// the reason a request fails, so a broken logger is swallowed.
        /// </summary>
        public static void Report(Exception ex, string context)
        {
            try
            {
                Action<Exception, string> handler = OnError;
                if (handler != null)
                {
                    handler(ex, context);
                }
            }
            catch
            {
                // Intentionally ignored.
            }
        }

        /// <summary>
        /// Runs a read and falls back to <paramref name="fallback"/> if the
        /// database is unreachable, rather than letting a page crash. Reads only:
        /// a failed write must surface, never be reported as done.
        /// </summary>
        public static T SafeRead<T>(Func<T> read, T fallback, string context)
        {
            if (read == null)
            {
                return fallback;
            }

            try
            {
                return read();
            }
            catch (SqlException ex)
            {
                Report(ex, context);
                return fallback;
            }
            catch (ConfigurationErrorsException ex)
            {
                Report(ex, context);
                return fallback;
            }
            catch (InvalidOperationException ex)
            {
                // Thrown when the connection cannot be opened at all.
                Report(ex, context);
                return fallback;
            }
        }

        // -----------------------------------------------------------------
        // Reader helpers
        //
        // DBNull is the single most common source of InvalidCastException in an
        // ADO.NET codebase, so every nullable column is read through one of these
        // instead of a cast at the call site.
        // -----------------------------------------------------------------

        public static string GetString(SqlDataReader reader, string column)
        {
            int i = reader.GetOrdinal(column);
            return reader.IsDBNull(i) ? null : reader.GetString(i);
        }

        public static int GetInt32(SqlDataReader reader, string column, int fallback = 0)
        {
            int i = reader.GetOrdinal(column);
            return reader.IsDBNull(i) ? fallback : reader.GetInt32(i);
        }

        public static int? GetNullableInt32(SqlDataReader reader, string column)
        {
            int i = reader.GetOrdinal(column);
            return reader.IsDBNull(i) ? (int?)null : reader.GetInt32(i);
        }

        public static decimal GetDecimal(SqlDataReader reader, string column, decimal fallback = 0m)
        {
            int i = reader.GetOrdinal(column);
            return reader.IsDBNull(i) ? fallback : reader.GetDecimal(i);
        }

        public static decimal? GetNullableDecimal(SqlDataReader reader, string column)
        {
            int i = reader.GetOrdinal(column);
            return reader.IsDBNull(i) ? (decimal?)null : reader.GetDecimal(i);
        }

        public static bool GetBoolean(SqlDataReader reader, string column, bool fallback = false)
        {
            int i = reader.GetOrdinal(column);
            return reader.IsDBNull(i) ? fallback : reader.GetBoolean(i);
        }

        public static byte GetByte(SqlDataReader reader, string column, byte fallback = 0)
        {
            int i = reader.GetOrdinal(column);
            return reader.IsDBNull(i) ? fallback : reader.GetByte(i);
        }

        public static DateTime GetDateTime(SqlDataReader reader, string column)
        {
            int i = reader.GetOrdinal(column);
            return reader.IsDBNull(i) ? DateTime.MinValue : reader.GetDateTime(i);
        }

        public static DateTime? GetNullableDateTime(SqlDataReader reader, string column)
        {
            int i = reader.GetOrdinal(column);
            return reader.IsDBNull(i) ? (DateTime?)null : reader.GetDateTime(i);
        }

        // -----------------------------------------------------------------
        // Parameter helpers
        // -----------------------------------------------------------------

        /// <summary>
        /// Adds a parameter, turning a null/empty string into DBNull so a nullable
        /// column stores NULL rather than an empty string.
        /// </summary>
        public static SqlParameter AddString(SqlParameterCollection parameters, string name,
                                             SqlDbType type, int size, string value)
        {
            SqlParameter parameter = parameters.Add(name, type, size);
            parameter.Value = string.IsNullOrWhiteSpace(value) ? (object)DBNull.Value : value.Trim();
            return parameter;
        }

        /// <summary>Adds a parameter whose value may legitimately be null.</summary>
        public static SqlParameter AddNullable(SqlParameterCollection parameters, string name,
                                               SqlDbType type, object value)
        {
            SqlParameter parameter = parameters.Add(name, type);
            parameter.Value = value ?? DBNull.Value;
            return parameter;
        }
    }

    // ----- was PasswordHasher.cs -----
    /// <summary>
    /// Password hashing for both customer and administrator accounts.
    ///
    /// PBKDF2-HMAC-SHA256, 100 000 iterations, a fresh 128-bit salt per account
    /// and a 256-bit derived key. Replaces the plaintext comparison the old
    /// in-memory AuthHelper did (<c>string.Equals(user.Password, password)</c>),
    /// so a copy of the Users table no longer hands over every account.
    ///
    /// Storage uses both columns the schema already defines:
    ///   Users.PasswordHash  "PBKDF2-SHA256$100000$&lt;base64 32-byte key&gt;"
    ///   Users.PasswordSalt  "&lt;base64 16-byte salt&gt;"
    /// The algorithm and iteration count travel with the hash, so the cost can be
    /// raised later without invalidating existing rows: Verify reads whatever the
    /// stored string says and <see cref="NeedsRehash"/> reports when a row is
    /// below the current policy.
    /// </summary>
    public static class PasswordHasher
    {
        private const string AlgorithmId = "PBKDF2-SHA256";
        private const char FieldSeparator = '$';

        // Technical configuration, not business data. Raise Iterations as hardware
        // improves; existing rows keep verifying with the count stored in them.
        private const int Iterations = 100000;
        private const int SaltBytes = 16;
        private const int KeyBytes = 32;

        /// <summary>
        /// What the seed script writes into PasswordHash for an account whose
        /// password has deliberately not been set. It is not a valid hash, so
        /// <see cref="Verify"/> rejects every password against it - the account
        /// exists but cannot be logged into until a real password is set.
        /// </summary>
        public const string UnusablePasswordHash = "!SET-ME!";

        /// <summary>
        /// Derives a hash and salt for a new or changed password.
        /// </summary>
        public static void Create(string password, out string hash, out string salt)
        {
            if (string.IsNullOrEmpty(password))
            {
                throw new ArgumentException("Password is required.", "password");
            }

            byte[] saltBytes = new byte[SaltBytes];
            using (RNGCryptoServiceProvider rng = new RNGCryptoServiceProvider())
            {
                rng.GetBytes(saltBytes);
            }

            byte[] keyBytes = Derive(password, saltBytes, Iterations, KeyBytes);

            salt = Convert.ToBase64String(saltBytes);
            hash = AlgorithmId + FieldSeparator +
                   Iterations.ToString(System.Globalization.CultureInfo.InvariantCulture) +
                   FieldSeparator + Convert.ToBase64String(keyBytes);
        }

        /// <summary>
        /// Checks a candidate password against a stored hash and salt. Returns
        /// false - never throws - for anything unparseable, so a corrupt or
        /// placeholder row fails closed instead of taking the login page down.
        /// </summary>
        public static bool Verify(string password, string storedHash, string storedSalt)
        {
            if (string.IsNullOrEmpty(password) ||
                string.IsNullOrWhiteSpace(storedHash) ||
                string.IsNullOrWhiteSpace(storedSalt))
            {
                return false;
            }

            // An account seeded without a password. Rejected here rather than
            // being allowed to parse as something.
            if (string.Equals(storedHash.Trim(), UnusablePasswordHash, StringComparison.Ordinal))
            {
                return false;
            }

            string[] parts = storedHash.Trim().Split(FieldSeparator);
            if (parts.Length != 3)
            {
                return false;
            }

            if (!string.Equals(parts[0], AlgorithmId, StringComparison.Ordinal))
            {
                return false;
            }

            int iterations;
            if (!int.TryParse(parts[1], System.Globalization.NumberStyles.Integer,
                              System.Globalization.CultureInfo.InvariantCulture, out iterations) ||
                iterations < 1000 || iterations > 10000000)
            {
                return false;
            }

            byte[] expected;
            byte[] saltBytes;
            try
            {
                expected = Convert.FromBase64String(parts[2]);
                saltBytes = Convert.FromBase64String(storedSalt.Trim());
            }
            catch (FormatException)
            {
                return false;
            }

            if (expected.Length == 0 || saltBytes.Length == 0)
            {
                return false;
            }

            byte[] actual = Derive(password, saltBytes, iterations, expected.Length);
            return FixedTimeEquals(expected, actual);
        }

        /// <summary>
        /// True when a stored hash verifies but was produced with weaker settings
        /// than the current policy, so the caller should re-hash the password it
        /// has just proved correct. Callers that do not care can ignore it.
        /// </summary>
        public static bool NeedsRehash(string storedHash)
        {
            if (string.IsNullOrWhiteSpace(storedHash))
            {
                return true;
            }

            string[] parts = storedHash.Trim().Split(FieldSeparator);
            if (parts.Length != 3 || !string.Equals(parts[0], AlgorithmId, StringComparison.Ordinal))
            {
                return true;
            }

            int iterations;
            return !int.TryParse(parts[1], System.Globalization.NumberStyles.Integer,
                                 System.Globalization.CultureInfo.InvariantCulture, out iterations)
                   || iterations < Iterations;
        }

        /// <summary>
        /// Hashes a one-time password for storage in PasswordResetTokens.OtpHash.
        ///
        /// Deliberately NOT the PBKDF2 above: a reset token is checked on a path
        /// that also has a 1-minute expiry, a 5-attempt cap and single use, and
        /// the OTP is compared on every verify post, so 100 000 iterations would
        /// be a self-inflicted denial of service. The guessing space is small
        /// either way, so what protects the OTP is the expiry and the attempt
        /// cap - the hash is here so a database dump does not hand over OTPs that
        /// are still live.
        ///
        /// The salt is the token's own random value, which is why this takes one.
        /// </summary>
        public static string HashOtp(string otp, string tokenSalt)
        {
            if (string.IsNullOrEmpty(otp))
            {
                throw new ArgumentException("OTP is required.", "otp");
            }

            if (string.IsNullOrEmpty(tokenSalt))
            {
                throw new ArgumentException("Token salt is required.", "tokenSalt");
            }

            using (SHA256 sha = SHA256.Create())
            {
                byte[] input = Encoding.UTF8.GetBytes(tokenSalt + FieldSeparator + otp);
                return Convert.ToBase64String(sha.ComputeHash(input));
            }
        }

        /// <summary>Constant-time comparison of a candidate OTP hash.</summary>
        public static bool VerifyOtp(string otp, string storedOtpHash, string tokenSalt)
        {
            if (string.IsNullOrEmpty(otp) ||
                string.IsNullOrWhiteSpace(storedOtpHash) ||
                string.IsNullOrEmpty(tokenSalt))
            {
                return false;
            }

            string candidate;
            try
            {
                candidate = HashOtp(otp, tokenSalt);
            }
            catch (ArgumentException)
            {
                return false;
            }

            byte[] expected;
            byte[] actual;
            try
            {
                expected = Convert.FromBase64String(storedOtpHash.Trim());
                actual = Convert.FromBase64String(candidate);
            }
            catch (FormatException)
            {
                return false;
            }

            return FixedTimeEquals(expected, actual);
        }

        /// <summary>A cryptographically random salt for a reset token.</summary>
        public static string NewTokenSalt()
        {
            byte[] bytes = new byte[SaltBytes];
            using (RNGCryptoServiceProvider rng = new RNGCryptoServiceProvider())
            {
                rng.GetBytes(bytes);
            }
            return Convert.ToBase64String(bytes);
        }

        private static byte[] Derive(string password, byte[] salt, int iterations, int length)
        {
            // The HashAlgorithmName overload is .NET Framework 4.7.2+, which is
            // this project's target. Without it Rfc2898DeriveBytes would silently
            // be PBKDF2-HMAC-SHA1.
            using (Rfc2898DeriveBytes pbkdf2 =
                new Rfc2898DeriveBytes(password, salt, iterations, HashAlgorithmName.SHA256))
            {
                return pbkdf2.GetBytes(length);
            }
        }

        /// <summary>
        /// Length-independent, value-independent comparison. A plain SequenceEqual
        /// returns as soon as two bytes differ, which leaks how much of a hash was
        /// matched.
        /// </summary>
        private static bool FixedTimeEquals(byte[] left, byte[] right)
        {
            if (left == null || right == null)
            {
                return false;
            }

            int difference = left.Length ^ right.Length;
            for (int i = 0; i < left.Length && i < right.Length; i++)
            {
                difference |= left[i] ^ right[i];
            }

            return difference == 0;
        }
    }

    // ----- was EmailService.cs -----
    /// <summary>
    /// Fills in the subject and body of an outgoing message. The service owns the
    /// transport, the credentials and the error policy; the caller owns the
    /// content. Keeping them apart is why this is a delegate and not a dozen
    /// overloads of Send.
    /// </summary>
    public delegate void MessageComposer(MailMessage message);

    /// <summary>
    /// Authenticated SMTP delivery via System.Net.Mail.
    ///
    /// Every setting comes from Web.config appSettings - no host, port, address or
    /// credential is written in C#. The real username and password belong in
    /// App_Data\smtp.local.config, which Web.config pulls in through the
    /// appSettings file= attribute and .gitignore keeps out of the repository.
    ///
    /// The contract that matters to the reset flow: <see cref="TrySend"/> returns
    /// true only when SmtpClient.Send completed without throwing. The caller uses
    /// that to decide whether to commit the OTP, so an OTP is never recorded as
    /// sent when the mail did not leave.
    /// </summary>
    public static class EmailService
    {
        private const int DefaultPort = 587;
        private const int DefaultTimeoutMs = 20000;

        /// <summary>
        /// Shown to the visitor when mail cannot be delivered. Deliberately free of
        /// host names, usernames and exception text - the detail goes to the log.
        /// </summary>
        public const string DeliveryFailedMessage =
            "We could not send the email just now. Please try again in a moment.";

        /// <summary>
        /// Shown when the server has no SMTP configuration at all, which is a
        /// deployment problem rather than a transient failure.
        /// </summary>
        public const string NotConfiguredMessage =
            "Email delivery is not configured on this server, so a code cannot be sent. " +
            "Please contact the site administrator.";

        /// <summary>
        /// Receives every delivery failure. Set once at startup so this class does
        /// not need to know how the application logs.
        /// </summary>
        public static Action<Exception, string> OnError { get; set; }

        /// <summary>
        /// The delivery step itself. Null means the real SmtpClient, which is
        /// the only thing production ever uses.
        ///
        /// An automated test assigns a mock here so the test run neither opens a
        /// socket nor mails a real person: everything above this line - the
        /// configuration checks, the From address, the subject and both body
        /// views - is still exercised exactly as it is in production, and only
        /// the wire is replaced.
        /// </summary>
        public static Action<MailMessage> Transport { get; set; }

        private static string Setting(string key)
        {
            return ConfigurationManager.AppSettings[key];
        }

        /// <summary>
        /// Names the setting(s) actually missing, for the log line that explains
        /// why nothing was sent.
        ///
        /// This used to say "SmtpHost is not set" whatever was wrong, which sent
        /// a real debugging session looking at the host when the host was fine
        /// and the App Password was the blank one. A diagnostic that names the
        /// wrong setting is worse than none.
        /// </summary>
        private static string MissingSettings()
        {
            List<string> missing = new List<string>();
            if (string.IsNullOrWhiteSpace(Setting("SmtpHost"))) { missing.Add("SmtpHost"); }
            if (string.IsNullOrWhiteSpace(Setting("SmtpUsername"))) { missing.Add("SmtpUsername"); }
            if (string.IsNullOrWhiteSpace(Setting("SmtpPassword"))) { missing.Add("SmtpPassword"); }

            if (missing.Count == 0)
            {
                // IsConfigured and this method disagreeing would itself be a bug.
                return "No SMTP setting is";
            }

            return string.Join(", ", missing.ToArray()) + (missing.Count == 1 ? " is" : " are");
        }

        /// <summary>
        /// True when enough is configured to attempt a send. A blank SmtpHost is
        /// treated as "mail is switched off" rather than as a misconfiguration to
        /// crash on, so the site still runs on a developer machine with no mail
        /// server - the OTP pages then say so instead of silently losing the code.
        /// </summary>
        public static bool IsConfigured
        {
            get
            {
                // All three, not just the host. The host and the From address are
                // not secrets and now ship in Web.config, so testing the host
                // alone would report "configured" on a machine that has never been
                // given an App Password - and the visitor would get a vague
                // "could not send" instead of being told the server is not set up.
                return !string.IsNullOrWhiteSpace(Setting("SmtpHost"))
                    && !string.IsNullOrWhiteSpace(Setting("SmtpUsername"))
                    && !string.IsNullOrWhiteSpace(Setting("SmtpPassword"));
            }
        }

        public static string FromEmail
        {
            get
            {
                string from = Setting("SmtpFromEmail");
                if (!string.IsNullOrWhiteSpace(from))
                {
                    return from.Trim();
                }

                // Many providers reject a From that is not the authenticated user,
                // so fall back to the username before giving up.
                string user = Setting("SmtpUsername");
                return string.IsNullOrWhiteSpace(user) ? null : user.Trim();
            }
        }

        private static string FromName
        {
            get
            {
                string name = Setting("SmtpFromName");
                return string.IsNullOrWhiteSpace(name) ? "Sabzify" : name.Trim();
            }
        }

        private static int Port
        {
            get { return ReadInt("SmtpPort", DefaultPort); }
        }

        private static int TimeoutMs
        {
            get { return ReadInt("SmtpTimeoutMs", DefaultTimeoutMs); }
        }

        private static bool EnableSsl
        {
            get
            {
                bool value;
                string raw = Setting("SmtpEnableSsl");
                // Default to true: an unset value must not silently downgrade the
                // connection to plaintext.
                return string.IsNullOrWhiteSpace(raw) || !bool.TryParse(raw.Trim(), out value) || value;
            }
        }

        private static int ReadInt(string key, int fallback)
        {
            int value;
            string raw = Setting(key);
            if (!string.IsNullOrWhiteSpace(raw) &&
                int.TryParse(raw.Trim(), NumberStyles.Integer, CultureInfo.InvariantCulture, out value) &&
                value > 0)
            {
                return value;
            }
            return fallback;
        }

        /// <summary>
        /// Sends one message. Returns true only on a completed send.
        /// <paramref name="friendlyError"/> is safe to show to the visitor.
        /// </summary>
        public static bool TrySend(string recipient, MessageComposer compose, out string friendlyError)
        {
            friendlyError = null;

            if (string.IsNullOrWhiteSpace(recipient) || compose == null)
            {
                friendlyError = DeliveryFailedMessage;
                return false;
            }

            if (!IsConfigured)
            {
                friendlyError = NotConfiguredMessage;
                Report(new ConfigurationErrorsException(
                    MissingSettings() + " not set in appSettings; no mail can be sent."),
                    "EmailService.TrySend");
                return false;
            }

            string from = FromEmail;
            if (string.IsNullOrWhiteSpace(from))
            {
                friendlyError = NotConfiguredMessage;
                Report(new ConfigurationErrorsException(
                    "Neither SmtpFromEmail nor SmtpUsername is set in appSettings."), "EmailService.TrySend");
                return false;
            }

            try
            {
                using (MailMessage message = new MailMessage())
                {
                    message.From = new MailAddress(from, FromName);
                    message.To.Add(new MailAddress(recipient.Trim()));
                    compose(message);

                    Action<MailMessage> mock = Transport;
                    if (mock != null)
                    {
                        mock(message);
                    }
                    else
                    {
                        using (SmtpClient client = new SmtpClient(Setting("SmtpHost").Trim(), Port))
                        {
                            client.EnableSsl = EnableSsl;
                            client.Timeout = TimeoutMs;
                            client.DeliveryMethod = SmtpDeliveryMethod.Network;

                            string username = Setting("SmtpUsername");
                            if (string.IsNullOrWhiteSpace(username))
                            {
                                // An unauthenticated relay is legitimate on an internal
                                // host, so this is allowed - but UseDefaultCredentials
                                // must be false either way or the worker process's own
                                // identity gets offered to the server.
                                client.UseDefaultCredentials = false;
                            }
                            else
                            {
                                client.UseDefaultCredentials = false;
                                // Trim the password as well as the username. An
                                // App Password copied out of Google arrives with
                                // trailing whitespace often enough, and an
                                // untrimmed one fails as a plain 535 - which
                                // System.Net.Mail then disguises as a dropped
                                // connection (see Classify). Trim only: spaces
                                // INSIDE a password are legal on other servers,
                                // so they are reported rather than stripped.
                                client.Credentials = new NetworkCredential(
                                    username.Trim(), (Setting("SmtpPassword") ?? string.Empty).Trim());
                            }

                            client.Send(message);
                        }
                    }
                }

                return true;
            }
            catch (SmtpException ex)
            {
                // The exception text can name the host and the authenticated user,
                // so it goes to the log and never to the page.
                Report(ex, "EmailService.TrySend to " + Mask(recipient) + " - " + Classify(ex));
                friendlyError = DeliveryFailedMessage;
                return false;
            }
            catch (FormatException ex)
            {
                Report(ex, "EmailService.TrySend bad address");
                friendlyError = DeliveryFailedMessage;
                return false;
            }
            catch (InvalidOperationException ex)
            {
                // Covers WebException too, which derives from this - a separate
                // catch for it would be unreachable.
                Report(ex, "EmailService.TrySend transport - " + Classify(ex));
                friendlyError = DeliveryFailedMessage;
                return false;
            }
        }

        /// <summary>
        /// Names the kind of failure, for the log only.
        ///
        /// WHY THIS EXISTS
        /// System.Net.Mail does not throw when the server rejects AUTH. It reads
        /// the 535, gives up on that mechanism, falls out of the loop and carries
        /// on unauthenticated - but Gmail has already hung up, so the next read,
        /// the one for the reply to MAIL FROM, fails with
        /// "net_io_connectionclosed". The logged exception therefore reads as a
        /// network fault with a stack through SmtpTransport.SendMail, while the
        /// real answer is a bad or revoked App Password. That mis-reading cost a
        /// debugging session; this method is here so it costs nobody another one.
        ///
        /// The returned text is a category and a hint - never the username, the
        /// password or the server's raw reply - and it only ever reaches the
        /// error log, never the page.
        /// </summary>
        private static string Classify(Exception ex)
        {
            bool credentialsOffered = !string.IsNullOrWhiteSpace(Setting("SmtpUsername"));

            // Google shows an App Password as four groups of four. Pasted in
            // that form it is 19 characters, SMTP AUTH sends it verbatim, and
            // Gmail answers 535 - which arrives here looking like a network
            // fault. Saying so by shape costs nothing and never reveals the
            // value; only the presence of an inner space is reported.
            string secret = Setting("SmtpPassword");
            string spacingHint = secret != null && secret.Trim().IndexOf(' ') >= 0
                ? " NOTE: the configured SmtpPassword contains a space. A Gmail App Password must be "
                  + "stored as the 16 characters WITHOUT the spaces Google displays between the groups."
                : string.Empty;

            for (Exception current = ex; current != null; current = current.InnerException)
            {
                if (current is AuthenticationException)
                {
                    return "TLS: the secure handshake with the SMTP host failed";
                }

                if (current is SocketException)
                {
                    return "NETWORK: the SMTP host could not be reached";
                }

                if (current is SmtpFailedRecipientException)
                {
                    return "RECIPIENT: the server refused the destination address";
                }

                SmtpException smtp = current as SmtpException;
                if (smtp != null && IsAuthStatus(smtp))
                {
                    return "AUTH: the server refused the credentials." + spacingHint;
                }

                IOException io = current as IOException;
                if (io != null && io.Message != null &&
                    io.Message.IndexOf("net_io_connectionclosed", StringComparison.OrdinalIgnoreCase) >= 0)
                {
                    return credentialsOffered
                        ? "AUTH (most likely): the server closed the connection without replying, which is "
                          + "how a rejected SMTP AUTH reaches this code. Check that SmtpPassword is a current "
                          + "App Password and that SmtpUsername is the exact account that generated it."
                          + spacingHint
                        : "NETWORK: the server closed the connection without replying";
                }
            }

            return "UNCLASSIFIED: see the exception below";
        }

        /// <summary>
        /// True when an SmtpException is the framework's way of saying the
        /// credentials were not accepted. The status code is checked first
        /// because it is not localised; the message scan is the fallback for the
        /// paths that leave the code at a generic value.
        /// </summary>
        private static bool IsAuthStatus(SmtpException smtp)
        {
            if (smtp.StatusCode == SmtpStatusCode.ClientNotPermitted ||
                smtp.StatusCode == SmtpStatusCode.MustIssueStartTlsFirst)
            {
                return true;
            }

            string text = smtp.Message;
            return !string.IsNullOrEmpty(text) &&
                   (text.IndexOf("5.7.8", StringComparison.Ordinal) >= 0 ||
                    text.IndexOf("not authenticated", StringComparison.OrdinalIgnoreCase) >= 0 ||
                    text.IndexOf("Authentication Required", StringComparison.OrdinalIgnoreCase) >= 0);
        }

        /// <summary>
        /// The password-reset OTP mail. The OTP itself is in the body and nowhere
        /// else: it is not logged, not put in the subject and not echoed to the
        /// page.
        /// </summary>
        public static bool TrySendOtp(string recipient, string otp, bool forAdmin,
                                      int validMinutes, out string friendlyError)
        {
            string audience = forAdmin ? "administrator" : "customer";

            return TrySend(recipient, message =>
            {
                message.Subject = "Your Sabzify password reset code";
                message.IsBodyHtml = false;
                message.Body = string.Format(
                    CultureInfo.InvariantCulture,
                    "Someone asked to reset the password for this Sabzify {0} account.\r\n\r\n" +
                    "Your verification code is: {1}\r\n\r\n" +
                    "The code expires in {2} minute{3}. It can be used once.\r\n\r\n" +
                    "If this was not you, you can ignore this email - your password has not changed.\r\n\r\n" +
                    "- Sabzify\r\n",
                    audience, otp, validMinutes, validMinutes == 1 ? string.Empty : "s");
            }, out friendlyError);
        }

        /// <summary>
        /// Sends the password-reset LINK.
        ///
        /// Both an HTML and a plain-text view go out: a client that blocks HTML
        /// still shows a working address rather than an empty message. The link
        /// appears twice on purpose - as a button and as literal text - because
        /// some clients strip the anchor but leave the text copyable.
        ///
        /// Nothing here reveals whether the address is registered; this method is
        /// only ever reached for an account that exists, and the caller returns
        /// the same wording either way.
        /// </summary>
        public static bool TrySendResetLink(string recipient, string resetUrl, bool forAdmin,
                                            int validMinutes, out string friendlyError)
        {
            string audience = forAdmin ? "administrator" : "customer";
            string safeUrl = HttpUtility.HtmlAttributeEncode(resetUrl);
            string shownUrl = HttpUtility.HtmlEncode(resetUrl);
            string minutes = validMinutes + (validMinutes == 1 ? " minute" : " minutes");

            return TrySend(recipient, message =>
            {
                message.Subject = "Sabzify - Password Reset Request";

                string text = string.Format(
                    CultureInfo.InvariantCulture,
                    "Reset your Sabzify password\r\n\r\n" +
                    "Someone asked to reset the password for this Sabzify {0} account.\r\n\r\n" +
                    "Open this link to choose a new password:\r\n{1}\r\n\r\n" +
                    "The link expires in {2} and can be used once.\r\n\r\n" +
                    "If this was not you, you can ignore this email - your password has not changed.\r\n\r\n" +
                    "- Sabzify\r\n",
                    audience, resetUrl, minutes);

                string html = string.Format(
                    CultureInfo.InvariantCulture,
                    "<html><body style=\"margin:0;padding:24px;background:#F4F7F3;" +
                    "font-family:Segoe UI,Helvetica,Arial,sans-serif;color:#111827;\">" +
                    "<div style=\"max-width:520px;margin:0 auto;background:#FFFFFF;border:1px solid #E6EAE3;" +
                    "border-radius:12px;padding:28px;\">" +
                    "<p style=\"margin:0 0 4px;font-size:20px;font-weight:700;color:#1F7A3A;\">Sabzify</p>" +
                    "<h1 style=\"margin:0 0 14px;font-size:19px;font-weight:600;\">Reset your password</h1>" +
                    "<p style=\"margin:0 0 18px;font-size:14px;line-height:1.55;color:#374151;\">" +
                    "Someone asked to reset the password for this Sabzify {0} account. " +
                    "Choose a new password using the button below.</p>" +
                    "<p style=\"margin:0 0 20px;\">" +
                    "<a href=\"{1}\" style=\"display:inline-block;padding:12px 26px;border-radius:8px;" +
                    "background:#1F7A3A;color:#FFFFFF;font-size:15px;font-weight:600;" +
                    "text-decoration:none;\">Reset Password</a></p>" +
                    "<p style=\"margin:0 0 18px;font-size:12px;line-height:1.5;color:#6B7280;\">" +
                    "If the button does not work, copy this address into your browser:<br />" +
                    "<span style=\"word-break:break-all;color:#374151;\">{2}</span></p>" +
                    "<p style=\"margin:0 0 18px;font-size:13px;line-height:1.5;color:#374151;\">" +
                    "This link expires in <strong>{3}</strong> and can be used once.</p>" +
                    "<p style=\"margin:0;padding-top:16px;border-top:1px solid #EDEFEA;" +
                    "font-size:12px;line-height:1.5;color:#6B7280;\">" +
                    "If this was not you, you can ignore this email - your password has not changed.</p>" +
                    "</div></body></html>",
                    audience, safeUrl, shownUrl, minutes);

                // Body stays the plain-text view and the HTML goes on as an
                // alternate, so IsBodyHtml must remain false or the text view
                // would be sent marked as HTML.
                message.IsBodyHtml = false;
                message.Body = text;
                message.AlternateViews.Add(
                    AlternateView.CreateAlternateViewFromString(html, null, MediaTypeNames.Text.Html));
            }, out friendlyError);
        }

        /// <summary>
        /// Keeps a recipient out of the log in full, so an error log is not also a
        /// list of which addresses asked for a reset.
        /// </summary>
        private static string Mask(string email)
        {
            if (string.IsNullOrWhiteSpace(email))
            {
                return "(none)";
            }

            string trimmed = email.Trim();
            int at = trimmed.IndexOf('@');
            if (at <= 0)
            {
                return "***";
            }

            return trimmed.Substring(0, 1) + "***" + trimmed.Substring(at);
        }

        private static void Report(Exception ex, string context)
        {
            try
            {
                Action<Exception, string> handler = OnError;
                if (handler != null)
                {
                    handler(ex, context);
                }
            }
            catch
            {
                // Logging must never break a send.
            }
        }
    }

    // ----- was PasswordResetService.cs -----
    /// <summary>Which table an account lives in. Never taken from the browser.</summary>
    public enum ResetAccountType
    {
        User = 0,
        Admin = 1
    }

    /// <summary>
    /// The result of a reset-flow step. <see cref="Message"/> is always safe to
    /// render: it never contains an OTP, an SMTP detail or an exception.
    /// </summary>
    public sealed class ResetOutcome
    {
        public bool Success { get; set; }
        public string Message { get; set; }

        /// <summary>
        /// Seconds the visitor must wait before another OTP can be sent. 0 when a
        /// resend is allowed now. Drives the on-page countdown - which is a
        /// convenience, not the control: the cooldown is enforced here.
        /// </summary>
        public int SecondsUntilResend { get; set; }

        /// <summary>Seconds left before the current OTP expires. 0 when none is live.</summary>
        public int SecondsUntilExpiry { get; set; }

        public static ResetOutcome Fail(string message)
        {
            return new ResetOutcome { Success = false, Message = message };
        }

        public static ResetOutcome Ok(string message)
        {
            return new ResetOutcome { Success = true, Message = message };
        }
    }

    /// <summary>
    /// The password-reset OTP workflow, shared by customers and administrators
    /// through one dbo.PasswordResetTokens table.
    ///
    /// WHAT THIS REPLACES
    /// The previous implementation kept the code in ASP.NET Session: one pending
    /// reset per browser, lost on an app-pool recycle, invisible to any other
    /// server, and with nothing to deliver it - AuthHelper wrote the code to the
    /// trace log and, in debug builds, to a file under App_Data.
    ///
    /// THE RULES, AND WHERE EACH ONE IS ENFORCED
    ///   OTP is 6 cryptographically random digits        NewOtp()
    ///   Expires exactly 60s after issue, by server time SQL: DATEADD on SYSUTCDATETIME()
    ///   Stored as a salted hash, never plaintext        PasswordHasher.HashOtp
    ///   Resend refused within 30s of the last send      SQL: DATEDIFF on LastSentUtc
    ///   A resend kills the previous OTP                 one transaction + UX_..._OneActive
    ///   At most 5 verification attempts                 Attempts column + CK constraint
    ///   At most 5 deliveries per token                  SendCount column + CK constraint
    ///   At most 10 requests per address per hour        RequestsInLastHour()
    ///   Single use                                      IsUsed / IsActive, set in the
    ///                                                   same transaction as the password
    ///   Never says whether an address is registered     identical outcome either way
    ///   Never recorded as sent if SMTP failed           the send runs INSIDE the transaction
    ///
    /// WHY THE EMAIL IS SENT INSIDE THE TRANSACTION
    /// The requirement is that an OTP must never be recorded as delivered when the
    /// mail did not leave, and that a failed send must not consume the cooldown.
    /// Doing the send between two committed statements cannot give that: the
    /// process can stop in the gap. So the token row is written, the mail is sent,
    /// and the transaction commits only if the send returned. If it throws or
    /// returns false, everything rolls back and the account is exactly as it was.
    ///
    /// The cost is that a Serializable transaction is held open for the duration
    /// of an SMTP round trip. The locks are range locks on this address's own key
    /// range in IX_PasswordResetTokens_Lookup, so what blocks is a second
    /// concurrent request for the SAME address - which is precisely what has to be
    /// serialised for the cooldown to be unbypassable. Other visitors are
    /// unaffected. SmtpTimeoutMs bounds how long that can last.
    /// </summary>
    public static class PasswordResetService
    {
        /// <summary>Lifetime of an OTP. Exactly one minute, measured by the database.</summary>
        public const int OtpValidSeconds = 60;

        /// <summary>
        /// Lifetime of an emailed reset LINK. Ten minutes, measured by the
        /// database exactly as the OTP is.
        ///
        /// Longer than the 60-second OTP on purpose and safely so: the secret in
        /// a link is <see cref="ResetTokenBytes"/> bytes of cryptographic
        /// randomness rather than six digits, so the window does not have to
        /// compensate for a small search space. Every other protection is shared
        /// with the OTP path - one active token per account, at most
        /// <see cref="MaxAttempts"/> attempts, at most <see cref="MaxSendsPerToken"/>
        /// deliveries, <see cref="MaxRequestsPerHour"/> requests per hour, stored
        /// only as a salted hash, and single use.
        /// </summary>
        public const int LinkValidSeconds = 600;

        /// <summary>
        /// Size of the secret carried in a reset link: 256 bits. Rendered
        /// base64url it is 43 characters, which survives an email client's line
        /// wrapping and needs no escaping in a query string.
        /// </summary>
        private const int ResetTokenBytes = 32;

        /// <summary>Minimum gap between two OTP deliveries for one account.</summary>
        public const int ResendCooldownSeconds = 30;

        /// <summary>Verification attempts before the token is destroyed. Matches CK_PasswordResetTokens_Att.</summary>
        public const int MaxAttempts = 5;

        /// <summary>Deliveries per token. Matches CK_PasswordResetTokens_SendCount.</summary>
        public const int MaxSendsPerToken = 5;

        /// <summary>New reset requests allowed per address per hour.</summary>
        public const int MaxRequestsPerHour = 10;

        /// <summary>
        /// How long a token stays usable after its OTP has been verified, for
        /// flows that collect the new password on a later page (the admin flow
        /// does: VerifyCode.aspx then ResetPassword.aspx).
        ///
        /// This is NOT a relaxation of the one-minute rule. The OTP itself must be
        /// entered within 60 seconds or it is rejected; this window only governs
        /// how long the *already proved* verification is honoured while the
        /// visitor types a new password. Without it a two-page flow would be
        /// impossible to complete. The customer flow collects the code and the new
        /// password on one page and never uses this.
        /// </summary>
        public const int VerifiedWindowSeconds = 600;

        // Deliberately identical for a registered and an unregistered address.
        private const string SentMessage =
            "If that email address has an account, we have sent a 6-digit code to it. " +
            "The code is valid for 1 minute.";

        // Same wording for a registered and an unregistered address, for the same
        // reason as SentMessage: the page must not become an account oracle.
        private const string LinkSentMessage =
            "If that email address has an account, we have sent a password reset link to it. " +
            "The link is valid for 10 minutes and can be used once.";

        private const string InvalidOtpMessage =
            "That code is not correct, or it has expired. Please request a new one.";

        private const string NoLiveTokenMessage =
            "Your reset request has expired. Please start again.";

        private const string TooManyRequestsMessage =
            "Too many reset requests for this address. Please try again later.";

        // -----------------------------------------------------------------
        // Step 1 - request an OTP, or resend one
        // -----------------------------------------------------------------

        /// <summary>
        /// Issues an OTP for <paramref name="email"/> and emails it.
        ///
        /// <paramref name="accountType"/> comes from the calling page, not from
        /// the request: Admin/ForgotPassword.aspx passes Admin and
        /// ForgotPassword.aspx passes User, so a customer cannot drive the admin
        /// branch by posting a field. The account id is then resolved here, from
        /// that one table, and stored on the token - so a later step can only ever
        /// reset the account the OTP was actually issued for.
        ///
        /// <paramref name="isResend"/> only changes the wording and the cooldown
        /// message; both paths enforce the same 30-second rule.
        /// </summary>
        public static ResetOutcome RequestOtp(string email, ResetAccountType accountType, bool isResend)
        {
            if (string.IsNullOrWhiteSpace(email))
            {
                return ResetOutcome.Fail("Please enter your email address.");
            }

            string normalised = email.Trim();

            // Resolve the account server-side. A miss is NOT reported: the same
            // message and timing come back either way, so this page cannot be used
            // to discover which addresses are registered.
            int accountId = ResolveAccountId(normalised, accountType);

            try
            {
                if (accountId <= 0)
                {
                    return new ResetOutcome
                    {
                        Success = true,
                        Message = SentMessage,
                        // A plausible cooldown so the unregistered case looks
                        // exactly like the registered one on screen too.
                        SecondsUntilResend = ResendCooldownSeconds,
                        SecondsUntilExpiry = OtpValidSeconds
                    };
                }

                if (RequestsInLastHour(normalised, accountType) >= MaxRequestsPerHour)
                {
                    return ResetOutcome.Fail(TooManyRequestsMessage);
                }

                return IssueAndSend(normalised, accountType, accountId, isResend,
                                    NewOtp(), OtpValidSeconds, SendOtp, SentMessage,
                                    "A new code is on its way. The previous code no longer works.");
            }
            catch (SqlException ex)
            {
                Db.Report(ex, "PasswordResetService.RequestOtp");
                return ResetOutcome.Fail(
                    "We could not start a password reset just now. Please try again in a moment.");
            }
        }

        /// <summary>
        /// Issues a reset LINK and emails it. This is what the Forgot Password
        /// pages use; <see cref="RequestOtp"/> remains for the older code-entry
        /// screens.
        ///
        /// Everything that protects the OTP protects this too, because it is the
        /// same token row written by the same transaction: one active token per
        /// account, the resend cooldown, the per-token send cap, the per-hour
        /// request cap, salted-hash storage, single use, and rollback if the mail
        /// does not leave. The only differences are the size of the secret and a
        /// ten-minute instead of one-minute lifetime.
        ///
        /// <paramref name="resetPageUrl"/> is the ABSOLUTE url of the page that
        /// will accept the link - supplied by the caller because this class has no
        /// HttpContext of its own and must not guess the host.
        ///
        /// A miss is not reported: an unregistered address gets the same message,
        /// the same cooldown and the same expiry as a registered one.
        /// </summary>
        public static ResetOutcome RequestResetLink(string email, ResetAccountType accountType,
                                                    bool isResend, Uri resetPageUrl)
        {
            if (string.IsNullOrWhiteSpace(email))
            {
                return ResetOutcome.Fail("Please enter your email address.");
            }

            if (resetPageUrl == null || !resetPageUrl.IsAbsoluteUri)
            {
                // A relative or missing url would produce a link that goes
                // nowhere. Better to refuse than to mail a broken reset.
                return ResetOutcome.Fail(
                    "We could not start a password reset just now. Please try again in a moment.");
            }

            string normalised = email.Trim();
            int accountId = ResolveAccountId(normalised, accountType);

            try
            {
                if (accountId <= 0)
                {
                    return new ResetOutcome
                    {
                        Success = true,
                        Message = LinkSentMessage,
                        SecondsUntilResend = ResendCooldownSeconds,
                        SecondsUntilExpiry = LinkValidSeconds
                    };
                }

                if (RequestsInLastHour(normalised, accountType) >= MaxRequestsPerHour)
                {
                    return ResetOutcome.Fail(TooManyRequestsMessage);
                }

                SecretSender sendLink = delegate(string recipient, string secret, bool forAdmin,
                                                 out string friendlyError)
                {
                    return EmailService.TrySendResetLink(
                        recipient,
                        BuildResetLink(resetPageUrl, recipient, accountType, secret),
                        forAdmin, LinkValidSeconds / 60, out friendlyError);
                };

                return IssueAndSend(normalised, accountType, accountId, isResend,
                                    NewResetToken(), LinkValidSeconds, sendLink, LinkSentMessage,
                                    "A new reset link is on its way. The previous link no longer works.");
            }
            catch (SqlException ex)
            {
                Db.Report(ex, "PasswordResetService.RequestResetLink");
                return ResetOutcome.Fail(
                    "We could not start a password reset just now. Please try again in a moment.");
            }
        }

        /// <summary>
        /// The address the email links to. The account is identified so the
        /// landing page can load the right token row; the secret is what proves
        /// the request came from the mailbox owner, and it is checked against the
        /// stored salted hash server-side before anything changes.
        /// </summary>
        private static string BuildResetLink(Uri resetPageUrl, string email,
                                             ResetAccountType accountType, string token)
        {
            return resetPageUrl.GetLeftPart(UriPartial.Path) +
                   "?e=" + Uri.EscapeDataString(email) +
                   "&a=" + Uri.EscapeDataString(ToDbValue(accountType)) +
                   "&t=" + Uri.EscapeDataString(token);
        }

        private static ResetOutcome IssueAndSend(string email, ResetAccountType accountType,
                                                 int accountId, bool isResend,
                                                 string secret, int validSeconds,
                                                 SecretSender send, string sentMessage,
                                                 string resentMessage)
        {
            string salt = PasswordHasher.NewTokenSalt();
            string hash = PasswordHasher.HashOtp(secret, salt);
            string accountTypeValue = ToDbValue(accountType);

            string failure = null;
            int secondsUntilResend = 0;
            bool issued;

            // Serializable so two posts for the same address cannot both read
            // "cooldown elapsed" and both send. See the class comment.
            Func<SqlConnection, SqlTransaction, bool> issue = (connection, transaction) =>
            {
                // The live token for this account, if any, with the cooldown and
                // the send count computed by the database - never by the client,
                // and never from a clock this process owns.
                LiveToken live = Db.QuerySingle(connection, transaction,
                    @"SELECT  TokenId, SendCount,
                              SecondsSinceLastSend = DATEDIFF(SECOND, LastSentUtc, SYSUTCDATETIME())
                      FROM    dbo.PasswordResetTokens WITH (UPDLOCK, HOLDLOCK)
                      WHERE   Email = @Email AND AccountType = @AccountType AND IsActive = 1;",
                    p =>
                    {
                        Db.AddString(p, "@Email", SqlDbType.NVarChar, 256, email);
                        p.Add("@AccountType", SqlDbType.NVarChar, 5).Value = accountTypeValue;
                    },
                    reader => new LiveToken
                    {
                        TokenId = Db.GetInt32(reader, "TokenId"),
                        SendCount = Db.GetInt32(reader, "SendCount"),
                        SecondsSinceLastSend = Db.GetInt32(reader, "SecondsSinceLastSend")
                    });

                if (live != null)
                {
                    int remaining = ResendCooldownSeconds - live.SecondsSinceLastSend;
                    if (remaining > 0)
                    {
                        secondsUntilResend = remaining;
                        failure = "Please wait " + remaining +
                                  (remaining == 1 ? " second" : " seconds") +
                                  " before requesting another code.";
                        return false;
                    }

                    if (live.SendCount >= MaxSendsPerToken)
                    {
                        // Retire it and make the visitor start a new request,
                        // rather than letting one token mail an address forever.
                        RetireToken(connection, transaction, live.TokenId);
                        failure = "You have requested this code too many times. Please start again.";
                        return false;
                    }

                    // A resend invalidates the previous OTP. Retiring the old row
                    // in the same transaction as the insert is also what keeps
                    // UX_PasswordResetTokens_OneActive satisfiable.
                    RetireToken(connection, transaction, live.TokenId);
                }

                int sendCount = live == null ? 1 : live.SendCount + 1;

                Db.Execute(connection, transaction,
                    @"INSERT dbo.PasswordResetTokens
                          (Email, AccountType, AccountId, OtpHash, OtpSalt,
                           ExpiresUtc, LastSentUtc, SendCount, Attempts,
                           IsVerified, IsUsed, IsActive)
                      VALUES
                          (@Email, @AccountType, @AccountId, @OtpHash, @OtpSalt,
                           DATEADD(SECOND, @ValidSeconds, SYSUTCDATETIME()), SYSUTCDATETIME(),
                           @SendCount, 0, 0, 0, 1);",
                    p =>
                    {
                        Db.AddString(p, "@Email", SqlDbType.NVarChar, 256, email);
                        p.Add("@AccountType", SqlDbType.NVarChar, 5).Value = accountTypeValue;
                        p.Add("@AccountId", SqlDbType.Int).Value = accountId;
                        p.Add("@OtpHash", SqlDbType.NVarChar, 128).Value = hash;
                        p.Add("@OtpSalt", SqlDbType.NVarChar, 32).Value = salt;
                        p.Add("@ValidSeconds", SqlDbType.Int).Value = validSeconds;
                        p.Add("@SendCount", SqlDbType.Int).Value = sendCount;
                    });

                // The send happens before the commit, so a failure here rolls the
                // token back: no live OTP the visitor never received, and no
                // cooldown consumed by a delivery that did not happen.
                string deliveryError;
                if (!send(email, secret, accountType == ResetAccountType.Admin, out deliveryError))
                {
                    failure = deliveryError;
                    throw new OtpNotDeliveredException();
                }

                return true;
            };

            try
            {
                issued = Db.WithTransaction(IsolationLevel.Serializable, issue);
            }
            catch (OtpNotDeliveredException)
            {
                // Db.WithTransaction has already rolled the token back, which is
                // the whole point of throwing: nothing was issued, no cooldown was
                // spent, and `failure` holds the message EmailService produced.
                issued = false;
            }

            if (!issued)
            {
                return new ResetOutcome
                {
                    Success = false,
                    Message = failure,
                    SecondsUntilResend = secondsUntilResend
                };
            }

            return new ResetOutcome
            {
                Success = true,
                Message = isResend ? resentMessage : sentMessage,
                SecondsUntilResend = ResendCooldownSeconds,
                SecondsUntilExpiry = validSeconds
            };
        }

        // -----------------------------------------------------------------
        // Step 2 - verify the OTP
        // -----------------------------------------------------------------

        /// <summary>
        /// Checks an OTP. On success the token is marked verified and the caller
        /// may go on to <see cref="ResetVerifiedPassword"/> within
        /// <see cref="VerifiedWindowSeconds"/>.
        ///
        /// Every failure returns the same message, so the page cannot be used to
        /// tell "wrong code" from "expired" from "no such request".
        /// </summary>
        public static ResetOutcome VerifyOtp(string email, string otp, ResetAccountType accountType)
        {
            if (string.IsNullOrWhiteSpace(email) || string.IsNullOrWhiteSpace(otp))
            {
                return ResetOutcome.Fail(InvalidOtpMessage);
            }

            try
            {
                return Db.WithTransaction(IsolationLevel.Serializable, (connection, transaction) =>
                {
                    VerifiableToken token = LoadLiveToken(connection, transaction, email.Trim(), accountType);

                    if (token == null || token.IsExpired || token.IsUsed)
                    {
                        return ResetOutcome.Fail(InvalidOtpMessage);
                    }

                    if (!ConsumeAttemptAndCheck(connection, transaction, token, otp))
                    {
                        return ResetOutcome.Fail(InvalidOtpMessage);
                    }

                    Db.Execute(connection, transaction,
                        @"UPDATE dbo.PasswordResetTokens
                             SET IsVerified = 1
                           WHERE TokenId = @TokenId;",
                        p => p.Add("@TokenId", SqlDbType.Int).Value = token.TokenId);

                    return ResetOutcome.Ok("Code verified. You can now set a new password.");
                });
            }
            catch (SqlException ex)
            {
                Db.Report(ex, "PasswordResetService.VerifyOtp");
                return ResetOutcome.Fail("We could not check that code just now. Please try again.");
            }
        }

        // -----------------------------------------------------------------
        // Step 3 - set the new password
        // -----------------------------------------------------------------

        /// <summary>
        /// The one-page flow: check the OTP and set the new password in a single
        /// transaction. Used by the customer pages, where both are on one form.
        ///
        /// Because it is one transaction, there is no window in which the OTP has
        /// been accepted but the password has not changed - and no way for two
        /// concurrent posts to both spend the same token.
        /// </summary>
        public static ResetOutcome VerifyOtpAndResetPassword(string email, string otp,
                                                             string newPassword,
                                                             ResetAccountType accountType)
        {
            if (string.IsNullOrWhiteSpace(email) || string.IsNullOrWhiteSpace(otp))
            {
                return ResetOutcome.Fail(InvalidOtpMessage);
            }

            if (string.IsNullOrEmpty(newPassword))
            {
                return ResetOutcome.Fail("Please enter a new password.");
            }

            try
            {
                return Db.WithTransaction(IsolationLevel.Serializable, (connection, transaction) =>
                {
                    VerifiableToken token = LoadLiveToken(connection, transaction, email.Trim(), accountType);

                    if (token == null || token.IsExpired || token.IsUsed)
                    {
                        return ResetOutcome.Fail(InvalidOtpMessage);
                    }

                    if (!ConsumeAttemptAndCheck(connection, transaction, token, otp))
                    {
                        return ResetOutcome.Fail(InvalidOtpMessage);
                    }

                    return ApplyNewPassword(connection, transaction, token, newPassword);
                });
            }
            catch (SqlException ex)
            {
                Db.Report(ex, "PasswordResetService.VerifyOtpAndResetPassword");
                return ResetOutcome.Fail("We could not reset the password just now. Please try again.");
            }
        }

        /// <summary>
        /// The two-page flow: set the password for a token whose OTP was already
        /// accepted by <see cref="VerifyOtp"/>. Used by the admin pages.
        ///
        /// The account is taken from the token's own AccountId, never from the
        /// request, so this cannot be pointed at a different account.
        /// </summary>
        public static ResetOutcome ResetVerifiedPassword(string email, string newPassword,
                                                         ResetAccountType accountType)
        {
            if (string.IsNullOrWhiteSpace(email))
            {
                return ResetOutcome.Fail(NoLiveTokenMessage);
            }

            if (string.IsNullOrEmpty(newPassword))
            {
                return ResetOutcome.Fail("Please enter a new password.");
            }

            try
            {
                return Db.WithTransaction(IsolationLevel.Serializable, (connection, transaction) =>
                {
                    VerifiableToken token = LoadLiveToken(connection, transaction, email.Trim(), accountType);

                    if (token == null || token.IsUsed || !token.IsVerified)
                    {
                        return ResetOutcome.Fail(NoLiveTokenMessage);
                    }

                    // The OTP's own 60 seconds are already spent by now - they were
                    // spent proving the code. What is checked here is the separate
                    // window for completing the change after that proof.
                    if (token.SecondsSinceCreated > VerifiedWindowSeconds)
                    {
                        RetireToken(connection, transaction, token.TokenId);
                        return ResetOutcome.Fail(NoLiveTokenMessage);
                    }

                    return ApplyNewPassword(connection, transaction, token, newPassword);
                });
            }
            catch (SqlException ex)
            {
                Db.Report(ex, "PasswordResetService.ResetVerifiedPassword");
                return ResetOutcome.Fail("We could not reset the password just now. Please try again.");
            }
        }

        /// <summary>
        /// Writes the password and consumes the token in one transaction, so a
        /// token can never be spent without the password changing, nor the
        /// password change without the token being spent.
        /// </summary>
        private static ResetOutcome ApplyNewPassword(SqlConnection connection, SqlTransaction transaction,
                                                     VerifiableToken token, string newPassword)
        {
            bool updated = token.AccountType == ResetAccountType.Admin
                ? AdminUserRepository.SetPassword(connection, transaction, token.AccountId, newPassword)
                : UserRepository.SetPassword(connection, transaction, token.AccountId, newPassword);

            if (!updated)
            {
                // The account disappeared between the OTP being issued and now.
                RetireToken(connection, transaction, token.TokenId);
                return ResetOutcome.Fail(NoLiveTokenMessage);
            }

            Db.Execute(connection, transaction,
                @"UPDATE dbo.PasswordResetTokens
                     SET IsUsed = 1, UsedUtc = SYSUTCDATETIME(), IsActive = 0
                   WHERE TokenId = @TokenId;",
                p => p.Add("@TokenId", SqlDbType.Int).Value = token.TokenId);

            // Any other token for this account dies too, so an OTP issued a moment
            // earlier cannot be used to change the password a second time.
            Db.Execute(connection, transaction,
                @"UPDATE dbo.PasswordResetTokens
                     SET IsActive = 0
                   WHERE AccountType = @AccountType AND AccountId = @AccountId
                     AND IsActive = 1 AND TokenId <> @TokenId;",
                p =>
                {
                    p.Add("@AccountType", SqlDbType.NVarChar, 5).Value = ToDbValue(token.AccountType);
                    p.Add("@AccountId", SqlDbType.Int).Value = token.AccountId;
                    p.Add("@TokenId", SqlDbType.Int).Value = token.TokenId;
                });

            return ResetOutcome.Ok("Your password has been changed. You can sign in with it now.");
        }

        /// <summary>
        /// Records one attempt and reports whether the OTP matched.
        ///
        /// The attempt is counted before the comparison and committed with the
        /// surrounding transaction, so a wrong guess costs an attempt even if the
        /// caller abandons the request. Reaching the cap destroys the token
        /// outright rather than leaving it to expire.
        /// </summary>
        private static bool ConsumeAttemptAndCheck(SqlConnection connection, SqlTransaction transaction,
                                                   VerifiableToken token, string otp)
        {
            if (token.Attempts >= MaxAttempts)
            {
                RetireToken(connection, transaction, token.TokenId);
                return false;
            }

            int attempts = token.Attempts + 1;

            Db.Execute(connection, transaction,
                "UPDATE dbo.PasswordResetTokens SET Attempts = @Attempts WHERE TokenId = @TokenId;",
                p =>
                {
                    p.Add("@Attempts", SqlDbType.Int).Value = attempts;
                    p.Add("@TokenId", SqlDbType.Int).Value = token.TokenId;
                });

            if (PasswordHasher.VerifyOtp(otp.Trim(), token.OtpHash, token.OtpSalt))
            {
                return true;
            }

            if (attempts >= MaxAttempts)
            {
                RetireToken(connection, transaction, token.TokenId);
            }

            return false;
        }

        // -----------------------------------------------------------------
        // Queries the pages use for their countdowns
        // -----------------------------------------------------------------

        /// <summary>
        /// Seconds until a resend is permitted, 0 if now. Read from the database
        /// so a reloaded page shows the true remaining time rather than
        /// restarting its own timer.
        /// </summary>
        public static int SecondsUntilResendAllowed(string email, ResetAccountType accountType)
        {
            if (string.IsNullOrWhiteSpace(email))
            {
                return 0;
            }

            return Db.SafeRead(() => Db.Scalar(
                @"SELECT TOP (1)
                         CASE WHEN DATEDIFF(SECOND, LastSentUtc, SYSUTCDATETIME()) >= @Cooldown
                              THEN 0
                              ELSE @Cooldown - DATEDIFF(SECOND, LastSentUtc, SYSUTCDATETIME())
                         END
                  FROM   dbo.PasswordResetTokens
                  WHERE  Email = @Email AND AccountType = @AccountType AND IsActive = 1
                  ORDER BY TokenId DESC;",
                p =>
                {
                    Db.AddString(p, "@Email", SqlDbType.NVarChar, 256, email);
                    p.Add("@AccountType", SqlDbType.NVarChar, 5).Value = ToDbValue(accountType);
                    p.Add("@Cooldown", SqlDbType.Int).Value = ResendCooldownSeconds;
                }, 0), 0, "PasswordResetService.SecondsUntilResendAllowed");
        }

        /// <summary>Seconds until the live OTP expires, 0 if none or already expired.</summary>
        public static int SecondsUntilExpiry(string email, ResetAccountType accountType)
        {
            if (string.IsNullOrWhiteSpace(email))
            {
                return 0;
            }

            int seconds = Db.SafeRead(() => Db.Scalar(
                @"SELECT TOP (1) DATEDIFF(SECOND, SYSUTCDATETIME(), ExpiresUtc)
                  FROM   dbo.PasswordResetTokens
                  WHERE  Email = @Email AND AccountType = @AccountType
                         AND IsActive = 1 AND IsUsed = 0
                  ORDER BY TokenId DESC;",
                p =>
                {
                    Db.AddString(p, "@Email", SqlDbType.NVarChar, 256, email);
                    p.Add("@AccountType", SqlDbType.NVarChar, 5).Value = ToDbValue(accountType);
                }, 0), 0, "PasswordResetService.SecondsUntilExpiry");

            return seconds < 0 ? 0 : seconds;
        }

        /// <summary>
        /// True when this address has a live, unexpired request. The admin flow's
        /// middle page uses it to refuse direct navigation.
        /// </summary>
        public static bool HasLiveRequest(string email, ResetAccountType accountType)
        {
            if (string.IsNullOrWhiteSpace(email))
            {
                return false;
            }

            return Db.SafeRead(() => Db.Scalar(
                @"SELECT COUNT(*)
                  FROM   dbo.PasswordResetTokens
                  WHERE  Email = @Email AND AccountType = @AccountType
                         AND IsActive = 1 AND IsUsed = 0;",
                p =>
                {
                    Db.AddString(p, "@Email", SqlDbType.NVarChar, 256, email);
                    p.Add("@AccountType", SqlDbType.NVarChar, 5).Value = ToDbValue(accountType);
                }, 0) > 0, false, "PasswordResetService.HasLiveRequest");
        }

        /// <summary>
        /// True when the OTP for this address has been verified and the reset step
        /// may be shown. Checked on every request to the final page so it cannot
        /// be reached by typing its URL.
        /// </summary>
        public static bool HasVerifiedRequest(string email, ResetAccountType accountType)
        {
            if (string.IsNullOrWhiteSpace(email))
            {
                return false;
            }

            return Db.SafeRead(() => Db.Scalar(
                @"SELECT COUNT(*)
                  FROM   dbo.PasswordResetTokens
                  WHERE  Email = @Email AND AccountType = @AccountType
                         AND IsActive = 1 AND IsUsed = 0 AND IsVerified = 1
                         AND DATEDIFF(SECOND, CreatedDate, SYSUTCDATETIME()) <= @Window;",
                p =>
                {
                    Db.AddString(p, "@Email", SqlDbType.NVarChar, 256, email);
                    p.Add("@AccountType", SqlDbType.NVarChar, 5).Value = ToDbValue(accountType);
                    p.Add("@Window", SqlDbType.Int).Value = VerifiedWindowSeconds;
                }, 0) > 0, false, "PasswordResetService.HasVerifiedRequest");
        }

        /// <summary>
        /// Retires every live token for an address. Called when a visitor abandons
        /// or restarts a flow.
        /// </summary>
        public static void CancelRequests(string email, ResetAccountType accountType)
        {
            if (string.IsNullOrWhiteSpace(email))
            {
                return;
            }

            try
            {
                Db.Execute(
                    @"UPDATE dbo.PasswordResetTokens
                         SET IsActive = 0
                       WHERE Email = @Email AND AccountType = @AccountType AND IsActive = 1;",
                    p =>
                    {
                        Db.AddString(p, "@Email", SqlDbType.NVarChar, 256, email);
                        p.Add("@AccountType", SqlDbType.NVarChar, 5).Value = ToDbValue(accountType);
                    });
            }
            catch (SqlException ex)
            {
                Db.Report(ex, "PasswordResetService.CancelRequests");
            }
        }

        // -----------------------------------------------------------------
        // Internals
        // -----------------------------------------------------------------

        /// <summary>
        /// Reads the live token for an address under an update lock, with expiry
        /// evaluated by the database. Nothing here trusts the caller's clock.
        /// </summary>
        private static VerifiableToken LoadLiveToken(SqlConnection connection, SqlTransaction transaction,
                                                     string email, ResetAccountType accountType)
        {
            return Db.QuerySingle(connection, transaction,
                @"SELECT  TokenId, AccountId, AccountType, OtpHash, OtpSalt, Attempts,
                          IsVerified, IsUsed,
                          IsExpired = CASE WHEN ExpiresUtc <= SYSUTCDATETIME() THEN 1 ELSE 0 END,
                          SecondsSinceCreated = DATEDIFF(SECOND, CreatedDate, SYSUTCDATETIME())
                  FROM    dbo.PasswordResetTokens WITH (UPDLOCK, HOLDLOCK)
                  WHERE   Email = @Email AND AccountType = @AccountType AND IsActive = 1;",
                p =>
                {
                    Db.AddString(p, "@Email", SqlDbType.NVarChar, 256, email);
                    p.Add("@AccountType", SqlDbType.NVarChar, 5).Value = ToDbValue(accountType);
                },
                reader => new VerifiableToken
                {
                    TokenId = Db.GetInt32(reader, "TokenId"),
                    AccountId = Db.GetInt32(reader, "AccountId"),
                    AccountType = FromDbValue(Db.GetString(reader, "AccountType")),
                    OtpHash = Db.GetString(reader, "OtpHash"),
                    OtpSalt = Db.GetString(reader, "OtpSalt"),
                    Attempts = Db.GetInt32(reader, "Attempts"),
                    IsVerified = Db.GetBoolean(reader, "IsVerified"),
                    IsUsed = Db.GetBoolean(reader, "IsUsed"),
                    IsExpired = Db.GetInt32(reader, "IsExpired") == 1,
                    SecondsSinceCreated = Db.GetInt32(reader, "SecondsSinceCreated")
                });
        }

        private static void RetireToken(SqlConnection connection, SqlTransaction transaction, int tokenId)
        {
            Db.Execute(connection, transaction,
                "UPDATE dbo.PasswordResetTokens SET IsActive = 0 WHERE TokenId = @TokenId;",
                p => p.Add("@TokenId", SqlDbType.Int).Value = tokenId);
        }

        private static int RequestsInLastHour(string email, ResetAccountType accountType)
        {
            return Db.Scalar(
                @"SELECT COUNT(*)
                  FROM   dbo.PasswordResetTokens
                  WHERE  Email = @Email AND AccountType = @AccountType
                         AND CreatedDate >= DATEADD(HOUR, -1, SYSUTCDATETIME());",
                p =>
                {
                    Db.AddString(p, "@Email", SqlDbType.NVarChar, 256, email);
                    p.Add("@AccountType", SqlDbType.NVarChar, 5).Value = ToDbValue(accountType);
                }, 0);
        }

        /// <summary>
        /// Looks the address up in the one table that matches the flow. A customer
        /// reset can only ever find a customer, and an admin reset an admin.
        /// </summary>
        private static int ResolveAccountId(string email, ResetAccountType accountType)
        {
            if (accountType == ResetAccountType.Admin)
            {
                AdminUser admin = AdminUserRepository.GetByEmail(email);
                return admin == null || !admin.IsActive ? 0 : admin.AdminUserId;
            }

            User user = UserRepository.GetByEmail(email);
            return user == null || !user.IsActive ? 0 : user.UserId;
        }

        /// <summary>
        /// Six cryptographically random digits, uniformly distributed.
        ///
        /// A plain "value % 1000000" over a 32-bit integer is very slightly biased
        /// toward low numbers, because 2^31 is not a multiple of 1,000,000. The
        /// rejection loop removes that bias.
        /// </summary>
        /// <summary>
        /// How a secret reaches its recipient. The issue-and-send transaction does
        /// not care whether it is mailing a six-digit code or a link, only that
        /// the send either completed or did not - so both paths share one
        /// transaction, and with it every rate limit and the rollback-on-failure
        /// guarantee.
        /// </summary>
        private delegate bool SecretSender(string recipient, string secret, bool forAdmin,
                                           out string friendlyError);

        private static bool SendOtp(string recipient, string secret, bool forAdmin,
                                    out string friendlyError)
        {
            return EmailService.TrySendOtp(recipient, secret, forAdmin,
                                           OtpValidSeconds / 60, out friendlyError);
        }

        /// <summary>
        /// The secret carried in a reset link: <see cref="ResetTokenBytes"/> bytes
        /// from the OS CSPRNG, base64url encoded so it is safe in a query string
        /// without escaping.
        ///
        /// Unlike <see cref="NewOtp"/> this is not guessable in the attempt budget
        /// a token allows, which is what lets the link live for ten minutes rather
        /// than one. It is still stored only as a salted hash and is still single
        /// use - the length changes the search space, not the rules.
        /// </summary>
        private static string NewResetToken()
        {
            byte[] bytes = new byte[ResetTokenBytes];
            using (RNGCryptoServiceProvider rng = new RNGCryptoServiceProvider())
            {
                rng.GetBytes(bytes);
            }

            // base64url: '+' and '/' would need percent-encoding in a URL and '='
            // padding is noise, so strip all three.
            return Convert.ToBase64String(bytes)
                          .TrimEnd('=')
                          .Replace('+', '-')
                          .Replace('/', '_');
        }

        private static string NewOtp()
        {
            const int range = 1000000;
            // Largest multiple of range that fits in a non-negative int.
            const int limit = int.MaxValue - (int.MaxValue % range);

            byte[] bytes = new byte[4];
            using (RNGCryptoServiceProvider rng = new RNGCryptoServiceProvider())
            {
                int value;
                do
                {
                    rng.GetBytes(bytes);
                    value = BitConverter.ToInt32(bytes, 0) & 0x7FFFFFFF;
                }
                while (value >= limit);

                return (value % range).ToString("D6");
            }
        }

        /// <summary>
        /// Retires every live reset code for one account, on a caller-owned
        /// transaction so it commits with the password change that triggered it.
        ///
        /// Without this, changing your password did not touch an outstanding
        /// code: someone who had already triggered a reset email could still
        /// redeem that code afterwards and take the account over, which makes
        /// the standard advice after a suspicious reset email - "change your
        /// password" - useless. Verified against the admin flow, where the
        /// owner changed their password and a pre-existing code still reset it.
        /// </summary>
        public static int InvalidateActiveTokens(SqlConnection connection, SqlTransaction transaction,
                                                 ResetAccountType accountType, int accountId)
        {
            if (accountId <= 0)
            {
                return 0;
            }

            return Db.Execute(connection, transaction,
                @"UPDATE dbo.PasswordResetTokens
                     SET IsActive = 0
                   WHERE AccountType = @AccountType
                     AND AccountId   = @AccountId
                     AND IsActive    = 1;",
                p =>
                {
                    Db.AddString(p, "@AccountType", SqlDbType.NVarChar, 10, ToDbValue(accountType));
                    p.Add("@AccountId", SqlDbType.Int).Value = accountId;
                });
        }

        private static string ToDbValue(ResetAccountType accountType)
        {
            return accountType == ResetAccountType.Admin ? "Admin" : "User";
        }

        private static ResetAccountType FromDbValue(string value)
        {
            return string.Equals(value, "Admin", StringComparison.OrdinalIgnoreCase)
                ? ResetAccountType.Admin
                : ResetAccountType.User;
        }

        private sealed class LiveToken
        {
            public int TokenId;
            public int SendCount;
            public int SecondsSinceLastSend;
        }

        private sealed class VerifiableToken
        {
            public int TokenId;
            public int AccountId;
            public ResetAccountType AccountType;
            public string OtpHash;
            public string OtpSalt;
            public int Attempts;
            public bool IsVerified;
            public bool IsUsed;
            public bool IsExpired;
            public int SecondsSinceCreated;
        }

        /// <summary>
        /// Thrown to roll the issuing transaction back when SMTP refused the
        /// message. Never leaves this class - IssueAndSend turns it into a
        /// ResetOutcome carrying the friendly text EmailService produced.
        /// </summary>
        private sealed class OtpNotDeliveredException : Exception
        {
        }
    }

    // ----- was SettingsRepository.cs -----
    /// <summary>
    /// dbo.StoreSettings - the delivery charge and order discount that used to be
    /// JavaScript constants on Cart.aspx and Checkout.aspx, disagreeing with each
    /// other and with the orders actually stored.
    ///
    /// These are read on every cart and checkout render. They are two short rows,
    /// so they are cached for a minute rather than fetched on each postback; a
    /// change made in the database is picked up on the next expiry without a
    /// restart.
    /// </summary>
    public static class SettingsRepository
    {
        /// <summary>
        /// Technical configuration: how long a settings read is reused. Short
        /// enough that an edit takes effect promptly, long enough that a busy
        /// cart page is not querying for two numbers on every postback.
        /// </summary>
        private static readonly TimeSpan CacheLifetime = TimeSpan.FromMinutes(1);

        private static readonly object CacheLock = new object();
        private static Dictionary<string, string> _cache;
        private static DateTime _loadedUtc;

        private static Dictionary<string, string> Current
        {
            get
            {
                lock (CacheLock)
                {
                    if (_cache != null && DateTime.UtcNow - _loadedUtc < CacheLifetime)
                    {
                        return _cache;
                    }

                    Dictionary<string, string> loaded = Db.SafeRead(
                        () =>
                        {
                            var map = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
                            List<KeyValuePair<string, string>> rows = Db.Query(
                                "SELECT SettingKey, SettingValue FROM dbo.StoreSettings;",
                                null,
                                reader => new KeyValuePair<string, string>(
                                    Db.GetString(reader, "SettingKey"),
                                    Db.GetString(reader, "SettingValue")));

                            foreach (KeyValuePair<string, string> row in rows)
                            {
                                if (!string.IsNullOrWhiteSpace(row.Key))
                                {
                                    map[row.Key] = row.Value;
                                }
                            }

                            return map;
                        },
                        null,
                        "SettingsRepository.Load");

                    if (loaded == null)
                    {
                        // Unreachable database. Keep whatever was last read rather
                        // than dropping to zero charges mid-session; if there is
                        // nothing cached, the callers' own fallbacks apply.
                        return _cache ?? new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
                    }

                    _cache = loaded;
                    _loadedUtc = DateTime.UtcNow;
                    return _cache;
                }
            }
        }

        /// <summary>Forces the next read to go to the database.</summary>
        public static void Invalidate()
        {
            lock (CacheLock)
            {
                _cache = null;
            }
        }

        private static decimal GetDecimal(string key, decimal fallback)
        {
            string raw;
            decimal value;

            if (Current.TryGetValue(key, out raw) &&
                decimal.TryParse(raw, NumberStyles.Number, CultureInfo.InvariantCulture, out value) &&
                value >= 0)
            {
                return value;
            }

            return fallback;
        }

        /// <summary>Flat delivery charge, in rupees.</summary>
        public static decimal DeliveryCharge
        {
            get { return GetDecimal("DeliveryCharge", 20m); }
        }

        /// <summary>Flat discount applied to a non-empty order, in rupees.</summary>
        public static decimal OrderDiscount
        {
            get { return GetDecimal("OrderDiscount", 10m); }
        }

        /// <summary>
        /// Subtotal at or above which delivery is free. 0 means never, which is
        /// what it is seeded with - the behaviour the pages had.
        /// </summary>
        public static decimal FreeDeliveryThreshold
        {
            get { return GetDecimal("FreeDeliveryThreshold", 0m); }
        }

        /// <summary>
        /// Works out the money for a basket. The single place these three figures
        /// are derived, so the cart, the checkout page and the saved order cannot
        /// show three different totals - which is exactly what happened when each
        /// page carried its own copy of the arithmetic.
        ///
        /// The result satisfies CK_Orders_TotalArithmetic
        /// (Total = Subtotal + Delivery - Discount) by construction.
        /// </summary>
        public static OrderTotals CalculateTotals(decimal subtotal)
        {
            if (subtotal <= 0)
            {
                return new OrderTotals();
            }

            decimal threshold = FreeDeliveryThreshold;
            decimal delivery = (threshold > 0 && subtotal >= threshold) ? 0m : DeliveryCharge;

            // Never discount more than the order is worth: CK_Orders_Money
            // requires a non-negative total.
            decimal discount = Math.Min(OrderDiscount, subtotal);

            return new OrderTotals
            {
                Subtotal = subtotal,
                DeliveryCharge = delivery,
                Discount = discount,
                Total = subtotal + delivery - discount
            };
        }
    }

    /// <summary>The four money figures an order and a cart both show.</summary>
    [Serializable]
    public class OrderTotals
    {
        public decimal Subtotal { get; set; }
        public decimal DeliveryCharge { get; set; }
        public decimal Discount { get; set; }
        public decimal Total { get; set; }
    }

    // =====================================================================
    // Models
    // =====================================================================

    // ----- was Account.cs -----
    /// <summary>
    /// What any signed-in account can tell the UI about itself, whether it is a
    /// customer from dbo.Users or an administrator from dbo.AdminUsers.
    ///
    /// WHY AN INTERFACE AND NOT JUST TWO CLASSES
    /// Both sides of the site paint the same avatar circle: a photo when the
    /// account has uploaded one, a two-letter monogram when it has not, and a
    /// has-photo class so the stylesheet can hide one behind the other. Before
    /// this existed, that was written twice - once in AuthHelper for customers
    /// and once in Admin/EditProfile.aspx.cs for administrators - and the two
    /// copies had already drifted: the admin one resolved and version-stamped
    /// the photo url for an &lt;img src&gt;, the customer one for a CSS
    /// background-image, and each had its own idea of what to do when the file
    /// was missing.
    ///
    /// With this contract, <see cref="AuthHelper"/> can answer the avatar
    /// question once for any account, and neither caller needs to know which
    /// table the account came from.
    /// </summary>
    public interface IAccountIdentity
    {
        /// <summary>The name to show. Never null or empty.</summary>
        string DisplayName { get; }

        /// <summary>The monogram to show while there is no photo.</summary>
        string Initials { get; }

        /// <summary>
        /// Relative path under the web root, or null. Settable because the
        /// profile screens assign it after an upload.
        /// </summary>
        string ProfilePhotoPath { get; set; }
    }

    /// <summary>
    /// The behaviour <see cref="User"/> and <see cref="AdminUser"/> share.
    ///
    /// WHY AN ABSTRACT CLASS AS WELL AS THE INTERFACE
    /// The interface says what an account can be asked. This says how one
    /// particular answer is worked out, and it is abstract because there is no
    /// such thing as a bare account: every one is either a customer row or an
    /// administrator row, and instantiating "an account" would mean an identity
    /// belonging to neither table.
    ///
    /// <see cref="Initials"/> is the reason it exists. The algorithm - first
    /// letters of the first two words, else the first two characters, else one -
    /// was present character for character in both classes, with the single
    /// difference that an empty name fell back to "U" in one and "A" in the
    /// other. That difference is now <see cref="FallbackInitial"/>, so there is
    /// one copy of the logic and the two types differ only where they genuinely
    /// differ.
    ///
    /// The data properties stay on the derived classes on purpose. They map to
    /// columns in two different tables, with two different sets of defaults, and
    /// pulling them up here would couple the two schemas together for no gain.
    /// </summary>
    [Serializable]
    public abstract class Account : IAccountIdentity
    {
        /// <summary>
        /// Each account type works this out from its own fields - a customer
        /// from FullName, then FirstName/LastName, then Email; an administrator
        /// from FullName then Email - so it is abstract rather than virtual:
        /// there is no sensible shared default to inherit.
        /// </summary>
        public abstract string DisplayName { get; }

        /// <summary>Declared here so <see cref="IAccountIdentity"/> is satisfied; stored by the derived class.</summary>
        public abstract string ProfilePhotoPath { get; set; }

        /// <summary>
        /// The letter to show when the account has no usable name at all - 'U'
        /// for a customer, 'A' for an administrator. Protected because it is an
        /// implementation detail of <see cref="Initials"/>, not something the UI
        /// asks for.
        /// </summary>
        protected abstract char FallbackInitial { get; }

        /// <summary>
        /// The two-letter monogram shown in the avatar circle until a photo is
        /// uploaded. An account with no photo used to render an empty white
        /// circle, which read as a broken image rather than as that member.
        ///
        /// Not virtual: both account types want exactly this, and a derived
        /// class quietly changing how a monogram is built is how the two copies
        /// drifted apart in the first place.
        /// </summary>
        public string Initials
        {
            get { return Monogram(DisplayName, FallbackInitial); }
        }

        /// <summary>
        /// Builds a monogram from a display name.
        ///
        /// Split on space and tab only - deliberately not on every whitespace
        /// character - because that is what the two original copies did, and
        /// this change must not alter a single rendered monogram.
        /// </summary>
        protected static string Monogram(string displayName, char fallback)
        {
            string source = (displayName ?? string.Empty).Trim();
            if (source.Length == 0)
            {
                return char.ToUpperInvariant(fallback).ToString();
            }

            string[] words = source.Split(new[] { ' ', '\t' }, StringSplitOptions.RemoveEmptyEntries);
            if (words.Length >= 2)
            {
                return char.ToUpperInvariant(words[0][0]).ToString() +
                       char.ToUpperInvariant(words[1][0]);
            }

            return source.Length >= 2
                ? source.Substring(0, 2).ToUpperInvariant()
                : char.ToUpperInvariant(source[0]).ToString();
        }
    }

    // ----- was User.cs -----
    /// <summary>
    /// A customer, as stored in dbo.Users.
    ///
    /// There is deliberately no Password property any more. This object is kept in
    /// Session for the signed-in visitor, and the old version carried the account's
    /// plaintext password in it - so every logged-in session held a readable
    /// password, and so did anything that serialised the session. The password now
    /// exists only as a PBKDF2 hash in the database and is passed to
    /// <see cref="UserRepository"/> as a separate argument when it is being set.
    /// </summary>
    [Serializable]
    public class User : Account
    {
        /// <summary>dbo.Users.UserId. 0 for an object not yet saved.</summary>
        public int UserId { get; set; }

        public string FullName { get; set; }
        public string FirstName { get; set; }
        public string LastName { get; set; }
        public string Email { get; set; }
        public string Mobile { get; set; }
        public string Address { get; set; }
        public string City { get; set; }
        public string State { get; set; }

        // Admin/AddUser.aspx collects both of these and used to throw them away:
        // the Pincode box was never read, and the Active/Inactive switch had no
        // effect on the account it created. Both are columns on dbo.Users now.
        public string Pincode { get; set; }
        public bool IsActive { get; set; } = true;

        /// <summary>Relative path under the web root, matching Product.ImageUrl.</summary>
        public override string ProfilePhotoPath { get; set; }

        public DateTime CreatedDate { get; set; }

        /// <summary>An account with no name at all shows "U", matching the "User" text fallback.</summary>
        protected override char FallbackInitial
        {
            get { return 'U'; }
        }

        public override string DisplayName
        {
            get
            {
                if (!string.IsNullOrWhiteSpace(FullName))
                    return FullName;
                if (!string.IsNullOrWhiteSpace(FirstName) || !string.IsNullOrWhiteSpace(LastName))
                    return $"{FirstName} {LastName}".Trim();
                if (!string.IsNullOrWhiteSpace(Email))
                    return Email;
                return "User";
            }
        }

        public string Location
        {
            get
            {
                if (!string.IsNullOrWhiteSpace(City) && !string.IsNullOrWhiteSpace(State))
                    return $"{City}, {State}";
                if (!string.IsNullOrWhiteSpace(City))
                    return City;
                return "Rajkot, Gujarat";
            }
        }

        // Initials used to be a full copy of the monogram algorithm here, and an
        // identical copy in AdminUser. Both now inherit the single copy on
        // Account, which differs between the two types only through
        // FallbackInitial above.
    }

    // ----- was AdminUser.cs -----
    /// <summary>
    /// An administrator, as stored in dbo.AdminUsers.
    ///
    /// There was no Admin class at all before: AuthHelper.Admins was a
    /// Dictionary&lt;email, plaintext password&gt;, which is why every field on
    /// Admin/EditProfile was fiction - its "Priyanshu kateshiya" default was
    /// hardcoded in the markup and had nowhere to be saved to. These are the
    /// fields that screen already collects.
    ///
    /// Like <see cref="User"/>, this deliberately carries no password.
    /// </summary>
    [Serializable]
    public class AdminUser : Account
    {
        public int AdminUserId { get; set; }
        public string Email { get; set; }
        public string FullName { get; set; }
        public string Mobile { get; set; }
        public override string ProfilePhotoPath { get; set; }

        /// <summary>'en', 'hi' or 'gu' - the three options on ddlLanguage.</summary>
        public string Language { get; set; }

        public bool EmailNotifications { get; set; }
        public bool SmsAlerts { get; set; }
        public bool IsActive { get; set; }
        public DateTime CreatedDate { get; set; }

        /// <summary>An administrator with no name at all shows "A".</summary>
        protected override char FallbackInitial
        {
            get { return 'A'; }
        }

        public override string DisplayName
        {
            get
            {
                if (!string.IsNullOrWhiteSpace(FullName))
                {
                    return FullName;
                }
                return string.IsNullOrWhiteSpace(Email) ? "Administrator" : Email;
            }
        }

        // The monogram Admin.Master and Admin/EditProfile show in the avatar
        // circle - where it used to be the literal "PK" - is inherited from
        // Account.Initials now. It was a verbatim copy of User.Initials.
    }

    // ----- was Product.cs -----
    /// <summary>
    /// A catalogue item, as stored in dbo.Products.
    /// </summary>
    [Serializable]
    public class Product
    {
        public int Id { get; set; }
        public string Name { get; set; }

        /// <summary>
        /// dbo.Products.CategoryId. The real relationship; <see cref="Category"/>
        /// is the name joined in for display.
        /// </summary>
        public int CategoryId { get; set; }

        /// <summary>
        /// Category name from dbo.Categories. Read-only as far as the database is
        /// concerned - a write goes through CategoryId.
        /// </summary>
        public string Category { get; set; }

        public decimal Price { get; set; }
        public decimal? OldPrice { get; set; }
        public string Unit { get; set; }
        public int StockQuantity { get; set; }
        public string ImageUrl { get; set; }
        public bool IsOrganic { get; set; }
        public bool IsSale { get; set; }
        public int DiscountPercent { get; set; }
        public string Status { get; set; }
        public int Popularity { get; set; }
        public string Description { get; set; }

        public string Badge
        {
            get
            {
                if (IsSale && DiscountPercent > 0) return "-" + DiscountPercent + "%";
                if (IsOrganic) return "Organic";
                return null;
            }
        }

        public bool IsActive
        {
            get { return string.Equals(Status, "Active", StringComparison.OrdinalIgnoreCase); }
        }

        public bool InStock
        {
            get { return StockQuantity > 0; }
        }
    }

    // ----- was Category.cs -----
    /// <summary>
    /// A product category, as stored in dbo.Categories.
    ///
    /// Admin/Categories, AddCategory and EditCategory were built as screens with
    /// no store behind them: their save handlers only redirected, and the three
    /// names listed in the markup matched none of the categories the catalogue
    /// actually used. This is the single source of truth those screens needed.
    /// </summary>
    [Serializable]
    public class Category
    {
        public int CategoryId { get; set; }
        public string Name { get; set; }
        public string Description { get; set; }
        public string Status { get; set; }
        public DateTime CreatedDate { get; set; }

        /// <summary>
        /// How many catalogue rows point at this category. Joined in for the admin
        /// list, which has to warn before a delete that would orphan products.
        /// </summary>
        public int ProductCount { get; set; }

        public bool IsActive
        {
            get { return string.Equals(Status, "Active", StringComparison.OrdinalIgnoreCase); }
        }
    }

    // ----- was Address.cs -----
    /// <summary>
    /// A saved delivery address, as stored in dbo.Addresses.
    ///
    /// AddAddress.aspx collected and validated eleven fields and then discarded
    /// every one of them; SavedAddresses.aspx rendered two hardcoded cards. These
    /// are that form's own field definitions.
    /// </summary>
    [Serializable]
    public class Address
    {
        public int AddressId { get; set; }
        public int UserId { get; set; }
        public string FullName { get; set; }
        public string CountryCode { get; set; }
        public string Phone { get; set; }
        public string Building { get; set; }
        public string Area { get; set; }
        public string Landmark { get; set; }
        public string City { get; set; }
        public string State { get; set; }
        public string Pincode { get; set; }
        public string AddressType { get; set; }
        public bool IsDefault { get; set; }

        /// <summary>
        /// The address on one line, which is the shape Checkout collects and
        /// dbo.Orders.DeliveryAddress stores as a snapshot. Building, Area and
        /// Landmark are separate columns because AddAddress collects them
        /// separately; this is where they are collapsed, once, instead of in each
        /// page that needs the flat form.
        /// </summary>
        public string SingleLine
        {
            get
            {
                StringBuilder builder = new StringBuilder();
                AppendPart(builder, Building);
                AppendPart(builder, Area);
                AppendPart(builder, Landmark);
                AppendPart(builder, City);
                AppendPart(builder, State);

                if (!string.IsNullOrWhiteSpace(Pincode))
                {
                    if (builder.Length > 0)
                    {
                        builder.Append(" - ");
                    }
                    builder.Append(Pincode.Trim());
                }

                return builder.ToString();
            }
        }

        /// <summary>
        /// Just the street part: Building, Area and Landmark, without City,
        /// State or Pincode.
        ///
        /// Checkout needs this because its form already has its own City, State
        /// and Pincode boxes. Pre-filling its address box with
        /// <see cref="SingleLine"/> put those three in twice, and the snapshot
        /// written to dbo.Orders.DeliveryAddress then read
        /// "... Rajkot, Gujarat - 360005, Rajkot, Gujarat - 360005".
        /// </summary>
        public string StreetLine
        {
            get
            {
                StringBuilder builder = new StringBuilder();
                AppendPart(builder, Building);
                AppendPart(builder, Area);
                AppendPart(builder, Landmark);
                return builder.ToString();
            }
        }

        /// <summary>Phone with its country code, as the order snapshot stores it.</summary>
        public string FullPhone
        {
            get
            {
                string code = (CountryCode ?? string.Empty).Trim();
                string phone = (Phone ?? string.Empty).Trim();

                if (phone.Length == 0)
                {
                    return string.Empty;
                }

                // Already prefixed - do not prefix twice.
                if (phone.StartsWith("+", StringComparison.Ordinal) || code.Length == 0)
                {
                    return phone;
                }

                return code + " " + phone;
            }
        }

        private static void AppendPart(StringBuilder builder, string part)
        {
            if (string.IsNullOrWhiteSpace(part))
            {
                return;
            }

            if (builder.Length > 0)
            {
                builder.Append(", ");
            }

            builder.Append(part.Trim());
        }
    }

    // ----- was CartLine.cs -----
    /// <summary>
    /// One row of a customer's cart: dbo.CartItems joined to dbo.Products.
    ///
    /// Named CartLine rather than CartItem so it cannot be confused with
    /// <see cref="OrderItem"/>, which looks similar but is a frozen historical
    /// snapshot - a cart line always reflects the catalogue as it is now.
    ///
    /// Cart.aspx was three hardcoded &lt;article&gt; rows with a JavaScript
    /// recalculator, and the header badge was the literal "3".
    /// </summary>
    [Serializable]
    public class CartLine
    {
        public int CartItemId { get; set; }
        public int ProductId { get; set; }
        public string ProductName { get; set; }
        public string Unit { get; set; }
        public string ImageUrl { get; set; }
        public decimal Price { get; set; }
        public decimal? OldPrice { get; set; }
        public int Quantity { get; set; }

        /// <summary>Live stock, so the cart can refuse a quantity it can no longer fill.</summary>
        public int StockQuantity { get; set; }

        public string Status { get; set; }

        public decimal LineTotal
        {
            get { return Price * Quantity; }
        }

        /// <summary>
        /// True when the product can still be bought at this quantity. A product
        /// the admin set to Inactive, or that has sold out since it was added,
        /// stays visible in the cart but cannot be checked out.
        /// </summary>
        public bool IsAvailable
        {
            get
            {
                return string.Equals(Status, "Active", StringComparison.OrdinalIgnoreCase)
                       && StockQuantity >= Quantity;
            }
        }

        public string UnavailableReason
        {
            get
            {
                if (!string.Equals(Status, "Active", StringComparison.OrdinalIgnoreCase))
                {
                    return "No longer available";
                }
                if (StockQuantity <= 0)
                {
                    return "Out of stock";
                }
                if (StockQuantity < Quantity)
                {
                    return "Only " + StockQuantity + " left";
                }
                return null;
            }
        }
    }

    // ----- was Payment.cs -----
    /// <summary>
    /// A payment ledger entry, as stored in dbo.Payments.
    ///
    /// Admin/Payments.aspx rendered a seven-column ledger and three KPI cards
    /// entirely from literals, with an empty Page_Load. Its table header was the
    /// specification for these fields.
    /// </summary>
    [Serializable]
    public class Payment
    {
        public int PaymentId { get; set; }
        public string TransactionId { get; set; }
        public int OrderId { get; set; }

        /// <summary>Joined in from dbo.Orders, since a ledger row is useless without it.</summary>
        public string OrderNumber { get; set; }

        public int? UserId { get; set; }
        public string CustomerName { get; set; }
        public int PaymentMethodId { get; set; }
        public string PaymentMethod { get; set; }
        public decimal Amount { get; set; }
        public string Status { get; set; }
        public DateTime PaidOn { get; set; }

        /// <summary>
        /// Status of the order this payment belongs to. Carried alongside the
        /// payment because settlement eligibility depends on it, and the ledger
        /// would otherwise have to query per row to decide whether to offer the
        /// Settle action.
        /// </summary>
        public string OrderStatus { get; set; }

        /// <summary>
        /// Whether an administrator may mark this payment settled.
        ///
        /// Cash on Delivery is the only payment method, so the money physically
        /// arrives when the order is handed over: a payment on an order that has
        /// not been delivered cannot have been collected, and one on a cancelled
        /// order never will be. Display only - the server re-checks both
        /// conditions under lock in PaymentRepository.Settle before writing.
        /// </summary>
        public bool CanSettle
        {
            get
            {
                return string.Equals(Status, "Pending", StringComparison.OrdinalIgnoreCase)
                    && string.Equals(OrderStatus, "Delivered", StringComparison.OrdinalIgnoreCase);
            }
        }
    }

    /// <summary>
    /// A selectable payment method, as stored in dbo.PaymentMethods.
    /// A lookup, not a customer wallet - PaymentMethods.aspx says so outright.
    /// </summary>
    [Serializable]
    public class PaymentMethod
    {
        public int PaymentMethodId { get; set; }
        public string MethodName { get; set; }
        public bool IsActive { get; set; }
        public int DisplayOrder { get; set; }
    }

    // ----- was Order.cs -----
    /// <summary>
    /// One line of an order, as stored in dbo.OrderItems.
    ///
    /// ProductName, Unit and Price are historical snapshots, not lookups: an
    /// invoice reprinted next year must show the name and the price that were
    /// actually charged, even if the catalogue has moved on.
    /// </summary>
    [Serializable]
    public class OrderItem
    {
        public int OrderItemId { get; set; }

        /// <summary>
        /// Print order. Both renderers number the lines (the Bill.aspx markup
        /// and Bill.GenerateInvoicePdf), so without this an invoice renumbers
        /// its own rows between reprints.
        /// </summary>
        public int LineNumber { get; set; }

        /// <summary>
        /// The catalogue row this line came from, where one can be identified.
        /// Nullable because the seeded orders name three products that exist in no
        /// catalogue row - see the note on dbo.OrderItems.
        /// </summary>
        public int? ProductId { get; set; }

        public string ProductName { get; set; }
        public int Quantity { get; set; }
        public string Unit { get; set; }
        public decimal Price { get; set; }
        public decimal Total => Quantity * Price;
    }

    /// <summary>
    /// An order, as stored in dbo.Orders.
    /// </summary>
    [Serializable]
    public class Order
    {
        /// <summary>
        /// dbo.Orders.OrderId - the integer primary key. This used to be the
        /// display string ("ORD003"); that value is now <see cref="OrderNumber"/>.
        /// </summary>
        public int OrderId { get; set; }

        /// <summary>
        /// The customer-facing identifier: 'ORD001', 'OR62051', 'SBZ-8924-M'.
        /// Unique, and what every URL and invoice shows.
        /// </summary>
        public string OrderNumber { get; set; }

        /// <summary>The account that placed it, where one is known.</summary>
        public int? UserId { get; set; }

        public string CustomerName { get; set; }
        public string CustomerEmail { get; set; }
        public string CustomerPhone { get; set; }

        /// <summary>
        /// A real date now, not a pre-formatted string, so orders can be sorted and
        /// filtered in SQL. Use <see cref="OrderDateText"/> to render it.
        /// </summary>
        public DateTime OrderDate { get; set; }

        public string Status { get; set; }

        public int PaymentMethodId { get; set; }

        /// <summary>Method name joined in from dbo.PaymentMethods, for display.</summary>
        public string PaymentMethod { get; set; }

        public int? DeliveryAddressId { get; set; }

        /// <summary>
        /// Flattened snapshot of the delivery address, kept so an invoice reprints
        /// as it was issued even after the customer edits the address it came from.
        /// </summary>
        public string DeliveryAddress { get; set; }

        public string DeliverySlot { get; set; }

        public List<OrderItem> Items { get; set; } = new List<OrderItem>();

        public decimal Subtotal { get; set; }
        public decimal DeliveryCharge { get; set; }

        /// <summary>Stored positive; subtracted when the total is rendered.</summary>
        public decimal Discount { get; set; }

        public decimal TotalAmount { get; set; }

        /// <summary>
        /// The one place the invoice date format lives. Previously each renderer
        /// formatted its own, so the page and the PDF could disagree.
        /// </summary>
        public string OrderDateText
        {
            get
            {
                return OrderDate == DateTime.MinValue
                    ? string.Empty
                    : OrderDate.ToString("MMM dd, yyyy", CultureInfo.InvariantCulture);
            }
        }

        public int ItemCount
        {
            get { return Items == null ? 0 : Items.Count; }
        }
    }

    // =====================================================================
    // Repositories
    // =====================================================================

    // ----- was AuthHelper.cs -----
    /// <summary>
    /// Session and authorisation for customers and administrators.
    ///
    /// WHAT CHANGED
    /// This class used to BE the user database: two static ConcurrentDictionary
    /// fields seeded in a static constructor with three customers and three
    /// administrators, all with plaintext passwords, compared with
    /// string.Equals. Registrations and password changes lived until the next
    /// app-pool recycle. The reset codes it issued were kept in Session and
    /// written to the trace log because nothing could send mail.
    ///
    /// It now holds no data at all. Accounts come from dbo.Users and
    /// dbo.AdminUsers through <see cref="UserRepository"/> and
    /// <see cref="AdminUserRepository"/>; passwords are PBKDF2 hashes; the reset
    /// flow is <see cref="PasswordResetService"/>, backed by
    /// dbo.PasswordResetTokens.
    ///
    /// Session is still used, but only for what a session is for: who is signed
    /// in on this browser. It is not storage for business data.
    ///
    /// SEPARATION OF CUSTOMER AND ADMINISTRATOR
    /// The two are different session keys, different tables and different guards.
    /// Signing in as a customer cannot populate the admin key and vice versa, so
    /// no customer session can satisfy <see cref="RequireAdminAuth"/>.
    /// </summary>
    public static class AuthHelper
    {
        public const string SessionUserKey = "CurrentUser";
        public const string SessionAdminKey = "CurrentAdmin";

        /// <summary>
        /// The email a reset flow is currently working on, remembered per browser
        /// so the later steps do not have to carry it in a form field where it
        /// could be swapped for someone else's. The token in the database remains
        /// the authority; this is only the question "whose reset is this browser
        /// in the middle of".
        /// </summary>
        public const string SessionResetEmailKey = "PasswordResetEmail";

        // -----------------------------------------------------------------
        // Current identity
        // -----------------------------------------------------------------

        public static User GetCurrentUser(HttpSessionState session)
        {
            if (session == null || !SessionBindingValid(session))
            {
                return null;
            }
            return session[SessionUserKey] as User;
        }

        /// <summary>
        /// The signed-in customer's id, or 0. Most repository calls need this and
        /// nothing else, so it saves them a null check each.
        /// </summary>
        public static int GetCurrentUserId(HttpSessionState session)
        {
            User user = GetCurrentUser(session);
            return user == null ? 0 : user.UserId;
        }

        // -----------------------------------------------------------------
        // Account avatar
        //
        // Profile.aspx grew its own copy of this and the other four account
        // pages had none at all, so the same member showed a photo on one
        // screen and an empty circle on the next. It lives here now because
        // every account page needs the identical answer.
        // -----------------------------------------------------------------

        /// <summary>
        /// The url of an account's uploaded photo, ready to put in an attribute:
        /// resolved against <paramref name="control"/>, version-stamped, and
        /// HTML-encoded. An empty string when the account has no photo.
        ///
        /// Takes <see cref="IAccountIdentity"/>, not User, because the admin
        /// side needs the identical answer. Admin/EditProfile.aspx.cs had its
        /// own copy of this - resolve, probe the file, append ?v=, encode - and
        /// the two were already subtly different in how they treated a path
        /// containing a backslash and a file that could not be read. One of them
        /// had to go, and a shared method behind the interface is what let it.
        ///
        /// <paramref name="control"/> only supplies ResolveUrl, so the stored
        /// relative path renders correctly whatever folder the page sits in -
        /// which matters precisely because one caller is under /Admin.
        /// </summary>
        public static string AvatarPhotoUrl(IAccountIdentity account, Control control)
        {
            string path = account == null ? null : account.ProfilePhotoPath;

            if (string.IsNullOrWhiteSpace(path) || control == null)
            {
                return string.Empty;
            }

            // Backslashes first: a path stored as "Content\Images\..." would
            // otherwise survive into the url and 404.
            string relative = "~/" + path.Trim().Replace('\\', '/').TrimStart('/');

            // Encoded because it lands inside an HTML attribute, even though the
            // stored name was sanitised on the way in.
            return HttpUtility.HtmlEncode(control.ResolveUrl(relative) + PhotoVersionQuery(relative));
        }

        /// <summary>
        /// Inline style that paints an account's uploaded photo into an avatar
        /// circle, or an empty string when there is no photo - in which case the
        /// stylesheet's circle and the <see cref="AvatarInitials"/> monogram show
        /// instead.
        /// </summary>
        public static string AvatarStyle(IAccountIdentity account, Control control)
        {
            string url = AvatarPhotoUrl(account, control);
            if (url.Length == 0)
            {
                return string.Empty;
            }

            return "background-image:url('" + url +
                   "');background-size:cover;background-position:center;";
        }

        /// <summary>
        /// " has-photo" when the account has a photo, so the stylesheet can hide
        /// the monogram underneath it. Empty otherwise.
        /// </summary>
        public static string AvatarClass(IAccountIdentity account)
        {
            string path = account == null ? null : account.ProfilePhotoPath;
            return string.IsNullOrWhiteSpace(path) ? string.Empty : " has-photo";
        }

        /// <summary>
        /// The monogram shown while no photo exists. <paramref name="whenNone"/>
        /// covers the no-account case, where there is no instance to ask.
        /// </summary>
        public static string AvatarInitials(IAccountIdentity account, string whenNone)
        {
            return account == null ? whenNone : account.Initials;
        }

        /// <summary>
        /// Avatar style for the signed-in CUSTOMER. Thin wrapper over
        /// <see cref="AvatarStyle"/>, kept because this is the name the five
        /// account pages and AccountSidebar.ascx already call.
        /// </summary>
        public static string ProfileAvatarStyle(HttpSessionState session, Control control)
        {
            return AvatarStyle(GetCurrentUser(session), control);
        }

        /// <summary>
        /// "?v=&lt;last write ticks&gt;" for the stored photo, or an empty string
        /// when the file cannot be read.
        ///
        /// Profile.TrySavePhoto deliberately names the file after the account -
        /// "user-7.jpg" - so re-uploading overwrites it and dbo.Users keeps the
        /// same path. The URL was therefore identical before and after an upload,
        /// and since IIS sends no Cache-Control for static files the browser kept
        /// showing the cached copy: the photo "would not update" even though the
        /// new bytes were already on disk. Stamping the write time onto the URL
        /// changes it exactly when the file changes, so the browser refetches then
        /// and caches freely the rest of the time.
        /// </summary>
        private static string PhotoVersionQuery(string virtualPath)
        {
            try
            {
                string absolute = HostingEnvironment.MapPath(virtualPath);
                if (absolute == null || !File.Exists(absolute))
                {
                    return string.Empty;
                }

                return "?v=" + File.GetLastWriteTimeUtc(absolute).Ticks.ToString(CultureInfo.InvariantCulture);
            }
            catch (Exception ex)
            {
                // A missing or unreadable file must not take the page down; the
                // avatar simply falls back to whatever the browser already has.
                Db.Report(ex, "AuthHelper.PhotoVersionQuery");
                return string.Empty;
            }
        }

        /// <summary>" has-photo" for the signed-in customer.</summary>
        public static string ProfileAvatarClass(HttpSessionState session)
        {
            return AvatarClass(GetCurrentUser(session));
        }

        /// <summary>
        /// The customer's monogram. "U" when nobody is signed in, matching the
        /// "User" fallback the account pages already use for the name.
        /// </summary>
        public static string ProfileAvatarInitials(HttpSessionState session)
        {
            return AvatarInitials(GetCurrentUser(session), "U");
        }

        /// <summary>
        /// Avatar photo url for the signed-in ADMINISTRATOR, for the
        /// &lt;img src&gt; the admin profile screen renders.
        /// </summary>
        public static string AdminAvatarPhotoUrl(HttpSessionState session, Control control)
        {
            return AvatarPhotoUrl(GetCurrentAdmin(session), control);
        }

        /// <summary>" has-photo" for the signed-in administrator.</summary>
        public static string AdminAvatarClass(HttpSessionState session)
        {
            return AvatarClass(GetCurrentAdmin(session));
        }

        /// <summary>The administrator's monogram, or "A" when none is signed in.</summary>
        public static string AdminAvatarInitials(HttpSessionState session)
        {
            return AvatarInitials(GetCurrentAdmin(session), "A");
        }

        public static AdminUser GetCurrentAdmin(HttpSessionState session)
        {
            if (session == null || !SessionBindingValid(session))
            {
                return null;
            }
            return session[SessionAdminKey] as AdminUser;
        }

        public static int GetCurrentAdminId(HttpSessionState session)
        {
            AdminUser admin = GetCurrentAdmin(session);
            return admin == null ? 0 : admin.AdminUserId;
        }

        public static bool IsLoggedIn(HttpSessionState session)
        {
            return GetCurrentUser(session) != null;
        }

        public static bool IsAdminLoggedIn(HttpSessionState session)
        {
            return GetCurrentAdmin(session) != null;
        }

        /// <summary>
        /// Re-reads the signed-in customer from the database and refreshes the
        /// session copy. Called after a profile change so the header and the
        /// profile page cannot show stale details, and by
        /// <see cref="RequireAuth"/> so an account blocked by an administrator
        /// loses access on its next request rather than at its next sign-in.
        /// </summary>
        public static User RefreshCurrentUser(HttpSessionState session)
        {
            User cached = GetCurrentUser(session);
            if (cached == null || cached.UserId <= 0)
            {
                return null;
            }

            User fresh = UserRepository.GetById(cached.UserId);
            if (fresh == null || !fresh.IsActive)
            {
                session.Remove(SessionUserKey);
                return null;
            }

            session[SessionUserKey] = fresh;
            return fresh;
        }

        // -----------------------------------------------------------------
        // Sign in / sign out
        // -----------------------------------------------------------------

        /// <summary>
        /// Signs a customer in against dbo.Users. False for an unknown address, a
        /// wrong password or a blocked account - the caller must not tell them
        /// apart on screen.
        /// </summary>
        public static bool Login(string email, string password, HttpSessionState session)
        {
            if (string.IsNullOrWhiteSpace(email) || string.IsNullOrEmpty(password) || session == null)
            {
                return false;
            }

            User user = UserRepository.Verify(email.Trim(), password);
            if (user == null)
            {
                return false;
            }

            // Drop whatever the anonymous session carried, then bind the session
            // to this browser so a session id captured beforehand cannot be used
            // to ride in on the authenticated session.
            RegenerateSession(session);
            BindSession(session);

            session[SessionUserKey] = user;
            return true;
        }

        /// <summary>
        /// Signs an administrator in against dbo.AdminUsers. Note that this reads
        /// a different table from <see cref="Login"/>: a customer account, however
        /// valid, can never produce an administrator session.
        /// </summary>
        public static bool AdminLogin(string email, string password, HttpSessionState session)
        {
            if (string.IsNullOrWhiteSpace(email) || string.IsNullOrEmpty(password) || session == null)
            {
                return false;
            }

            AdminUser admin = AdminUserRepository.Verify(email.Trim(), password);
            if (admin == null)
            {
                return false;
            }

            RegenerateSession(session);
            BindSession(session);

            session[SessionAdminKey] = admin;
            return true;
        }

        public static void Logout(HttpSessionState session, HttpResponse response)
        {
            if (session != null)
            {
                session.Clear();
                session.Abandon();
            }

            if (response != null)
            {
                HttpCookie cookie = new HttpCookie("ASP.NET_SessionId", string.Empty)
                {
                    Expires = DateTime.Now.AddDays(-1),
                    HttpOnly = true
                };
                response.Cookies.Add(cookie);

                // Without this the binding cookie outlives the session it was
                // minted for and would be presented against the next one.
                ClearSessionBinding(response);
            }
        }

        /// <summary>
        /// Ends only the administrator session. A customer signed in on the same
        /// browser stays signed in, which is why this does not Abandon.
        /// </summary>
        public static void AdminLogout(HttpSessionState session, HttpResponse response)
        {
            if (session != null)
            {
                session.Remove(SessionAdminKey);
            }
        }

        // -----------------------------------------------------------------
        // Registration and profile
        // -----------------------------------------------------------------

        /// <summary>
        /// Creates a customer account. The password is a separate argument
        /// because <see cref="User"/> no longer carries one - it is hashed by
        /// <see cref="UserRepository.Insert"/> and never stored or held in
        /// readable form.
        ///
        /// Returns false when the address is already registered.
        /// </summary>
        public static bool Register(User newUser, string password, HttpSessionState session)
        {
            if (newUser == null || string.IsNullOrWhiteSpace(newUser.Email) ||
                string.IsNullOrEmpty(password))
            {
                return false;
            }

            int userId = UserRepository.Insert(newUser, password);
            if (userId <= 0)
            {
                return false;
            }

            newUser.UserId = userId;

            if (session != null)
            {
                RegenerateSession(session);
                session[SessionUserKey] = newUser;
            }

            return true;
        }

        /// <summary>
        /// Persists profile changes and refreshes the session copy, so the two
        /// cannot diverge. Returns false when nothing was written.
        /// </summary>
        public static bool UpdateUser(User updatedUser, HttpSessionState session)
        {
            if (updatedUser == null || updatedUser.UserId <= 0)
            {
                return false;
            }

            if (!UserRepository.Update(updatedUser))
            {
                return false;
            }

            if (session != null)
            {
                session[SessionUserKey] = UserRepository.GetById(updatedUser.UserId) ?? updatedUser;
            }

            return true;
        }

        /// <summary>Persists administrator profile changes and refreshes the session copy.</summary>
        public static bool UpdateAdmin(AdminUser updatedAdmin, HttpSessionState session)
        {
            if (updatedAdmin == null || updatedAdmin.AdminUserId <= 0)
            {
                return false;
            }

            if (!AdminUserRepository.Update(updatedAdmin))
            {
                return false;
            }

            if (session != null)
            {
                session[SessionAdminKey] =
                    AdminUserRepository.GetById(updatedAdmin.AdminUserId) ?? updatedAdmin;
            }

            return true;
        }

        // -----------------------------------------------------------------
        // Reset-flow session marker
        // -----------------------------------------------------------------

        /// <summary>Remembers which address this browser is resetting.</summary>
        public static void SetResetEmail(HttpSessionState session, string email)
        {
            if (session == null)
            {
                return;
            }

            if (string.IsNullOrWhiteSpace(email))
            {
                session.Remove(SessionResetEmailKey);
            }
            else
            {
                session[SessionResetEmailKey] = email.Trim();
            }
        }

        /// <summary>The address this browser is resetting, or null.</summary>
        public static string GetResetEmail(HttpSessionState session)
        {
            return session == null ? null : session[SessionResetEmailKey] as string;
        }

        public static void ClearResetRequest(HttpSessionState session)
        {
            if (session != null)
            {
                session.Remove(SessionResetEmailKey);
            }
        }

        // -----------------------------------------------------------------
        // Authorisation guards
        //
        // These run server-side on every request to a protected page. Hiding a
        // link is presentation; this is the control.
        // -----------------------------------------------------------------

        /// <summary>
        /// Requires a signed-in customer. Also re-reads the account, so one an
        /// administrator has just blocked is signed out on its next request
        /// rather than keeping access until the session expires.
        /// </summary>
        public static void RequireAuth(Page page)
        {
            if (page == null)
            {
                return;
            }

            if (RefreshCurrentUser(page.Session) == null)
            {
                string rawUrl = page.Request == null ? "~/Home.aspx" : page.Request.RawUrl;
                string returnUrl = HttpUtility.UrlEncode(rawUrl);
                page.Response.Redirect("~/Login.aspx?ReturnUrl=" + returnUrl, true);
            }
        }

        /// <summary>
        /// Requires a signed-in administrator, and re-reads the account for the
        /// same reason as above. A customer session never satisfies this.
        /// </summary>
        public static void RequireAdminAuth(Page page)
        {
            if (page == null)
            {
                return;
            }

            if (!IsAdminStillValid(page.Session))
            {
                string rawUrl = page.Request == null ? "~/Admin/Dashboard.aspx" : page.Request.RawUrl;
                string returnUrl = HttpUtility.UrlEncode(rawUrl);
                page.Response.Redirect("~/Admin/Login.aspx?ReturnUrl=" + returnUrl, true);
            }
        }

        /// <summary>
        /// Re-reads the administrator behind the session and refreshes the cached
        /// copy. False when the session has none, or the account has been
        /// deactivated or deleted since sign-in.
        /// </summary>
        public static bool IsAdminStillValid(HttpSessionState session)
        {
            AdminUser cached = GetCurrentAdmin(session);
            if (cached == null || cached.AdminUserId <= 0)
            {
                return false;
            }

            AdminUser fresh = AdminUserRepository.GetById(cached.AdminUserId);
            if (fresh == null || !fresh.IsActive)
            {
                session.Remove(SessionAdminKey);
                return false;
            }

            session[SessionAdminKey] = fresh;
            return true;
        }

        /// <summary>
        /// Drops anything the pre-sign-in session was carrying.
        ///
        /// This does NOT change the ASP.NET session id, despite what this method
        /// used to claim: Clear() empties the item collection and never touches
        /// the ASP.NET_SessionId cookie, and ASP.NET exposes no supported way to
        /// swap the id mid-request and still write to the new session. Fixation
        /// is therefore defeated by <see cref="BindSession"/> instead - see the
        /// note there.
        /// </summary>
        private static void RegenerateSession(HttpSessionState session)
        {
            if (session == null)
            {
                return;
            }

            try
            {
                session.Clear();
            }
            catch (Exception ex)
            {
                // Never let session hygiene stop a valid sign-in.
                Db.Report(ex, "AuthHelper.RegenerateSession");
            }
        }

        // -----------------------------------------------------------------
        // Session binding (anti session-fixation)
        // -----------------------------------------------------------------

        /// <summary>
        /// Name of the cookie that proves this browser is the one that signed in.
        /// </summary>
        private const string BindingCookieName = "SbzAuth";

        private const string SessionBindingKey = "AuthBinding";

        /// <summary>
        /// Ties the authenticated session to a secret this browser alone holds.
        ///
        /// Clearing the session is not enough on its own, because the session id
        /// survives a sign-in unchanged: anyone who fixed the ASP.NET_SessionId
        /// value in the victim's browser beforehand still holds a valid id once
        /// the victim authenticates. So at sign-in we mint 256 bits of random,
        /// keep it in the session and hand the same value to the browser in a
        /// separate HttpOnly cookie. <see cref="GetCurrentUser"/> and
        /// <see cref="GetCurrentAdmin"/> only return an identity when the two
        /// match, so a stolen or planted session id is worthless without the
        /// cookie that was issued to the real browser at the moment of login.
        /// </summary>
        private static void BindSession(HttpSessionState session)
        {
            HttpContext context = HttpContext.Current;
            if (session == null || context == null)
            {
                return;
            }

            try
            {
                byte[] raw = new byte[32];
                using (RandomNumberGenerator rng = RandomNumberGenerator.Create())
                {
                    rng.GetBytes(raw);
                }

                string token = Convert.ToBase64String(raw);
                session[SessionBindingKey] = token;

                HttpCookie cookie = new HttpCookie(BindingCookieName, token)
                {
                    HttpOnly = true,
                    Path = "/",
                    // Only over TLS when the request already is; forcing it on a
                    // plain-HTTP deployment would drop the cookie and lock
                    // everyone out.
                    Secure = context.Request.IsSecureConnection
                };
                context.Response.Cookies.Set(cookie);

                // The cookie is only in the RESPONSE until the browser sends it
                // back. Mirror it into the request so an identity read later in
                // this same request - a master page, a redirect target - still
                // sees a bound session.
                context.Request.Cookies.Set(cookie);
            }
            catch (Exception ex)
            {
                Db.Report(ex, "AuthHelper.BindSession");
            }
        }

        /// <summary>
        /// True when this browser presented the binding cookie minted for this
        /// session. Fails closed: no token, no cookie, or any mismatch means the
        /// session is not treated as authenticated.
        /// </summary>
        private static bool SessionBindingValid(HttpSessionState session)
        {
            if (session == null)
            {
                return false;
            }

            string expected = session[SessionBindingKey] as string;
            if (string.IsNullOrEmpty(expected))
            {
                // No identity has been established in this session, so there is
                // nothing for the caller to read anyway.
                return false;
            }

            HttpContext context = HttpContext.Current;
            if (context == null || context.Request == null)
            {
                return false;
            }

            HttpCookie presented = context.Request.Cookies[BindingCookieName];
            if (presented == null || string.IsNullOrEmpty(presented.Value))
            {
                return false;
            }

            return FixedTimeEquals(expected, presented.Value);
        }

        /// <summary>Length-independent, non-short-circuiting string compare.</summary>
        private static bool FixedTimeEquals(string a, string b)
        {
            if (a == null || b == null)
            {
                return false;
            }

            int diff = a.Length ^ b.Length;
            for (int i = 0; i < a.Length && i < b.Length; i++)
            {
                diff |= a[i] ^ b[i];
            }
            return diff == 0;
        }

        /// <summary>Expires the binding cookie when a session is torn down.</summary>
        private static void ClearSessionBinding(HttpResponse response)
        {
            if (response == null)
            {
                return;
            }

            response.Cookies.Add(new HttpCookie(BindingCookieName, string.Empty)
            {
                Expires = DateTime.Now.AddDays(-1),
                HttpOnly = true,
                Path = "/"
            });
        }
    }

    /// <summary>
    /// Saves a profile photo for Profile.aspx and Admin/EditProfile.aspx, which
    /// each used to carry their own copy of this.
    ///
    /// The extension is only a first filter - it is chosen by whoever uploads
    /// the file. What decides is the file's own header: the stored extension is
    /// taken from the detected format, never from the posted name, so a renamed
    /// script is rejected and a .jfif (which is plain JPEG) is stored as .jpg,
    /// a type every IIS already serves. The stored name is the caller's
    /// account-based base name, so nothing attacker-named lands in the web root.
    /// </summary>
    public static class ProfilePhotoUpload
    {
        public const int MaxBytes = 2 * 1024 * 1024;

        /// <summary>Where profile photos are written, relative to the web root.</summary>
        public const string Folder = "Content/Images/Profiles/";

        public const string UnsupportedTypeMessage = "Use a JPG, PNG, GIF or WEBP image.";

        private static readonly string[] AllowedExtensions =
            { ".jpg", ".jpeg", ".jfif", ".png", ".gif", ".webp" };

        /// <summary>
        /// Writes <paramref name="posted"/> as Folder + baseName + detected
        /// extension. On failure returns false with a message for the page;
        /// nothing is reported as saved unless it was.
        /// </summary>
        public static bool TrySave(HttpPostedFile posted, string baseName, string context,
                                   out string relativePath, out string error)
        {
            relativePath = null;
            error = null;

            string extension = Path.GetExtension(posted == null ? string.Empty : posted.FileName ?? string.Empty)
                                   .ToLowerInvariant();
            if (Array.IndexOf(AllowedExtensions, extension) < 0)
            {
                error = UnsupportedTypeMessage;
                return false;
            }

            if (posted.ContentLength == 0 || posted.ContentLength > MaxBytes)
            {
                error = "Choose an image of 2 MB or smaller.";
                return false;
            }

            string storedExtension = DetectImageExtension(posted.InputStream);
            if (storedExtension == null)
            {
                error = "That file is not a valid JPG, PNG, GIF or WEBP image.";
                return false;
            }

            try
            {
                string folder = HostingEnvironment.MapPath("~/" + Folder);
                Directory.CreateDirectory(folder);

                string fileName = baseName + storedExtension;
                posted.SaveAs(Path.Combine(folder, fileName));

                relativePath = Folder + fileName;
                return true;
            }
            catch (Exception ex)
            {
                Db.Report(ex, context);
                error = "The photo could not be saved - try another file.";
                return false;
            }
        }

        /// <summary>
        /// ".jpg", ".png", ".gif" or ".webp" from the file's magic bytes, or null
        /// when the content is none of them.
        /// </summary>
        private static string DetectImageExtension(Stream stream)
        {
            if (stream == null || !stream.CanSeek)
            {
                return null;
            }

            var header = new byte[12];
            int read = 0;
            stream.Position = 0;
            int n;
            while (read < header.Length && (n = stream.Read(header, read, header.Length - read)) > 0)
            {
                read += n;
            }
            stream.Position = 0;

            if (read >= 3 && header[0] == 0xFF && header[1] == 0xD8 && header[2] == 0xFF)
            {
                return ".jpg";
            }
            if (read >= 8 && header[0] == 0x89 && header[1] == 0x50 && header[2] == 0x4E && header[3] == 0x47 &&
                header[4] == 0x0D && header[5] == 0x0A && header[6] == 0x1A && header[7] == 0x0A)
            {
                return ".png";
            }
            string ascii = Encoding.ASCII.GetString(header, 0, read);
            if (ascii.StartsWith("GIF87a", StringComparison.Ordinal) || ascii.StartsWith("GIF89a", StringComparison.Ordinal))
            {
                return ".gif";
            }
            if (read == 12 && ascii.StartsWith("RIFF", StringComparison.Ordinal) && ascii.Substring(8, 4) == "WEBP")
            {
                return ".webp";
            }
            return null;
        }
    }

    // ----- was UserRepository.cs -----
    /// <summary>
    /// dbo.Users - customer accounts.
    ///
    /// Replaces AuthHelper's ConcurrentDictionary&lt;string, User&gt;, which was
    /// seeded with three demo accounts holding plaintext passwords and lost every
    /// registration on an app-pool recycle.
    ///
    /// No method here ever returns a password or a hash: <see cref="Verify"/> is
    /// the only thing that touches the stored hash, and it returns an account or
    /// null.
    /// </summary>
    public static class UserRepository
    {
        private const string SelectColumns =
            @"SELECT  u.UserId, u.Email, u.FullName, u.FirstName, u.LastName, u.Mobile,
                      u.AddressLine, u.City, u.[State], u.Pincode, u.ProfilePhotoPath,
                      u.IsActive, u.CreatedDate
              FROM    dbo.Users u";

        private static readonly RowMapper<User> MapUser = reader => new User
        {
            UserId = Db.GetInt32(reader, "UserId"),
            Email = Db.GetString(reader, "Email"),
            FullName = Db.GetString(reader, "FullName"),
            FirstName = Db.GetString(reader, "FirstName"),
            LastName = Db.GetString(reader, "LastName"),
            Mobile = Db.GetString(reader, "Mobile"),
            Address = Db.GetString(reader, "AddressLine"),
            City = Db.GetString(reader, "City"),
            State = Db.GetString(reader, "State"),
            Pincode = Db.GetString(reader, "Pincode"),
            ProfilePhotoPath = Db.GetString(reader, "ProfilePhotoPath"),
            IsActive = Db.GetBoolean(reader, "IsActive", true),
            CreatedDate = Db.GetDateTime(reader, "CreatedDate")
        };

        // -----------------------------------------------------------------
        // Reads
        // -----------------------------------------------------------------

        public static User GetByEmail(string email)
        {
            if (string.IsNullOrWhiteSpace(email))
            {
                return null;
            }

            return Db.SafeRead(
                () => Db.QuerySingle(
                    SelectColumns + " WHERE u.Email = @Email;",
                    p => Db.AddString(p, "@Email", SqlDbType.NVarChar, 256, email),
                    MapUser),
                null,
                "UserRepository.GetByEmail");
        }

        public static User GetById(int userId)
        {
            if (userId <= 0)
            {
                return null;
            }

            return Db.SafeRead(
                () => Db.QuerySingle(
                    SelectColumns + " WHERE u.UserId = @UserId;",
                    p => p.Add("@UserId", SqlDbType.Int).Value = userId,
                    MapUser),
                null,
                "UserRepository.GetById");
        }

        public static List<User> GetAll()
        {
            return Db.SafeRead(
                () => Db.Query(SelectColumns + " ORDER BY u.FullName, u.UserId;", null, MapUser),
                new List<User>(),
                "UserRepository.GetAll");
        }

        /// <summary>
        /// Database-backed search for the admin Users screen: name, email or
        /// mobile, optionally narrowed to active or blocked accounts.
        /// </summary>
        public static List<User> Search(string term, bool? isActive)
        {
            string sql = SelectColumns + " WHERE 1 = 1";

            if (!string.IsNullOrWhiteSpace(term))
            {
                sql += " AND (u.FullName LIKE @Term OR u.Email LIKE @Term OR u.Mobile LIKE @Term)";
            }

            if (isActive.HasValue)
            {
                sql += " AND u.IsActive = @IsActive";
            }

            sql += " ORDER BY u.FullName, u.UserId;";

            return Db.SafeRead(
                () => Db.Query(sql, p =>
                {
                    if (!string.IsNullOrWhiteSpace(term))
                    {
                        p.Add("@Term", SqlDbType.NVarChar, 300).Value =
                            "%" + term.Trim().Replace("[", "[[]").Replace("%", "[%]").Replace("_", "[_]") + "%";
                    }
                    if (isActive.HasValue)
                    {
                        p.Add("@IsActive", SqlDbType.Bit).Value = isActive.Value;
                    }
                }, MapUser),
                new List<User>(),
                "UserRepository.Search");
        }

        /// <summary>True when the address is already registered to a customer.</summary>
        public static bool EmailExists(string email)
        {
            if (string.IsNullOrWhiteSpace(email))
            {
                return false;
            }

            return Db.SafeRead(
                () => Db.Scalar(
                    "SELECT COUNT(*) FROM dbo.Users WHERE Email = @Email;",
                    p => Db.AddString(p, "@Email", SqlDbType.NVarChar, 256, email), 0) > 0,
                // Fail closed - report "taken" rather than let a duplicate through.
                true,
                "UserRepository.EmailExists");
        }

        // -----------------------------------------------------------------
        // Authentication
        // -----------------------------------------------------------------

        /// <summary>
        /// Checks an email and password against the stored PBKDF2 hash.
        ///
        /// Returns the account only when it exists, is active and the password
        /// verifies. Returns null in every other case, and does the hash
        /// computation even for an unknown address so that a missing account and
        /// a wrong password take about the same time - a fast "no" is how an
        /// attacker enumerates which addresses are registered.
        /// </summary>
        public static User Verify(string email, string password)
        {
            if (string.IsNullOrWhiteSpace(email) || string.IsNullOrEmpty(password))
            {
                return null;
            }

            Credentials credentials = Db.SafeRead(
                () => Db.QuerySingle(
                    @"SELECT UserId, PasswordHash, PasswordSalt, IsActive
                      FROM   dbo.Users
                      WHERE  Email = @Email;",
                    p => Db.AddString(p, "@Email", SqlDbType.NVarChar, 256, email),
                    reader => new Credentials
                    {
                        AccountId = Db.GetInt32(reader, "UserId"),
                        Hash = Db.GetString(reader, "PasswordHash"),
                        Salt = Db.GetString(reader, "PasswordSalt"),
                        IsActive = Db.GetBoolean(reader, "IsActive", true)
                    }),
                null,
                "UserRepository.Verify");

            if (credentials == null)
            {
                // Burn comparable time on a dummy verify so "no such account" is
                // not measurably faster than "wrong password".
                Credentials equaliser = TimingEqualiser.Value;
                PasswordHasher.Verify(password, equaliser.Hash, equaliser.Salt);
                return null;
            }

            if (!PasswordHasher.Verify(password, credentials.Hash, credentials.Salt))
            {
                return null;
            }

            // An account the admin switched off must not be able to sign in. The
            // check is here rather than at the call site so no login path can
            // forget it.
            if (!credentials.IsActive)
            {
                return null;
            }

            return GetById(credentials.AccountId);
        }

        // -----------------------------------------------------------------
        // Writes
        // -----------------------------------------------------------------

        /// <summary>
        /// Creates a customer account. Returns the new id, or 0 when the address
        /// is already taken.
        ///
        /// The duplicate check and the insert share one transaction, so two
        /// simultaneous registrations for the same address cannot both pass the
        /// check; the UNIQUE constraint on Email is the backstop if they somehow do.
        /// </summary>
        public static int Insert(User user, string password)
        {
            if (user == null || string.IsNullOrWhiteSpace(user.Email) || string.IsNullOrEmpty(password))
            {
                return 0;
            }

            string hash;
            string salt;
            PasswordHasher.Create(password, out hash, out salt);

            try
            {
                return Db.WithTransaction((connection, transaction) =>
                {
                    int existing = Db.Scalar(connection, transaction,
                        "SELECT COUNT(*) FROM dbo.Users WHERE Email = @Email;",
                        p => Db.AddString(p, "@Email", SqlDbType.NVarChar, 256, user.Email), 0);

                    if (existing > 0)
                    {
                        return 0;
                    }

                    return Db.ExecuteInsert(connection, transaction,
                        @"INSERT dbo.Users (Email, PasswordHash, PasswordSalt, FullName, FirstName,
                                            LastName, Mobile, AddressLine, City, [State], Pincode,
                                            ProfilePhotoPath, IsActive)
                          OUTPUT INSERTED.UserId
                          SELECT @Email, @PasswordHash, @PasswordSalt, @FullName, @FirstName,
                                 @LastName, @Mobile, @AddressLine, @City, @State, @Pincode,
                                 @ProfilePhotoPath, @IsActive;",
                        p =>
                        {
                            BindProfileFields(p, user);
                            p.Add("@PasswordHash", SqlDbType.NVarChar, 256).Value = hash;
                            p.Add("@PasswordSalt", SqlDbType.NVarChar, 64).Value = salt;
                            p.Add("@IsActive", SqlDbType.Bit).Value = user.IsActive;
                        });
                });
            }
            catch (SqlException ex)
            {
                // 2627 unique constraint, 2601 unique index: the race the
                // transaction above is designed to lose gracefully.
                if (ex.Number == 2627 || ex.Number == 2601)
                {
                    return 0;
                }

                Db.Report(ex, "UserRepository.Insert");
                throw;
            }
        }

        /// <summary>
        /// Updates the editable profile fields. Email is the account key and is
        /// never changed here; the password has its own method.
        /// </summary>
        public static bool Update(User user)
        {
            if (user == null || user.UserId <= 0)
            {
                return false;
            }

            return Db.Execute(
                @"UPDATE dbo.Users
                     SET FullName         = @FullName,
                         FirstName        = @FirstName,
                         LastName         = @LastName,
                         Mobile           = @Mobile,
                         AddressLine      = @AddressLine,
                         City             = @City,
                         [State]          = @State,
                         Pincode          = @Pincode,
                         ProfilePhotoPath = @ProfilePhotoPath,
                         ModifiedDate     = SYSUTCDATETIME()
                   WHERE UserId = @UserId;",
                p =>
                {
                    BindProfileFields(p, user);
                    p.Add("@UserId", SqlDbType.Int).Value = user.UserId;
                }) > 0;
        }

        /// <summary>Blocks or unblocks an account from the admin Users screen.</summary>
        public static bool SetActive(int userId, bool isActive)
        {
            if (userId <= 0)
            {
                return false;
            }

            return Db.Execute(
                @"UPDATE dbo.Users
                     SET IsActive = @IsActive, ModifiedDate = SYSUTCDATETIME()
                   WHERE UserId = @UserId;",
                p =>
                {
                    p.Add("@IsActive", SqlDbType.Bit).Value = isActive;
                    p.Add("@UserId", SqlDbType.Int).Value = userId;
                }) > 0;
        }

        /// <summary>
        /// Stores a new password hash. Used by the profile screen and by the
        /// password-reset flow, which calls the transaction-scoped overload so the
        /// change commits together with the token being consumed.
        /// </summary>
        public static bool SetPassword(int userId, string newPassword)
        {
            return Db.WithTransaction((connection, transaction) =>
                SetPassword(connection, transaction, userId, newPassword));
        }

        /// <summary>Password change on a caller-owned transaction.</summary>
        public static bool SetPassword(SqlConnection connection, SqlTransaction transaction,
                                       int userId, string newPassword)
        {
            if (userId <= 0 || string.IsNullOrEmpty(newPassword))
            {
                return false;
            }

            string hash;
            string salt;
            PasswordHasher.Create(newPassword, out hash, out salt);

            bool changed = Db.Execute(connection, transaction,
                @"UPDATE dbo.Users
                     SET PasswordHash = @PasswordHash,
                         PasswordSalt = @PasswordSalt,
                         ModifiedDate = SYSUTCDATETIME()
                   WHERE UserId = @UserId;",
                p =>
                {
                    p.Add("@PasswordHash", SqlDbType.NVarChar, 256).Value = hash;
                    p.Add("@PasswordSalt", SqlDbType.NVarChar, 64).Value = salt;
                    p.Add("@UserId", SqlDbType.Int).Value = userId;
                }) > 0;

            if (changed)
            {
                // Any reset code still outstanding for this account dies with the
                // old password, so a code issued before the change cannot be
                // redeemed after it. Harmless for the reset flow itself, which is
                // consuming its own token in this same transaction anyway.
                PasswordResetService.InvalidateActiveTokens(
                    connection, transaction, ResetAccountType.User, userId);
            }

            return changed;
        }

        private static void BindProfileFields(SqlParameterCollection parameters, User user)
        {
            Db.AddString(parameters, "@Email", SqlDbType.NVarChar, 256, user.Email);
            Db.AddString(parameters, "@FullName", SqlDbType.NVarChar, 100, user.FullName);
            Db.AddString(parameters, "@FirstName", SqlDbType.NVarChar, 50, user.FirstName);
            Db.AddString(parameters, "@LastName", SqlDbType.NVarChar, 50, user.LastName);

            // CK_Users_Mobile accepts exactly ten digits starting 6-9, but the
            // forms allow a space or hyphen, so strip to digits here rather than
            // letting the constraint reject a number the user typed reasonably.
            string mobile = new string((user.Mobile ?? string.Empty).Where(char.IsDigit).ToArray());
            if (mobile.Length > 10)
            {
                // A number entered with its +91 country code.
                mobile = mobile.Substring(mobile.Length - 10);
            }
            parameters.Add("@Mobile", SqlDbType.NVarChar, 10).Value = mobile;

            Db.AddString(parameters, "@AddressLine", SqlDbType.NVarChar, 250, user.Address);
            Db.AddString(parameters, "@City", SqlDbType.NVarChar, 50, user.City);
            Db.AddString(parameters, "@State", SqlDbType.NVarChar, 50, user.State);
            Db.AddString(parameters, "@Pincode", SqlDbType.Char, 6, user.Pincode);
            Db.AddString(parameters, "@ProfilePhotoPath", SqlDbType.NVarChar, 120, user.ProfilePhotoPath);
        }

        /// <summary>What <see cref="Verify"/> reads; never leaves this class.</summary>
        private sealed class Credentials
        {
            public int AccountId;
            public string Hash;
            public string Salt;
            public bool IsActive;
        }

        /// <summary>
        /// A real hash/salt pair at the current cost, derived once per process,
        /// so the unknown-account path in <see cref="Verify"/> performs the same
        /// PBKDF2 work as the known one. It verifies against nothing - no password
        /// is expected to match it - its only job is to take the same time.
        /// </summary>
        private static readonly Lazy<Credentials> TimingEqualiser = new Lazy<Credentials>(() =>
        {
            string hash;
            string salt;
            PasswordHasher.Create(Guid.NewGuid().ToString("N"), out hash, out salt);
            return new Credentials { Hash = hash, Salt = salt };
        });
    }

    // ----- was AdminUserRepository.cs -----
    /// <summary>
    /// dbo.AdminUsers - administrator accounts.
    ///
    /// Replaces AuthHelper's ConcurrentDictionary&lt;string, string&gt; of
    /// email -> plaintext password, which is why Admin/EditProfile had nowhere to
    /// store a name, a photo or a notification preference and simply discarded
    /// everything it collected.
    ///
    /// Kept deliberately separate from <see cref="UserRepository"/>: a customer
    /// account and an administrator account are different tables with different
    /// privileges, and one query that could return either is exactly how a
    /// customer ends up authenticated as an admin.
    /// </summary>
    public static class AdminUserRepository
    {
        private const string SelectColumns =
            @"SELECT  a.AdminUserId, a.Email, a.FullName, a.Mobile, a.ProfilePhotoPath,
                      a.[Language], a.EmailNotifications, a.SmsAlerts, a.IsActive, a.CreatedDate
              FROM    dbo.AdminUsers a";

        private static readonly RowMapper<AdminUser> MapAdmin = reader => new AdminUser
        {
            AdminUserId = Db.GetInt32(reader, "AdminUserId"),
            Email = Db.GetString(reader, "Email"),
            FullName = Db.GetString(reader, "FullName"),
            Mobile = Db.GetString(reader, "Mobile"),
            ProfilePhotoPath = Db.GetString(reader, "ProfilePhotoPath"),
            Language = Db.GetString(reader, "Language"),
            EmailNotifications = Db.GetBoolean(reader, "EmailNotifications", true),
            SmsAlerts = Db.GetBoolean(reader, "SmsAlerts"),
            IsActive = Db.GetBoolean(reader, "IsActive", true),
            CreatedDate = Db.GetDateTime(reader, "CreatedDate")
        };

        public static AdminUser GetByEmail(string email)
        {
            if (string.IsNullOrWhiteSpace(email))
            {
                return null;
            }

            return Db.SafeRead(
                () => Db.QuerySingle(
                    SelectColumns + " WHERE a.Email = @Email;",
                    p => Db.AddString(p, "@Email", SqlDbType.NVarChar, 256, email),
                    MapAdmin),
                null,
                "AdminUserRepository.GetByEmail");
        }

        public static AdminUser GetById(int adminUserId)
        {
            if (adminUserId <= 0)
            {
                return null;
            }

            return Db.SafeRead(
                () => Db.QuerySingle(
                    SelectColumns + " WHERE a.AdminUserId = @AdminUserId;",
                    p => p.Add("@AdminUserId", SqlDbType.Int).Value = adminUserId,
                    MapAdmin),
                null,
                "AdminUserRepository.GetById");
        }

        public static List<AdminUser> GetAll()
        {
            return Db.SafeRead(
                () => Db.Query(SelectColumns + " ORDER BY a.Email;", null, MapAdmin),
                new List<AdminUser>(),
                "AdminUserRepository.GetAll");
        }

        /// <summary>
        /// True when the address belongs to an administrator. Used by the reset
        /// flow to decide which table an address belongs to - never to decide
        /// whether someone is authenticated.
        /// </summary>
        public static bool EmailExists(string email)
        {
            if (string.IsNullOrWhiteSpace(email))
            {
                return false;
            }

            return Db.SafeRead(
                () => Db.Scalar(
                    "SELECT COUNT(*) FROM dbo.AdminUsers WHERE Email = @Email;",
                    p => Db.AddString(p, "@Email", SqlDbType.NVarChar, 256, email), 0) > 0,
                false,
                "AdminUserRepository.EmailExists");
        }

        /// <summary>
        /// Checks an administrator's credentials against the stored PBKDF2 hash.
        /// Returns the account only when it exists, is active and the password
        /// verifies - null otherwise.
        ///
        /// Accounts seeded with the '!SET-ME!' placeholder hash never verify, so a
        /// freshly seeded database has administrators that exist but cannot be
        /// signed into until a password is set. That is deliberate: the seed
        /// script must not ship a working password.
        /// </summary>
        public static AdminUser Verify(string email, string password)
        {
            if (string.IsNullOrWhiteSpace(email) || string.IsNullOrEmpty(password))
            {
                return null;
            }

            Credentials credentials = Db.SafeRead(
                () => Db.QuerySingle(
                    @"SELECT AdminUserId, PasswordHash, PasswordSalt, IsActive
                      FROM   dbo.AdminUsers
                      WHERE  Email = @Email;",
                    p => Db.AddString(p, "@Email", SqlDbType.NVarChar, 256, email),
                    reader => new Credentials
                    {
                        AccountId = Db.GetInt32(reader, "AdminUserId"),
                        Hash = Db.GetString(reader, "PasswordHash"),
                        Salt = Db.GetString(reader, "PasswordSalt"),
                        IsActive = Db.GetBoolean(reader, "IsActive", true)
                    }),
                null,
                "AdminUserRepository.Verify");

            if (credentials == null)
            {
                Credentials equaliser = TimingEqualiser.Value;
                PasswordHasher.Verify(password, equaliser.Hash, equaliser.Salt);
                return null;
            }

            if (!PasswordHasher.Verify(password, credentials.Hash, credentials.Salt))
            {
                return null;
            }

            if (!credentials.IsActive)
            {
                return null;
            }

            return GetById(credentials.AccountId);
        }

        /// <summary>
        /// Confirms a password for an administrator already signed in. Used by
        /// Admin/EditProfile, where changing the password requires the current
        /// one. Separate from <see cref="Verify"/> because this must not care
        /// whether the account is active - it already is, by definition.
        /// </summary>
        public static bool CheckPassword(int adminUserId, string password)
        {
            if (adminUserId <= 0 || string.IsNullOrEmpty(password))
            {
                return false;
            }

            Credentials credentials = Db.SafeRead(
                () => Db.QuerySingle(
                    @"SELECT AdminUserId, PasswordHash, PasswordSalt, IsActive
                      FROM   dbo.AdminUsers
                      WHERE  AdminUserId = @AdminUserId;",
                    p => p.Add("@AdminUserId", SqlDbType.Int).Value = adminUserId,
                    reader => new Credentials
                    {
                        AccountId = Db.GetInt32(reader, "AdminUserId"),
                        Hash = Db.GetString(reader, "PasswordHash"),
                        Salt = Db.GetString(reader, "PasswordSalt"),
                        IsActive = Db.GetBoolean(reader, "IsActive", true)
                    }),
                null,
                "AdminUserRepository.CheckPassword");

            return credentials != null
                && PasswordHasher.Verify(password, credentials.Hash, credentials.Salt);
        }

        /// <summary>Updates the profile fields Admin/EditProfile collects.</summary>
        public static bool Update(AdminUser admin)
        {
            if (admin == null || admin.AdminUserId <= 0)
            {
                return false;
            }

            return Db.Execute(
                @"UPDATE dbo.AdminUsers
                     SET FullName           = @FullName,
                         Mobile             = @Mobile,
                         ProfilePhotoPath   = @ProfilePhotoPath,
                         [Language]         = @Language,
                         EmailNotifications = @EmailNotifications,
                         SmsAlerts          = @SmsAlerts,
                         ModifiedDate       = SYSUTCDATETIME()
                   WHERE AdminUserId = @AdminUserId;",
                p =>
                {
                    Db.AddString(p, "@FullName", SqlDbType.NVarChar, 100, admin.FullName);
                    Db.AddString(p, "@Mobile", SqlDbType.NVarChar, 16, admin.Mobile);
                    Db.AddString(p, "@ProfilePhotoPath", SqlDbType.NVarChar, 120, admin.ProfilePhotoPath);

                    // CK_AdminUsers_Language allows only these three.
                    string language = (admin.Language ?? string.Empty).Trim().ToLowerInvariant();
                    if (language != "hi" && language != "gu")
                    {
                        language = "en";
                    }
                    p.Add("@Language", SqlDbType.Char, 2).Value = language;

                    p.Add("@EmailNotifications", SqlDbType.Bit).Value = admin.EmailNotifications;
                    p.Add("@SmsAlerts", SqlDbType.Bit).Value = admin.SmsAlerts;
                    p.Add("@AdminUserId", SqlDbType.Int).Value = admin.AdminUserId;
                }) > 0;
        }

        /// <summary>Stores a new administrator password hash.</summary>
        public static bool SetPassword(int adminUserId, string newPassword)
        {
            return Db.WithTransaction((connection, transaction) =>
                SetPassword(connection, transaction, adminUserId, newPassword));
        }

        /// <summary>Password change on a caller-owned transaction.</summary>
        public static bool SetPassword(SqlConnection connection, SqlTransaction transaction,
                                       int adminUserId, string newPassword)
        {
            if (adminUserId <= 0 || string.IsNullOrEmpty(newPassword))
            {
                return false;
            }

            string hash;
            string salt;
            PasswordHasher.Create(newPassword, out hash, out salt);

            bool changed = Db.Execute(connection, transaction,
                @"UPDATE dbo.AdminUsers
                     SET PasswordHash = @PasswordHash,
                         PasswordSalt = @PasswordSalt,
                         ModifiedDate = SYSUTCDATETIME()
                   WHERE AdminUserId = @AdminUserId;",
                p =>
                {
                    p.Add("@PasswordHash", SqlDbType.NVarChar, 256).Value = hash;
                    p.Add("@PasswordSalt", SqlDbType.NVarChar, 64).Value = salt;
                    p.Add("@AdminUserId", SqlDbType.Int).Value = adminUserId;
                }) > 0;

            if (changed)
            {
                // See UserRepository.SetPassword: an administrator who changes
                // their password must not leave a live reset code behind. This
                // was reproduced as a full takeover - the owner changed their
                // password and a pre-existing code still reset it.
                PasswordResetService.InvalidateActiveTokens(
                    connection, transaction, ResetAccountType.Admin, adminUserId);
            }

            return changed;
        }

        private sealed class Credentials
        {
            public int AccountId;
            public string Hash;
            public string Salt;
            public bool IsActive;
        }

        private static readonly Lazy<Credentials> TimingEqualiser = new Lazy<Credentials>(() =>
        {
            string hash;
            string salt;
            PasswordHasher.Create(Guid.NewGuid().ToString("N"), out hash, out salt);
            return new Credentials { Hash = hash, Salt = salt };
        });
    }

    // ----- was ProductRepository.cs -----
    /// <summary>
    /// dbo.Products.
    ///
    /// This class used to be 898 lines: a ConcurrentDictionary seeded with 48
    /// hardcoded Product objects and an Interlocked counter standing in for
    /// IDENTITY. Every edit an administrator made lived until the next app-pool
    /// recycle and then vanished. The 48 rows now live in the database (seeded by
    /// Database/SabzifyDatabase.sql, ids 1-48 preserved) and every method here
    /// reads or writes them.
    ///
    /// The public method names are unchanged so the pages that call them did not
    /// have to be rewritten around a new API.
    /// </summary>
    public static class ProductRepository
    {
        /// <summary>
        /// Columns every read projects. Category is joined in by name because the
        /// Product model and the whole UI identify a category by its name, while
        /// the database relates on CategoryId.
        /// </summary>
        private const string SelectColumns =
            @"SELECT  p.ProductId, p.Name, p.CategoryId, c.Name AS CategoryName,
                      p.Price, p.OldPrice, p.Unit, p.StockQuantity, p.ImageUrl,
                      p.IsOrganic, p.IsSale, p.DiscountPercent, p.Status,
                      p.Popularity, p.[Description]
              FROM    dbo.Products p
              JOIN    dbo.Categories c ON c.CategoryId = p.CategoryId";

        private static readonly RowMapper<Product> MapProduct = reader => new Product
        {
            Id = Db.GetInt32(reader, "ProductId"),
            Name = Db.GetString(reader, "Name"),
            CategoryId = Db.GetInt32(reader, "CategoryId"),
            Category = Db.GetString(reader, "CategoryName"),
            Price = Db.GetDecimal(reader, "Price"),
            OldPrice = Db.GetNullableDecimal(reader, "OldPrice"),
            Unit = Db.GetString(reader, "Unit"),
            StockQuantity = Db.GetInt32(reader, "StockQuantity"),
            ImageUrl = Db.GetString(reader, "ImageUrl"),
            IsOrganic = Db.GetBoolean(reader, "IsOrganic"),
            IsSale = Db.GetBoolean(reader, "IsSale"),
            DiscountPercent = Db.GetByte(reader, "DiscountPercent"),
            Status = Db.GetString(reader, "Status"),
            Popularity = Db.GetInt32(reader, "Popularity"),
            Description = Db.GetString(reader, "Description")
        };

        // -----------------------------------------------------------------
        // Reads
        // -----------------------------------------------------------------

        /// <summary>Every product, active or not. The admin catalogue list.</summary>
        public static List<Product> GetAllProducts()
        {
            return Db.SafeRead(
                () => Db.Query(SelectColumns + " ORDER BY p.ProductId;", null, MapProduct),
                new List<Product>(),
                "ProductRepository.GetAllProducts");
        }

        /// <summary>
        /// Active products only. Everything customer-facing uses this, so a
        /// product the admin sets to Inactive disappears from the storefront.
        /// </summary>
        public static List<Product> GetActiveProducts()
        {
            return Db.SafeRead(
                () => Db.Query(SelectColumns + " WHERE p.Status = N'Active' ORDER BY p.ProductId;",
                               null, MapProduct),
                new List<Product>(),
                "ProductRepository.GetActiveProducts");
        }

        public static Product GetById(int id)
        {
            return GetProductById(id);
        }

        public static Product GetProductById(int id)
        {
            if (id <= 0)
            {
                return null;
            }

            return Db.SafeRead(
                () => Db.QuerySingle(
                    SelectColumns + " WHERE p.ProductId = @ProductId;",
                    p => p.Add("@ProductId", SqlDbType.Int).Value = id,
                    MapProduct),
                null,
                "ProductRepository.GetProductById");
        }

        /// <summary>
        /// The most popular active products, for the Home page's featured strip.
        /// </summary>
        public static List<Product> GetFeatured(int count)
        {
            if (count <= 0)
            {
                return new List<Product>();
            }

            return Db.SafeRead(
                () => Db.Query(
                    @"SELECT TOP (@Count) p.ProductId, p.Name, p.CategoryId, c.Name AS CategoryName,
                             p.Price, p.OldPrice, p.Unit, p.StockQuantity, p.ImageUrl,
                             p.IsOrganic, p.IsSale, p.DiscountPercent, p.Status,
                             p.Popularity, p.[Description]
                      FROM   dbo.Products p
                      JOIN   dbo.Categories c ON c.CategoryId = p.CategoryId
                      WHERE  p.Status = N'Active'
                      ORDER BY p.Popularity DESC, p.ProductId;",
                    p => p.Add("@Count", SqlDbType.Int).Value = count,
                    MapProduct),
                new List<Product>(),
                "ProductRepository.GetFeatured");
        }

        /// <summary>
        /// Database-backed search, filter, sort and paging for the admin
        /// catalogue. Every input is bound as a parameter; the only thing built
        /// into the SQL text is the ORDER BY, and that is chosen from a fixed set
        /// of literals below rather than taken from the request.
        /// </summary>
        public static List<Product> Search(string term, int categoryId, string status,
                                           string sort, int pageIndex, int pageSize,
                                           out int totalCount)
        {
            StringBuilder where = new StringBuilder(" WHERE 1 = 1");

            if (!string.IsNullOrWhiteSpace(term))
            {
                where.Append(" AND p.Name LIKE @Term");
            }

            if (categoryId > 0)
            {
                where.Append(" AND p.CategoryId = @CategoryId");
            }

            if (!string.IsNullOrWhiteSpace(status))
            {
                where.Append(" AND p.Status = @Status");
            }

            string filter = where.ToString();

            ParameterBinder bindFilters = parameters =>
            {
                if (!string.IsNullOrWhiteSpace(term))
                {
                    // Escaped so a customer searching for "50%" does not get a
                    // wildcard, and bound as a parameter either way.
                    parameters.Add("@Term", SqlDbType.NVarChar, 120).Value =
                        "%" + EscapeLike(term.Trim()) + "%";
                }
                if (categoryId > 0)
                {
                    parameters.Add("@CategoryId", SqlDbType.Int).Value = categoryId;
                }
                if (!string.IsNullOrWhiteSpace(status))
                {
                    parameters.Add("@Status", SqlDbType.NVarChar, 8).Value = status.Trim();
                }
            };

            int resolvedTotal = 0;
            int safePageSize = pageSize <= 0 ? 20 : pageSize;
            int safePageIndex = pageIndex < 0 ? 0 : pageIndex;

            List<Product> page = Db.SafeRead(() => Db.WithConnection(connection =>
            {
                resolvedTotal = Db.Scalar(connection, null,
                    "SELECT COUNT(*) FROM dbo.Products p" + filter + ";",
                    bindFilters, 0);

                return Db.Query(connection, null,
                    SelectColumns + filter + " ORDER BY " + OrderByClause(sort) +
                    " OFFSET @Skip ROWS FETCH NEXT @Take ROWS ONLY;",
                    parameters =>
                    {
                        bindFilters(parameters);
                        parameters.Add("@Skip", SqlDbType.Int).Value = safePageIndex * safePageSize;
                        parameters.Add("@Take", SqlDbType.Int).Value = safePageSize;
                    },
                    MapProduct);
            }), new List<Product>(), "ProductRepository.Search");

            totalCount = resolvedTotal;
            return page;
        }

        /// <summary>
        /// Maps a sort key to a fixed ORDER BY. The caller's string is never
        /// concatenated into SQL - only one of these literals can be returned, so
        /// a crafted sort parameter cannot inject anything.
        /// </summary>
        private static string OrderByClause(string sort)
        {
            switch ((sort ?? string.Empty).Trim().ToLowerInvariant())
            {
                case "name": return "p.Name ASC, p.ProductId ASC";
                case "name_desc": return "p.Name DESC, p.ProductId ASC";
                case "price": return "p.Price ASC, p.ProductId ASC";
                case "price_desc": return "p.Price DESC, p.ProductId ASC";
                case "stock": return "p.StockQuantity ASC, p.ProductId ASC";
                case "stock_desc": return "p.StockQuantity DESC, p.ProductId ASC";
                case "popular": return "p.Popularity DESC, p.ProductId ASC";
                case "newest": return "p.ProductId DESC";
                default: return "p.ProductId ASC";
            }
        }

        /// <summary>
        /// Neutralises LIKE wildcards in user input. Pairs with ESCAPE N'\' in the
        /// queries above... which SQL Server applies by default for [ ] pairs, so
        /// the brackets are escaped by wrapping instead.
        /// </summary>
        private static string EscapeLike(string value)
        {
            return value
                .Replace("[", "[[]")
                .Replace("%", "[%]")
                .Replace("_", "[_]");
        }

        // -----------------------------------------------------------------
        // Writes
        // -----------------------------------------------------------------

        /// <summary>
        /// Inserts a product and stamps the generated id back onto the object.
        /// Resolves CategoryId from the category name when the caller only has
        /// the name, which is what the admin dropdown posts.
        /// </summary>
        public static void AddProduct(Product product)
        {
            if (product == null)
            {
                return;
            }

            product.Id = Db.ExecuteInsert(
                @"INSERT dbo.Products (Name, CategoryId, Price, OldPrice, Unit, StockQuantity,
                                       ImageUrl, IsOrganic, IsSale, DiscountPercent, Status,
                                       Popularity, [Description])
                  OUTPUT INSERTED.ProductId
                  SELECT @Name, @CategoryId, @Price, @OldPrice, @Unit, @StockQuantity,
                         @ImageUrl, @IsOrganic, @IsSale, @DiscountPercent, @Status,
                         @Popularity, @Description;",
                p => BindWritableFields(p, product));
        }

        /// <summary>Updates every editable column. Returns true when a row changed.</summary>
        public static bool UpdateProduct(Product product)
        {
            if (product == null || product.Id <= 0)
            {
                return false;
            }

            return Db.Execute(
                @"UPDATE dbo.Products
                     SET Name            = @Name,
                         CategoryId      = @CategoryId,
                         Price           = @Price,
                         OldPrice        = @OldPrice,
                         Unit            = @Unit,
                         StockQuantity   = @StockQuantity,
                         ImageUrl        = @ImageUrl,
                         IsOrganic       = @IsOrganic,
                         IsSale          = @IsSale,
                         DiscountPercent = @DiscountPercent,
                         Status          = @Status,
                         Popularity      = @Popularity,
                         [Description]   = @Description,
                         ModifiedDate    = SYSUTCDATETIME()
                   WHERE ProductId = @ProductId;",
                p =>
                {
                    BindWritableFields(p, product);
                    p.Add("@ProductId", SqlDbType.Int).Value = product.Id;
                }) > 0;
        }

        /// <summary>
        /// Retires a product. Deliberately a status change, not a DELETE: order
        /// history points at these rows through a non-cascading FK, and deleting
        /// one would either fail or destroy an invoice's product link. The admin
        /// UI has no hard-delete action for exactly this reason.
        /// </summary>
        public static bool Deactivate(int productId)
        {
            if (productId <= 0)
            {
                return false;
            }

            return Db.Execute(
                @"UPDATE dbo.Products
                     SET Status = N'Inactive', ModifiedDate = SYSUTCDATETIME()
                   WHERE ProductId = @ProductId;",
                p => p.Add("@ProductId", SqlDbType.Int).Value = productId) > 0;
        }

        /// <summary>
        /// Reduces stock for one line of an order, refusing to go negative.
        /// Returns false when the rows on hand no longer cover the quantity, which
        /// is how checkout detects that a product sold out mid-basket.
        ///
        /// The WHERE clause carries the check, so the decrement and the test are a
        /// single atomic statement - a separate "read then write" would let two
        /// concurrent checkouts both pass and oversell the last unit.
        /// </summary>
        public static bool TryReduceStock(SqlConnection connection, SqlTransaction transaction,
                                          int productId, int quantity)
        {
            if (productId <= 0 || quantity <= 0)
            {
                return false;
            }

            return Db.Execute(connection, transaction,
                @"UPDATE dbo.Products
                     SET StockQuantity = StockQuantity - @Quantity,
                         ModifiedDate  = SYSUTCDATETIME()
                   WHERE ProductId     = @ProductId
                     AND Status        = N'Active'
                     AND StockQuantity >= @Quantity;",
                p =>
                {
                    p.Add("@ProductId", SqlDbType.Int).Value = productId;
                    p.Add("@Quantity", SqlDbType.Int).Value = quantity;
                }) > 0;
        }

        /// <summary>
        /// Puts back everything one order reserved. The mirror of
        /// <see cref="TryReduceStock"/>: cancelling an order changed its status
        /// but left the reserved units written off, so every cancellation shrank
        /// inventory permanently.
        /// </summary>
        public static int RestoreStockForOrder(SqlConnection connection, SqlTransaction transaction,
                                               int orderId)
        {
            return ShiftStockForOrder(connection, transaction, orderId, 1);
        }

        /// <summary>
        /// Takes the stock back off the shelf when an order leaves Cancelled and
        /// becomes live again, so re-opening a cancelled order cannot mint
        /// inventory out of nothing.
        /// </summary>
        public static int ReserveStockForOrder(SqlConnection connection, SqlTransaction transaction,
                                               int orderId)
        {
            return ShiftStockForOrder(connection, transaction, orderId, -1);
        }

        /// <summary>
        /// Moves every product in an order by its ordered quantity, in the given
        /// direction.
        ///
        /// Aggregated by product on purpose: an order that holds the same product
        /// on two lines must move by the total, and an UPDATE ... JOIN against
        /// the raw lines would apply only one arbitrary match. Lines whose
        /// ProductId is NULL - a product removed since the order was placed -
        /// have nothing to move and are skipped. The CASE floor keeps the result
        /// non-negative so CK_Products_Stock can never be violated.
        /// </summary>
        private static int ShiftStockForOrder(SqlConnection connection, SqlTransaction transaction,
                                              int orderId, int sign)
        {
            if (orderId <= 0)
            {
                return 0;
            }

            return Db.Execute(connection, transaction,
                @"UPDATE p
                     SET p.StockQuantity = CASE
                                             WHEN p.StockQuantity + (@Sign * agg.Qty) < 0 THEN 0
                                             ELSE p.StockQuantity + (@Sign * agg.Qty)
                                           END,
                         p.ModifiedDate  = SYSUTCDATETIME()
                    FROM dbo.Products p
                    JOIN (SELECT ProductId, SUM(Quantity) AS Qty
                            FROM dbo.OrderItems
                           WHERE OrderId = @OrderId
                             AND ProductId IS NOT NULL
                           GROUP BY ProductId) agg
                      ON agg.ProductId = p.ProductId;",
                p =>
                {
                    p.Add("@OrderId", SqlDbType.Int).Value = orderId;
                    p.Add("@Sign", SqlDbType.Int).Value = sign;
                });
        }

        private static void BindWritableFields(SqlParameterCollection parameters, Product product)
        {
            Db.AddString(parameters, "@Name", SqlDbType.NVarChar, 60, product.Name);

            // A caller that knows only the category name (the admin dropdown posts
            // a name) gets it resolved here, so no page has to know the id scheme.
            int categoryId = product.CategoryId;
            if (categoryId <= 0)
            {
                Category category = CategoryRepository.GetByName(product.Category);
                categoryId = category == null ? 0 : category.CategoryId;
            }
            parameters.Add("@CategoryId", SqlDbType.Int).Value = categoryId;

            parameters.Add("@Price", SqlDbType.Decimal).Value = product.Price;
            Db.AddNullable(parameters, "@OldPrice", SqlDbType.Decimal, product.OldPrice);
            parameters.Add("@Unit", SqlDbType.NVarChar, 2).Value =
                string.Equals(product.Unit, "GM", StringComparison.OrdinalIgnoreCase) ? "GM" : "KG";
            parameters.Add("@StockQuantity", SqlDbType.Int).Value = product.StockQuantity;
            Db.AddString(parameters, "@ImageUrl", SqlDbType.NVarChar, 120, product.ImageUrl);
            parameters.Add("@IsOrganic", SqlDbType.Bit).Value = product.IsOrganic;
            parameters.Add("@IsSale", SqlDbType.Bit).Value = product.IsSale;
            parameters.Add("@DiscountPercent", SqlDbType.TinyInt).Value =
                (byte)Math.Max(0, Math.Min(100, product.DiscountPercent));
            parameters.Add("@Status", SqlDbType.NVarChar, 8).Value =
                string.Equals(product.Status, "Inactive", StringComparison.OrdinalIgnoreCase)
                    ? "Inactive"
                    : "Active";
            parameters.Add("@Popularity", SqlDbType.Int).Value = product.Popularity;
            Db.AddString(parameters, "@Description", SqlDbType.NVarChar, 300, product.Description);
        }
    }

    // ----- was CategoryRepository.cs -----
    /// <summary>
    /// dbo.Categories. Backs the admin category screens and every category
    /// dropdown in the application, which used to be five mutually inconsistent
    /// hardcoded &lt;asp:ListItem&gt; lists.
    /// </summary>
    /// <summary>
    /// What changed about a category, carried by
    /// <see cref="CategoryRepository.Changed"/>.
    ///
    /// A plain EventArgs would have been enough for the one subscriber there is
    /// today - it only needs to know that SOMETHING changed - but a subscriber
    /// that caches per category, or an audit log, needs to know which row and
    /// what happened to it, and adding that later would be a breaking change to
    /// every handler. The id and the action are what the three call sites
    /// already have in hand.
    /// </summary>
    public class CategoryChangedEventArgs : EventArgs
    {
        public CategoryChangedEventArgs(int categoryId, CategoryChange change)
        {
            CategoryId = categoryId;
            Change = change;
        }

        /// <summary>The row affected. 0 when the insert produced no id.</summary>
        public int CategoryId { get; private set; }

        public CategoryChange Change { get; private set; }
    }

    /// <summary>The three things that can happen to a category row.</summary>
    public enum CategoryChange
    {
        Added,
        Updated,
        Deleted
    }

    public static class CategoryRepository
    {
        /// <summary>
        /// Raised after a category row is successfully written. Never raised for
        /// a write that failed or changed nothing.
        ///
        /// WHY AN EVENT
        /// This class must not know that a cache exists. A direct
        /// CategoryCache.Invalidate() call here would make the data layer depend
        /// on System.Web and on a caching policy that is none of its business,
        /// and it would have to be repeated in - and kept in step with - every
        /// write method. The event lets interested parties subscribe instead:
        /// CategoryCache.Attach() does, from Application_Start, and nothing here
        /// changes if a second subscriber is added or the cache is removed.
        ///
        /// A handler that throws must not undo a write that has already
        /// committed, so <see cref="RaiseChanged"/> swallows and reports.
        /// </summary>
        public static event EventHandler<CategoryChangedEventArgs> Changed;

        private static void RaiseChanged(int categoryId, CategoryChange change)
        {
            // Copy to a local first: between the null check and the invoke another
            // thread could unsubscribe the last handler and turn this into a
            // NullReferenceException.
            EventHandler<CategoryChangedEventArgs> handler = Changed;
            if (handler == null)
            {
                return;
            }

            try
            {
                handler(null, new CategoryChangedEventArgs(categoryId, change));
            }
            catch (Exception ex)
            {
                // The row is already committed. A subscriber failing is worth
                // recording but must not be reported to the caller as a failed
                // save, which is what rethrowing here would do.
                Db.Report(ex, "CategoryRepository.Changed handler");
            }
        }

        // One mapper, used by every read in this class. This is the duplication
        // the RowMapper delegate removes: without it each method below would
        // repeat the same eight assignments.
        private static readonly RowMapper<Category> MapCategory = reader => new Category
        {
            CategoryId = Db.GetInt32(reader, "CategoryId"),
            Name = Db.GetString(reader, "Name"),
            Description = Db.GetString(reader, "Description"),
            Status = Db.GetString(reader, "Status"),
            CreatedDate = Db.GetDateTime(reader, "CreatedDate"),
            ProductCount = Db.GetInt32(reader, "ProductCount")
        };

        private const string SelectList =
            @"SELECT  c.CategoryId, c.Name, c.Description, c.Status, c.CreatedDate,
                      ProductCount = (SELECT COUNT(*) FROM dbo.Products p WHERE p.CategoryId = c.CategoryId)
              FROM    dbo.Categories c";

        /// <summary>Every category, active or not. The admin list.</summary>
        public static List<Category> GetAll()
        {
            return Db.SafeRead(
                () => Db.Query(SelectList + " ORDER BY c.Name;", null, MapCategory),
                new List<Category>(),
                "CategoryRepository.GetAll");
        }

        /// <summary>Active categories only. Everything customer-facing uses this.</summary>
        public static List<Category> GetActive()
        {
            return Db.SafeRead(
                () => Db.Query(SelectList + " WHERE c.Status = N'Active' ORDER BY c.Name;", null, MapCategory),
                new List<Category>(),
                "CategoryRepository.GetActive");
        }

        public static Category GetById(int categoryId)
        {
            if (categoryId <= 0)
            {
                return null;
            }

            return Db.SafeRead(
                () => Db.QuerySingle(
                    SelectList + " WHERE c.CategoryId = @CategoryId;",
                    p => p.Add("@CategoryId", SqlDbType.Int).Value = categoryId,
                    MapCategory),
                null,
                "CategoryRepository.GetById");
        }

        public static Category GetByName(string name)
        {
            if (string.IsNullOrWhiteSpace(name))
            {
                return null;
            }

            return Db.SafeRead(
                () => Db.QuerySingle(
                    SelectList + " WHERE c.Name = @Name;",
                    p => Db.AddString(p, "@Name", SqlDbType.NVarChar, 50, name),
                    MapCategory),
                null,
                "CategoryRepository.GetByName");
        }

        /// <summary>
        /// True when another category already uses this name.
        /// <paramref name="exceptCategoryId"/> lets the edit screen exclude the
        /// row being edited, so saving a category under its own name is allowed.
        /// </summary>
        public static bool NameExists(string name, int exceptCategoryId = 0)
        {
            if (string.IsNullOrWhiteSpace(name))
            {
                return false;
            }

            return Db.SafeRead(
                () => Db.Scalar(
                    @"SELECT COUNT(*) FROM dbo.Categories
                      WHERE Name = @Name AND CategoryId <> @ExceptId;",
                    p =>
                    {
                        Db.AddString(p, "@Name", SqlDbType.NVarChar, 50, name);
                        p.Add("@ExceptId", SqlDbType.Int).Value = exceptCategoryId;
                    }, 0) > 0,
                // Fail closed: if the check cannot run, report "taken" rather than
                // letting an insert through to a UNIQUE violation.
                true,
                "CategoryRepository.NameExists");
        }

        /// <summary>Inserts a category and returns its new id, or 0 on failure.</summary>
        public static int Insert(Category category)
        {
            if (category == null || string.IsNullOrWhiteSpace(category.Name))
            {
                return 0;
            }

            int categoryId = Db.ExecuteInsert(
                @"INSERT dbo.Categories (Name, [Description], Status)
                  OUTPUT INSERTED.CategoryId
                  VALUES (@Name, @Description, @Status);",
                p => BindWritableFields(p, category));

            if (categoryId > 0)
            {
                RaiseChanged(categoryId, CategoryChange.Added);
            }

            return categoryId;
        }

        /// <summary>Updates a category. Returns true when a row changed.</summary>
        public static bool Update(Category category)
        {
            if (category == null || category.CategoryId <= 0 || string.IsNullOrWhiteSpace(category.Name))
            {
                return false;
            }

            bool updated = Db.Execute(
                @"UPDATE dbo.Categories
                     SET Name = @Name,
                         [Description] = @Description,
                         Status = @Status,
                         ModifiedDate = SYSUTCDATETIME()
                   WHERE CategoryId = @CategoryId;",
                p =>
                {
                    BindWritableFields(p, category);
                    p.Add("@CategoryId", SqlDbType.Int).Value = category.CategoryId;
                }) > 0;

            if (updated)
            {
                // Status is one of the editable columns, so an Active ->
                // Inactive edit changes what GetActive returns. Without this the
                // storefront would keep offering a category the admin had just
                // retired until the cache expired on its own.
                RaiseChanged(category.CategoryId, CategoryChange.Updated);
            }

            return updated;
        }

        /// <summary>
        /// Deletes a category, but only when no product references it.
        /// dbo.Products.CategoryId is a non-cascading FK, so a delete with
        /// products attached would fail at the constraint; this turns that into a
        /// checked, reportable outcome instead of an exception page.
        ///
        /// Both statements run in one transaction so the count cannot go stale
        /// between the check and the delete.
        /// </summary>
        public static bool TryDelete(int categoryId, out string error)
        {
            error = null;

            if (categoryId <= 0)
            {
                error = "That category no longer exists.";
                return false;
            }

            string failure = null;

            bool deleted = Db.WithTransaction((connection, transaction) =>
            {
                int inUse = Db.Scalar(connection, transaction,
                    "SELECT COUNT(*) FROM dbo.Products WHERE CategoryId = @CategoryId;",
                    p => p.Add("@CategoryId", SqlDbType.Int).Value = categoryId, 0);

                if (inUse > 0)
                {
                    failure = inUse == 1
                        ? "This category still has 1 product in it. Move or remove that product first."
                        : "This category still has " + inUse + " products in it. Move or remove them first.";
                    return false;
                }

                int rows = Db.Execute(connection, transaction,
                    "DELETE FROM dbo.Categories WHERE CategoryId = @CategoryId;",
                    p => p.Add("@CategoryId", SqlDbType.Int).Value = categoryId);

                if (rows == 0)
                {
                    failure = "That category no longer exists.";
                    return false;
                }

                return true;
            });

            error = failure;

            if (deleted)
            {
                RaiseChanged(categoryId, CategoryChange.Deleted);
            }

            return deleted;
        }

        private static void BindWritableFields(SqlParameterCollection parameters, Category category)
        {
            Db.AddString(parameters, "@Name", SqlDbType.NVarChar, 50, category.Name);
            Db.AddString(parameters, "@Description", SqlDbType.NVarChar, 200, category.Description);
            parameters.Add("@Status", SqlDbType.NVarChar, 8).Value =
                string.Equals(category.Status, "Inactive", StringComparison.OrdinalIgnoreCase)
                    ? "Inactive"
                    : "Active";
        }
    }

    // ----- was AddressRepository.cs -----
    /// <summary>
    /// dbo.Addresses - a customer's saved delivery addresses.
    ///
    /// AddAddress.aspx validated eleven fields and then threw them all away;
    /// SavedAddresses.aspx showed two hardcoded cards to every customer. Both now
    /// read and write here.
    ///
    /// Every method takes the owning UserId and includes it in the WHERE clause.
    /// That is deliberate: it makes it impossible to read, edit or delete another
    /// customer's address by guessing an AddressId, because the id alone never
    /// identifies a row.
    /// </summary>
    public static class AddressRepository
    {
        private const string SelectColumns =
            @"SELECT  AddressId, UserId, FullName, CountryCode, Phone, Building, Area,
                      Landmark, City, [State], Pincode, AddressType, IsDefault
              FROM    dbo.Addresses";

        private static readonly RowMapper<Address> MapAddress = reader => new Address
        {
            AddressId = Db.GetInt32(reader, "AddressId"),
            UserId = Db.GetInt32(reader, "UserId"),
            FullName = Db.GetString(reader, "FullName"),
            CountryCode = Db.GetString(reader, "CountryCode"),
            Phone = Db.GetString(reader, "Phone"),
            Building = Db.GetString(reader, "Building"),
            Area = Db.GetString(reader, "Area"),
            Landmark = Db.GetString(reader, "Landmark"),
            City = Db.GetString(reader, "City"),
            State = Db.GetString(reader, "State"),
            Pincode = Db.GetString(reader, "Pincode"),
            AddressType = Db.GetString(reader, "AddressType"),
            IsDefault = Db.GetBoolean(reader, "IsDefault")
        };

        /// <summary>A customer's addresses, default first.</summary>
        public static List<Address> GetForUser(int userId)
        {
            if (userId <= 0)
            {
                return new List<Address>();
            }

            return Db.SafeRead(
                () => Db.Query(
                    SelectColumns +
                    @" WHERE UserId = @UserId AND IsActive = 1
                       ORDER BY IsDefault DESC, AddressId;",
                    p => p.Add("@UserId", SqlDbType.Int).Value = userId,
                    MapAddress),
                new List<Address>(),
                "AddressRepository.GetForUser");
        }

        /// <summary>
        /// One address, but only if it belongs to this customer. Returns null
        /// otherwise - an id from another account is indistinguishable from one
        /// that does not exist.
        /// </summary>
        public static Address GetForUser(int userId, int addressId)
        {
            if (userId <= 0 || addressId <= 0)
            {
                return null;
            }

            return Db.SafeRead(
                () => Db.QuerySingle(
                    SelectColumns + " WHERE AddressId = @AddressId AND UserId = @UserId AND IsActive = 1;",
                    p =>
                    {
                        p.Add("@AddressId", SqlDbType.Int).Value = addressId;
                        p.Add("@UserId", SqlDbType.Int).Value = userId;
                    },
                    MapAddress),
                null,
                "AddressRepository.GetForUser(id)");
        }

        /// <summary>The address checkout should preselect, or null.</summary>
        public static Address GetDefault(int userId)
        {
            if (userId <= 0)
            {
                return null;
            }

            return Db.SafeRead(
                () => Db.QuerySingle(
                    SelectColumns +
                    @" WHERE UserId = @UserId AND IsActive = 1
                       ORDER BY IsDefault DESC, AddressId;",
                    p => p.Add("@UserId", SqlDbType.Int).Value = userId,
                    MapAddress),
                null,
                "AddressRepository.GetDefault");
        }

        /// <summary>
        /// Saves a new address. When it is marked default, or when it is the
        /// customer's first, the previous default is cleared in the same
        /// transaction - UX_Addresses_OneDefaultPerUser is a unique filtered
        /// index, so two defaults would be rejected outright.
        /// </summary>
        public static int Insert(Address address)
        {
            if (address == null || address.UserId <= 0)
            {
                return 0;
            }

            try
            {
                return Db.WithTransaction((connection, transaction) =>
                {
                    bool makeDefault = address.IsDefault || !HasAny(connection, transaction, address.UserId);

                    if (makeDefault)
                    {
                        ClearDefault(connection, transaction, address.UserId);
                    }

                    return Db.ExecuteInsert(connection, transaction,
                        @"INSERT dbo.Addresses (UserId, FullName, CountryCode, Phone, Building, Area,
                                                Landmark, City, [State], Pincode, AddressType, IsDefault)
                          OUTPUT INSERTED.AddressId
                          SELECT @UserId, @FullName, @CountryCode, @Phone, @Building, @Area,
                                 @Landmark, @City, @State, @Pincode, @AddressType, @IsDefault;",
                        p =>
                        {
                            BindFields(p, address);
                            p.Add("@IsDefault", SqlDbType.Bit).Value = makeDefault;
                        });
                });
            }
            catch (SqlException ex)
            {
                Db.Report(ex, "AddressRepository.Insert");
                return 0;
            }
        }

        /// <summary>Updates an address the customer owns.</summary>
        public static bool Update(Address address)
        {
            if (address == null || address.UserId <= 0 || address.AddressId <= 0)
            {
                return false;
            }

            try
            {
                return Db.WithTransaction((connection, transaction) =>
                {
                    // Confirm the row is this customer's before touching anything
                    // else. The old order cleared every default first, so an edit
                    // naming an address they do not own wiped their default and
                    // committed anyway.
                    if (!OwnsActiveAddress(connection, transaction, address.UserId, address.AddressId))
                    {
                        return false;
                    }

                    if (address.IsDefault)
                    {
                        // Before the write, not after: the unique filtered index
                        // forbids a second default even momentarily.
                        ClearDefault(connection, transaction, address.UserId);
                    }

                    int rows = Db.Execute(connection, transaction,
                        @"UPDATE dbo.Addresses
                             SET FullName    = @FullName,
                                 CountryCode = @CountryCode,
                                 Phone       = @Phone,
                                 Building    = @Building,
                                 Area        = @Area,
                                 Landmark    = @Landmark,
                                 City        = @City,
                                 [State]     = @State,
                                 Pincode     = @Pincode,
                                 AddressType = @AddressType,
                                 IsDefault   = @IsDefault,
                                 ModifiedDate = SYSUTCDATETIME()
                           WHERE AddressId = @AddressId AND UserId = @UserId AND IsActive = 1;",
                        p =>
                        {
                            BindFields(p, address);
                            p.Add("@IsDefault", SqlDbType.Bit).Value = address.IsDefault;
                            p.Add("@AddressId", SqlDbType.Int).Value = address.AddressId;
                        });

                    return rows > 0;
                });
            }
            catch (SqlException ex)
            {
                Db.Report(ex, "AddressRepository.Update");
                return false;
            }
        }

        /// <summary>
        /// Makes one address the default and clears the rest, atomically.
        /// </summary>
        public static bool SetDefault(int userId, int addressId)
        {
            if (userId <= 0 || addressId <= 0)
            {
                return false;
            }

            try
            {
                return Db.WithTransaction((connection, transaction) =>
                {
                    // Check the address is really this customer's BEFORE clearing
                    // anything. Clearing first meant an id that did not belong to
                    // them - or no longer exists - left them with no default at
                    // all, because WithTransaction commits the body whatever it
                    // returns, false included.
                    //
                    // The clear still has to happen before the promotion rather
                    // than after: UX_Addresses_OneDefaultPerUser is a unique
                    // filtered index, so two defaults cannot coexist even for one
                    // statement.
                    if (!OwnsActiveAddress(connection, transaction, userId, addressId))
                    {
                        return false;
                    }

                    ClearDefault(connection, transaction, userId);

                    return Db.Execute(connection, transaction,
                        @"UPDATE dbo.Addresses
                             SET IsDefault = 1, ModifiedDate = SYSUTCDATETIME()
                           WHERE AddressId = @AddressId AND UserId = @UserId AND IsActive = 1;",
                        p =>
                        {
                            p.Add("@AddressId", SqlDbType.Int).Value = addressId;
                            p.Add("@UserId", SqlDbType.Int).Value = userId;
                        }) > 0;
                });
            }
            catch (SqlException ex)
            {
                Db.Report(ex, "AddressRepository.SetDefault");
                return false;
            }
        }

        /// <summary>
        /// Removes an address. A soft delete, because dbo.Orders.DeliveryAddressId
        /// points at these rows: a hard DELETE would either be refused by the
        /// foreign key or sever a past order from the address it shipped to.
        /// </summary>
        public static bool Delete(int userId, int addressId)
        {
            if (userId <= 0 || addressId <= 0)
            {
                return false;
            }

            try
            {
                return Db.WithTransaction((connection, transaction) =>
                {
                    bool wasDefault = Db.Scalar(connection, transaction,
                        @"SELECT COUNT(*) FROM dbo.Addresses
                          WHERE AddressId = @AddressId AND UserId = @UserId AND IsDefault = 1;",
                        p =>
                        {
                            p.Add("@AddressId", SqlDbType.Int).Value = addressId;
                            p.Add("@UserId", SqlDbType.Int).Value = userId;
                        }, 0) > 0;

                    int rows = Db.Execute(connection, transaction,
                        @"UPDATE dbo.Addresses
                             SET IsActive = 0, IsDefault = 0, ModifiedDate = SYSUTCDATETIME()
                           WHERE AddressId = @AddressId AND UserId = @UserId AND IsActive = 1;",
                        p =>
                        {
                            p.Add("@AddressId", SqlDbType.Int).Value = addressId;
                            p.Add("@UserId", SqlDbType.Int).Value = userId;
                        });

                    // Removing the default would otherwise leave the customer with
                    // addresses but no default, and checkout with nothing selected.
                    if (rows > 0 && wasDefault)
                    {
                        Db.Execute(connection, transaction,
                            @"UPDATE dbo.Addresses
                                 SET IsDefault = 1
                               WHERE AddressId = (SELECT TOP (1) AddressId
                                                  FROM   dbo.Addresses
                                                  WHERE  UserId = @UserId AND IsActive = 1
                                                  ORDER BY AddressId);",
                            p => p.Add("@UserId", SqlDbType.Int).Value = userId);
                    }

                    return rows > 0;
                });
            }
            catch (SqlException ex)
            {
                Db.Report(ex, "AddressRepository.Delete");
                return false;
            }
        }

        private static bool HasAny(SqlConnection connection, SqlTransaction transaction, int userId)
        {
            return Db.Scalar(connection, transaction,
                "SELECT COUNT(*) FROM dbo.Addresses WHERE UserId = @UserId AND IsActive = 1;",
                p => p.Add("@UserId", SqlDbType.Int).Value = userId, 0) > 0;
        }

        private static void ClearDefault(SqlConnection connection, SqlTransaction transaction, int userId)
        {
            Db.Execute(connection, transaction,
                "UPDATE dbo.Addresses SET IsDefault = 0 WHERE UserId = @UserId AND IsDefault = 1;",
                p => p.Add("@UserId", SqlDbType.Int).Value = userId);
        }

        /// <summary>
        /// True when this active address really belongs to this customer. Taken
        /// under UPDLOCK so a concurrent delete cannot slip between the check and
        /// the write that follows it.
        /// </summary>
        private static bool OwnsActiveAddress(SqlConnection connection, SqlTransaction transaction,
                                              int userId, int addressId)
        {
            return Db.Scalar(connection, transaction,
                @"SELECT COUNT(*) FROM dbo.Addresses WITH (UPDLOCK, HOLDLOCK)
                   WHERE AddressId = @AddressId AND UserId = @UserId AND IsActive = 1;",
                p =>
                {
                    p.Add("@AddressId", SqlDbType.Int).Value = addressId;
                    p.Add("@UserId", SqlDbType.Int).Value = userId;
                }, 0) > 0;
        }

        private static void BindFields(SqlParameterCollection parameters, Address address)
        {
            parameters.Add("@UserId", SqlDbType.Int).Value = address.UserId;
            Db.AddString(parameters, "@FullName", SqlDbType.NVarChar, 100, address.FullName);
            parameters.Add("@CountryCode", SqlDbType.NVarChar, 4).Value =
                string.IsNullOrWhiteSpace(address.CountryCode) ? "+91" : address.CountryCode.Trim();
            Db.AddString(parameters, "@Phone", SqlDbType.NVarChar, 16, address.Phone);
            Db.AddString(parameters, "@Building", SqlDbType.NVarChar, 150, address.Building);
            Db.AddString(parameters, "@Area", SqlDbType.NVarChar, 150, address.Area);
            Db.AddString(parameters, "@Landmark", SqlDbType.NVarChar, 100, address.Landmark);
            Db.AddString(parameters, "@City", SqlDbType.NVarChar, 50, address.City);
            Db.AddString(parameters, "@State", SqlDbType.NVarChar, 50, address.State);
            Db.AddString(parameters, "@Pincode", SqlDbType.Char, 6, address.Pincode);

            // CK_Addresses_Type allows exactly these three.
            string type = (address.AddressType ?? string.Empty).Trim();
            if (!string.Equals(type, "Office", StringComparison.OrdinalIgnoreCase) &&
                !string.Equals(type, "Other", StringComparison.OrdinalIgnoreCase))
            {
                type = "Home";
            }
            parameters.Add("@AddressType", SqlDbType.NVarChar, 10).Value = type;
        }
    }

    // ----- was CartRepository.cs -----
    /// <summary>
    /// dbo.Carts and dbo.CartItems.
    ///
    /// There was no cart at all before: Cart.aspx was three hardcoded article
    /// rows with a JavaScript recalculator, the "Add to cart" buttons only
    /// redirected, and the header badge was the literal "3". A cart now belongs
    /// to an account and survives sign-out, a new browser and an app-pool
    /// recycle.
    ///
    /// Carts has UNIQUE (UserId) - one open cart per customer - so every write
    /// here goes through <see cref="EnsureCart"/>.
    /// </summary>
    public static class CartRepository
    {
        /// <summary>Matches CK_CartItems_Quantity and the page's own clamp.</summary>
        public const int MaxQuantityPerLine = 10;

        private static readonly RowMapper<CartLine> MapLine = reader => new CartLine
        {
            CartItemId = Db.GetInt32(reader, "CartItemId"),
            ProductId = Db.GetInt32(reader, "ProductId"),
            ProductName = Db.GetString(reader, "Name"),
            Unit = Db.GetString(reader, "Unit"),
            ImageUrl = Db.GetString(reader, "ImageUrl"),
            Price = Db.GetDecimal(reader, "Price"),
            OldPrice = Db.GetNullableDecimal(reader, "OldPrice"),
            Quantity = Db.GetInt32(reader, "Quantity"),
            StockQuantity = Db.GetInt32(reader, "StockQuantity"),
            Status = Db.GetString(reader, "Status")
        };

        /// <summary>Every line in a customer's cart, with live catalogue data.</summary>
        public static List<CartLine> GetLines(int userId)
        {
            if (userId <= 0)
            {
                return new List<CartLine>();
            }

            return Db.SafeRead(
                () => Db.Query(
                    @"SELECT  ci.CartItemId, ci.ProductId, ci.Quantity,
                              p.Name, p.Unit, p.ImageUrl, p.Price, p.OldPrice,
                              p.StockQuantity, p.Status
                      FROM    dbo.CartItems ci
                      JOIN    dbo.Carts    c ON c.CartId    = ci.CartId
                      JOIN    dbo.Products p ON p.ProductId = ci.ProductId
                      WHERE   c.UserId = @UserId
                      ORDER BY ci.AddedDate, ci.CartItemId;",
                    p => p.Add("@UserId", SqlDbType.Int).Value = userId,
                    MapLine),
                new List<CartLine>(),
                "CartRepository.GetLines");
        }

        /// <summary>
        /// Total units in the cart - the header badge, which was the literal "3".
        /// </summary>
        public static int GetItemCount(int userId)
        {
            if (userId <= 0)
            {
                return 0;
            }

            return Db.SafeRead(
                () => Db.Scalar(
                    @"SELECT ISNULL(SUM(ci.Quantity), 0)
                      FROM   dbo.CartItems ci
                      JOIN   dbo.Carts c ON c.CartId = ci.CartId
                      WHERE  c.UserId = @UserId;",
                    p => p.Add("@UserId", SqlDbType.Int).Value = userId, 0),
                0,
                "CartRepository.GetItemCount");
        }

        /// <summary>
        /// Adds a product, or raises the quantity if it is already there.
        ///
        /// The quantity is clamped to what is actually in stock and to the
        /// per-line maximum, so the cart can never hold more than could be
        /// bought. Returns false with a reason when nothing could be added.
        /// </summary>
        public static bool AddItem(int userId, int productId, int quantity, out string error)
        {
            error = null;

            if (userId <= 0 || productId <= 0)
            {
                error = "That product could not be added.";
                return false;
            }

            if (quantity <= 0)
            {
                quantity = 1;
            }

            try
            {
                string failure = null;

                bool added = Db.WithTransaction((connection, transaction) =>
                {
                    ProductStock stock = Db.QuerySingle(connection, transaction,
                        @"SELECT StockQuantity, Status FROM dbo.Products WHERE ProductId = @ProductId;",
                        p => p.Add("@ProductId", SqlDbType.Int).Value = productId,
                        reader => new ProductStock
                        {
                            StockQuantity = Db.GetInt32(reader, "StockQuantity"),
                            Status = Db.GetString(reader, "Status")
                        });

                    if (stock == null ||
                        !string.Equals(stock.Status, "Active", StringComparison.OrdinalIgnoreCase))
                    {
                        failure = "That product is no longer available.";
                        return false;
                    }

                    if (stock.StockQuantity <= 0)
                    {
                        failure = "That product is out of stock.";
                        return false;
                    }

                    int cartId = EnsureCart(connection, transaction, userId);

                    int existing = Db.Scalar(connection, transaction,
                        @"SELECT ISNULL((SELECT Quantity FROM dbo.CartItems
                                         WHERE CartId = @CartId AND ProductId = @ProductId), 0);",
                        p =>
                        {
                            p.Add("@CartId", SqlDbType.Int).Value = cartId;
                            p.Add("@ProductId", SqlDbType.Int).Value = productId;
                        }, 0);

                    int target = Math.Min(
                        Math.Min(existing + quantity, MaxQuantityPerLine),
                        stock.StockQuantity);

                    if (target <= existing)
                    {
                        failure = existing >= MaxQuantityPerLine
                            ? "You already have the maximum of " + MaxQuantityPerLine + " in your cart."
                            : "Only " + stock.StockQuantity + " left in stock.";
                        return false;
                    }

                    if (existing == 0)
                    {
                        Db.Execute(connection, transaction,
                            @"INSERT dbo.CartItems (CartId, ProductId, Quantity)
                              VALUES (@CartId, @ProductId, @Quantity);",
                            p =>
                            {
                                p.Add("@CartId", SqlDbType.Int).Value = cartId;
                                p.Add("@ProductId", SqlDbType.Int).Value = productId;
                                p.Add("@Quantity", SqlDbType.Int).Value = target;
                            });
                    }
                    else
                    {
                        Db.Execute(connection, transaction,
                            @"UPDATE dbo.CartItems SET Quantity = @Quantity
                              WHERE CartId = @CartId AND ProductId = @ProductId;",
                            p =>
                            {
                                p.Add("@Quantity", SqlDbType.Int).Value = target;
                                p.Add("@CartId", SqlDbType.Int).Value = cartId;
                                p.Add("@ProductId", SqlDbType.Int).Value = productId;
                            });
                    }

                    TouchCart(connection, transaction, cartId);
                    return true;
                });

                error = failure;
                return added;
            }
            catch (SqlException ex)
            {
                Db.Report(ex, "CartRepository.AddItem");
                error = "That product could not be added just now.";
                return false;
            }
        }

        /// <summary>
        /// Sets an exact quantity for one line; 0 or less removes it. The CartId
        /// is resolved from the UserId, so a posted CartItemId from another
        /// customer's cart matches nothing.
        /// </summary>
        public static bool SetQuantity(int userId, int productId, int quantity)
        {
            if (userId <= 0 || productId <= 0)
            {
                return false;
            }

            if (quantity <= 0)
            {
                return RemoveItem(userId, productId);
            }

            try
            {
                return Db.WithTransaction((connection, transaction) =>
                {
                    int available = Db.Scalar(connection, transaction,
                        @"SELECT StockQuantity FROM dbo.Products
                          WHERE ProductId = @ProductId AND Status = N'Active';",
                        p => p.Add("@ProductId", SqlDbType.Int).Value = productId, 0);

                    if (available <= 0)
                    {
                        return false;
                    }

                    int clamped = Math.Min(Math.Min(quantity, MaxQuantityPerLine), available);

                    return Db.Execute(connection, transaction,
                        @"UPDATE ci
                             SET ci.Quantity = @Quantity
                          FROM dbo.CartItems ci
                          JOIN dbo.Carts c ON c.CartId = ci.CartId
                         WHERE c.UserId = @UserId AND ci.ProductId = @ProductId;",
                        p =>
                        {
                            p.Add("@Quantity", SqlDbType.Int).Value = clamped;
                            p.Add("@UserId", SqlDbType.Int).Value = userId;
                            p.Add("@ProductId", SqlDbType.Int).Value = productId;
                        }) > 0;
                });
            }
            catch (SqlException ex)
            {
                Db.Report(ex, "CartRepository.SetQuantity");
                return false;
            }
        }

        public static bool RemoveItem(int userId, int productId)
        {
            if (userId <= 0 || productId <= 0)
            {
                return false;
            }

            try
            {
                return Db.Execute(
                    @"DELETE ci
                        FROM dbo.CartItems ci
                        JOIN dbo.Carts c ON c.CartId = ci.CartId
                       WHERE c.UserId = @UserId AND ci.ProductId = @ProductId;",
                    p =>
                    {
                        p.Add("@UserId", SqlDbType.Int).Value = userId;
                        p.Add("@ProductId", SqlDbType.Int).Value = productId;
                    }) > 0;
            }
            catch (SqlException ex)
            {
                Db.Report(ex, "CartRepository.RemoveItem");
                return false;
            }
        }

        /// <summary>Empties the cart. Called after a successful checkout.</summary>
        /// <summary>
        /// Empties the cart on its own connection. Tolerant of failure, because
        /// the callers that use this form have nothing to roll back.
        /// </summary>
        public static void Clear(int userId)
        {
            if (userId <= 0)
            {
                return;
            }

            try
            {
                Db.Execute(ClearSql, BindUser(userId));
            }
            catch (SqlException ex)
            {
                Db.Report(ex, "CartRepository.Clear");
            }
        }

        /// <summary>
        /// Empties the cart on a caller-owned transaction, so clearing it can
        /// commit together with the order that consumed it.
        ///
        /// Deliberately does NOT swallow: inside someone else's transaction a
        /// silent failure would commit an order whose basket was never emptied,
        /// and the customer would be invited to buy the same things again. Let it
        /// escape so the whole order rolls back.
        /// </summary>
        public static void Clear(SqlConnection connection, SqlTransaction transaction, int userId)
        {
            if (userId <= 0)
            {
                return;
            }

            if (connection == null)
            {
                Clear(userId);
                return;
            }

            Db.Execute(connection, transaction, ClearSql, BindUser(userId));
        }

        private const string ClearSql =
            @"DELETE ci
                FROM dbo.CartItems ci
                JOIN dbo.Carts c ON c.CartId = ci.CartId
               WHERE c.UserId = @UserId;";

        private static ParameterBinder BindUser(int userId)
        {
            return p => p.Add("@UserId", SqlDbType.Int).Value = userId;
        }

        /// <summary>
        /// Returns the customer's cart id, creating the cart if this is their
        /// first item. UNIQUE (UserId) makes a double-insert impossible; the
        /// SELECT after the INSERT covers the race where another request created
        /// it first.
        /// </summary>
        private static int EnsureCart(SqlConnection connection, SqlTransaction transaction, int userId)
        {
            int cartId = Db.Scalar(connection, transaction,
                "SELECT ISNULL((SELECT CartId FROM dbo.Carts WHERE UserId = @UserId), 0);",
                p => p.Add("@UserId", SqlDbType.Int).Value = userId, 0);

            if (cartId > 0)
            {
                return cartId;
            }

            return Db.ExecuteInsert(connection, transaction,
                @"INSERT dbo.Carts (UserId) OUTPUT INSERTED.CartId SELECT @UserId;",
                p => p.Add("@UserId", SqlDbType.Int).Value = userId);
        }

        private static void TouchCart(SqlConnection connection, SqlTransaction transaction, int cartId)
        {
            Db.Execute(connection, transaction,
                "UPDATE dbo.Carts SET ModifiedDate = SYSUTCDATETIME() WHERE CartId = @CartId;",
                p => p.Add("@CartId", SqlDbType.Int).Value = cartId);
        }

        private sealed class ProductStock
        {
            public int StockQuantity;
            public string Status;
        }
    }

    // ----- was OrderRepository.cs -----
    /// <summary>
    /// dbo.Orders, dbo.OrderItems and dbo.OrderStatusHistory.
    ///
    /// Replaces a ConcurrentDictionary of four hardcoded demo orders, all of them
    /// belonging to one customer, which also meant GetOrder() handed back
    /// "ORD003" for any id it did not recognise - so an unknown ?orderId= printed
    /// a real customer's invoice.
    ///
    /// An order and its items are written in one transaction: a half-saved order
    /// with no lines, or lines charged against stock for an order that failed, is
    /// exactly the failure mode SqlTransaction exists to prevent.
    /// </summary>
    public static class OrderRepository
    {
        /// <summary>
        /// The one status that moves stock. Named so the cancellation handling in
        /// <see cref="UpdateStatus"/> cannot drift from the value the admin
        /// dropdown and CK_Orders_Status use.
        /// </summary>
        public const string CancelledStatus = "Cancelled";

        private const string SelectColumns =
            @"SELECT  o.OrderId, o.OrderNumber, o.UserId, o.CustomerName, o.CustomerEmail,
                      o.CustomerPhone, o.OrderDate, o.Status, o.PaymentMethodId,
                      pm.MethodName AS PaymentMethodName, o.DeliveryAddressId,
                      o.DeliveryAddress, o.DeliverySlot, o.Subtotal, o.DeliveryCharge,
                      o.Discount, o.TotalAmount
              FROM    dbo.Orders o
              JOIN    dbo.PaymentMethods pm ON pm.PaymentMethodId = o.PaymentMethodId";

        private static readonly RowMapper<Order> MapOrder = reader => new Order
        {
            OrderId = Db.GetInt32(reader, "OrderId"),
            OrderNumber = Db.GetString(reader, "OrderNumber"),
            UserId = Db.GetNullableInt32(reader, "UserId"),
            CustomerName = Db.GetString(reader, "CustomerName"),
            CustomerEmail = Db.GetString(reader, "CustomerEmail"),
            CustomerPhone = Db.GetString(reader, "CustomerPhone"),
            OrderDate = Db.GetDateTime(reader, "OrderDate"),
            Status = Db.GetString(reader, "Status"),
            PaymentMethodId = Db.GetInt32(reader, "PaymentMethodId"),
            PaymentMethod = Db.GetString(reader, "PaymentMethodName"),
            DeliveryAddressId = Db.GetNullableInt32(reader, "DeliveryAddressId"),
            DeliveryAddress = Db.GetString(reader, "DeliveryAddress"),
            DeliverySlot = Db.GetString(reader, "DeliverySlot"),
            Subtotal = Db.GetDecimal(reader, "Subtotal"),
            DeliveryCharge = Db.GetDecimal(reader, "DeliveryCharge"),
            Discount = Db.GetDecimal(reader, "Discount"),
            TotalAmount = Db.GetDecimal(reader, "TotalAmount")
        };

        private static readonly RowMapper<OrderItem> MapItem = reader => new OrderItem
        {
            OrderItemId = Db.GetInt32(reader, "OrderItemId"),
            LineNumber = Db.GetInt32(reader, "LineNumber"),
            ProductId = Db.GetNullableInt32(reader, "ProductId"),
            ProductName = Db.GetString(reader, "ProductName"),
            Unit = Db.GetString(reader, "Unit"),
            Quantity = Db.GetInt32(reader, "Quantity"),
            Price = Db.GetDecimal(reader, "Price")
        };

        // -----------------------------------------------------------------
        // Reads
        // -----------------------------------------------------------------

        /// <summary>
        /// One order by its customer-facing number, with its lines. Returns null
        /// for an unknown number - there is no "fall back to someone else's
        /// order" behaviour any more.
        /// </summary>
        public static Order GetOrderByNumber(string orderNumber)
        {
            if (string.IsNullOrWhiteSpace(orderNumber))
            {
                return null;
            }

            string clean = orderNumber.Trim().TrimStart('#');

            return Db.SafeRead(() => Db.WithConnection(connection =>
            {
                Order order = Db.QuerySingle(connection, null,
                    SelectColumns + " WHERE o.OrderNumber = @OrderNumber;",
                    p => Db.AddString(p, "@OrderNumber", SqlDbType.NVarChar, 20, clean),
                    MapOrder);

                if (order != null)
                {
                    order.Items = LoadItems(connection, null, order.OrderId);
                }

                return order;
            }), null, "OrderRepository.GetOrderByNumber");
        }

        /// <summary>
        /// Kept for callers that still pass a display id. Strict: an id matching
        /// nothing returns null.
        /// </summary>
        public static Order GetOrderById(string orderNumber)
        {
            return GetOrderByNumber(orderNumber);
        }

        /// <summary>One order by its integer key, with its lines.</summary>
        public static Order GetById(int orderId)
        {
            if (orderId <= 0)
            {
                return null;
            }

            return Db.SafeRead(() => Db.WithConnection(connection =>
            {
                Order order = Db.QuerySingle(connection, null,
                    SelectColumns + " WHERE o.OrderId = @OrderId;",
                    p => p.Add("@OrderId", SqlDbType.Int).Value = orderId,
                    MapOrder);

                if (order != null)
                {
                    order.Items = LoadItems(connection, null, order.OrderId);
                }

                return order;
            }), null, "OrderRepository.GetById");
        }

        /// <summary>
        /// Every order, newest first, with lines. The admin order list.
        /// </summary>
        public static List<Order> GetAllOrders()
        {
            return LoadWithItems(string.Empty, null, "OrderRepository.GetAllOrders");
        }

        /// <summary>
        /// A customer's own orders, newest first. Ownership is matched on UserId
        /// where the order has one and on email otherwise, because orders seeded
        /// before accounts existed carry only an address.
        /// </summary>
        public static List<Order> GetOrdersForUser(int userId, string email)
        {
            if (userId <= 0 && string.IsNullOrWhiteSpace(email))
            {
                return new List<Order>();
            }

            return LoadWithItems(
                @"WHERE (@UserId > 0 AND o.UserId = @UserId)
                     OR (o.UserId IS NULL AND o.CustomerEmail = @Email)",
                p =>
                {
                    p.Add("@UserId", SqlDbType.Int).Value = userId;
                    Db.AddString(p, "@Email", SqlDbType.NVarChar, 256, email);
                },
                "OrderRepository.GetOrdersForUser");
        }

        /// <summary>
        /// Admin list with database-backed search, status filter and date range.
        ///
        /// The date range is a parameter rather than something the caller filters
        /// afterwards. Admin/Orders.aspx did the latter - it asked for every
        /// order, with every line, and then dropped the ones outside the range in
        /// LINQ before showing ten of them. On this database that is 19 orders
        /// and 41 item rows fetched to display at most 10, and it got worse with
        /// every order placed. The server is both better placed to do it and able
        /// to use the index on OrderDate.
        ///
        /// <paramref name="fromInclusive"/> and <paramref name="toInclusive"/>
        /// are whole days: the upper bound is compared with "&lt; to + 1 day", so
        /// an order placed at 18:40 on the end date is included. That is the
        /// behaviour the in-memory filter had, kept exactly.
        /// </summary>
        public static List<Order> Search(string term, string status,
                                         DateTime? fromInclusive = null,
                                         DateTime? toInclusive = null)
        {
            string where = "WHERE 1 = 1";

            if (!string.IsNullOrWhiteSpace(term))
            {
                where += @" AND (o.OrderNumber LIKE @Term
                              OR o.CustomerName LIKE @Term
                              OR o.CustomerEmail LIKE @Term)";
            }

            if (!string.IsNullOrWhiteSpace(status))
            {
                where += " AND o.Status = @Status";
            }

            if (fromInclusive.HasValue)
            {
                where += " AND o.OrderDate >= @FromDate";
            }

            if (toInclusive.HasValue)
            {
                where += " AND o.OrderDate < @ToDateExclusive";
            }

            return LoadWithItems(where, p =>
            {
                if (!string.IsNullOrWhiteSpace(term))
                {
                    // Escaping expands the text - "[" becomes "[[]", so a term of
                    // brackets triples in length. Declaring NVarChar(300) against
                    // the ESCAPED value therefore truncated it silently, and a
                    // truncated LIKE pattern matches the wrong rows rather than
                    // failing. Size the parameter from the pattern itself.
                    string pattern = "%" + term.Trim()
                        .Replace("[", "[[]").Replace("%", "[%]").Replace("_", "[_]") + "%";
                    p.Add("@Term", SqlDbType.NVarChar, pattern.Length).Value = pattern;
                }
                if (!string.IsNullOrWhiteSpace(status))
                {
                    p.Add("@Status", SqlDbType.NVarChar, 20).Value = status.Trim();
                }
                if (fromInclusive.HasValue)
                {
                    p.Add("@FromDate", SqlDbType.DateTime2).Value = fromInclusive.Value.Date;
                }
                if (toInclusive.HasValue)
                {
                    // AddDays(1) on 9999-12-31 throws ArgumentOutOfRangeException,
                    // and the binder runs inside Db.SafeRead, which catches only
                    // SqlException / ConfigurationErrorsException /
                    // InvalidOperationException - so it would escape to an error
                    // page instead of returning an empty list.
                    DateTime upper = toInclusive.Value.Date;
                    p.Add("@ToDateExclusive", SqlDbType.DateTime2).Value =
                        upper >= DateTime.MaxValue.Date ? DateTime.MaxValue : upper.AddDays(1);
                }
            }, "OrderRepository.Search");
        }

        /// <summary>
        /// The delivery timeline for TrackOrder.aspx, which rendered four
        /// hardcoded stages. Oldest first, so the page can walk it in order.
        /// </summary>
        public static List<OrderStatusEntry> GetStatusHistory(int orderId)
        {
            if (orderId <= 0)
            {
                return new List<OrderStatusEntry>();
            }

            return Db.SafeRead(
                () => Db.Query(
                    @"SELECT Status, Note, ChangedDate
                      FROM   dbo.OrderStatusHistory
                      WHERE  OrderId = @OrderId
                      ORDER BY ChangedDate, OrderStatusHistoryId;",
                    p => p.Add("@OrderId", SqlDbType.Int).Value = orderId,
                    reader => new OrderStatusEntry
                    {
                        Status = Db.GetString(reader, "Status"),
                        Note = Db.GetString(reader, "Note"),
                        ChangedDate = Db.GetDateTime(reader, "ChangedDate")
                    }),
                new List<OrderStatusEntry>(),
                "OrderRepository.GetStatusHistory");
        }

        /// <summary>
        /// The order of every list this class returns. All three callers of
        /// <see cref="LoadWithItems"/> wanted exactly this, so it lives here
        /// once instead of being repeated in each of their SQL strings.
        /// </summary>
        private const string NewestFirst = " ORDER BY o.OrderDate DESC, o.OrderId DESC;";

        /// <summary>
        /// Loads orders matching <paramref name="where"/> together with their
        /// lines, in ONE round trip.
        ///
        /// WHY THIS IS THE DISCONNECTED MODEL AND NOT A READER
        /// It used to be: one query for the orders, then - inside a foreach over
        /// the result - one more query per order for its items. For the admin
        /// order list that is 1 + 18 = 19 round trips to render one screen, and
        /// it grows with the table: every order added to the database made the
        /// page one query slower. MyOrders and the customer's own order history
        /// paid the same cost on a smaller scale.
        ///
        /// The command below returns two result sets instead. SqlDataAdapter
        /// fills both into a DataSet, a DataRelation on OrderId expresses the
        /// parent-child key, and DataRow.GetChildRows walks it - so the items
        /// are attached to their orders in memory rather than by asking the
        /// server again. One round trip, whatever the row count.
        ///
        /// The alternative with a reader would be a single flat join, but then
        /// all seventeen order columns repeat on every item row and have to be
        /// de-duplicated by hand while reading. This is the shape the
        /// disconnected classes exist for.
        ///
        /// <paramref name="where"/> is a predicate over dbo.Orders only - never
        /// over the joined pm alias - because it is used twice: once to select
        /// the orders and once, as a sub-query, to select their items. Both
        /// statements are in one command, so the parameters are bound once.
        /// </summary>
        private static List<Order> LoadWithItems(string where, ParameterBinder bind, string context)
        {
            string sql =
                SelectColumns + " " + where + NewestFirst +
                @"
                  SELECT  oi.OrderId, oi.OrderItemId, oi.LineNumber, oi.ProductId,
                          oi.ProductName, oi.Unit, oi.Quantity, oi.Price
                  FROM    dbo.OrderItems oi
                  WHERE   oi.OrderId IN (SELECT o.OrderId FROM dbo.Orders o " + where + @")
                  ORDER BY oi.OrderId, oi.LineNumber;";

            return Db.SafeRead(
                () => ProjectOrders(Db.FillSet(sql, bind, OrdersTable, ItemsTable)),
                new List<Order>(),
                context);
        }

        private const string OrdersTable = "Orders";
        private const string ItemsTable = "OrderItems";
        private const string OrderToItems = "OrderToItems";

        /// <summary>
        /// Turns the filled DataSet into the Order objects the pages bind to.
        ///
        /// The DataSet is a transport, not the model: everything above this line
        /// still works with typed objects, so no page had to change for this.
        /// </summary>
        private static List<Order> ProjectOrders(DataSet data)
        {
            List<Order> orders = new List<Order>();

            if (data == null || !data.Tables.Contains(OrdersTable))
            {
                return orders;
            }

            DataTable orderTable = data.Tables[OrdersTable];
            DataTable itemTable = data.Tables.Contains(ItemsTable) ? data.Tables[ItemsTable] : null;

            if (itemTable != null && !data.Relations.Contains(OrderToItems))
            {
                DataColumn parent = orderTable.Columns["OrderId"];
                DataColumn child = itemTable.Columns["OrderId"];

                // createConstraints: false deliberately.
                //
                // The two SELECTs are separate statements, so under READ
                // COMMITTED they do not share a snapshot: an order placed
                // between them can produce item rows whose parent is not in the
                // first result set. With a ForeignKeyConstraint that throws and
                // takes the whole page down; without one the orphan rows are
                // simply never reached by GetChildRows, which is the right
                // outcome - the new order appears on the next refresh.
                data.Relations.Add(new DataRelation(OrderToItems, parent, child, false));
            }

            foreach (DataRow row in orderTable.Rows)
            {
                Order order = MapOrderRow(row);

                if (itemTable != null)
                {
                    foreach (DataRow itemRow in row.GetChildRows(OrderToItems))
                    {
                        order.Items.Add(MapItemRow(itemRow));
                    }
                }

                orders.Add(order);
            }

            return orders;
        }

        /// <summary>
        /// The DataRow twin of <see cref="MapOrder"/>. The two exist because the
        /// single-order reads below are still a DataReader - one order and its
        /// lines is two round trips either way, and a reader is the cheaper of
        /// the two for that.
        /// </summary>
        private static Order MapOrderRow(DataRow row)
        {
            return new Order
            {
                OrderId = Db.GetInt32(row, "OrderId"),
                OrderNumber = Db.GetString(row, "OrderNumber"),
                UserId = Db.GetNullableInt32(row, "UserId"),
                CustomerName = Db.GetString(row, "CustomerName"),
                CustomerEmail = Db.GetString(row, "CustomerEmail"),
                CustomerPhone = Db.GetString(row, "CustomerPhone"),
                OrderDate = Db.GetDateTime(row, "OrderDate"),
                Status = Db.GetString(row, "Status"),
                PaymentMethodId = Db.GetInt32(row, "PaymentMethodId"),
                PaymentMethod = Db.GetString(row, "PaymentMethodName"),
                DeliveryAddressId = Db.GetNullableInt32(row, "DeliveryAddressId"),
                DeliveryAddress = Db.GetString(row, "DeliveryAddress"),
                DeliverySlot = Db.GetString(row, "DeliverySlot"),
                Subtotal = Db.GetDecimal(row, "Subtotal"),
                DeliveryCharge = Db.GetDecimal(row, "DeliveryCharge"),
                Discount = Db.GetDecimal(row, "Discount"),
                TotalAmount = Db.GetDecimal(row, "TotalAmount")
            };
        }

        private static OrderItem MapItemRow(DataRow row)
        {
            return new OrderItem
            {
                OrderItemId = Db.GetInt32(row, "OrderItemId"),
                LineNumber = Db.GetInt32(row, "LineNumber"),
                ProductId = Db.GetNullableInt32(row, "ProductId"),
                ProductName = Db.GetString(row, "ProductName"),
                Unit = Db.GetString(row, "Unit"),
                Quantity = Db.GetInt32(row, "Quantity"),
                Price = Db.GetDecimal(row, "Price")
            };
        }

        private static List<OrderItem> LoadItems(SqlConnection connection, SqlTransaction transaction,
                                                 int orderId)
        {
            return Db.Query(connection, transaction,
                @"SELECT OrderItemId, LineNumber, ProductId, ProductName, Unit, Quantity, Price
                  FROM   dbo.OrderItems
                  WHERE  OrderId = @OrderId
                  ORDER BY LineNumber;",
                p => p.Add("@OrderId", SqlDbType.Int).Value = orderId,
                MapItem);
        }

        // -----------------------------------------------------------------
        // Writes
        // -----------------------------------------------------------------

        /// <summary>
        /// Places an order: header, lines, stock decrement, first status-history
        /// entry and payment row, all in one transaction.
        ///
        /// Returns the saved order on success. On failure nothing is written -
        /// no order without its lines, and no stock taken for an order that did
        /// not happen. <paramref name="error"/> then says why in words safe to
        /// show the customer.
        /// </summary>
        public static Order PlaceOrder(Order order, out string error)
        {
            error = null;

            if (order == null || order.Items == null || order.Items.Count == 0)
            {
                error = "Your cart is empty.";
                return null;
            }

            string failure = null;

            try
            {
                Order saved = Db.WithTransaction((connection, transaction) =>
                {
                    // A unique, human-readable number generated from the identity
                    // the database is about to hand out would need the insert
                    // first, so a collision-checked candidate is used instead.
                    string orderNumber = NextOrderNumber(connection, transaction);

                    int orderId = Db.ExecuteInsert(connection, transaction,
                        @"INSERT dbo.Orders (OrderNumber, UserId, CustomerName, CustomerEmail,
                                             CustomerPhone, OrderDate, Status, PaymentMethodId,
                                             DeliveryAddressId, DeliveryAddress, DeliverySlot,
                                             Subtotal, DeliveryCharge, Discount, TotalAmount)
                          OUTPUT INSERTED.OrderId
                          SELECT @OrderNumber, @UserId, @CustomerName, @CustomerEmail,
                                 @CustomerPhone, SYSUTCDATETIME(), @Status, @PaymentMethodId,
                                 @DeliveryAddressId, @DeliveryAddress, @DeliverySlot,
                                 @Subtotal, @DeliveryCharge, @Discount, @TotalAmount;",
                        p =>
                        {
                            Db.AddString(p, "@OrderNumber", SqlDbType.NVarChar, 20, orderNumber);
                            Db.AddNullable(p, "@UserId", SqlDbType.Int, order.UserId);
                            Db.AddString(p, "@CustomerName", SqlDbType.NVarChar, 100, order.CustomerName);
                            Db.AddString(p, "@CustomerEmail", SqlDbType.NVarChar, 256, order.CustomerEmail);
                            Db.AddString(p, "@CustomerPhone", SqlDbType.NVarChar, 16, order.CustomerPhone);
                            p.Add("@Status", SqlDbType.NVarChar, 20).Value =
                                string.IsNullOrWhiteSpace(order.Status) ? "Pending" : order.Status;
                            p.Add("@PaymentMethodId", SqlDbType.Int).Value = order.PaymentMethodId;
                            Db.AddNullable(p, "@DeliveryAddressId", SqlDbType.Int, order.DeliveryAddressId);
                            Db.AddString(p, "@DeliveryAddress", SqlDbType.NVarChar, 300, order.DeliveryAddress);
                            Db.AddString(p, "@DeliverySlot", SqlDbType.NVarChar, 10, order.DeliverySlot);
                            p.Add("@Subtotal", SqlDbType.Decimal).Value = order.Subtotal;
                            p.Add("@DeliveryCharge", SqlDbType.Decimal).Value = order.DeliveryCharge;
                            p.Add("@Discount", SqlDbType.Decimal).Value = order.Discount;
                            p.Add("@TotalAmount", SqlDbType.Decimal).Value = order.TotalAmount;
                        });

                    int line = 1;
                    foreach (OrderItem item in order.Items)
                    {
                        // Stock comes down inside the same transaction, and the
                        // decrement itself carries the "is there enough" test, so
                        // two simultaneous checkouts cannot both take the last unit.
                        if (item.ProductId.HasValue &&
                            !ProductRepository.TryReduceStock(connection, transaction,
                                                              item.ProductId.Value, item.Quantity))
                        {
                            failure = "\"" + item.ProductName +
                                      "\" is no longer available in that quantity. " +
                                      "Please review your cart and try again.";
                            throw new OrderNotPlacedException();
                        }

                        int lineNumber = line++;

                        Db.Execute(connection, transaction,
                            @"INSERT dbo.OrderItems (OrderId, LineNumber, ProductId, ProductName,
                                                     Unit, Quantity, Price)
                              VALUES (@OrderId, @LineNumber, @ProductId, @ProductName,
                                      @Unit, @Quantity, @Price);",
                            p =>
                            {
                                p.Add("@OrderId", SqlDbType.Int).Value = orderId;
                                p.Add("@LineNumber", SqlDbType.Int).Value = lineNumber;
                                Db.AddNullable(p, "@ProductId", SqlDbType.Int, item.ProductId);
                                Db.AddString(p, "@ProductName", SqlDbType.NVarChar, 100, item.ProductName);
                                p.Add("@Unit", SqlDbType.NVarChar, 10).Value =
                                    string.IsNullOrWhiteSpace(item.Unit) ? "KG" : item.Unit.Trim();
                                p.Add("@Quantity", SqlDbType.Int).Value = item.Quantity;
                                p.Add("@Price", SqlDbType.Decimal).Value = item.Price;
                            });
                    }

                    AppendStatus(connection, transaction, orderId,
                                 string.IsNullOrWhiteSpace(order.Status) ? "Pending" : order.Status,
                                 "Order placed", null);

                    // Cash on delivery is collected later, so the ledger row is
                    // created Pending rather than Completed. Without it an order
                    // would never appear on the admin payments screen at all.
                    int paymentId = Db.ExecuteInsert(connection, transaction,
                        @"INSERT dbo.Payments (TransactionId, OrderId, UserId, PaymentMethodId,
                                               Amount, Status, PaidOn)
                          OUTPUT INSERTED.PaymentId
                          VALUES (@TransactionId, @OrderId, @UserId, @PaymentMethodId,
                                  @Amount, N'Pending', SYSUTCDATETIME());",
                        p =>
                        {
                            Db.AddString(p, "@TransactionId", SqlDbType.NVarChar, 40,
                                         "TXN-" + orderNumber);
                            p.Add("@OrderId", SqlDbType.Int).Value = orderId;
                            Db.AddNullable(p, "@UserId", SqlDbType.Int, order.UserId);
                            p.Add("@PaymentMethodId", SqlDbType.Int).Value = order.PaymentMethodId;
                            p.Add("@Amount", SqlDbType.Decimal).Value = order.TotalAmount;
                        });

                    // Opening entry in the payment's audit trail, written in this
                    // same transaction so a payment can never exist without one.
                    // PreviousStatus is null because there is no status before the
                    // one it is created with, and no administrator is recorded:
                    // a customer checking out is not an admin action.
                    PaymentRepository.AppendHistory(connection, transaction, paymentId,
                                                    null, "Pending", null);

                    // The basket that produced this order is emptied here, inside
                    // the same transaction. Checkout used to clear it after the
                    // commit, and CartRepository.Clear swallowed its own
                    // exception, so a failure there left the order placed and the
                    // basket still full with nothing reported - inviting the
                    // customer to buy the same items a second time.
                    if (order.UserId.HasValue && order.UserId.Value > 0)
                    {
                        CartRepository.Clear(connection, transaction, order.UserId.Value);
                    }

                    order.OrderId = orderId;
                    order.OrderNumber = orderNumber;
                    return order;
                });

                return saved;
            }
            catch (OrderNotPlacedException)
            {
                error = failure;
                return null;
            }
            catch (SqlException ex)
            {
                Db.Report(ex, "OrderRepository.PlaceOrder");
                error = "We could not place your order just now. Please try again.";
                return null;
            }
        }

        /// <summary>
        /// Changes an order's status and records the change in the history the
        /// tracking timeline reads. Both in one transaction, so the current status
        /// and its audit trail cannot disagree.
        /// </summary>
        public static bool UpdateStatus(int orderId, string status, int? adminUserId, string note)
        {
            if (orderId <= 0 || string.IsNullOrWhiteSpace(status))
            {
                return false;
            }

            try
            {
                string newStatus = status.Trim();

                return Db.WithTransaction((connection, transaction) =>
                {
                    // Read the status under a lock before changing it: the stock
                    // adjustment below depends on which way this order crosses the
                    // Cancelled boundary, and two admins changing the same order at
                    // once must not both decide they are the ones cancelling it.
                    string previous = Db.Scalar<string>(connection, transaction,
                        @"SELECT Status FROM dbo.Orders WITH (UPDLOCK, HOLDLOCK)
                           WHERE OrderId = @OrderId;",
                        p => p.Add("@OrderId", SqlDbType.Int).Value = orderId,
                        null);

                    if (previous == null)
                    {
                        return false;
                    }

                    int rows = Db.Execute(connection, transaction,
                        @"UPDATE dbo.Orders
                             SET Status = @Status, ModifiedDate = SYSUTCDATETIME()
                           WHERE OrderId = @OrderId AND Status <> @Status;",
                        p =>
                        {
                            p.Add("@Status", SqlDbType.NVarChar, 20).Value = newStatus;
                            p.Add("@OrderId", SqlDbType.Int).Value = orderId;
                        });

                    if (rows == 0)
                    {
                        // Either no such order, or it is already in that status -
                        // neither is worth a history entry.
                        return false;
                    }

                    // Cancelling used to change the status and nothing else, so the
                    // units the order had reserved were never returned and every
                    // cancellation shrank inventory for good. Both directions are
                    // handled so re-opening a cancelled order cannot mint stock.
                    bool wasCancelled = string.Equals(previous, CancelledStatus,
                                                      StringComparison.OrdinalIgnoreCase);
                    bool nowCancelled = string.Equals(newStatus, CancelledStatus,
                                                      StringComparison.OrdinalIgnoreCase);

                    if (nowCancelled && !wasCancelled)
                    {
                        ProductRepository.RestoreStockForOrder(connection, transaction, orderId);
                    }
                    else if (wasCancelled && !nowCancelled)
                    {
                        ProductRepository.ReserveStockForOrder(connection, transaction, orderId);
                    }

                    AppendStatus(connection, transaction, orderId, newStatus, note, adminUserId);
                    return true;
                });
            }
            catch (SqlException ex)
            {
                Db.Report(ex, "OrderRepository.UpdateStatus");
                return false;
            }
        }

        private static void AppendStatus(SqlConnection connection, SqlTransaction transaction,
                                         int orderId, string status, string note, int? adminUserId)
        {
            Db.Execute(connection, transaction,
                @"INSERT dbo.OrderStatusHistory (OrderId, Status, Note, ChangedByAdminUserId)
                  VALUES (@OrderId, @Status, @Note, @AdminUserId);",
                p =>
                {
                    p.Add("@OrderId", SqlDbType.Int).Value = orderId;
                    p.Add("@Status", SqlDbType.NVarChar, 20).Value = status;
                    Db.AddString(p, "@Note", SqlDbType.NVarChar, 200, note);
                    Db.AddNullable(p, "@AdminUserId", SqlDbType.Int, adminUserId);
                });
        }

        /// <summary>
        /// Produces an unused order number in the existing 'ORD###' style,
        /// continuing from the highest one already stored rather than restarting
        /// at 1. Runs inside the caller's transaction, so two checkouts cannot be
        /// handed the same number.
        /// </summary>
        private static string NextOrderNumber(SqlConnection connection, SqlTransaction transaction)
        {
            // Only numbers matching ORD + digits take part in the sequence; the
            // seeded 'OR62051' and any hand-entered number are ignored rather than
            // breaking the arithmetic.
            int highest = Db.Scalar(connection, transaction,
                @"SELECT ISNULL(MAX(TRY_CONVERT(INT, SUBSTRING(OrderNumber, 4, 17))), 0)
                  FROM   dbo.Orders WITH (UPDLOCK, HOLDLOCK)
                  WHERE  OrderNumber LIKE N'ORD[0-9]%'
                    AND  TRY_CONVERT(INT, SUBSTRING(OrderNumber, 4, 17)) IS NOT NULL;",
                null, 0);

            return "ORD" + (highest + 1).ToString("D3", CultureInfo.InvariantCulture);
        }

        /// <summary>Rolls the whole order back when a line cannot be fulfilled.</summary>
        private sealed class OrderNotPlacedException : Exception
        {
        }
    }

    /// <summary>One entry of an order's delivery timeline.</summary>
    [Serializable]
    public class OrderStatusEntry
    {
        public string Status { get; set; }
        public string Note { get; set; }
        public DateTime ChangedDate { get; set; }
    }

    // ----- was PaymentRepository.cs -----
    /// <summary>
    /// Why a settlement attempt did or did not go through. Returned instead of a
    /// bare bool so the ledger can say which rule stopped it rather than "could
    /// not settle".
    /// </summary>
    public enum PaymentSettlement
    {
        /// <summary>Pending -&gt; Completed was written.</summary>
        Settled = 0,

        /// <summary>No payment with that id.</summary>
        NotFound = 1,

        /// <summary>Already Completed; a second click changes nothing.</summary>
        AlreadySettled = 2,

        /// <summary>Refunded, or some other status that is not Pending.</summary>
        NotPending = 3,

        /// <summary>The order has not been delivered, so no cash can have been taken.</summary>
        OrderNotDelivered = 4,

        /// <summary>
        /// The UPDATE moved no row even though the locked read said it should.
        /// That is a race between two administrators, not a server fault, and
        /// nothing was changed.
        /// </summary>
        Failed = 5,

        /// <summary>
        /// The transaction threw and was rolled back, so nothing was changed.
        ///
        /// This is a fault on the server - a missing object, a lost connection -
        /// and NOT a decision about this payment. It is kept apart from
        /// <see cref="Failed"/> because the two need opposite responses: an
        /// administrator who sees Failed should re-read the ledger, while this
        /// one should be sent to the error log. Reporting both as "could not be
        /// settled" is what made a missing audit table look like a refusal.
        /// </summary>
        SystemError = 6
    }

    /// <summary>
    /// dbo.Payments and dbo.PaymentMethods.
    ///
    /// Admin/Payments.aspx rendered a seven-column ledger and three KPI cards
    /// from literals with an empty Page_Load; PaymentMethods.aspx offered one
    /// hardcoded method. Both read from here now.
    /// </summary>
    public static class PaymentRepository
    {
        private const string SelectColumns =
            @"SELECT  pay.PaymentId, pay.TransactionId, pay.OrderId, o.OrderNumber,
                      pay.UserId, o.CustomerName, pay.PaymentMethodId,
                      pm.MethodName AS PaymentMethodName, pay.Amount, pay.Status, pay.PaidOn,
                      o.Status AS OrderStatus
              FROM    dbo.Payments pay
              JOIN    dbo.Orders o          ON o.OrderId = pay.OrderId
              JOIN    dbo.PaymentMethods pm ON pm.PaymentMethodId = pay.PaymentMethodId";

        private static readonly RowMapper<Payment> MapPayment = reader => new Payment
        {
            PaymentId = Db.GetInt32(reader, "PaymentId"),
            TransactionId = Db.GetString(reader, "TransactionId"),
            OrderId = Db.GetInt32(reader, "OrderId"),
            OrderNumber = Db.GetString(reader, "OrderNumber"),
            UserId = Db.GetNullableInt32(reader, "UserId"),
            CustomerName = Db.GetString(reader, "CustomerName"),
            PaymentMethodId = Db.GetInt32(reader, "PaymentMethodId"),
            PaymentMethod = Db.GetString(reader, "PaymentMethodName"),
            Amount = Db.GetDecimal(reader, "Amount"),
            Status = Db.GetString(reader, "Status"),
            PaidOn = Db.GetDateTime(reader, "PaidOn"),
            OrderStatus = Db.GetString(reader, "OrderStatus")
        };

        /// <summary>The admin ledger, newest first, with search and status filter.</summary>
        public static List<Payment> Search(string term, string status)
        {
            // The ledger renders the transaction id as "#TXN-ORD001", but the "#"
            // is decoration - it is not part of TransactionId. An administrator
            // copying the id off the screen and pasting it into the search box
            // therefore matched nothing. Drop a leading "#" so the value shown and
            // the value searched are the same thing.
            if (term != null)
            {
                term = term.Trim();
                if (term.StartsWith("#", StringComparison.Ordinal))
                {
                    term = term.Substring(1).Trim();
                }
            }

            string sql = SelectColumns + " WHERE 1 = 1";

            if (!string.IsNullOrWhiteSpace(term))
            {
                sql += @" AND (pay.TransactionId LIKE @Term
                            OR o.OrderNumber LIKE @Term
                            OR o.CustomerName LIKE @Term)";
            }

            if (!string.IsNullOrWhiteSpace(status))
            {
                sql += " AND pay.Status = @Status";
            }

            sql += " ORDER BY pay.PaidOn DESC, pay.PaymentId DESC;";

            return Db.SafeRead(
                () => Db.Query(sql, p =>
                {
                    if (!string.IsNullOrWhiteSpace(term))
                    {
                        p.Add("@Term", SqlDbType.NVarChar, 300).Value =
                            "%" + term.Trim().Replace("[", "[[]").Replace("%", "[%]").Replace("_", "[_]") + "%";
                    }
                    if (!string.IsNullOrWhiteSpace(status))
                    {
                        p.Add("@Status", SqlDbType.NVarChar, 10).Value = status.Trim();
                    }
                }, MapPayment),
                new List<Payment>(),
                "PaymentRepository.Search");
        }

        /// <summary>
        /// Every figure the three KPI cards show, in one round trip rather than
        /// six. The cards previously read Rs 1,24,500 / 842 / 14 with the captions
        /// "+12% from last month" and "98% success rate", none of which came from
        /// anywhere.
        /// </summary>
        public static PaymentTotals GetTotals()
        {
            return Db.SafeRead(
                () => Db.QuerySingle(
                    @"SELECT  Completed      = ISNULL(SUM(CASE WHEN Status = N'Completed' THEN Amount END), 0),
                              Pending        = ISNULL(SUM(CASE WHEN Status = N'Pending'   THEN Amount END), 0),
                              Refunded       = ISNULL(SUM(CASE WHEN Status = N'Refunded'  THEN Amount END), 0),
                              TotalRows      = COUNT(*),
                              CompletedCount = SUM(CASE WHEN Status = N'Completed' THEN 1 ELSE 0 END),
                              PendingCount   = SUM(CASE WHEN Status = N'Pending'   THEN 1 ELSE 0 END),
                              ThisMonth      = ISNULL(SUM(CASE WHEN Status = N'Completed'
                                                               AND PaidOn >= DATEFROMPARTS(YEAR(SYSUTCDATETIME()), MONTH(SYSUTCDATETIME()), 1)
                                                              THEN Amount END), 0),
                              LastMonth      = ISNULL(SUM(CASE WHEN Status = N'Completed'
                                                               AND PaidOn >= DATEADD(MONTH, -1, DATEFROMPARTS(YEAR(SYSUTCDATETIME()), MONTH(SYSUTCDATETIME()), 1))
                                                               AND PaidOn <  DATEFROMPARTS(YEAR(SYSUTCDATETIME()), MONTH(SYSUTCDATETIME()), 1)
                                                              THEN Amount END), 0)
                      FROM    dbo.Payments;",
                    null,
                    reader => new PaymentTotals
                    {
                        Completed = Db.GetDecimal(reader, "Completed"),
                        Pending = Db.GetDecimal(reader, "Pending"),
                        Refunded = Db.GetDecimal(reader, "Refunded"),
                        Count = Db.GetInt32(reader, "TotalRows"),
                        CompletedCount = Db.GetInt32(reader, "CompletedCount"),
                        PendingCount = Db.GetInt32(reader, "PendingCount"),
                        ThisMonth = Db.GetDecimal(reader, "ThisMonth"),
                        LastMonth = Db.GetDecimal(reader, "LastMonth")
                    }) ?? new PaymentTotals(),
                new PaymentTotals(),
                "PaymentRepository.GetTotals");
        }

        /// <summary>
        /// Marks a payment settled. Used when an order is delivered and the cash
        /// has been taken.
        /// </summary>
        /// <summary>
        /// Marks a Cash-on-Delivery payment as collected.
        ///
        /// WHAT THIS IS, AND IS NOT
        /// This is a MANUAL administrative settlement. Nothing here contacts a
        /// payment provider and nothing verifies that money changed hands - the
        /// only payment method is Cash on Delivery, so an administrator is
        /// recording that the delivery driver handed the cash in. It must never
        /// be described to anyone as a confirmed or gateway-verified payment.
        ///
        /// ELIGIBILITY, re-checked here rather than trusted from the page:
        ///   - the payment must still be Pending (never Completed or Refunded);
        ///   - the order must be Delivered, because COD money arrives with the
        ///     goods. A payment on an undelivered order cannot have been
        ///     collected, and one on a cancelled order never will be.
        ///
        /// The read and the write share one transaction and the row is taken
        /// under UPDLOCK, so two administrators clicking Settle at the same
        /// moment cannot both succeed. PaidOn is deliberately left alone: it is
        /// the ledger's displayed date and feeds the month-over-month revenue
        /// figures, so settling must not rewrite history.
        /// </summary>
        public static PaymentSettlement Settle(int paymentId, int? changedByAdminUserId)
        {
            if (paymentId <= 0)
            {
                return PaymentSettlement.NotFound;
            }

            try
            {
                return Db.WithTransaction((connection, transaction) =>
                {
                    Payment current = Db.QuerySingle(connection, transaction,
                        @"SELECT  pay.Status AS PayStatus, o.Status AS OrderStatus
                            FROM  dbo.Payments pay WITH (UPDLOCK, HOLDLOCK)
                            JOIN  dbo.Orders o ON o.OrderId = pay.OrderId
                           WHERE  pay.PaymentId = @PaymentId;",
                        p => p.Add("@PaymentId", SqlDbType.Int).Value = paymentId,
                        reader => new Payment
                        {
                            Status = Db.GetString(reader, "PayStatus"),
                            OrderStatus = Db.GetString(reader, "OrderStatus")
                        });

                    if (current == null)
                    {
                        return PaymentSettlement.NotFound;
                    }

                    if (string.Equals(current.Status, "Completed", StringComparison.OrdinalIgnoreCase))
                    {
                        return PaymentSettlement.AlreadySettled;
                    }

                    if (!string.Equals(current.Status, "Pending", StringComparison.OrdinalIgnoreCase))
                    {
                        // Refunded, or any status a later migration introduces.
                        return PaymentSettlement.NotPending;
                    }

                    if (!string.Equals(current.OrderStatus, "Delivered", StringComparison.OrdinalIgnoreCase))
                    {
                        return PaymentSettlement.OrderNotDelivered;
                    }

                    // The Status predicate repeats the check the lock already
                    // guarantees, so the write is still correct if the locking
                    // ever changes.
                    int rows = Db.Execute(connection, transaction,
                        @"UPDATE dbo.Payments
                             SET Status = N'Completed'
                           WHERE PaymentId = @PaymentId
                             AND Status    = N'Pending';",
                        p => p.Add("@PaymentId", SqlDbType.Int).Value = paymentId);

                    if (rows != 1)
                    {
                        // No row moved, so there is nothing to record. Writing an
                        // audit entry here would claim a change that did not happen.
                        return PaymentSettlement.Failed;
                    }

                    // Same transaction as the UPDATE above: the trail and the
                    // status it describes commit together or not at all. If this
                    // throws, WithTransaction rolls back and the payment stays
                    // Pending rather than changing silently without a record.
                    AppendHistory(connection, transaction, paymentId,
                                  "Pending", "Completed", changedByAdminUserId);

                    return PaymentSettlement.Settled;
                });
            }
            catch (SqlException ex)
            {
                // The payment id is the one thing the log entry was missing:
                // without it, an error here cannot be tied back to the row the
                // administrator was looking at. It is an internal key, not
                // personal data, and this sink is the server-side error log -
                // nothing from the exception reaches the browser.
                Db.Report(ex, "PaymentRepository.Settle paymentId=" + paymentId);

                // WithTransaction has already rolled back, so the payment is
                // untouched and no audit row was written. Saying so precisely
                // is the point of a separate result: the caller must not word
                // this like a rejected settlement.
                return PaymentSettlement.SystemError;
            }
        }

        /// <summary>
        /// Writes one row of dbo.PaymentStatusHistory on a caller-owned
        /// transaction, so the trail commits with the change it describes.
        ///
        /// Callers must only reach this after their own UPDATE has actually
        /// moved a row: an entry here asserts that a change happened.
        ///
        /// <paramref name="previousStatus"/> is null only for the opening row a
        /// payment gets when it is created. <paramref name="changedByAdminUserId"/>
        /// is null whenever no administrator was responsible - a customer
        /// checking out - and is never filled with a stand-in value.
        /// </summary>
        public static void AppendHistory(SqlConnection connection, SqlTransaction transaction,
                                         int paymentId, string previousStatus, string newStatus,
                                         int? changedByAdminUserId)
        {
            if (paymentId <= 0 || string.IsNullOrWhiteSpace(newStatus))
            {
                return;
            }

            Db.Execute(connection, transaction,
                @"INSERT dbo.PaymentStatusHistory
                         (PaymentId, PreviousStatus, NewStatus, ChangedDate, ChangedByAdminUserId)
                  VALUES (@PaymentId, @PreviousStatus, @NewStatus, SYSUTCDATETIME(), @AdminUserId);",
                p =>
                {
                    p.Add("@PaymentId", SqlDbType.Int).Value = paymentId;
                    Db.AddString(p, "@PreviousStatus", SqlDbType.NVarChar, 10, previousStatus);
                    Db.AddString(p, "@NewStatus", SqlDbType.NVarChar, 10, newStatus);

                    // 0 is "nobody signed in", which must land as NULL, not as a
                    // foreign key to an administrator that does not exist.
                    Db.AddNullable(p, "@AdminUserId", SqlDbType.Int,
                                   (changedByAdminUserId.HasValue && changedByAdminUserId.Value > 0)
                                       ? changedByAdminUserId
                                       : null);
                });
        }

        public static bool SetStatus(int paymentId, string status)
        {
            if (paymentId <= 0 || string.IsNullOrWhiteSpace(status))
            {
                return false;
            }

            return Db.Execute(
                "UPDATE dbo.Payments SET Status = @Status WHERE PaymentId = @PaymentId;",
                p =>
                {
                    p.Add("@Status", SqlDbType.NVarChar, 10).Value = status.Trim();
                    p.Add("@PaymentId", SqlDbType.Int).Value = paymentId;
                }) > 0;
        }

        /// <summary>
        /// The selectable payment methods, in display order. Replaces the
        /// hardcoded single option on the checkout and payment screens.
        /// </summary>
        public static List<PaymentMethod> GetActiveMethods()
        {
            return Db.SafeRead(
                () => Db.Query(
                    @"SELECT PaymentMethodId, MethodName, IsActive, DisplayOrder
                      FROM   dbo.PaymentMethods
                      WHERE  IsActive = 1
                      ORDER BY DisplayOrder, MethodName;",
                    null,
                    reader => new PaymentMethod
                    {
                        PaymentMethodId = Db.GetInt32(reader, "PaymentMethodId"),
                        MethodName = Db.GetString(reader, "MethodName"),
                        IsActive = Db.GetBoolean(reader, "IsActive", true),
                        DisplayOrder = Db.GetInt32(reader, "DisplayOrder")
                    }),
                new List<PaymentMethod>(),
                "PaymentRepository.GetActiveMethods");
        }

        /// <summary>
        /// The id checkout should default to. Returns 0 when none is configured,
        /// which the caller must treat as "cannot take an order" rather than
        /// substituting a hardcoded 1.
        /// </summary>
        public static int GetDefaultMethodId()
        {
            return Db.SafeRead(
                () => Db.Scalar(
                    @"SELECT ISNULL((SELECT TOP (1) PaymentMethodId
                                     FROM   dbo.PaymentMethods
                                     WHERE  IsActive = 1
                                     ORDER BY DisplayOrder, PaymentMethodId), 0);",
                    null, 0),
                0,
                "PaymentRepository.GetDefaultMethodId");
        }
    }

    /// <summary>The admin payment KPIs.</summary>
    [Serializable]
    public class PaymentTotals
    {
        public decimal Completed { get; set; }
        public decimal Pending { get; set; }
        public decimal Refunded { get; set; }
        public int Count { get; set; }
        public int CompletedCount { get; set; }
        public int PendingCount { get; set; }
        public decimal ThisMonth { get; set; }
        public decimal LastMonth { get; set; }

        /// <summary>
        /// Settled payments as a percentage of all of them. The card used to say
        /// a flat "98% success rate".
        /// </summary>
        public int SuccessRatePercent
        {
            get { return Count == 0 ? 0 : (int)Math.Round(CompletedCount * 100m / Count); }
        }

        /// <summary>
        /// Revenue change against the previous calendar month, as a percentage.
        /// Null when last month has nothing to compare against - which is honest,
        /// where the hardcoded "+12% from last month" was not.
        /// </summary>
        public int? MonthOverMonthPercent
        {
            get
            {
                if (LastMonth <= 0)
                {
                    return null;
                }

                return (int)Math.Round((ThisMonth - LastMonth) * 100m / LastMonth);
            }
        }
    }

    // ----- was DashboardRepository.cs -----
    /// <summary>
    /// The four KPI tiles and the recent-orders table on Admin/Dashboard.aspx,
    /// which were the literals 124 / 567 / 1,240 / Rs 45,230 and four invented
    /// customers. Page_Load was empty.
    /// </summary>
    public static class DashboardRepository
    {
        /// <summary>
        /// All four counters in one round trip. Separate queries would be four
        /// connections for one screen, and could disagree with each other.
        /// </summary>
        public static DashboardStats GetStats()
        {
            return Db.SafeRead(
                () => Db.QuerySingle(
                    @"SELECT
                        TotalProducts  = (SELECT COUNT(*) FROM dbo.Products WHERE Status = N'Active'),
                        TotalOrders    = (SELECT COUNT(*) FROM dbo.Orders),
                        TotalUsers     = (SELECT COUNT(*) FROM dbo.Users WHERE IsActive = 1),
                        TodaysSales    = (SELECT ISNULL(SUM(TotalAmount), 0)
                                          FROM   dbo.Orders
                                          WHERE  OrderDate >= CAST(CAST(SYSUTCDATETIME() AS DATE) AS DATETIME2(0))
                                            AND  Status <> N'Cancelled'),
                        PendingOrders  = (SELECT COUNT(*) FROM dbo.Orders WHERE Status = N'Pending'),
                        LowStockCount  = (SELECT COUNT(*) FROM dbo.Products
                                          WHERE Status = N'Active' AND StockQuantity <= 10);",
                    null,
                    reader => new DashboardStats
                    {
                        TotalProducts = Db.GetInt32(reader, "TotalProducts"),
                        TotalOrders = Db.GetInt32(reader, "TotalOrders"),
                        TotalUsers = Db.GetInt32(reader, "TotalUsers"),
                        TodaysSales = Db.GetDecimal(reader, "TodaysSales"),
                        PendingOrders = Db.GetInt32(reader, "PendingOrders"),
                        LowStockCount = Db.GetInt32(reader, "LowStockCount")
                    }) ?? new DashboardStats(),
                new DashboardStats(),
                "DashboardRepository.GetStats");
        }

        /// <summary>
        /// Orders per day, newest first, optionally bounded by the admin
        /// Orders screen's date filter. Replaces the three invented rows
        /// ("Oct 24, 2024 - 142") on the Daily Sales Overview panel.
        /// </summary>
        public static List<DailySales> GetDailySales(DateTime? from, DateTime? to, int days)
        {
            if (days <= 0)
            {
                days = 7;
            }

            return Db.SafeRead(
                () => Db.Query(
                    @"SELECT TOP (@Days)
                             SalesDate  = CAST(OrderDate AS DATE),
                             OrderCount = COUNT(*),
                             Revenue    = ISNULL(SUM(TotalAmount), 0)
                      FROM   dbo.Orders
                      WHERE  Status <> N'Cancelled'
                        AND  (@From IS NULL OR OrderDate >= @From)
                        AND  (@To   IS NULL OR OrderDate <  DATEADD(DAY, 1, @To))
                      GROUP BY CAST(OrderDate AS DATE)
                      ORDER BY SalesDate DESC;",
                    p =>
                    {
                        p.Add("@Days", SqlDbType.Int).Value = days;
                        Db.AddNullable(p, "@From", SqlDbType.DateTime2, from);
                        Db.AddNullable(p, "@To", SqlDbType.DateTime2, to);
                    },
                    reader => new DailySales
                    {
                        SalesDate = Db.GetDateTime(reader, "SalesDate"),
                        OrderCount = Db.GetInt32(reader, "OrderCount"),
                        Revenue = Db.GetDecimal(reader, "Revenue")
                    }),
                new List<DailySales>(),
                "DashboardRepository.GetDailySales");
        }

        /// <summary>
        /// Best sellers by units shipped, from dbo.OrderItems. Replaces three
        /// invented rows, one of which named a category ("Fruiting Vegetables")
        /// that does not exist.
        ///
        /// Grouped by ProductName rather than ProductId because OrderItems.ProductId
        /// is nullable - six seeded rows have none - and a line with no catalogue
        /// link still sold units that should be counted.
        /// </summary>
        public static List<TopProduct> GetTopProducts(DateTime? from, DateTime? to, int count)
        {
            if (count <= 0)
            {
                count = 5;
            }

            return Db.SafeRead(
                () => Db.Query(
                    @"SELECT TOP (@Count)
                             ProductName = oi.ProductName,
                             CategoryName = ISNULL(MAX(c.Name), N'-'),
                             UnitsSold   = SUM(oi.Quantity)
                      FROM   dbo.OrderItems oi
                      JOIN   dbo.Orders o     ON o.OrderId = oi.OrderId
                      LEFT  JOIN dbo.Products p  ON p.ProductId = oi.ProductId
                      LEFT  JOIN dbo.Categories c ON c.CategoryId = p.CategoryId
                      WHERE  o.Status <> N'Cancelled'
                        AND  (@From IS NULL OR o.OrderDate >= @From)
                        AND  (@To   IS NULL OR o.OrderDate <  DATEADD(DAY, 1, @To))
                      GROUP BY oi.ProductName
                      ORDER BY UnitsSold DESC, oi.ProductName;",
                    p =>
                    {
                        p.Add("@Count", SqlDbType.Int).Value = count;
                        Db.AddNullable(p, "@From", SqlDbType.DateTime2, from);
                        Db.AddNullable(p, "@To", SqlDbType.DateTime2, to);
                    },
                    reader => new TopProduct
                    {
                        ProductName = Db.GetString(reader, "ProductName"),
                        CategoryName = Db.GetString(reader, "CategoryName"),
                        UnitsSold = Db.GetInt32(reader, "UnitsSold")
                    }),
                new List<TopProduct>(),
                "DashboardRepository.GetTopProducts");
        }

        /// <summary>
        /// The most recent orders for the dashboard table. Returns the fields that
        /// table actually shows, rather than loading every order with its lines.
        /// </summary>
        public static List<RecentOrder> GetRecentOrders(int count)
        {
            if (count <= 0)
            {
                return new List<RecentOrder>();
            }

            return Db.SafeRead(
                () => Db.Query(
                    @"SELECT TOP (@Count) OrderNumber, CustomerName, TotalAmount, Status, OrderDate
                      FROM   dbo.Orders
                      ORDER BY OrderDate DESC, OrderId DESC;",
                    p => p.Add("@Count", SqlDbType.Int).Value = count,
                    reader => new RecentOrder
                    {
                        OrderNumber = Db.GetString(reader, "OrderNumber"),
                        CustomerName = Db.GetString(reader, "CustomerName"),
                        TotalAmount = Db.GetDecimal(reader, "TotalAmount"),
                        Status = Db.GetString(reader, "Status"),
                        OrderDate = Db.GetDateTime(reader, "OrderDate")
                    }),
                new List<RecentOrder>(),
                "DashboardRepository.GetRecentOrders");
        }
    }

    [Serializable]
    public class DashboardStats
    {
        public int TotalProducts { get; set; }
        public int TotalOrders { get; set; }
        public int TotalUsers { get; set; }
        public decimal TodaysSales { get; set; }
        public int PendingOrders { get; set; }
        public int LowStockCount { get; set; }
    }

    /// <summary>One row of the Daily Sales Overview panel.</summary>
    [Serializable]
    public class DailySales
    {
        public DateTime SalesDate { get; set; }
        public int OrderCount { get; set; }
        public decimal Revenue { get; set; }

        public string SalesDateText
        {
            get
            {
                return SalesDate.ToString("MMM dd, yyyy",
                    System.Globalization.CultureInfo.InvariantCulture);
            }
        }
    }

    /// <summary>One row of the Top Selling Products panel.</summary>
    [Serializable]
    public class TopProduct
    {
        public string ProductName { get; set; }
        public string CategoryName { get; set; }
        public int UnitsSold { get; set; }
    }

    [Serializable]
    public class RecentOrder
    {
        public string OrderNumber { get; set; }
        public string CustomerName { get; set; }
        public decimal TotalAmount { get; set; }
        public string Status { get; set; }
        public DateTime OrderDate { get; set; }

        /// <summary>
        /// The CSS modifier the dashboard table uses for the status pill. Mapping
        /// it here keeps the page markup free of a switch over status strings.
        /// </summary>
        public string StatusCssClass
        {
            get
            {
                switch ((Status ?? string.Empty).Trim().ToLowerInvariant())
                {
                    case "delivered": return "status-delivered";
                    case "cancelled": return "status-cancelled";
                    case "out for delivery": return "status-processing";
                    case "confirmed": return "status-processing";
                    default: return "status-pending";
                }
            }
        }
    }

    // =====================================================================
    // Caching (ASP.NET Cache, subscribed to CategoryRepository.Changed)
    // =====================================================================

    // ----- was CategoryCache.cs -----
    /// <summary>
    /// The active category list, held in the ASP.NET cache.
    ///
    /// WHY A CACHE AT ALL
    /// dbo.Categories has four rows and changes perhaps twice a year, yet
    /// CategoryRepository.GetActive() is queried on every storefront render:
    /// the Vegetables filter list, the home page's category grid, and every
    /// admin product form's dropdown. Each of those calls runs a SELECT with a
    /// correlated COUNT(*) sub-query per row. Caching it removes that query from
    /// the hot path without any page having to know.
    ///
    /// WHY HttpRuntime.Cache AND NOT Application[...]
    /// Both are application-wide server-side state, and this is exactly the
    /// decision Unit 8 is about:
    ///
    ///   - Application state never expires and is never evicted. Anything put
    ///     there is leaked until the app pool recycles, and every read and write
    ///     needs the caller to take Application.Lock() by hand.
    ///   - Cache expires on a policy, evicts itself under memory pressure, and
    ///     is internally thread-safe. A stale read is therefore impossible to
    ///     keep forever even if an invalidation is ever missed.
    ///
    /// Read-mostly reference data belongs in Cache. Application state is left
    /// unused in this application deliberately - there is no shared mutable
    /// value every request needs, and using it here would be strictly worse.
    ///
    /// WHY AN ABSOLUTE EXPIRY AS WELL AS EVENT INVALIDATION
    /// <see cref="Attach"/> drops the entry whenever CategoryRepository reports
    /// a write, so an admin edit shows up immediately. The expiry is the belt to
    /// that braces: a row changed directly in SQL, or by another instance of the
    /// site against the same database, raises no event here and would otherwise
    /// be invisible until a restart.
    /// </summary>
    public static class CategoryCache
    {
        private const string ActiveKey = "Sabzify.Categories.Active";

        /// <summary>
        /// How long a cached list is reused when nothing reports a change.
        /// Technical configuration, not business data.
        /// </summary>
        private static readonly TimeSpan Lifetime = TimeSpan.FromMinutes(10);

        /// <summary>
        /// Subscribes the cache to <see cref="CategoryRepository.Changed"/>.
        /// Called once from Application_Start.
        ///
        /// This is why CategoryRepository raises an event instead of calling a
        /// cache: the repository is a data-access class that must not know a
        /// cache exists, let alone a System.Web one. The event inverts that
        /// dependency - the repository announces "a category changed" and
        /// whoever cares subscribes. It is the same reason Db.OnError is a
        /// delegate rather than a call to a logger.
        /// </summary>
        public static void Attach()
        {
            // -= first so a second call (a recycled app domain re-running
            // Application_Start against a static event) cannot double-subscribe.
            CategoryRepository.Changed -= OnCategoryChanged;
            CategoryRepository.Changed += OnCategoryChanged;
        }

        private static void OnCategoryChanged(object sender, CategoryChangedEventArgs e)
        {
            Invalidate();
        }

        /// <summary>
        /// Active categories, from the cache when it has them.
        ///
        /// Falls straight through to the repository when there is no
        /// HttpContext - a background or startup caller - rather than failing.
        /// </summary>
        public static List<Category> GetActive()
        {
            Cache cache = HttpRuntime.Cache;
            if (cache == null)
            {
                return CategoryRepository.GetActive();
            }

            List<Category> cached = cache[ActiveKey] as List<Category>;
            if (cached != null)
            {
                return cached;
            }

            List<Category> fresh = CategoryRepository.GetActive();

            // An empty list is not cached. GetActive returns one both for a
            // genuinely empty table and for an unreachable database (it goes
            // through Db.SafeRead), and caching the second would keep the site
            // showing no categories for ten minutes after the database came
            // back.
            if (fresh.Count > 0)
            {
                cache.Insert(ActiveKey, fresh, null,
                             DateTime.UtcNow.Add(Lifetime),
                             Cache.NoSlidingExpiration,
                             CacheItemPriority.Normal, null);
            }

            return fresh;
        }

        /// <summary>Forces the next <see cref="GetActive"/> to query.</summary>
        public static void Invalidate()
        {
            Cache cache = HttpRuntime.Cache;
            if (cache != null)
            {
                cache.Remove(ActiveKey);
            }
        }
    }
}
