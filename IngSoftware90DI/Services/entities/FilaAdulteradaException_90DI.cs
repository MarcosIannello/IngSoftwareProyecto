namespace Services_90DI.entities
{
    // Un ABM quiso tocar una fila cuyo ValorDV_90DI no coincide con sus datos: alguien la
    // modificó fuera del sistema. El ABM se cancela entero (rollback) para no convalidarla.
    // El mensaje es genérico a propósito: tabla y fila quedan en la bitácora para el admin.
    public class FilaAdulteradaException_90DI : InvalidOperationException
    {
        private const string MensajePorDefecto =
            "No se pudo guardar el cambio: se detectó un problema de integridad en los datos.\n\n" +
            "Por favor, comuníquese con un administrador.";

        public string Tabla_90DI { get; }
        public string Fila_90DI  { get; }

        public FilaAdulteradaException_90DI(string tabla, string fila, Exception? inner = null)
            : base(Mensaje(), inner)
        {
            Tabla_90DI = tabla;
            Fila_90DI  = fila;
        }

        public static string Titulo => Traducir("dv_msg_abm_rechazado_title", "Integridad");

        private static string Mensaje() => Traducir("dv_msg_abm_rechazado", MensajePorDefecto);

        // Antes de cargar un idioma, T_90DI devuelve "[clave]"
        private static string Traducir(string clave, string porDefecto)
        {
            var texto = LanguageManager_90DI.T_90DI(clave);
            return texto.StartsWith('[') ? porDefecto : texto;
        }
    }
}
