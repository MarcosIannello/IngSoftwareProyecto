using DAL;
using Service_90DI;
using Services_90DI.entities;
using Services_90DI.constantes;

namespace BLL_90DI
{
    public class BitacoraBLL_90DI
    {
        private readonly BitacoraDAL_90DI _dal = new BitacoraDAL_90DI();

        public BitacoraBLL_90DI() { }

        // El DV del evento nuevo lo calcula la DAL en la misma transacción del INSERT.
        public bool CreateLogEvent_90DI(Event_90DI logEvent_90DI)
        {
            return _dal.CreateLogEvent_90DI(logEvent_90DI);
        }

        public bool CreateLogEvent_90DI(string evento, string modulo, byte criticidad = 1)
        {
            return CreateLogEvent_90DI(new Event_90DI
            {
                Login_90DI      = SessionManager_90DI.Instancia_90DI.userActual_90DI.NombreUsuario_90DI,
                Fecha_90DI      = DateTime.Now,
                Hora_90DI       = DateTime.Now.TimeOfDay,
                Modulo_90DI     = modulo,
                Evento_90DI     = evento,
                Criticidad_90DI = criticidad
            });
        }

        // Corre un ABM y, si el DV lo rechazó porque la fila estaba adulterada, deja constancia
        // en la bitácora (con tabla y fila, para el admin) antes de dejar pasar la excepción.
        // login: para cuando todavía no hay sesión (bloqueo por intentos fallidos).
        public T EjecutarABMYRegistrarPosibleProblemaIntegridad_90DI<T>(Func<T> abm, string modulo, string? login = null)
        {
            try
            {
                return abm();
            }
            catch (FilaAdulteradaException_90DI ex)
            {
                CreateLogEvent_90DI(new Event_90DI
                {
                    Login_90DI      = login ?? SessionManager_90DI.Instancia_90DI.userActual_90DI.NombreUsuario_90DI,
                    Fecha_90DI      = DateTime.Now,
                    Hora_90DI       = DateTime.Now.TimeOfDay,
                    Modulo_90DI     = modulo,
                    Evento_90DI     = $"ABM rechazado por integridad: fila {ex.Fila_90DI} de {ex.Tabla_90DI} modificada fuera del sistema",
                    Criticidad_90DI = 3
                });
                throw;
            }
        }

        public List<Event_90DI> GetLogEvent_90DI()
        {
            return _dal.GetLogEvent_90DI();
        }
    }
}
