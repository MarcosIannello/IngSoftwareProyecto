using System.Data;
using Microsoft.Data.SqlClient;
using NLog;
using Services_90DI.constantes;
using Services_90DI.entities;

namespace DAL
{
    public class FamiliaDAL_90DI
    {
        private readonly ConexionSql_90DI _conexion = new ConexionSql_90DI();
        private readonly IntegridadDAL_90DI _dv = new IntegridadDAL_90DI();
        private readonly Logger _logger = LogManager.GetCurrentClassLogger();

        private void LogError(string method, Exception ex)
        {
            _logger.Error(ex);
            Console.WriteLine($"[DAL][{method}] ERROR: {ex.Message}");
        }

        public List<Familia_90DI> GetAllFamilias_90DI()
        {
            var result = new List<Familia_90DI>();
            try
            {
                using var con = _conexion.GetConnection();
                con.Open();
                using var cmd = con.CreateCommand();
                cmd.CommandText =
                    """
                    SELECT IdFamilia_90DI, Nombre_90DI, Descripcion_90DI, FechaAlta_90DI
                    FROM Familia_90DI
                    ORDER BY Nombre_90DI
                    """;
                using var reader = cmd.ExecuteReader();
                while (reader.Read())
                    result.Add(MapFamilia(reader));
            }
            catch (Exception ex) { LogError(nameof(GetAllFamilias_90DI), ex); }
            return result;
        }

        public Familia_90DI? GetFamiliaCompleta_90DI(int idFamilia)
        {
            try
            {
                using var con = _conexion.GetConnection();
                con.Open();
                using var cmd = con.CreateCommand();
                cmd.CommandType = CommandType.StoredProcedure;
                cmd.CommandText = "sp_GetFamiliaCompleta_90DI";
                cmd.Parameters.AddWithValue("@IdFamilia", idFamilia);

                using var reader = cmd.ExecuteReader();

                if (!reader.Read()) return null;
                var familia = MapFamilia(reader);

                reader.NextResult();
                while (reader.Read())
                    familia.Patentes_90DI.Add(PatenteDAL_90DI.MapPatente(reader));

                reader.NextResult();
                while (reader.Read())
                    familia.SubFamilias_90DI.Add(MapFamilia(reader));

                return familia;
            }
            catch (Exception ex) { LogError(nameof(GetFamiliaCompleta_90DI), ex); return null; }
        }

        public bool FamiliaEstaEnRol_90DI(int idFamilia)
        {
            try
            {
                using var con = _conexion.GetConnection();
                con.Open();
                using var cmd = con.CreateCommand();
                cmd.CommandText = "SELECT COUNT(1) FROM Rol_Familia_90DI WHERE IdFamilia_90DI = @id";
                cmd.Parameters.AddWithValue("@id", idFamilia);
                return (int)cmd.ExecuteScalar() > 0;
            }
            catch (Exception ex) { LogError(nameof(FamiliaEstaEnRol_90DI), ex); return false; }
        }

        // Altas, bajas y modificaciones. Todas pasan por EjecutarABMConDV_90DI: antes de tocar
        // una fila se verifica su DV (dv.VerificarFilasAModificar_90DI) y, al final, se recalcula en la misma transacción.

        public bool InsertFamilia_90DI(Familia_90DI familia) =>
            EjecutarABM_90DI(nameof(InsertFamilia_90DI), dv =>
            {
                using var cmd = dv.CrearComando_90DI(
                    """
                    INSERT INTO Familia_90DI (Nombre_90DI, Descripcion_90DI, FechaAlta_90DI)
                    VALUES (@nombre, @descripcion, GETDATE());
                    SELECT CAST(SCOPE_IDENTITY() AS INT);
                    """);
                cmd.Parameters.AddWithValue("@nombre",      familia.Nombre_90DI);
                cmd.Parameters.AddWithValue("@descripcion", familia.Descripcion_90DI);

                var scalar = cmd.ExecuteScalar();
                if (scalar == null || scalar == DBNull.Value) return false;
                int idFamilia = Convert.ToInt32(scalar);
                familia.IdFamilia_90DI = idFamilia;

                dv.RegistrarFilasInsertadas_90DI(TablasDV_90DI.Familia,        TablasDV_90DI.ColIdFamilia,      idFamilia);
                dv.VerificarFilasAModificar_90DI(TablasDV_90DI.FamiliaPatente, TablasDV_90DI.ColIdFamilia,      idFamilia);
                dv.VerificarFilasAModificar_90DI(TablasDV_90DI.FamiliaFamilia, TablasDV_90DI.ColIdFamiliaPadre, idFamilia);

                foreach (var patente in familia.Patentes_90DI)
                {
                    cmd.Parameters.Clear();
                    cmd.CommandText =
                        """
                        IF NOT EXISTS (SELECT 1 FROM Familia_Patente_90DI WHERE IdFamilia_90DI = @idFamilia AND IdPatente_90DI = @idPatente)
                            INSERT INTO Familia_Patente_90DI (IdFamilia_90DI, IdPatente_90DI) VALUES (@idFamilia, @idPatente)
                        """;
                    cmd.Parameters.AddWithValue("@idFamilia", idFamilia);
                    cmd.Parameters.AddWithValue("@idPatente", patente.IdPatente_90DI);
                    cmd.ExecuteNonQuery();
                }

                foreach (var hija in familia.SubFamilias_90DI)
                {
                    cmd.Parameters.Clear();
                    cmd.CommandText =
                        """
                        IF NOT EXISTS (SELECT 1 FROM Familia_Familia_90DI WHERE IdFamiliaPadre_90DI = @idPadre AND IdFamiliaHija_90DI = @idHija)
                            INSERT INTO Familia_Familia_90DI (IdFamiliaPadre_90DI, IdFamiliaHija_90DI) VALUES (@idPadre, @idHija)
                        """;
                    cmd.Parameters.AddWithValue("@idPadre", idFamilia);
                    cmd.Parameters.AddWithValue("@idHija",  hija.IdFamilia_90DI);
                    cmd.ExecuteNonQuery();
                }

                return true;
            });

        public bool UpdateFamilia_90DI(Familia_90DI familia) =>
            EjecutarABM_90DI(nameof(UpdateFamilia_90DI), dv =>
            {
                dv.VerificarFilasAModificar_90DI(TablasDV_90DI.Familia,        TablasDV_90DI.ColIdFamilia,      familia.IdFamilia_90DI);
                dv.VerificarFilasAModificar_90DI(TablasDV_90DI.FamiliaPatente, TablasDV_90DI.ColIdFamilia,      familia.IdFamilia_90DI);
                dv.VerificarFilasAModificar_90DI(TablasDV_90DI.FamiliaFamilia, TablasDV_90DI.ColIdFamiliaPadre, familia.IdFamilia_90DI);

                using var cmd = dv.CrearComando_90DI(
                    """
                    UPDATE Familia_90DI
                    SET Nombre_90DI      = @nombre,
                        Descripcion_90DI = @descripcion
                    WHERE IdFamilia_90DI = @id
                    """);
                cmd.Parameters.AddWithValue("@nombre",      familia.Nombre_90DI);
                cmd.Parameters.AddWithValue("@descripcion", familia.Descripcion_90DI);
                cmd.Parameters.AddWithValue("@id",          familia.IdFamilia_90DI);
                cmd.ExecuteNonQuery();

                cmd.Parameters.Clear();
                cmd.CommandText = "DELETE FROM Familia_Patente_90DI WHERE IdFamilia_90DI = @id";
                cmd.Parameters.AddWithValue("@id", familia.IdFamilia_90DI);
                cmd.ExecuteNonQuery();

                foreach (var patente in familia.Patentes_90DI)
                {
                    cmd.Parameters.Clear();
                    cmd.CommandText =
                        """
                        INSERT INTO Familia_Patente_90DI (IdFamilia_90DI, IdPatente_90DI)
                        VALUES (@idFamilia, @idPatente)
                        """;
                    cmd.Parameters.AddWithValue("@idFamilia", familia.IdFamilia_90DI);
                    cmd.Parameters.AddWithValue("@idPatente", patente.IdPatente_90DI);
                    cmd.ExecuteNonQuery();
                }

                cmd.Parameters.Clear();
                cmd.CommandText = "DELETE FROM Familia_Familia_90DI WHERE IdFamiliaPadre_90DI = @id";
                cmd.Parameters.AddWithValue("@id", familia.IdFamilia_90DI);
                cmd.ExecuteNonQuery();

                foreach (var hija in familia.SubFamilias_90DI)
                {
                    cmd.Parameters.Clear();
                    cmd.CommandText =
                        """
                        IF NOT EXISTS (SELECT 1 FROM Familia_Familia_90DI WHERE IdFamiliaPadre_90DI = @idPadre AND IdFamiliaHija_90DI = @idHija)
                            INSERT INTO Familia_Familia_90DI (IdFamiliaPadre_90DI, IdFamiliaHija_90DI) VALUES (@idPadre, @idHija)
                        """;
                    cmd.Parameters.AddWithValue("@idPadre", familia.IdFamilia_90DI);
                    cmd.Parameters.AddWithValue("@idHija",  hija.IdFamilia_90DI);
                    cmd.ExecuteNonQuery();
                }

                return true;
            });

        public bool DeleteFamilia_90DI(int idFamilia, bool tienePatentes, bool tieneSubFamilias) =>
            EjecutarABM_90DI(nameof(DeleteFamilia_90DI), dv =>
            {
                dv.VerificarFilasAModificar_90DI(TablasDV_90DI.FamiliaPatente, TablasDV_90DI.ColIdFamilia,      idFamilia);
                dv.VerificarFilasAModificar_90DI(TablasDV_90DI.FamiliaFamilia, TablasDV_90DI.ColIdFamiliaPadre, idFamilia);
                dv.VerificarFilasAModificar_90DI(TablasDV_90DI.FamiliaFamilia, TablasDV_90DI.ColIdFamiliaHija,  idFamilia);
                dv.VerificarFilasAModificar_90DI(TablasDV_90DI.Familia,        TablasDV_90DI.ColIdFamilia,      idFamilia);

                var sql = new System.Text.StringBuilder();
                if (tienePatentes)
                    sql.AppendLine("DELETE FROM Familia_Patente_90DI WHERE IdFamilia_90DI = @id;");
                if (tieneSubFamilias)
                    sql.AppendLine("DELETE FROM Familia_Familia_90DI WHERE IdFamiliaPadre_90DI = @id OR IdFamiliaHija_90DI = @id;");
                sql.AppendLine("DELETE FROM Familia_90DI WHERE IdFamilia_90DI = @id;");

                using var cmd = dv.CrearComando_90DI(sql.ToString());
                cmd.Parameters.AddWithValue("@id", idFamilia);
                cmd.ExecuteNonQuery();
                return true;
            });

        // Corre el ABM dentro de la transacción del DV. Una fila adulterada sale como excepción
        // para que la UI avise; cualquier otro error devuelve false, como antes.
        private bool EjecutarABM_90DI(string metodo, Func<TransaccionDV_90DI, bool> abm)
        {
            try
            {
                return _dv.EjecutarABMConDV_90DI(abm);
            }
            catch (FilaAdulteradaException_90DI)
            {
                throw;
            }
            catch (Exception ex)
            {
                LogError(metodo, ex);
                return false;
            }
        }

        internal static Familia_90DI MapFamilia(SqlDataReader r) => new()
        {
            IdFamilia_90DI   = r.GetInt32(0),
            Nombre_90DI      = r.IsDBNull(1) ? "" : r.GetString(1),
            Descripcion_90DI = r.IsDBNull(2) ? "" : r.GetString(2),
            FechaAlta_90DI   = r.IsDBNull(3) ? DateTime.MinValue : r.GetDateTime(3)
        };
    }
}
