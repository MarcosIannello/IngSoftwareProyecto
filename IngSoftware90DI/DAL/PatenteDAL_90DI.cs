using System.Data;
using Microsoft.Data.SqlClient;
using NLog;
using Services_90DI.entities;

namespace DAL
{
    public class PatenteDAL_90DI
    {
        private readonly ConexionSql_90DI _conexion = new ConexionSql_90DI();
        private readonly Logger _logger = LogManager.GetCurrentClassLogger();

        private void LogError(string method, Exception ex)
        {
            _logger.Error(ex);
            Console.WriteLine($"[DAL][{method}] ERROR: {ex.Message}");
        }

        public List<Patente_90DI> GetAllPatentes_90DI()
        {
            var result = new List<Patente_90DI>();
            try
            {
                using var con = _conexion.GetConnection();
                con.Open();
                using var cmd = con.CreateCommand();
                cmd.CommandType = CommandType.StoredProcedure;
                cmd.CommandText = "sp_GetAllPatentes_90DI";

                using var reader = cmd.ExecuteReader();
                while (reader.Read())
                    result.Add(MapPatente(reader));
            }
            catch (Exception ex) { LogError(nameof(GetAllPatentes_90DI), ex); }
            return result;
        }

        internal static Patente_90DI MapPatente(SqlDataReader r) => new()
        {
            IdPatente_90DI   = r.GetInt32(0),
            Nombre_90DI      = r.IsDBNull(1) ? "" : r.GetString(1),
            Descripcion_90DI = r.IsDBNull(2) ? "" : r.GetString(2),
            FechaAlta_90DI   = r.IsDBNull(3) ? DateTime.MinValue : r.GetDateTime(3)
        };
    }
}
