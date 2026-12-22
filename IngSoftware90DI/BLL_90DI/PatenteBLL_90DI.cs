using DAL;
using Services_90DI.entities;

namespace BLL
{
    public class PatenteBLL_90DI
    {
        private readonly PatenteDAL_90DI _dal = new PatenteDAL_90DI();
        private readonly RolBLL_90DI _rolBLL = new RolBLL_90DI();
        private readonly FamiliaBLL_90DI _familiaBLL = new FamiliaBLL_90DI();

        public List<Patente_90DI> GetAllPatentes_90DI()
        {
            return _dal.GetAllPatentes_90DI();
        }

        // Devuelve los nombres de todas las patentes del rol: las que tiene asignadas directo
        // más las que hereda de sus familias (y subfamilias). Ignora mayúsculas porque después
        // se compara contra los Tag del menú.
        public HashSet<string> GetPatentesEfectivas_90DI(int idRol)
        {
            var patentes = new HashSet<string>(StringComparer.OrdinalIgnoreCase);

            var rol = _rolBLL.GetRolCompleto_90DI(idRol);
            if (rol == null) return patentes;

            // Las que tiene asignadas directo
            foreach (var p in rol.Patentes_90DI)
                patentes.Add(p.Nombre_90DI.Trim());

            // Las que vienen de cada familia
            var visitadas = new HashSet<int>();
            foreach (var f in rol.Familias_90DI)
                AgregarPatentesFamilia_90DI(f.IdFamilia_90DI, patentes, visitadas);

            return patentes;
        }

        // Agrega las patentes de la familia y sigue bajando por las subfamilias.
        // 'visitadas' está por si alguna vez quedan familias en ciclo, para no entrar en loop.
        private void AgregarPatentesFamilia_90DI(int idFamilia, HashSet<string> patentes, HashSet<int> visitadas)
        {
            if (!visitadas.Add(idFamilia)) return;

            var familia = _familiaBLL.GetFamiliaCompleta_90DI(idFamilia);
            if (familia == null) return;

            foreach (var p in familia.Patentes_90DI)
                patentes.Add(p.Nombre_90DI.Trim());

            foreach (var sub in familia.SubFamilias_90DI)
                AgregarPatentesFamilia_90DI(sub.IdFamilia_90DI, patentes, visitadas);
        }
    }
}
