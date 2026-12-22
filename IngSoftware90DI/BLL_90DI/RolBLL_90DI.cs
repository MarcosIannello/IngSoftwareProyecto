using BLL_90DI;
using DAL;
using Service_90DI;
using Services_90DI.entities;
using Services_90DI.constantes;

namespace BLL
{
    public class RolBLL_90DI
    {
        private readonly RolDAL_90DI _dal = new RolDAL_90DI();
        private readonly BitacoraBLL_90DI _bitacora = new BitacoraBLL_90DI();
        private readonly IntegridadBLL_90DI _integridad = new IntegridadBLL_90DI();

        public List<Rol_90DI> GetAllRoles_90DI()         => _dal.GetAllRoles_90DI();
        public Rol_90DI? GetRolCompleto_90DI(int idRol)  => _dal.GetRolCompleto_90DI(idRol);

        // true si otro rol (distinto de idExcluir) ya usa ese nombre, sin importar mayúsculas ni espacios.
        public bool NombreRolOcupado_90DI(string nombre, int idExcluir = 0) =>
            _dal.GetAllRoles_90DI().Any(r => r.IdRol_90DI != idExcluir &&
                                             r.Nombre_90DI.Trim().Equals(nombre.Trim(), StringComparison.OrdinalIgnoreCase));

        public bool RolEstaAsignado_90DI(int idRol) => _dal.RolEstaAsignado_90DI(idRol);

        public bool CreateRol_90DI(Rol_90DI rol)
        {
            if (NombreRolOcupado_90DI(rol.Nombre_90DI)) return false;

            var result = EjecutarABMYRegistrarPosibleProblemaIntegridad_90DI(() => _dal.InsertRol_90DI(rol), Modulos_90DI.Roles);
            if (result)
            {
                _bitacora.CreateLogEvent_90DI(new Event_90DI
                {
                    Login_90DI      = SessionManager_90DI.Instancia_90DI.userActual_90DI.NombreUsuario_90DI,
                    Fecha_90DI      = DateTime.Now,
                    Hora_90DI       = DateTime.Now.TimeOfDay,
                    Modulo_90DI     = Modulos_90DI.Roles,
                    Evento_90DI     = $"Alta rol: {rol.Nombre_90DI}",
                    Criticidad_90DI = 1
                });
            }
            return result;
        }

        public bool UpdateRol_90DI(Rol_90DI rol)
        {
            if (NombreRolOcupado_90DI(rol.Nombre_90DI, rol.IdRol_90DI)) return false;

            var result = EjecutarABMYRegistrarPosibleProblemaIntegridad_90DI(() => _dal.UpdateRol_90DI(rol), Modulos_90DI.Roles);
            if (result)
            {
                _bitacora.CreateLogEvent_90DI(new Event_90DI
                {
                    Login_90DI      = SessionManager_90DI.Instancia_90DI.userActual_90DI.NombreUsuario_90DI,
                    Fecha_90DI      = DateTime.Now,
                    Hora_90DI       = DateTime.Now.TimeOfDay,
                    Modulo_90DI     = Modulos_90DI.Roles,
                    Evento_90DI     = $"Modificación rol ID {rol.IdRol_90DI}: {rol.Nombre_90DI}",
                    Criticidad_90DI = 1
                });
            }
            return result;
        }

        public bool DeleteRol_90DI(int idRol, string nombreRol)
        {
            var result = EjecutarABMYRegistrarPosibleProblemaIntegridad_90DI(() => _dal.DeleteRol_90DI(idRol), Modulos_90DI.Roles);
            if (result)
            {
                _bitacora.CreateLogEvent_90DI(new Event_90DI
                {
                    Login_90DI      = SessionManager_90DI.Instancia_90DI.userActual_90DI.NombreUsuario_90DI,
                    Fecha_90DI      = DateTime.Now,
                    Hora_90DI       = DateTime.Now.TimeOfDay,
                    Modulo_90DI     = Modulos_90DI.Roles,
                    Evento_90DI     = $"Baja rol ID {idRol}: {nombreRol}",
                    Criticidad_90DI = 2
                });
            }
            return result;
        }

        private bool EjecutarABMYRegistrarPosibleProblemaIntegridad_90DI(Func<bool> abm, string modulo) =>
            _integridad.EjecutarABMYRegistrarPosibleProblemaIntegridad_90DI(abm, modulo);
    }
}
