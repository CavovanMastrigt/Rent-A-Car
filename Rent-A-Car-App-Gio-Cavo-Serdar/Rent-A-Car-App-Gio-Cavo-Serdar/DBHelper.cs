using System;
using System.Collections.Generic;
using System.Data;
using System.Data.Common;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace Rent_A_Car_App_Gio_Cavo_Serdar
{
    internal class DBHelper
    {
        public static int loggedinuserid = 0;
        public static string ConnectionString = "Server=localhost;Port=3306;Database=RentACar;Uid=root;Pwd=;SslMode=None;AllowPublicKeyRetrieval=True;";

        public static int RunSql(string sql)
        {
            using (var connection = createConnection())
            using (var command = connection.CreateCommand())
            {
                command.CommandText = sql;
                connection.Open();
                return command.ExecuteNonQuery();
            }
        }

        public static int RunSql(string sql, IDictionary<string, object> parameters)
        {
            using (var connection = createConnection())
            using (var command = connection.CreateCommand())
            {
                command.CommandText = sql;
                if (parameters != null)
                {
                    foreach (var pair in parameters)
                    {
                        var parameter = command.CreateParameter();
                        parameter.ParameterName = pair.Key;
                        parameter.Value = pair.Value ?? DBNull.Value;
                        command.Parameters.Add(parameter);
                    }
                }
                connection.Open();
                return command.ExecuteNonQuery();
            }
        }

        public static DataTable getdataTable(string sql)
        {
            using (var connection = createConnection())
            using (var command = connection.CreateCommand())
            {
                command.CommandText = sql;
                connection.Open();

                using (var reader = command.ExecuteReader())
                {
                    var table = new DataTable();
                    table.Load(reader);
                    return table;
                }
            }
        }

        public static DataTable getdataTable(
            string sql,
            IDictionary<string, object> parameters)
        {
            using (var connection = createConnection())
            using (var command = connection.CreateCommand())
            {
                command.CommandText = sql;

                if (parameters != null)
                {
                    foreach (KeyValuePair<string, object> pair in parameters)
                    {
                        var parameter = command.CreateParameter();
                        parameter.ParameterName = pair.Key;
                        parameter.Value = pair.Value ?? DBNull.Value;
                        command.Parameters.Add(parameter);
                    }
                }

                connection.Open();

                using (var reader = command.ExecuteReader())
                {
                    var table = new DataTable();
                    table.Load(reader);
                    return table;
                }
            }
        }

        public static object getScalar(string sql)
        {
            using (var connection = createConnection())
            using (var command = connection.CreateCommand())
            {
                command.CommandText = sql;
                connection.Open();
                return command.ExecuteScalar();
            }
        }

        public static object getScalar(
            string sql,
            IDictionary<string, object> parameters)
        {
            using (var connection = createConnection())
            using (var command = connection.CreateCommand())
            {
                command.CommandText = sql;

                if (parameters != null)
                {
                    foreach (KeyValuePair<string, object> pair in parameters)
                    {
                        var parameter = command.CreateParameter();
                        parameter.ParameterName = pair.Key;
                        parameter.Value = pair.Value ?? DBNull.Value;
                        command.Parameters.Add(parameter);
                    }
                }

                connection.Open();
                return command.ExecuteScalar();
            }
        }

        private static DbConnection createConnection()
        {
            var type = Type.GetType("MySqlConnector.MySqlConnection, MySqlConnector", throwOnError: true);
            return (DbConnection)Activator.CreateInstance(type, ConnectionString);
        }

        private bool isWithinOpeningHours(DateTime dateTime)
        {
            string weekday = dateTime.DayOfWeek.ToString();

            DataTable table = DBHelper.getdataTable(
                "SELECT Time_Open, Time_Closed " +
                "FROM openingtimes " +
                "WHERE Weekday = " + AuthHelper.sql(weekday));

            if (table.Rows.Count == 0)
            {
                return false;
            }

            TimeSpan openTime = TimeSpan.Parse(table.Rows[0]["Time_Open"].ToString());
            TimeSpan closeTime = TimeSpan.Parse(table.Rows[0]["Time_Closed"].ToString());

            return dateTime.TimeOfDay >= openTime &&
                   dateTime.TimeOfDay <= closeTime;
        }
    }
}
