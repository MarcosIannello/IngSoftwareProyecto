using BLL_90DI;
using Services_90DI;

namespace UI_90DI
{
    // Pantalla de backup para el admin. Hay un solo archivo de backup: se puede hacer
    // uno nuevo (pisa el anterior) o restaurar el último. Mostramos la fecha del último
    // para que se sepa a qué momento vuelve la base si restaura.
    public partial class FrmBackup_90DI : Form, IObserver_90DI
    {
        private readonly BackupBLL_90DI _backup = new BackupBLL_90DI();

        // Formato de la fecha del último backup en pantalla.
        private const string FormatoFecha = "dd/MM/yyyy HH:mm:ss";

        public FrmBackup_90DI()
        {
            InitializeComponent();

            AplicarTraducciones();
            RefrescarUltimoBackup();

            LanguageManager_90DI.Current_90DI.AddObserver_90DI(this);
            var t = LanguageManager_90DI.Current_90DI.TraduccionesActuales_90DI;
            if (t.Count > 0) UpdateLanguage_90DI(t);
        }

        private void AplicarTraducciones()
        {
            Text = LanguageManager_90DI.T_90DI("backup_form_titulo");
            lblUltimoTitulo.Text = LanguageManager_90DI.T_90DI("backup_lbl_ultimo");
            lblInfo.Text = LanguageManager_90DI.T_90DI("backup_lbl_info");
            btnGenerar.Text = LanguageManager_90DI.T_90DI("backup_btn_generar");
            btnAplicar.Text = LanguageManager_90DI.T_90DI("backup_btn_aplicar");
            btnCerrar.Text = LanguageManager_90DI.T_90DI("backup_btn_cerrar");
        }

        // Busca la fecha del último backup y la muestra. Si no hay ninguno lo avisa
        // y deshabilita restaurar.
        private void RefrescarUltimoBackup()
        {
            DateTime? fecha = _backup.ObtenerFechaUltimoBackup_90DI();

            if (fecha.HasValue)
            {
                lblUltimoFecha.Text = fecha.Value.ToString(FormatoFecha);
                btnAplicar.Enabled = true;
            }
            else
            {
                lblUltimoFecha.Text = LanguageManager_90DI.T_90DI("backup_lbl_sin_backup");
                btnAplicar.Enabled = false;
            }
        }

        // Opción 1: hacer un backup nuevo.
        private void BtnGenerar_Click(object sender, EventArgs e)
        {
            var confirmar = MessageBox.Show(
                LanguageManager_90DI.T_90DI("menu_backup_confirm"),
                LanguageManager_90DI.T_90DI("backup_form_titulo"),
                MessageBoxButtons.YesNo,
                MessageBoxIcon.Question);

            if (confirmar != DialogResult.Yes)
                return;

            EjecutarConEspera(() =>
            {
                bool ok = _backup.GenerarBackup_90DI();

                MessageBox.Show(
                    LanguageManager_90DI.T_90DI(ok ? "menu_backup_ok" : "menu_backup_error"),
                    LanguageManager_90DI.T_90DI("backup_form_titulo"),
                    MessageBoxButtons.OK,
                    ok ? MessageBoxIcon.Information : MessageBoxIcon.Error);

                if (ok) RefrescarUltimoBackup();
            });
        }

        // Opción 2: restaurar el último backup. En la confirmación mostramos la fecha
        // así queda claro a qué momento vuelve la base.
        private void BtnAplicar_Click(object sender, EventArgs e)
        {
            DateTime? fecha = _backup.ObtenerFechaUltimoBackup_90DI();
            if (!fecha.HasValue)
            {
                MessageBox.Show(
                    LanguageManager_90DI.T_90DI("backup_restore_sin_backup"),
                    LanguageManager_90DI.T_90DI("backup_form_titulo"),
                    MessageBoxButtons.OK, MessageBoxIcon.Warning);
                RefrescarUltimoBackup();
                return;
            }

            var mensaje = string.Format(
                LanguageManager_90DI.T_90DI("backup_restore_confirm"),
                fecha.Value.ToString(FormatoFecha));

            var confirmar = MessageBox.Show(
                mensaje,
                LanguageManager_90DI.T_90DI("backup_form_titulo"),
                MessageBoxButtons.YesNo,
                MessageBoxIcon.Warning);

            if (confirmar != DialogResult.Yes)
                return;

            EjecutarConEspera(() =>
            {
                bool ok = _backup.RestaurarBackup_90DI();

                MessageBox.Show(
                    LanguageManager_90DI.T_90DI(ok ? "backup_restore_ok" : "backup_restore_error"),
                    LanguageManager_90DI.T_90DI("backup_form_titulo"),
                    MessageBoxButtons.OK,
                    ok ? MessageBoxIcon.Information : MessageBoxIcon.Error);

                RefrescarUltimoBackup();
            });
        }

        private void BtnCerrar_Click(object sender, EventArgs e)
        {
            Close();
        }

        // Corre el backup/restore con el cursor de espera y los botones deshabilitados,
        // para que no se pueda disparar otro mientras SQL está trabajando.
        private void EjecutarConEspera(Action accion)
        {
            btnGenerar.Enabled = false;
            btnAplicar.Enabled = false;
            var cursorAnterior = Cursor.Current;
            Cursor.Current = Cursors.WaitCursor;
            try
            {
                accion();
            }
            catch (Exception ex)
            {
                MessageBox.Show(ex.Message, LanguageManager_90DI.T_90DI("backup_form_titulo"),
                    MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
            finally
            {
                Cursor.Current = cursorAnterior;
                btnGenerar.Enabled = true;
                // btnAplicar lo vuelve a habilitar RefrescarUltimoBackup, si hay backup.
                RefrescarUltimoBackup();
            }
        }

        public void UpdateLanguage_90DI(Dictionary<string, string> traducciones)
        {
            if (traducciones.TryGetValue("backup_form_titulo", out var v)) Text = v;
            if (traducciones.TryGetValue("backup_lbl_ultimo", out v)) lblUltimoTitulo.Text = v;
            if (traducciones.TryGetValue("backup_lbl_info", out v)) lblInfo.Text = v;
            if (traducciones.TryGetValue("backup_btn_generar", out v)) btnGenerar.Text = v;
            if (traducciones.TryGetValue("backup_btn_aplicar", out v)) btnAplicar.Text = v;
            if (traducciones.TryGetValue("backup_btn_cerrar", out v)) btnCerrar.Text = v;

            // La fecha puede estar mostrando "sin backup" en el idioma anterior, así que la refrescamos.
            RefrescarUltimoBackup();
        }

        protected override void OnLoad(EventArgs e)
        {
            LayoutHelper_90DI.AjustarAPantalla_90DI(this);
            base.OnLoad(e);
        }

        protected override void OnFormClosed(FormClosedEventArgs e)
        {
            LanguageManager_90DI.Current_90DI.Unsubscribe_90DI(this);
            base.OnFormClosed(e);
        }
    }
}
