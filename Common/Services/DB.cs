#region using

using System;
using System.Data;
using System.Data.SqlClient;
using System.Linq;
using System.Threading.Tasks;

#endregion

namespace Common.Services
{
    public class DB
    {
        public static DataTable ExecuteDT(SqlConnection cn, string text, SqlParameter[] @params)
        {
            Exception err = null;
            try
            {
                var cm = new SqlCommand(text, cn) { CommandType = CommandType.StoredProcedure };
                if (@params != null)
                    cm.Parameters.AddRange(@params);

                var da = new SqlDataAdapter(cm);
                var dt = new DataTable();
                da.Fill(dt);

                var logCm = new SqlCommand("spSaveAuditSQL", cn) { CommandType = CommandType.StoredProcedure };
                logCm.Parameters.Add(new SqlParameter("sql", text));
                if (@params != null && @params.Length > 0)
                    logCm.Parameters.Add("@params", string.Join(",", @params.Select(p => ParamText(p))));
                if (cn.State == ConnectionState.Closed)
                    cn.Open();
                logCm.ExecuteNonQuery();

                cn.Close();
                return dt;
            }
            catch (Exception ex)
            {
                err = ex;
            }

            if (err.ToString().Contains(" outdated"))
                throw new Exception(err.Message);
            else
            {
                var pText = string.Empty;
                if (@params != null && @params.Length > 0)
                    pText = string.Join(",", @params.Select(ParamText));

                throw new Exception($"SqlError: {text} {pText}", err);
            }
        }

        public static async Task<DataTable> ExecuteDTAsync(SqlConnection cn, string text, SqlParameter[] @params)
        {
            Exception err = null;
            try
            {
                var cm = new SqlCommand(text, cn) { CommandType = CommandType.StoredProcedure };
                if (@params != null)
                    cm.Parameters.AddRange(@params);

                var da = new SqlDataAdapter(cm);
                var dt = new DataTable();

                await Task.Run(() =>
                {
                    da.Fill(dt);

                    var logCm = new SqlCommand("spSaveAuditSQL", cn) { CommandType = CommandType.StoredProcedure };
                    logCm.Parameters.Add(new SqlParameter("sql", text));
                    if (@params != null && @params.Length > 0)
                        logCm.Parameters.Add("@params", string.Join(",", @params.Select(p => ParamText(p))));
                    if (cn.State == ConnectionState.Closed)
                        cn.Open();
                    logCm.ExecuteNonQuery();
                }).ConfigureAwait(false);

                cn.Close();
                return dt;
            }
            catch (Exception ex)
            {
                err = ex;
            }

            if (err.ToString().Contains(" outdated"))
                throw new Exception(err.Message);
            else
            {
                var pText = string.Empty;
                if (@params != null && @params.Length > 0)
                    pText = string.Join(",", @params.Select(ParamText));

                throw new Exception($"SqlError: {text} {pText}", err);
            }
        }

        public static DataSet ExecuteDS(SqlConnection cn, string text, SqlParameter[] @params)
        {
            Exception err = null;
            try
            {
                var cm = new SqlCommand(text, cn) { CommandType = CommandType.StoredProcedure };
                if (@params != null)
                    cm.Parameters.AddRange(@params);

                var da = new SqlDataAdapter(cm);
                var ds = new DataSet();
                da.Fill(ds);

                var logCm = new SqlCommand("spSaveAuditSQL", cn) { CommandType = CommandType.StoredProcedure };
                logCm.Parameters.Add(new SqlParameter("sql", text));
                if (@params != null && @params.Length > 0)
                    logCm.Parameters.Add("@params", string.Join(",", @params.Select(p => ParamText(p))));
                if (cn.State == ConnectionState.Closed)
                    cn.Open();
                logCm.ExecuteNonQuery();

                cn.Close();
                return ds;
            }
            catch (Exception ex)
            {
                err = ex;
            }

            if (err.ToString().Contains(" outdated"))
                throw new Exception(err.Message);
            else
            {
                var pText = string.Empty;
                if (@params != null && @params.Length > 0)
                    pText = string.Join(",", @params.Select(ParamText));

                throw new Exception($"SqlError: {text} {pText}", err);
            }
        }

        public static async Task<DataSet> ExecuteDSAsync(SqlConnection cn, string text, SqlParameter[] @params)
        {
            Exception err = null;
            try
            {
                var cm = new SqlCommand(text, cn) { CommandType = CommandType.StoredProcedure };
                if (@params != null)
                    cm.Parameters.AddRange(@params);

                var da = new SqlDataAdapter(cm);
                var ds = new DataSet();

                await Task.Run(() =>
                {
                    da.Fill(ds);

                    var logCm = new SqlCommand("spSaveAuditSQL", cn) { CommandType = CommandType.StoredProcedure };
                    logCm.Parameters.Add(new SqlParameter("sql", text));
                    if (@params != null && @params.Length > 0)
                        logCm.Parameters.Add("@params", string.Join(",", @params.Select(p => ParamText(p))));
                    if (cn.State == ConnectionState.Closed)
                        cn.Open();
                    logCm.ExecuteNonQuery();
                }).ConfigureAwait(false);

                cn.Close();
                return ds;
            }
            catch (Exception ex)
            {
                err = ex;
            }

            if (err.ToString().Contains(" outdated"))
                throw new Exception(err.Message);
            else
            {
                var pText = string.Empty;
                if (@params != null && @params.Length > 0)
                    pText = string.Join(",", @params.Select(ParamText));

                throw new Exception($"SqlError: {text} {pText}", err);
            }
        }

        #region Help Methods

        private static string ParamText(SqlParameter x)
        {
            if (x.Value == DBNull.Value)
            {
                return (x.ParameterName + "= null");
            }

            switch (x.DbType)
            {
                case DbType.Date:
                case DbType.DateTime:
                case DbType.DateTime2:
                case DbType.Guid:
                case DbType.String:
                case DbType.StringFixedLength:
                    return $"{x.ParameterName}= '{DbConverter.ConvertString(x.Value)}'";
                case DbType.Binary:
                    return $"{x.ParameterName}= <binary>";
                case DbType.Decimal:
                    return $"{x.ParameterName} = {Convert.ToDecimal(x.Value).ToString()}";
                default:
                    return $"{x.ParameterName}= {Convert.ToDouble(x.Value).ToString()}";
            }
        }

    

        #endregion
    }
}