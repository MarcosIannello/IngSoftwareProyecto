using System.Data;
using System.Globalization;
using Microsoft.Data.SqlClient;

namespace DAL
{
    // Transacción de un ABM sobre tablas protegidas por el DV. La abre y la confirma
    // IntegridadDAL_90DI.EjecutarABMConDV_90DI; el ABM la usa para crear sus comandos y para
    // avisar qué filas va a tocar:
    //   VerificarFilasAModificar_90DI(...)  antes de modificar o borrar: compara esas filas con su ValorDV_90DI.
    //   RegistrarFilasInsertadas_90DI(...)  filas que el ABM acaba de insertar: no hay nada que verificar.
    // Al final, RecalcularDVYActualizarMaestra_90DI recalcula el ValorDV de todas esas filas y ajusta
    // el total en la maestra, dentro de la misma transacción que el ABM.
    public sealed class TransaccionDV_90DI
    {
        private readonly SqlConnection  _con;
        private readonly SqlTransaction _tx;

        // Filas a las que hay que recalcularles el ValorDV al final (sin repetir)
        private readonly List<(string Tabla, string Columna, string Valor)> _filasARecalcular = new();
        // Cuánto cambia el total de cada tabla en la maestra: suma de ValorDV y cantidad de filas
        private readonly Dictionary<string, (decimal Suma, int Filas)> _diferenciaMaestra = new(StringComparer.OrdinalIgnoreCase);

        internal TransaccionDV_90DI(SqlConnection con, SqlTransaction tx)
        {
            _con = con;
            _tx  = tx;
        }

        public SqlCommand CrearComando_90DI(string sql)
        {
            var cmd = _con.CreateCommand();
            cmd.Transaction = _tx;
            cmd.CommandText = sql;
            return cmd;
        }

        // Antes de modificar o borrar. Compara las filas donde [columna] = valor con su ValorDV_90DI:
        // si alguna no coincide la modificaron a mano, el SP tira el error 50010 y se cancela todo el ABM.
        // Si coinciden, les pone ValorDV en NULL y descuenta su valor del total de la maestra.
        public void VerificarFilasAModificar_90DI(string tabla, string columna, object valor)
        {
            var texto = ValorComoTexto(valor);
            var (sumaVieja, filas) = EjecutarSPDeFilas("sp_DV_Abrir_" + tabla, columna, texto);
            AcumularDiferenciaMaestra(tabla, -sumaVieja, -filas);
            AgregarFilasARecalcular(tabla, columna, texto);
        }

        // Después de un INSERT: las filas nuevas solo se anotan para calcularles el ValorDV al final.
        public void RegistrarFilasInsertadas_90DI(string tabla, string columna, object valor) =>
            AgregarFilasARecalcular(tabla, columna, ValorComoTexto(valor));

        // Al terminar el ABM: calcula el ValorDV de las filas verificadas o insertadas y
        // ajusta la maestra con la diferencia (total - valores viejos + valores nuevos).
        internal void RecalcularDVYActualizarMaestra_90DI()
        {
            foreach (var (tabla, columna, valor) in _filasARecalcular)
            {
                var (sumaNueva, filas) = EjecutarSPDeFilas("sp_DV_Cerrar_" + tabla, columna, valor);
                AcumularDiferenciaMaestra(tabla, sumaNueva, filas);
            }

            foreach (var (tabla, dif) in _diferenciaMaestra)
            {
                if (dif.Suma == 0 && dif.Filas == 0) continue;

                using var cmd = CrearComando_90DI("dbo.sp_DV_ActualizarMaestro_90DI");
                cmd.CommandType = CommandType.StoredProcedure;
                cmd.Parameters.Add("@NombreTabla", SqlDbType.NVarChar, 100).Value = tabla;
                cmd.Parameters.Add(ParametroDecimal38("@Delta", dif.Suma));
                cmd.Parameters.Add("@DeltaFilas", SqlDbType.Int).Value = dif.Filas;
                cmd.ExecuteNonQuery();
            }
        }

        // Ejecuta sp_DV_Abrir_<Tabla> o sp_DV_Cerrar_<Tabla>; devuelve la suma de ValorDV y la cantidad de filas.
        private (decimal Suma, int Filas) EjecutarSPDeFilas(string sp, string columna, string valor)
        {
            using var cmd = CrearComando_90DI("dbo." + sp);
            cmd.CommandType = CommandType.StoredProcedure;
            cmd.Parameters.Add("@Columna", SqlDbType.NVarChar, 128).Value = columna;
            cmd.Parameters.Add("@Valor",   SqlDbType.NVarChar, 400).Value = valor;
            var suma  = cmd.Parameters.Add(ParametroDecimal38("@Suma", 0m));
            var filas = cmd.Parameters.Add("@Filas", SqlDbType.Int);
            suma.Direction  = ParameterDirection.Output;
            filas.Direction = ParameterDirection.Output;

            cmd.ExecuteNonQuery();
            return (Convert.ToDecimal(suma.Value), Convert.ToInt32(filas.Value));
        }

        private void AgregarFilasARecalcular(string tabla, string columna, string valor)
        {
            if (!_filasARecalcular.Contains((tabla, columna, valor)))
                _filasARecalcular.Add((tabla, columna, valor));
        }

        private void AcumularDiferenciaMaestra(string tabla, decimal suma, int filas)
        {
            _diferenciaMaestra.TryGetValue(tabla, out var actual);
            _diferenciaMaestra[tabla] = (actual.Suma + suma, actual.Filas + filas);
        }

        private static SqlParameter ParametroDecimal38(string nombre, decimal valor) =>
            new(nombre, SqlDbType.Decimal) { Precision = 38, Scale = 0, Value = valor };

        private static string ValorComoTexto(object valor) =>
            Convert.ToString(valor, CultureInfo.InvariantCulture) ?? "";
    }
}
