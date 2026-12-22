using BLL_90DI;
using DAL;
using Service_90DI;
using Services_90DI.entities;
using Services_90DI.constantes;

namespace BLL
{
    public class FamiliaBLL_90DI
    {
        private readonly FamiliaDAL_90DI _dal = new FamiliaDAL_90DI();
        private readonly BitacoraBLL_90DI _bitacora = new BitacoraBLL_90DI();
        private readonly IntegridadBLL_90DI _integridad = new IntegridadBLL_90DI();

        public List<Familia_90DI> GetAllFamilias_90DI()
        {
            return _dal.GetAllFamilias_90DI();
        }

        public Familia_90DI? GetFamiliaCompleta_90DI(int idFamilia)
        {
            return _dal.GetFamiliaCompleta_90DI(idFamilia);
        }

        public bool FamiliaEstaEnRol_90DI(int idFamilia) => _dal.FamiliaEstaEnRol_90DI(idFamilia);

        // true si la familia es la buscada o la tiene entre sus subfamilias, a cualquier nivel.
        public bool FamiliaContiene_90DI(int idFamilia, int idBuscada)
        {
            var visitadas = new HashSet<int>();
            var pendientes = new Stack<int>();
            pendientes.Push(idFamilia);

            while (pendientes.Count > 0)
            {
                var actual = pendientes.Pop();
                if (actual == idBuscada) return true;
                if (!visitadas.Add(actual)) continue;

                var familia = _dal.GetFamiliaCompleta_90DI(actual);
                if (familia == null) continue;
                foreach (var sub in familia.SubFamilias_90DI)
                    pendientes.Push(sub.IdFamilia_90DI);
            }
            return false;
        }

        public bool CreateFamilia_90DI(Familia_90DI familia)
        {
            var result = EjecutarABMYRegistrarPosibleProblemaIntegridad_90DI(() => _dal.InsertFamilia_90DI(familia), Modulos_90DI.Familias);
            if (result)
            {
                _bitacora.CreateLogEvent_90DI(new Event_90DI
                {
                    Login_90DI      = SessionManager_90DI.Instancia_90DI.userActual_90DI.NombreUsuario_90DI,
                    Fecha_90DI      = DateTime.Now,
                    Hora_90DI       = DateTime.Now.TimeOfDay,
                    Modulo_90DI     = Modulos_90DI.Familias,
                    Evento_90DI     = $"Alta familia: {familia.Nombre_90DI}",
                    Criticidad_90DI = 1
                });
            }
            return result;
        }

        public bool UpdateFamilia_90DI(Familia_90DI familia)
        {
            if (familia.SubFamilias_90DI.Any(s => FamiliaContiene_90DI(s.IdFamilia_90DI, familia.IdFamilia_90DI)))
                return false;

            var result = EjecutarABMYRegistrarPosibleProblemaIntegridad_90DI(() => _dal.UpdateFamilia_90DI(familia), Modulos_90DI.Familias);
            if (result)
            {
                _bitacora.CreateLogEvent_90DI(new Event_90DI
                {
                    Login_90DI      = SessionManager_90DI.Instancia_90DI.userActual_90DI.NombreUsuario_90DI,
                    Fecha_90DI      = DateTime.Now,
                    Hora_90DI       = DateTime.Now.TimeOfDay,
                    Modulo_90DI     = Modulos_90DI.Familias,
                    Evento_90DI     = $"Modificación familia ID {familia.IdFamilia_90DI}: {familia.Nombre_90DI}",
                    Criticidad_90DI = 1
                });
            }
            return result;
        }

        public bool DeleteFamilia_90DI(int idFamilia, string nombreFamilia)
        {
            if (FamiliaEstaEnRol_90DI(idFamilia)) return false;

            var familia = _dal.GetFamiliaCompleta_90DI(idFamilia);
            bool tienePatentes    = familia?.Patentes_90DI.Count > 0;
            bool tieneSubFamilias = familia?.SubFamilias_90DI.Count > 0;

            var result = EjecutarABMYRegistrarPosibleProblemaIntegridad_90DI(() => _dal.DeleteFamilia_90DI(idFamilia, tienePatentes, tieneSubFamilias), Modulos_90DI.Familias);
            if (result)
            {
                _bitacora.CreateLogEvent_90DI(new Event_90DI
                {
                    Login_90DI      = SessionManager_90DI.Instancia_90DI.userActual_90DI.NombreUsuario_90DI,
                    Fecha_90DI      = DateTime.Now,
                    Hora_90DI       = DateTime.Now.TimeOfDay,
                    Modulo_90DI     = Modulos_90DI.Familias,
                    Evento_90DI     = $"Baja familia ID {idFamilia}: {nombreFamilia}",
                    Criticidad_90DI = 2
                });
            }
            return result;
        }

        private bool EjecutarABMYRegistrarPosibleProblemaIntegridad_90DI(Func<bool> abm, string modulo) =>
            _integridad.EjecutarABMYRegistrarPosibleProblemaIntegridad_90DI(abm, modulo);
    }
}
