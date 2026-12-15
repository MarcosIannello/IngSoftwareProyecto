using System.Data;
using Microsoft.Data.SqlClient;
using NLog;
using Services_90DI.entities;

namespace DAL
{
    public class IntegridadDAL_90DI
    {
        private const int ErrorFilaAdulterada = 50010;

        private readonly ConexionSql_90DI _conexion = new ConexionSql_90DI();
        private readonly Logger _logger = LogManager.GetCurrentClassLogger();

        public IntegridadDAL_90DI() { }

        // Único camino para escribir en una tabla protegida por el DV. En una sola transacción:
        //   1. el ABM marca con dv.VerificarFilasAModificar_90DI(...) las filas que va a tocar: se verifican contra su
        //      ValorDV_90DI y, si alguna no coincide, se cancela todo (FilaAdulteradaException_90DI);
        //   2. el ABM hace su INSERT/UPDATE/DELETE con dv.CrearComando_90DI(...);
        //   3. se recalcula el ValorDV de esas filas y el total de la tabla en la maestra
        //      (total - valores viejos + valores nuevos, sin releer la tabla).
        // Si cualquier paso falla se hace rollback: el dato y su DV nunca quedan desfasados.
        public T EjecutarABMConDV_90DI<T>(Func<TransaccionDV_90DI, T> abm)
        {
            using var con = _conexion.GetConnection();
            con.Open();
            using var tx = con.BeginTransaction();

            try
            {
                var dv = new TransaccionDV_90DI(con, tx);
                var resultado = abm(dv);
                dv.RecalcularDVYActualizarMaestra_90DI();
                tx.Commit();
                return resultado;
            }
            catch (SqlException ex) when (ex.Number == ErrorFilaAdulterada)
            {
                Rollback(tx);

                // Mensaje del SP: DV_FILA_ADULTERADA|<tabla>|<fila>
                var partes = ex.Message.Split('|');
                var tabla  = partes.Length > 1 ? partes[1] : "?";
                var fila   = partes.Length > 2 ? partes[2] : "?";
                _logger.Warn($"[IntegridadDAL] ABM rechazado: fila adulterada en {tabla}, fila {fila}");
                throw new FilaAdulteradaException_90DI(tabla, fila, ex);
            }
            catch
            {
                Rollback(tx);
                throw;
            }
        }

        // Si el servidor ya deshizo la transacción, Rollback tira; no hay nada más que deshacer.
        private void Rollback(SqlTransaction tx)
        {
            try { tx.Rollback(); }
            catch (Exception ex) { _logger.Debug(ex, "[IntegridadDAL] Rollback sobre una transacción ya cerrada"); }
        }

        // Recalcula el DV de todas las tablas de DigitoVerificadorMaestro_90DI (regenera sus SP
        // por si cambió la estructura). Da por buenos los datos actuales: solo para el admin.
        public bool RecalcularDVTodasLasTablas_90DI()
        {
            try
            {
                using var con = _conexion.GetConnection();
                con.Open();
                using var cmd = con.CreateCommand();
                cmd.CommandText = "sp_RecalcularTodo_90DI";
                cmd.CommandType = CommandType.StoredProcedure;
                cmd.CommandTimeout = 300;
                cmd.ExecuteNonQuery();
                return true;
            }
            catch (Exception ex)
            {
                _logger.Error(ex, "[IntegridadDAL] RecalcularDVTodasLasTablas_90DI");
                return false;
            }
        }

        // Verifica todas las tablas de la maestra sin guardar nada. Devuelve todos los resultados
        // (íntegros, corruptos y errores) y, si algo está corrupto, en qué fila.
        // Se llama al iniciar sesión. Si falla devuelve la lista vacía; la BLL la completa con
        // ERROR para que no quede como íntegro.
        public List<ResultadoIntegridad_90DI> VerificarTodasLasTablas_90DI()
        {
            var resultados = new List<ResultadoIntegridad_90DI>();

            try
            {
                using var con = _conexion.GetConnection();
                con.Open();
                using var cmd = con.CreateCommand();
                cmd.CommandText = "sp_VerificarTodo_90DI";
                cmd.CommandType = CommandType.StoredProcedure;

                using var reader = cmd.ExecuteReader();
                while (reader.Read())
                {
                    resultados.Add(new ResultadoIntegridad_90DI
                    {
                        NombreTabla_90DI     = reader.IsDBNull(0) ? "" : reader.GetString(0),
                        Estado_90DI          = reader.IsDBNull(1) ? "" : reader.GetString(1),
                        FilaAfectada_90DI    = reader.IsDBNull(2) ? null : reader.GetString(2),
                        ColumnaAfectada_90DI = reader.IsDBNull(3) ? null : reader.GetString(3)
                    });
                }
            }
            catch (Exception ex)
            {
                _logger.Error(ex, "[IntegridadDAL] VerificarTodasLasTablas_90DI");
            }

            return resultados;
        }
    }
}
