using DAL;
using Service_90DI;
using Services_90DI.entities;
using Services_90DI.constantes;

namespace BLL_90DI
{
    public class BitacoraBLL_90DI
    {
        private readonly BitacoraDAL_90DI _dal = new BitacoraDAL_90DI();
        private IntegridadBLL_90DI? _integridad;
        private IntegridadBLL_90DI Integridad => _integridad ??= new IntegridadBLL_90DI();

        public BitacoraBLL_90DI() { }

        // Inserta el evento y recalcula únicamente su fila con el SP incremental.
        public bool CreateLogEvent_90DI(Event_90DI logEvent_90DI)
        {
            if (!_dal.CreateLogEvent_90DI(logEvent_90DI))
                return false;

            return Integridad.RecalcularFilas_90DI(
                TablasDV_90DI.Eventos, TablasDV_90DI.ColIdEvento, logEvent_90DI.IdEvento_90DI);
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

        public List<Event_90DI> GetLogEvent_90DI()
        {
            return _dal.GetLogEvent_90DI();
        }
    }
}
