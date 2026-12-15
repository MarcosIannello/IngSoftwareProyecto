using Service_90DI;
using DAL;
using Services_90DI.entities;
using Services_90DI.constantes;

namespace BLL_90DI
{
    public class IntegridadBLL_90DI
    {
        private readonly IntegridadDAL_90DI _dal = new IntegridadDAL_90DI();
        private BitacoraBLL_90DI? _bitacora;
        private BitacoraBLL_90DI Bitacora => _bitacora ??= new BitacoraBLL_90DI();

        public IntegridadBLL_90DI() { }

        // Recalcula todas las tablas de DigitoVerificadorMaestro_90DI. Solo lo usa el admin,
        // y si sale bien queda registrado en la bitácora.
        public bool RecalcularDVTodasLasTablas_90DI()
        {
            var response = _dal.RecalcularDVTodasLasTablas_90DI();

            if (response)
                return Bitacora.CreateLogEvent_90DI("Recálculo total de integridad completado", Modulos_90DI.Integridad, 1);

            return response;
        }

        // Verifica todo sin guardar nada y devuelve el resultado de cada tabla.
        // Las tablas que el código da por protegidas tienen que aparecer sí o sí: si falta alguna
        // (la verificación falló o la sacaron de DigitoVerificadorMaestro_90DI) se agrega como ERROR.
        public List<ResultadoIntegridad_90DI> VerificarTodasLasTablas_90DI()
        {
            var resultados = _dal.VerificarTodasLasTablas_90DI();

            foreach (var tabla in TablasDV_90DI.TodasLasProtegidas)
            {
                if (!resultados.Any(r => string.Equals(r.NombreTabla_90DI, tabla, StringComparison.OrdinalIgnoreCase)))
                    resultados.Add(new ResultadoIntegridad_90DI { NombreTabla_90DI = tabla, Estado_90DI = "ERROR" });
            }

            return resultados;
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
                Bitacora.CreateLogEvent_90DI(new Event_90DI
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

        // true solo si todas las tablas dieron INTEGRO (un ERROR también cuenta como problema).
        public bool EsSistemaIntegro_90DI() =>
            VerificarTodasLasTablas_90DI().All(r => r.EsIntegro);
    }
}
