using System.Data;
using System.Globalization;
using Microsoft.Data.SqlClient;

namespace DAL
{
    // Transacción de un ABM sobre tablas protegidas por el DV. La abre y la cierra
    // IntegridadDAL_90DI.EjecutarConDV_90DI; el ABM la usa para crear sus comandos y para
    // avisar qué filas va a tocar:
    //   Abrir(...)  antes de modificar o borrar: verifica esas filas contra su ValorDV_90DI.
    //   Nuevas(...) filas que el ABM acaba de insertar (id nuevo): no hay nada que verificar.
    // Al final se recalcula el ValorDV de todas esas filas y se ajusta el total en la maestra,
    // todo dentro de la misma transacción que el ABM.
    public sealed class TransaccionDV_90DI
    {
        private readonly SqlConnection  _con;
        private readonly SqlTransaction _tx;

        // Alcances a recalcular al final (sin repetir) y diferencia acumulada por tabla
        private readonly List<(string Tabla, string Columna, string Valor)> _alcances = new();
        private readonly Dictionary<string, (decimal Suma, int Filas)> _diferencia = new(StringComparer.OrdinalIgnoreCase);

        internal TransaccionDV_90DI(SqlConnection con, SqlTransaction tx)
        {
            _con = con;
            _tx  = tx;
        }

        public SqlCommand Comando(string sql)
        {
            var cmd = _con.CreateCommand();
            cmd.Transaction = _tx;
            cmd.CommandText = sql;
            return cmd;
        }

        // Verifica que las filas donde [columna] = valor coincidan con su ValorDV_90DI y descuenta
        // su valor del total. Si alguna no coincide la modificaron a mano: el SP tira el error 50010
        // y EjecutarConDV_90DI cancela todo el ABM.
        public void Abrir(string tabla, string columna, object valor)
        {
            var texto = Texto(valor);
            var (suma, filas) = EjecutarSP("sp_DV_Abrir_" + tabla, columna, texto);
            Acumular(tabla, -suma, -filas);
            Registrar(tabla, columna, texto);
        }

        public void Nuevas(string tabla, string columna, object valor) =>
            Registrar(tabla, columna, Texto(valor));

        // Calcula el ValorDV de las filas abiertas o nuevas y actualiza la maestra.
        internal void Cerrar()
        {
            foreach (var (tabla, columna, valor) in _alcances)
            {
                var (suma, filas) = EjecutarSP("sp_DV_Cerrar_" + tabla, columna, valor);
                Acumular(tabla, suma, filas);
            }

            foreach (var (tabla, dif) in _diferencia)
            {
                if (dif.Suma == 0 && dif.Filas == 0) continue;

                using var cmd = Comando("dbo.sp_DV_ActualizarMaestro_90DI");
                cmd.CommandType = CommandType.StoredProcedure;
                cmd.Parameters.Add("@NombreTabla", SqlDbType.NVarChar, 100).Value = tabla;
                cmd.Parameters.Add(Decimal38("@Delta", dif.Suma));
                cmd.Parameters.Add("@DeltaFilas", SqlDbType.Int).Value = dif.Filas;
                cmd.ExecuteNonQuery();
            }
        }

        private (decimal Suma, int Filas) EjecutarSP(string sp, string columna, string valor)
        {
            using var cmd = Comando("dbo." + sp);
            cmd.CommandType = CommandType.StoredProcedure;
            cmd.Parameters.Add("@Columna", SqlDbType.NVarChar, 128).Value = columna;
            cmd.Parameters.Add("@Valor",   SqlDbType.NVarChar, 400).Value = valor;
            var suma  = cmd.Parameters.Add(Decimal38("@Suma", 0m));
            var filas = cmd.Parameters.Add("@Filas", SqlDbType.Int);
            suma.Direction  = ParameterDirection.Output;
            filas.Direction = ParameterDirection.Output;

            cmd.ExecuteNonQuery();
            return (Convert.ToDecimal(suma.Value), Convert.ToInt32(filas.Value));
        }

        private void Registrar(string tabla, string columna, string valor)
        {
            if (!_alcances.Contains((tabla, columna, valor)))
                _alcances.Add((tabla, columna, valor));
        }

        private void Acumular(string tabla, decimal suma, int filas)
        {
            _diferencia.TryGetValue(tabla, out var actual);
            _diferencia[tabla] = (actual.Suma + suma, actual.Filas + filas);
        }

        private static SqlParameter Decimal38(string nombre, decimal valor) =>
            new(nombre, SqlDbType.Decimal) { Precision = 38, Scale = 0, Value = valor };

        private static string Texto(object valor) =>
            Convert.ToString(valor, CultureInfo.InvariantCulture) ?? "";
    }
}
