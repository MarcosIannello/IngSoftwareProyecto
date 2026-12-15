using BLL_90DI;
using Capital_;
using Service_90DI;
using Services_90DI;
using Services_90DI.constantes;
using Services_90DI.entities;

namespace UI_90DI
{
    // Qué hace la UI cuando un ABM se rechaza porque encontró una fila adulterada.
    // Es la misma regla que el login:
    //   Admin          → aviso y pantalla de integridad, para que vea la fila y decida si repara.
    //   Usuario común  → aviso genérico y se cierra la sesión.
    public static class IntegridadRotaUI_90DI
    {
        public static void Manejar_90DI(FilaAdulteradaException_90DI rechazo)
        {
            var sesion = SessionManager_90DI.Instancia_90DI;

            // Todavía no hay sesión (por ejemplo, el bloqueo por intentos fallidos en el login)
            if (!sesion.SesionActiva_90DI)
            {
                Avisar(rechazo.Message);
                return;
            }

            if (sesion.TienePatente_90DI(Patentes_90DI.AdminRoles))
            {
                Avisar(Texto("dv_msg_abm_rechazado_admin",
                    "No se pudo guardar el cambio: se detectó un problema de integridad en los datos.\n\n" +
                    "A continuación se abre la pantalla de integridad."));
                DespuesDelEvento(() =>
                {
                    var resultado = new FrmAdminIntegridad_90DI(new IntegridadBLL_90DI().VerificarTodasLasTablas_90DI()).ShowDialog();
                    // Si no reparó (Cancelar o X), mismo criterio que el login: no sigue trabajando.
                    if (resultado != DialogResult.OK)
                        SesionUI_90DI.Logout_90DI(new UsersBLL_90DI());
                });
            }
            else
            {
                Avisar(rechazo.Message + "\n\n" + Texto("dv_msg_sesion_cerrada", "La sesión se va a cerrar."));
                DespuesDelEvento(() => SesionUI_90DI.Logout_90DI(new UsersBLL_90DI()));
            }
        }

        // Se ejecuta cuando termina el evento que falló: así no se cierra un form
        // mientras su propio código todavía está corriendo.
        private static void DespuesDelEvento(Action accion)
        {
            var contexto = SynchronizationContext.Current;
            if (contexto != null) contexto.Post(_ => accion(), null);
            else accion();
        }

        private static void Avisar(string mensaje) =>
            MessageBox.Show(mensaje, FilaAdulteradaException_90DI.Titulo, MessageBoxButtons.OK, MessageBoxIcon.Warning);

        // Antes de cargar un idioma, T_90DI devuelve "[clave]"
        private static string Texto(string clave, string porDefecto)
        {
            var texto = LanguageManager_90DI.T_90DI(clave);
            return texto.StartsWith('[') ? porDefecto : texto;
        }
    }
}
