using NLog;
using Services_90DI.entities;

namespace DAL
{
    public class BitacoraDAL_90DI
    {
        private readonly ConexionSql_90DI _conexion = new ConexionSql_90DI();
        private readonly Logger _logger = LogManager.GetCurrentClassLogger();

        public BitacoraDAL_90DI() { }

        public bool CreateLogEvent_90DI(Event_90DI logEvent_90DI)
        {
            try
            {
                using (var con = _conexion.GetConnection())
                {
                    con.Open();

                    using (var cmd = con.CreateCommand())
                    {
                        cmd.CommandText =
                            """
                            SET XACT_ABORT ON;
                            BEGIN TRY
                                BEGIN TRANSACTION;
                                -- Bloquear la tabla durante verificación, alta y recálculo.
                                DECLARE @Cantidad BIGINT;
                                SELECT @Cantidad = COUNT_BIG(*) FROM dbo.EVENTOS_90DI WITH (TABLOCKX, HOLDLOCK);
                                CREATE TABLE #EstadoEventos (
                                    Tabla NVARCHAR(100), Estado NVARCHAR(100),
                                    Fila NVARCHAR(200), Columna NVARCHAR(100));
                                INSERT INTO #EstadoEventos EXEC dbo.sp_VerificarDV_90DI @NombreTabla = N'EVENTOS_90DI';
                                -- Nunca dar por buenas modificaciones ajenas al evento que se agrega.
                                IF NOT EXISTS (SELECT 1 FROM #EstadoEventos WHERE Estado = N'INTEGRO')
                                    THROW 50001, 'La bitácora requiere reparar su integridad antes de agregar eventos.', 1;

                                INSERT INTO dbo.EVENTOS_90DI (Login, Fecha, Hora, Modulo, Evento, Criticidad)
                                VALUES (@Login, @Fecha, @Hora, @Modulo, @Evento, @Criticidad);
                                DECLARE @NuevoId INT = CAST(SCOPE_IDENTITY() AS INT);
                                -- Compatible con el procedimiento de la base importada (un parámetro).
                                EXEC dbo.sp_RecalcularDV_90DI @NombreTabla = N'EVENTOS_90DI';
                                COMMIT TRANSACTION;
                                SELECT @NuevoId;
                            END TRY
                            BEGIN CATCH
                                IF XACT_STATE() <> 0 ROLLBACK TRANSACTION;
                                THROW;
                            END CATCH;
                            """;
                        cmd.Parameters.AddWithValue("@Login", logEvent_90DI.Login_90DI);
                        cmd.Parameters.AddWithValue("@Fecha", logEvent_90DI.Fecha_90DI.Date);
                        cmd.Parameters.AddWithValue("@Hora", logEvent_90DI.Hora_90DI);
                        cmd.Parameters.AddWithValue("@Modulo", logEvent_90DI.Modulo_90DI);
                        cmd.Parameters.AddWithValue("@Evento", logEvent_90DI.Evento_90DI);
                        cmd.Parameters.AddWithValue("@Criticidad", logEvent_90DI.Criticidad_90DI);

                        // El evento y su integridad ya quedaron guardados en la misma transacción.
                        var scalar = cmd.ExecuteScalar();
                        if (scalar == null || scalar == DBNull.Value) return false;
                        logEvent_90DI.IdEvento_90DI = Convert.ToInt32(scalar);

                        return true;
                    }
                }
            }
            catch (Exception ex)
            {
                _logger.Error(ex);
                return false;
            }
        }

        public List<Event_90DI> GetLogEvent_90DI()
        {
            var eventos = new List<Event_90DI>();

            try
            {
                using (var con = _conexion.GetConnection())
                {
                    con.Open();

                    using (var cmd = con.CreateCommand())
                    {
                        cmd.CommandText =
                            """
                            SELECT Id_Evento, Login, Fecha, Hora, Modulo, Evento, Criticidad
                            FROM EVENTOS_90DI
                            ORDER BY Fecha DESC, Hora DESC
                            """;

                        using (var reader = cmd.ExecuteReader())
                        {
                            while (reader.Read())
                            {
                                eventos.Add(new Event_90DI
                                {
                                    IdEvento_90DI   = reader.GetInt32(0),
                                    Login_90DI      = reader.IsDBNull(1) ? "" : reader.GetString(1),
                                    Fecha_90DI      = reader.IsDBNull(2) ? DateTime.MinValue : reader.GetDateTime(2),
                                    Hora_90DI       = reader.IsDBNull(3) ? TimeSpan.Zero : reader.GetTimeSpan(3),
                                    Modulo_90DI     = reader.IsDBNull(4) ? "" : reader.GetString(4),
                                    Evento_90DI     = reader.IsDBNull(5) ? "" : reader.GetString(5),
                                    Criticidad_90DI = reader.IsDBNull(6) ? (byte)0 : reader.GetByte(6)
                                });
                            }
                        }
                    }
                }
            }
            catch (Exception ex)
            {
                _logger.Error(ex);
            }

            return eventos;
        }
    }
}
