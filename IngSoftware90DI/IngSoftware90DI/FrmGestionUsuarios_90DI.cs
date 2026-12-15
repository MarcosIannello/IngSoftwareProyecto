using BLL;
using BLL_90DI;
using DAL;
using Service_90DI;
using Services_90DI;
using Services_90DI.entities;
using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Data;
using System.Drawing;
using System.Text;
using System.Text.RegularExpressions;
using System.Windows.Forms;

namespace UI_90DI
{
    public partial class FrmGestionUsuarios : Form, IObserver_90DI
    {
        UsersBLL_90DI _users      = new UsersBLL_90DI();
        BitacoraBLL_90DI _bitacora   = new BitacoraBLL_90DI();
        RolBLL_90DI _rolesBLL         = new RolBLL_90DI();
        List<User_90DI> usersList     = new List<User_90DI>();
        List<Rol_90DI> rolesList      = new List<Rol_90DI>();
        User_90DI newUser             = new User_90DI();
        private readonly FrmMenu_90DI _menu;

      

        private string _modoKey = "users_mode_consulta";

        User_90DI? temp;
        private readonly RadioButton rdbBlocked = new RadioButton();
        private readonly Button btnBuscar = new Button();
        private string _ultimoDniValido = "";
        private bool _restaurandoDni;
        private string? _mensajeKey;
        private bool _lecturaFallida;
        bool createMode = false;
        bool editMode = false;
        bool viewMode = true;
        bool unblockMode = false;
        bool activateMode = false;

        public FrmGestionUsuarios(FrmMenu_90DI menu)
        {
            _menu = menu;
            InitializeComponent();

            // La grilla es solo lectura
            dataGridUsers.ReadOnly              = true;
            dataGridUsers.AllowUserToAddRows    = false;
            dataGridUsers.AllowUserToDeleteRows = false;
            dataGridUsers.SelectionMode         = DataGridViewSelectionMode.CellSelect;
            dataGridUsers.MultiSelect           = false;
            // Para poder copiar una celda con Ctrl+C
            dataGridUsers.ClipboardCopyMode     = DataGridViewClipboardCopyMode.EnableWithoutHeaderText;

            txtDni.MaxLength = 10;
            txtDni.KeyPress += txtDni_KeyPress;
            txtDni.TextChanged += ValidarDniIngresado;
            chkBlock.AutoCheck = false;
            chkActiveUSer.AutoCheck = false;
            rdbBlocked.AutoSize = true;
            // Con el mismo paso que hay entre los otros radios: medido en px ya escalados, así no se
            // pisan a otra escala de DPI (un número fijo sí).
            rdbBlocked.Location = new Point(rdbActive.Left - (rdbTodos.Left - rdbActive.Left), rdbActive.Top);
            rdbBlocked.CheckedChanged += (_, _) => { if (rdbBlocked.Checked) AplicarFiltroGrid(); };
            Controls.Add(rdbBlocked);
            btnBuscar.Location = new Point(btnAplicar.Left - (btnCancelar.Left - btnAplicar.Left), btnAplicar.Top);
            btnBuscar.Size = btnAplicar.Size;
            btnBuscar.Click += (_, _) => { if (viewMode) searchByQuery(); };
            Controls.Add(btnBuscar);
            txtActiveMode.Multiline = true;
            txtActiveMode.ScrollBars = ScrollBars.Vertical;
            txtActiveMode.Height = 80;

            GetUsers();
            try { LoadRoles(); }
            catch (Exception ex) { MostrarError(ex); }
            EnableQueryFields();
            CleanForm();
            rdbActive.Checked = true;
            SetActionButtons(true);
            btnCancelar.Enabled = false;
            btnAplicar.Enabled = false;
            ActualizarMensaje();

            LanguageManager_90DI.Current_90DI.AddObserver_90DI(this);
            var t = LanguageManager_90DI.Current_90DI.TraduccionesActuales_90DI;
            if (t.Count > 0) UpdateLanguage_90DI(t);
        }

        public void UpdateLanguage_90DI(Dictionary<string, string> traducciones)
        {
            if (traducciones.TryGetValue("users_form_titulo", out var tituloVentana)) Text = tituloVentana;
            rdbBlocked.Text = LanguageManager_90DI.T_90DI("users_rdb_bloqueados");
            btnBuscar.Text = LanguageManager_90DI.T_90DI("users_btn_buscar");
            if (traducciones.TryGetValue("users_title",          out var v)) label1.Text          = v;
            if (traducciones.TryGetValue("users_btn_crear",      out v))     btnCrear.Text         = v;
            if (traducciones.TryGetValue("users_btn_desbloquear",out v))     btnDesbloquear.Text   = v;
            if (traducciones.TryGetValue("users_btn_modificar",  out v))     btnModificar.Text     = v;
            if (traducciones.TryGetValue("users_btn_activar",    out v))     btnActive.Text        = v;
            if (traducciones.TryGetValue("users_btn_aplicar",    out v))     btnAplicar.Text       = v;
            if (traducciones.TryGetValue("users_btn_cancelar",   out v))     btnCancelar.Text      = v;
            if (traducciones.TryGetValue("users_btn_salir",      out v))     button1.Text          = v;
            if (traducciones.TryGetValue("users_lbl_dni",        out v))     label2.Text           = v;
            if (traducciones.TryGetValue("users_lbl_apellido",   out v))     label3.Text           = v;
            if (traducciones.TryGetValue("users_lbl_email",      out v))     label4.Text           = v;
            if (traducciones.TryGetValue("users_lbl_nombre",     out v))     label5.Text           = v;
            if (traducciones.TryGetValue("users_lbl_login",      out v))     label6.Text           = v;
            if (traducciones.TryGetValue("users_lbl_rol",        out v))     label7.Text           = v;
            if (traducciones.TryGetValue("users_lbl_bloqueado",  out v))     label9.Text           = v;
            if (traducciones.TryGetValue("users_lbl_activo",     out v))     label8.Text           = v;
            if (traducciones.TryGetValue("users_lbl_modo",       out v))     label10.Text          = v;
            if (traducciones.TryGetValue("users_chk_block",      out v))     chkBlock.Text         = v;
            if (traducciones.TryGetValue("users_chk_activo",     out v))     chkActiveUSer.Text    = v;
            if (traducciones.TryGetValue("users_rdb_activos",    out v))     rdbActive.Text        = v;
            if (traducciones.TryGetValue("users_rdb_todos",      out v))     rdbTodos.Text         = v;
            if (traducciones.TryGetValue("users_lbl_cant",       out v))     lblCantUsers.Text     = v + (usersList?.Count ?? 0);
            ActualizarMensaje();
        }

        protected override void OnFormClosed(FormClosedEventArgs e)
        {
            LanguageManager_90DI.Current_90DI.Unsubscribe_90DI(this);
            base.OnFormClosed(e);
        }

        private void FrmGestionUsuarios_90DI_Load(object sender, EventArgs e)
        {
            UI_90DI.LayoutHelper_90DI.AjustarAPantalla_90DI(this);
        }
        private void radioButton1_CheckedChanged(object sender, EventArgs e) { }
        private void textBox4_TextChanged(object sender, EventArgs e) { }

        // Estado de los botones

        private void SetActionButtons(bool enabled)
        {
            btnCrear.Enabled = enabled;
            btnModificar.Enabled = enabled && temp != null;
            btnDesbloquear.Enabled = enabled && temp?.Bloqueo_90DI == true;
            btnActive.Enabled = enabled && temp != null;
            button1.Enabled = enabled;
        }

        private void GoToConsultaMode()
        {
            SetMode();
            temp = null;
            _mensajeKey = null;
            EnableQueryFields();
            CleanForm();
            btnCancelar.Enabled = false;
            btnAplicar.Enabled = false;
            SetActionButtons(true);
            rdbActive.Checked = true;
            AplicarFiltroGrid();
            _modoKey = "users_mode_consulta";
            ActualizarMensaje();
        }

        // Modos de pantalla

        private void SetMode(bool create = false, bool edit = false, bool unblock = false, bool activate = false)
        {
            createMode = create;
            editMode = edit;
            unblockMode = unblock;
            activateMode = activate;
            viewMode = !create && !edit && !unblock && !activate;
            dataGridUsers.Enabled = viewMode;
            rdbActive.Enabled = rdbTodos.Enabled = rdbBlocked.Enabled = viewMode;
            btnBuscar.Enabled = viewMode;
            btnAplicar.Enabled = !viewMode;
            txtLogin.ReadOnly = !viewMode; // se escribe solo para buscar; al crear se genera
            _mensajeKey = null;
        }

        // Qué campos se pueden editar

        public void BlockForm()
        {
            txtApellido.Enabled   = false;
            txtDni.Enabled        = false;
            txtEmail.Enabled      = false;
            txtLogin.Enabled      = false;
            txtNombre.Enabled     = false;
            cmbRolActual.Enabled  = false;
            chkActiveUSer.Enabled = false;
            chkBlock.Enabled      = false;
        }

        public void EnableQueryFields()
        {
            txtApellido.Enabled   = true;
            txtDni.Enabled        = true;
            txtEmail.Enabled      = true;
            txtLogin.Enabled      = true;
            txtNombre.Enabled     = true;
            cmbRolActual.Enabled  = false; // en consulta no se cambia el rol
            chkActiveUSer.Enabled = false;
            chkBlock.Enabled      = false;
        }

        public void UnblockForm()
        {
            txtApellido.Enabled   = true;
            txtDni.Enabled        = true;
            txtEmail.Enabled      = true;
            txtLogin.Enabled      = true;
            txtNombre.Enabled     = true;
            cmbRolActual.Enabled  = true;
            chkActiveUSer.Enabled = false;
            chkBlock.Enabled      = false;
        }

        public void CleanForm()
        {
            txtApellido.Text      = "";
            txtDni.Text           = "";
            txtEmail.Text         = "";
            txtLogin.Text         = "";
            txtNombre.Text        = "";
            cmbRolActual.SelectedIndex = rolesList.Count > 0 ? 0 : -1;
            chkActiveUSer.Checked = false;
            chkBlock.Checked      = false;
        }

        // Validaciones

        private bool ValidateForm(int excluirId = 0)
        {
            if (string.IsNullOrWhiteSpace(txtDni.Text) || string.IsNullOrWhiteSpace(txtApellido.Text) ||
                string.IsNullOrWhiteSpace(txtNombre.Text) || string.IsNullOrWhiteSpace(txtEmail.Text))
                return ErrorValidacion("users_msg_required");
            if (!Regex.IsMatch(txtDni.Text, @"^[0-9]{1,10}$"))
                return ErrorValidacion("users_msg_val_dni_numbers", txtDni);
            if (!Regex.IsMatch(txtEmail.Text.Trim(), @"^[^@\s]+@[^@\s]+\.[^@\s]+$"))
                return ErrorValidacion("users_msg_val_email", txtEmail);
            if (cmbRolActual.SelectedItem is not Rol_90DI rol || rol.IdRol_90DI <= 0)
                return ErrorValidacion("users_msg_role", cmbRolActual);
            if (string.IsNullOrWhiteSpace(txtLogin.Text) || txtLogin.Text.Length > 100)
                return ErrorValidacion("users_msg_login_length", txtNombre);
            return true;
        }

        private void txtDni_KeyPress(object? sender, KeyPressEventArgs e)
        {
            if (!char.IsControl(e.KeyChar) && (e.KeyChar < '0' || e.KeyChar > '9'))
                e.Handled = true;
        }

        private void ValidarDniIngresado(object? sender, EventArgs e)
        {
            if (_restaurandoDni) return;
            if (txtDni.Text.All(c => c >= '0' && c <= '9') && txtDni.Text.Length <= 10)
            {
                _ultimoDniValido = txtDni.Text;
                return;
            }
            int posicion = txtDni.SelectionStart;
            _restaurandoDni = true;
            txtDni.Text = _ultimoDniValido;
            txtDni.SelectionStart = Math.Min(posicion, txtDni.TextLength);
            _restaurandoDni = false;
            _mensajeKey = "users_msg_val_dni_numbers";
            ActualizarMensaje();
        }

        private bool ErrorValidacion(string key, Control? control = null)
        {
            MostrarMensaje(key, MessageBoxIcon.Warning);
            control?.Focus();
            return false;
        }

        private void ActualizarMensaje()
        {
            txtActiveMode.Text = LanguageManager_90DI.T_90DI(_modoKey);
            if (_mensajeKey != null)
                txtActiveMode.AppendText(Environment.NewLine + LanguageManager_90DI.T_90DI(_mensajeKey));
        }

        private void MostrarMensaje(string key, MessageBoxIcon icon)
        {
            _mensajeKey = key;
            ActualizarMensaje();
            MessageBox.Show(LanguageManager_90DI.T_90DI(key),
                LanguageManager_90DI.T_90DI("users_title"), MessageBoxButtons.OK, icon);
        }

        private void MostrarError(Exception ex)
        {
            // Fila adulterada fuera del sistema: misma regla que el login (el detalle quedó en la bitácora).
            if (ex is FilaAdulteradaException_90DI rechazo)
            {
                IntegridadRotaUI_90DI.Manejar_90DI(rechazo);
                return;
            }

            NLog.LogManager.GetCurrentClassLogger().Error(ex);
            string key = ex.Message switch
            {
                "USER_DNI_DUPLICATE" => "users_msg_val_dni_dup",
                "USER_LOGIN_DUPLICATE" => "users_msg_login_duplicate",
                "USER_SAVED_INTEGRITY_FAILED" => "users_msg_partial_integrity",
                "USER_SAVED_LOG_FAILED" => "users_msg_partial_log",
                _ => "users_msg_technical_error"
            };
            if (ex is Microsoft.Data.SqlClient.SqlException sql)
                key = sql.Number is 2601 or 2627 ? "users_msg_duplicate" : "users_msg_database_error";
            MostrarMensaje(key, MessageBoxIcon.Error);
        }

        // El login se arma con nombre + apellido, sin repetir (solo al crear)
        private void AutoFillLogin()
        {
            if (!createMode) return;
            txtLogin.Text = UsersBLL_90DI.GenerarLogin_90DI(txtNombre.Text, txtApellido.Text,
                                                           usersList.Select(u => u.NombreUsuario_90DI));
        }

        private void txtNombre_TextChanged(object sender, EventArgs e)   => AutoFillLogin();
        private void txtApellido_TextChanged(object sender, EventArgs e) => AutoFillLogin();

        // Grilla

        public void GetUsers()
        {
            try
            {
                var loaded = _users.GetAllUsers_90DI();
                usersList = loaded;
                _lecturaFallida = false;
                AplicarFiltroGrid();
            }
            catch (Exception ex) { _lecturaFallida = true; MostrarError(ex); }
        }

        // Filtra la grilla según el radio. Lo llamamos a mano porque si rdbActive ya
        // estaba marcado, volver a marcarlo no dispara el evento y se verían todos.
        private void AplicarFiltroGrid()
        {
            temp = null;
            var rows = rdbBlocked.Checked ? usersList.Where(u => u.Bloqueo_90DI).ToList()
                : rdbTodos.Checked ? usersList : usersList.Where(u => u.Activo_90DI).ToList();
            RefreshGrid(rows);
            dataGridUsers.ClearSelection();
            if (viewMode) SetActionButtons(true);
        }

        // Llena el combo de roles (el value es el IdRol)
        private void LoadRoles()
        {   
            cmbRolActual.DropDownStyle = ComboBoxStyle.DropDownList; // solo selección, no se puede escribir
            rolesList = _rolesBLL.GetAllRoles_90DI();
            cmbRolActual.DisplayMember = "Nombre_90DI";
            cmbRolActual.ValueMember   = "IdRol_90DI";
            cmbRolActual.DataSource    = rolesList;
            cmbRolActual.SelectedIndex = rolesList.Count > 0 ? 0 : -1;
        }

        // Devuelve el IdRol seleccionado en el combo, como string
        private string GetSelectedRolId()
        {
            return cmbRolActual.SelectedValue?.ToString() ?? "0";
        }

        private void RefreshGrid(List<User_90DI> list)
        {
            dataGridUsers.DataSource = list;
            if (dataGridUsers.Columns[nameof(User_90DI.Password_90DI)] is DataGridViewColumn passwordColumn)
                passwordColumn.Visible = false;
            lblCantUsers.Text = LanguageManager_90DI.T_90DI("users_lbl_cant") + list.Count;

            // Los inactivos en rojo
            foreach (DataGridViewRow row in dataGridUsers.Rows)
            {
                var user = row.DataBoundItem as User_90DI;
                if (user != null && !user.Activo_90DI)
                    row.DefaultCellStyle.BackColor = Color.LightCoral;
                else
                    row.DefaultCellStyle.BackColor = Color.White;
            }
        }

        private void dataGridUsers_CellClick(object sender, DataGridViewCellEventArgs e)
        {
            if (!viewMode || e.RowIndex < 0 || dataGridUsers.Rows[e.RowIndex].DataBoundItem is not User_90DI user)
                return;
            temp = user;
            CompleteForm(user);
            SetActionButtons(true);
        }

        private void CompleteForm(User_90DI user)
        {
            txtApellido.Text      = user.Apellidos_90DI;
            txtDni.Text           = user.DNI_90DI;
            txtLogin.Text         = user.NombreUsuario_90DI;
            txtNombre.Text        = user.Nombre_90DI;
            // Seleccionamos en el combo el rol del usuario
            if (int.TryParse(user.Rol_90DI, out var idRolUser))
                cmbRolActual.SelectedValue = idRolUser;
            else
                cmbRolActual.SelectedIndex = rolesList.Count > 0 ? 0 : -1;
            txtEmail.Text         = user.Email_90DI;
            chkActiveUSer.Checked = user.Activo_90DI;
            chkBlock.Checked      = user.Bloqueo_90DI;
            btnDesbloquear.Enabled = viewMode && user.Bloqueo_90DI;
        }

        // Radio buttons

        private void rdbActive_CheckedChanged(object sender, EventArgs e)
        {
            if (!rdbActive.Checked) return;
            AplicarFiltroGrid();
        }

        private void rdbTodos_CheckedChanged(object sender, EventArgs e)
        {
            if (!rdbTodos.Checked) return;
            AplicarFiltroGrid();
        }

        // Botones

        private void btnCrear_Click(object sender, EventArgs e)
        {
            SetMode(create: true);
            temp = null;
            dataGridUsers.ClearSelection();
            UnblockForm();
            CleanForm();
            chkActiveUSer.Checked = true;
            chkBlock.Checked = false;
            btnCancelar.Enabled = true;
            SetActionButtons(false);
            _modoKey = "users_mode_crear";
            ActualizarMensaje();
            txtDni.Focus();
        }

        private void btnModificar_Click(object sender, EventArgs e)
        {
            if (temp == null) { MessageBox.Show(LanguageManager_90DI.T_90DI("users_msg_select_first"), LanguageManager_90DI.T_90DI("users_msg_aviso_title"), MessageBoxButtons.OK, MessageBoxIcon.Warning); return; }
            SetMode(edit: true);
            UnblockForm();
            btnCancelar.Enabled = true;
            SetActionButtons(false);
            _modoKey = "users_mode_editar";
            ActualizarMensaje();
        }

        private void btnDesbloquear_Click(object sender, EventArgs e)
        {
            if (temp == null) { MessageBox.Show(LanguageManager_90DI.T_90DI("users_msg_select_first"), LanguageManager_90DI.T_90DI("users_msg_aviso_title"), MessageBoxButtons.OK, MessageBoxIcon.Warning); return; }
            SetMode(unblock: true);
            BlockForm();
            btnCancelar.Enabled = true;
            SetActionButtons(false);
            _modoKey = "users_mode_desbloquear";
            ActualizarMensaje();
        }

        private void btnActive_Click(object sender, EventArgs e)
        {
            if (temp == null) { MessageBox.Show(LanguageManager_90DI.T_90DI("users_msg_select_first"), LanguageManager_90DI.T_90DI("users_msg_aviso_title"), MessageBoxButtons.OK, MessageBoxIcon.Warning); return; }
            SetMode(activate: true);
            BlockForm();
            btnCancelar.Enabled = true;
            SetActionButtons(false);
            _modoKey = "users_mode_activar";
            ActualizarMensaje();
        }

        // Aplicar

        public bool createUser()
        {
            newUser = new User_90DI
            {
                NombreUsuario_90DI = txtLogin.Text.Trim(),
                DNI_90DI = txtDni.Text.Trim(),
                Apellidos_90DI = txtApellido.Text.Trim(),
                Nombre_90DI = txtNombre.Text.Trim(),
                Activo_90DI = true,
                FechaAlta_90DI = DateTime.Now,
                Rol_90DI = GetSelectedRolId(),
                Bloqueo_90DI = false,
                Password_90DI = txtDni.Text.Trim() + txtApellido.Text.Trim(),
                Email_90DI = txtEmail.Text.Trim(),
                Idioma_90DI = "es"
            };
            return _users.CreateUser_90DI(newUser);
        }

        private void btnAplicar_Click(object sender, EventArgs e)
        {
            if (viewMode) return;
            try
            {
                bool response;
                if (createMode)
                {
                    AutoFillLogin();
                    if (!ValidateForm()) return;
                    response = createUser();
                }
                else
                {
                    if (temp == null) { ErrorValidacion("users_msg_select_first"); return; }
                    if (editMode)
                    {
                        if (!ValidateForm(temp.IdUsuario_90DI)) return;
                        var edited = new User_90DI
                        {
                            IdUsuario_90DI = temp.IdUsuario_90DI,
                            NombreUsuario_90DI = temp.NombreUsuario_90DI,
                            DNI_90DI = txtDni.Text.Trim(), Nombre_90DI = txtNombre.Text.Trim(),
                            Apellidos_90DI = txtApellido.Text.Trim(), Email_90DI = txtEmail.Text.Trim(),
                            Rol_90DI = GetSelectedRolId(), Activo_90DI = temp.Activo_90DI,
                            Bloqueo_90DI = temp.Bloqueo_90DI
                        };
                        response = _users.UpdateUser_90DI(edited);
                    }
                    else if (unblockMode)
                    {
                        if (!temp.Bloqueo_90DI) { ErrorValidacion("users_msg_not_blocked"); return; }
                        if (!Confirmar("users_msg_confirm_desbloquear", "users_msg_confirm_desbloquear_title", temp.NombreUsuario_90DI)) return;
                        response = _users.UnblockUser_90DI(temp);
                    }
                    else if (activateMode)
                    {
                        var accion = LanguageManager_90DI.T_90DI(temp.Activo_90DI ? "users_msg_desactivar" : "users_msg_activar");
                        if (!Confirmar("users_msg_confirm_activar", "users_msg_confirm_activar_title", accion, temp.NombreUsuario_90DI)) return;
                        response = _users.ActivateUser_90DI(temp);
                    }
                    else return;
                }
                if (!response) { MostrarMensaje("users_msg_fail", MessageBoxIcon.Warning); return; }
                GetUsers();
                bool refreshFailed = _lecturaFallida;
                GoToConsultaMode();
                MostrarMensaje(refreshFailed ? "users_msg_saved_refresh_failed" : "users_msg_success",
                    refreshFailed ? MessageBoxIcon.Warning : MessageBoxIcon.Information);
            }
            catch (Exception ex)
            {
                if (ex.Message is "USER_SAVED_INTEGRITY_FAILED" or "USER_SAVED_LOG_FAILED")
                {
                    GetUsers();
                    GoToConsultaMode();
                }
                MostrarError(ex);
            }
        }

        private bool Confirmar(string key, string title, params object[] args) =>
            MessageBox.Show(string.Format(LanguageManager_90DI.T_90DI(key), args),
                LanguageManager_90DI.T_90DI(title), MessageBoxButtons.YesNo,
                MessageBoxIcon.Question) == DialogResult.Yes;

        // Cancelar / Salir

        private void btnCancelar_Click(object sender, EventArgs e)
        {
            GoToConsultaMode();
        }

        private void button1_Click(object sender, EventArgs e)
        {
            _menu.Show();
            this.Close();
        }

        private void FrmGestionUsuarios_90DI_FormClosed(object sender, FormClosedEventArgs e)
        {
            _menu.Show();
        }

        // Búsqueda (LINQ)

        public void searchByQuery()
        {
            temp = null;
            SetActionButtons(true);
            var filtered = usersList.AsEnumerable();

            if (!string.IsNullOrWhiteSpace(txtDni.Text))
                filtered = filtered.Where(u => u.DNI_90DI.Contains(txtDni.Text.Trim()));

            if (!string.IsNullOrWhiteSpace(txtApellido.Text))
                filtered = filtered.Where(u => u.Apellidos_90DI.Contains(txtApellido.Text.Trim(), StringComparison.OrdinalIgnoreCase));

            if (!string.IsNullOrWhiteSpace(txtNombre.Text))
                filtered = filtered.Where(u => u.Nombre_90DI.Contains(txtNombre.Text.Trim(), StringComparison.OrdinalIgnoreCase));

            if (!string.IsNullOrWhiteSpace(txtEmail.Text))
                filtered = filtered.Where(u => u.Email_90DI.Contains(txtEmail.Text.Trim(), StringComparison.OrdinalIgnoreCase));

            if (!string.IsNullOrWhiteSpace(txtLogin.Text))
                filtered = filtered.Where(u => u.NombreUsuario_90DI.Contains(txtLogin.Text.Trim(), StringComparison.OrdinalIgnoreCase));

            RefreshGrid(filtered.ToList());
            dataGridUsers.ClearSelection();
        }
    }
}
