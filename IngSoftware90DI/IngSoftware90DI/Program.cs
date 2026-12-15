using NLog;
using Services_90DI;
using Services_90DI.entities;

namespace UI_90DI
{
    internal static class Program
    {
        /// <summary>
        ///  The main entry point for the application.
        /// </summary>
        [STAThread]
        static void Main()
        {
            // Clave AES-256 (32 bytes en Base64) para el cifrado reversible. Por ahora no la usa
            // ninguna entidad, queda para las de negocio.
            SecurityService_90DI.Initialize_90DI("K2bD5gH8jL1nP4rT7vY0zA3cF6iM9qS+uWxEeGhJoQr=");

            // Un ABM rechazado por el DV puede salir de cualquier pantalla de alta, baja o
            // modificación: se avisa acá una sola vez en lugar de agregar un catch en cada form.
            Application.SetUnhandledExceptionMode(UnhandledExceptionMode.CatchException);
            Application.ThreadException += (_, e) => MostrarError(e.Exception);

            // To customize application configuration such as set high DPI settings or default font,
            // see https://aka.ms/applicationconfiguration.
            ApplicationConfiguration.Initialize();
            Application.Run(new FrmLogin_90DI());
        }

        private static void MostrarError(Exception ex)
        {
            if (ex is FilaAdulteradaException_90DI rechazo)
            {
                MessageBox.Show(rechazo.Message, FilaAdulteradaException_90DI.Titulo,
                                MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }

            LogManager.GetCurrentClassLogger().Error(ex, "Error no controlado en la UI");
            MessageBox.Show("Error inesperado: " + ex.Message, "Error", MessageBoxButtons.OK, MessageBoxIcon.Error);
        }
    }
}
