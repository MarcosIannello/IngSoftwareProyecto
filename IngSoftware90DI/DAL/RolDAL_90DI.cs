using System.Data;
using Microsoft.Data.SqlClient;
using NLog;
using Services_90DI.constantes;
using Services_90DI.entities;

namespace DAL
{
    public class RolDAL_90DI
    {
        private readonly ConexionSql_90DI _conexion = new ConexionSql_90DI();
        private readonly IntegridadDAL_90DI _dv = new IntegridadDAL_90DI();
        private readonly Logger _logger = LogManager.GetCurrentClassLogger();

        private void LogError(string method, Exception ex)
        {
            _logger.Error(ex);
            Console.WriteLine($"[DAL][{method}] ERROR: {ex.Message}");
        }

        public List<Rol_90DI> GetAllRoles_90DI()
        {
            var result = new List<Rol_90DI>();
            try
            {
                using var con = _conexion.GetConnection();
                con.Open();
                using var cmd = con.CreateCommand();
                cmd.CommandType = CommandType.StoredProcedure;
                cmd.CommandText = "sp_GetAllRoles_90DI";

                using var reader = cmd.ExecuteReader();
                while (reader.Read())
                    result.Add(MapRol(reader));
            }
            catch (Exception ex) { LogError(nameof(GetAllRoles_90DI), ex); }
            return result;
        }

        public Rol_90DI? GetRolCompleto_90DI(int idRol)
        {
            try
            {
                using var con = _conexion.GetConnection();
                con.Open();
                using var cmd = con.CreateCommand();
                cmd.CommandType = CommandType.StoredProcedure;
                cmd.CommandText = "sp_GetRolCompleto_90DI";
                cmd.Parameters.AddWithValue("@IdRol", idRol);

                using var reader = cmd.ExecuteReader();

                if (!reader.Read()) return null;
                var rol = MapRol(reader);

                reader.NextResult();
                while (reader.Read())
                    rol.Familias_90DI.Add(FamiliaDAL_90DI.MapFamilia(reader));

                reader.NextResult();
                while (reader.Read())
                    rol.Patentes_90DI.Add(PatenteDAL_90DI.MapPatente(reader));

                return rol;
            }
            catch (Exception ex) { LogError(nameof(GetRolCompleto_90DI), ex); return null; }
        }

        // Ante un error devuelve true: si no se puede confirmar que está libre, no se borra.
        public bool RolEstaAsignado_90DI(int idRol)
        {
            try
            {
                using var con = _conexion.GetConnection();
                con.Open();
                using var cmd = con.CreateCommand();
                cmd.CommandText = "SELECT COUNT(1) FROM User_90DI WHERE Rol_90DI = @id";
                cmd.Parameters.AddWithValue("@id", idRol);
                return (int)cmd.ExecuteScalar() > 0;
            }
            catch (Exception ex) { LogError(nameof(RolEstaAsignado_90DI), ex); return true; }
        }

        // Altas, bajas y modificaciones. Todas pasan por EjecutarABMConDV_90DI: antes de tocar
        // una fila se verifica su DV (dv.VerificarFilasAModificar_90DI) y, al final, se recalcula en la misma transacción.

        public bool InsertRol_90DI(Rol_90DI rol) =>
            EjecutarABM_90DI(nameof(InsertRol_90DI), dv =>
            {
                using var cmd = dv.CrearComando_90DI(
                    """
                    INSERT INTO Rol_90DI (Nombre_90DI, Descripcion_90DI, FechaAlta_90DI)
                    VALUES (@nombre, @descripcion, GETDATE());
                    SELECT CAST(SCOPE_IDENTITY() AS INT);
                    """);
                cmd.Parameters.AddWithValue("@nombre",      rol.Nombre_90DI);
                cmd.Parameters.AddWithValue("@descripcion", rol.Descripcion_90DI);

                var scalar = cmd.ExecuteScalar();
                if (scalar == null || scalar == DBNull.Value) return false;
                int idRol = Convert.ToInt32(scalar);
                rol.IdRol_90DI = idRol;

                dv.RegistrarFilasInsertadas_90DI(TablasDV_90DI.Rol,        TablasDV_90DI.ColIdRol, idRol);
                dv.VerificarFilasAModificar_90DI(TablasDV_90DI.RolPatente, TablasDV_90DI.ColIdRol, idRol);
                dv.VerificarFilasAModificar_90DI(TablasDV_90DI.RolFamilia, TablasDV_90DI.ColIdRol, idRol);

                foreach (var p in rol.Patentes_90DI)
                {
                    cmd.Parameters.Clear();
                    cmd.CommandText =
                        """
                        IF NOT EXISTS (SELECT 1 FROM Rol_Patente_90DI WHERE IdRol_90DI = @idRol AND IdPatente_90DI = @idPatente)
                            INSERT INTO Rol_Patente_90DI (IdRol_90DI, IdPatente_90DI) VALUES (@idRol, @idPatente)
                        """;
                    cmd.Parameters.AddWithValue("@idRol",     idRol);
                    cmd.Parameters.AddWithValue("@idPatente", p.IdPatente_90DI);
                    cmd.ExecuteNonQuery();
                }

                foreach (var f in rol.Familias_90DI)
                {
                    cmd.Parameters.Clear();
                    cmd.CommandText =
                        """
                        IF NOT EXISTS (SELECT 1 FROM Rol_Familia_90DI WHERE IdRol_90DI = @idRol AND IdFamilia_90DI = @idFamilia)
                            INSERT INTO Rol_Familia_90DI (IdRol_90DI, IdFamilia_90DI) VALUES (@idRol, @idFamilia)
                        """;
                    cmd.Parameters.AddWithValue("@idRol",     idRol);
                    cmd.Parameters.AddWithValue("@idFamilia", f.IdFamilia_90DI);
                    cmd.ExecuteNonQuery();
                }

                return true;
            });

        public bool UpdateRol_90DI(Rol_90DI rol) =>
            EjecutarABM_90DI(nameof(UpdateRol_90DI), dv =>
            {
                dv.VerificarFilasAModificar_90DI(TablasDV_90DI.Rol,        TablasDV_90DI.ColIdRol, rol.IdRol_90DI);
                dv.VerificarFilasAModificar_90DI(TablasDV_90DI.RolPatente, TablasDV_90DI.ColIdRol, rol.IdRol_90DI);
                dv.VerificarFilasAModificar_90DI(TablasDV_90DI.RolFamilia, TablasDV_90DI.ColIdRol, rol.IdRol_90DI);

                using var cmd = dv.CrearComando_90DI(
                    """
                    UPDATE Rol_90DI
                    SET Nombre_90DI      = @nombre,
                        Descripcion_90DI = @descripcion
                    WHERE IdRol_90DI = @id
                    """);
                cmd.Parameters.AddWithValue("@nombre",      rol.Nombre_90DI);
                cmd.Parameters.AddWithValue("@descripcion", rol.Descripcion_90DI);
                cmd.Parameters.AddWithValue("@id",          rol.IdRol_90DI);
                cmd.ExecuteNonQuery();

                cmd.Parameters.Clear();
                cmd.CommandText = "DELETE FROM Rol_Patente_90DI WHERE IdRol_90DI = @id";
                cmd.Parameters.AddWithValue("@id", rol.IdRol_90DI);
                cmd.ExecuteNonQuery();

                foreach (var p in rol.Patentes_90DI)
                {
                    cmd.Parameters.Clear();
                    cmd.CommandText = "INSERT INTO Rol_Patente_90DI (IdRol_90DI, IdPatente_90DI) VALUES (@idRol, @idPatente)";
                    cmd.Parameters.AddWithValue("@idRol",     rol.IdRol_90DI);
                    cmd.Parameters.AddWithValue("@idPatente", p.IdPatente_90DI);
                    cmd.ExecuteNonQuery();
                }

                cmd.Parameters.Clear();
                cmd.CommandText = "DELETE FROM Rol_Familia_90DI WHERE IdRol_90DI = @id";
                cmd.Parameters.AddWithValue("@id", rol.IdRol_90DI);
                cmd.ExecuteNonQuery();

                foreach (var f in rol.Familias_90DI)
                {
                    cmd.Parameters.Clear();
                    cmd.CommandText = "INSERT INTO Rol_Familia_90DI (IdRol_90DI, IdFamilia_90DI) VALUES (@idRol, @idFamilia)";
                    cmd.Parameters.AddWithValue("@idRol",     rol.IdRol_90DI);
                    cmd.Parameters.AddWithValue("@idFamilia", f.IdFamilia_90DI);
                    cmd.ExecuteNonQuery();
                }

                return true;
            });

        public bool DeleteRol_90DI(int idRol) =>
            EjecutarABM_90DI(nameof(DeleteRol_90DI), dv =>
            {
                // Se vuelve a chequear dentro de la transacción: un rol con usuarios no se borra.
                using (var enUso = dv.CrearComando_90DI("SELECT COUNT(1) FROM User_90DI WITH (UPDLOCK, HOLDLOCK) WHERE Rol_90DI = @idRol"))
                {
                    enUso.Parameters.AddWithValue("@idRol", idRol);
                    if ((int)enUso.ExecuteScalar() > 0) return false;
                }

                dv.VerificarFilasAModificar_90DI(TablasDV_90DI.RolPatente, TablasDV_90DI.ColIdRol, idRol);
                dv.VerificarFilasAModificar_90DI(TablasDV_90DI.RolFamilia, TablasDV_90DI.ColIdRol, idRol);
                dv.VerificarFilasAModificar_90DI(TablasDV_90DI.Rol,        TablasDV_90DI.ColIdRol, idRol);

                using var cmd = dv.CrearComando_90DI(
                    """
                    DELETE FROM Rol_Patente_90DI WHERE IdRol_90DI = @idRol;
                    DELETE FROM Rol_Familia_90DI WHERE IdRol_90DI = @idRol;
                    DELETE FROM Rol_90DI         WHERE IdRol_90DI = @idRol;
                    """);
                cmd.Parameters.AddWithValue("@idRol", idRol);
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

        private static Rol_90DI MapRol(SqlDataReader r) => new()
        {
            IdRol_90DI       = r.GetInt32(0),
            Nombre_90DI      = r.IsDBNull(1) ? "" : r.GetString(1),
            Descripcion_90DI = r.IsDBNull(2) ? "" : r.GetString(2),
            FechaAlta_90DI   = r.IsDBNull(3) ? DateTime.MinValue : r.GetDateTime(3)
        };
    }
}
