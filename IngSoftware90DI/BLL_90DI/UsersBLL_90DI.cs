using BLL_90DI;
using DAL;
using Service_90DI;
using Services_90DI;
using Services_90DI.entities;
using Services_90DI.constantes;

namespace BLL_90DI
{
    public class UsersBLL_90DI
    {
        private readonly UserDAL_90DI _dal = new UserDAL_90DI();
        private readonly BitacoraBLL_90DI _bitacora = new BitacoraBLL_90DI();
        private readonly IntegridadBLL_90DI _integridad = new IntegridadBLL_90DI();

        private const int MAX_INTENTOS = 3;

        private int _intentos = 0;
        // Guardamos el último usuario que intentó entrar para saber cuándo reiniciar el contador.
        private string? _lastUsername;

        public UsersBLL_90DI() { }

        public User_90DI? GetUserByUsername_90DI(string Username)
        {
            return _dal.GetUserByUsername_90DI(Username);
        }

        public User_90DI? Login_90DI(string username, string password)
        {
            // Los intentos se cuentan por usuario: si prueba con otro nombre, arranca de cero.
            if (!string.Equals(username, _lastUsername, StringComparison.OrdinalIgnoreCase))
            {
                _intentos = 0;
                _lastUsername = username;
            }

            var user = GetUserByUsername_90DI(username);

            if(user != null && user.Bloqueo_90DI)
            {
                _intentos = 0;
                return new User_90DI { Bloqueo_90DI = true };
            }

            if (user != null)
            {
                if (SecurityService_90DI.Verify_90DI(password, user.Password_90DI))
                {
                    _intentos = 0; // entró bien, reseteamos los intentos

                    // Registramos el login en la bitácora
                    _bitacora.CreateLogEvent_90DI(new Event_90DI
                    {
                        Login_90DI = user.NombreUsuario_90DI,
                        Fecha_90DI = DateTime.Now,
                        Hora_90DI = DateTime.Now.TimeOfDay,
                        Modulo_90DI = Modulos_90DI.Login,
                        Evento_90DI = "Inicio de sesion exitoso",
                        Criticidad_90DI = 1
                    });

                    return user;
                }
                else
                {
                    // Clave incorrecta: sumamos un intento y vemos si hay que bloquearlo
                    _intentos++;

                    if (_intentos >= MAX_INTENTOS)
                    {
                        _dal.BlockUser_90DI(user.IdUsuario_90DI);
                        _integridad.RecalcularFilas_90DI(TablasDV_90DI.User, TablasDV_90DI.ColIdUsuario, user.IdUsuario_90DI);
                        _intentos = 0;
                        return new User_90DI { Bloqueo_90DI = true };
                    }
                    return null;
                }
            }

            return null;
        }

        public void Logout_90DI()
        {
            var username = SessionManager_90DI.Instancia_90DI.userActual_90DI.NombreUsuario_90DI;
            try
            {
                _bitacora.CreateLogEvent_90DI(new Event_90DI
                {
                    Login_90DI = username,
                    Fecha_90DI = DateTime.Now,
                    Hora_90DI = DateTime.Now.TimeOfDay,
                    Modulo_90DI = Modulos_90DI.Login,
                    Evento_90DI = "Cierre de sesion",
                    Criticidad_90DI = 1
                });
            }
            catch { /* el registro es best-effort; no debe abortar el logout */ }

            // Pase lo que pase con la bitácora, la sesión se cierra igual.
            SessionManager_90DI.Instancia_90DI.CerrarSesion_90DI();
        }

        public bool updatePassword_90DI(int idUsuario, string password)
        {
            var hashPassword = getHashPassword_90DI(password);
            var result = _dal.UpdatePassword_90DI(idUsuario, hashPassword);
            if (result)
            {
                CreateLogEvent_90DI("Contraseña actualizada para el usuario ID: " + idUsuario, 2);
                _integridad.RecalcularFilas_90DI(TablasDV_90DI.User, TablasDV_90DI.ColIdUsuario, idUsuario);
            }
            return result;
        }

        public bool UpdateIdioma_90DI(int idUsuario, string idioma, bool registrarBitacora = true)
        {
            var result = _dal.UpdateIdioma_90DI(idUsuario, idioma);
            if (result)
            {
                _integridad.RecalcularFilas_90DI(TablasDV_90DI.User, TablasDV_90DI.ColIdUsuario, idUsuario);
                if (registrarBitacora)
                    CreateLogEvent_90DI($"Cambio de idioma a '{idioma}' para usuario ID: {idUsuario}", 3);
            }
            return result;
        }

        public string getHashPassword_90DI(string password)
        {
            return SecurityService_90DI.HashPassword_90DI(password);
        }

        public bool VerifyPassword_90DI(string password, string storedHash)
        {
            return SecurityService_90DI.Verify_90DI(password, storedHash);
        }

        public List<User_90DI> GetAllUsers_90DI()
        {
            return _dal.GetAllUsers_90DI();
        }

        public bool CreateUser_90DI(User_90DI user)
        {
            try
            {
                var todosLosUsuarios = _dal.GetAllUsers_90DI();
                bool dniDuplicado = todosLosUsuarios.Any(u => u.DNI_90DI.Trim() == user.DNI_90DI.Trim());
                if (dniDuplicado)
                    throw new InvalidOperationException("USER_DNI_DUPLICATE");

                bool loginDuplicado = todosLosUsuarios.Any(u => u.NombreUsuario_90DI.Trim().Equals(user.NombreUsuario_90DI.Trim(), StringComparison.OrdinalIgnoreCase));
                if (loginDuplicado)
                    throw new InvalidOperationException("USER_LOGIN_DUPLICATE");

                user.Password_90DI = getHashPassword_90DI(user.Password_90DI);

                var response = _dal.CreateUser_90DI(user);
                if (response)
                {
                    // Todavía no tenemos el id nuevo; el nombre de usuario es único
                    if (!_integridad.RecalcularFilas_90DI(TablasDV_90DI.User, TablasDV_90DI.ColNombreUsuario, user.NombreUsuario_90DI))
                        throw new InvalidOperationException("USER_SAVED_INTEGRITY_FAILED");
                    CreateLogEvent_90DI("Usuario creado exitosamente: " + user.NombreUsuario_90DI, 2, verificarResultado: true);
                }
                return response;
            }
            catch (InvalidOperationException)
            {
                throw; // lo tiramos para arriba así la UI muestra el mensaje
            }
            catch (Exception)
            {
                throw;
            }
        }

        public bool UnblockUser_90DI(User_90DI user)
        {
            // Usamos los datos persistidos, no una selección de la UI que puede estar desactualizada.
            var actual = _dal.GetUserByUsername_90DI(user.NombreUsuario_90DI);
            if (actual == null || actual.IdUsuario_90DI != user.IdUsuario_90DI || !actual.Bloqueo_90DI)
                return false;

            var hashInicial = getHashPassword_90DI(actual.DNI_90DI + actual.Apellidos_90DI);
            var response = _dal.UnblockUser_90DI(actual.IdUsuario_90DI, hashInicial);
            if (response)
            {
                // El desbloqueo y la clave inicial se guardan en una sola operación.
                _intentos = 0;
                if (!_integridad.RecalcularFilas_90DI(TablasDV_90DI.User, TablasDV_90DI.ColIdUsuario, user.IdUsuario_90DI))
                    throw new InvalidOperationException("USER_SAVED_INTEGRITY_FAILED");
                CreateLogEvent_90DI("Usuario desbloqueado y contraseña reseteada: " + user.NombreUsuario_90DI, 3, verificarResultado: true);
            }
            return response;
        }

        public bool UpdateUser_90DI(User_90DI user)
        {
            try
            {
                var todosLosUsuarios = _dal.GetAllUsers_90DI();
                bool dniDuplicado = todosLosUsuarios.Any(u => u.DNI_90DI.Trim() == user.DNI_90DI.Trim()
                                                           && u.IdUsuario_90DI != user.IdUsuario_90DI);
                if (dniDuplicado)
                    throw new InvalidOperationException("USER_DNI_DUPLICATE");

                var response = _dal.UpdateUser_90DI(user);
                if (response)
                {
                    if (!_integridad.RecalcularFilas_90DI(TablasDV_90DI.User, TablasDV_90DI.ColIdUsuario, user.IdUsuario_90DI))
                        throw new InvalidOperationException("USER_SAVED_INTEGRITY_FAILED");
                    CreateLogEvent_90DI("Usuario actualizado exitosamente: " + user.NombreUsuario_90DI, 2, verificarResultado: true);
                }
                return response;
            }
            catch (InvalidOperationException)
            {
                throw; // lo tiramos para arriba así la UI muestra el mensaje
            }
            catch (Exception)
            {
                throw;
            }
        }

        public bool ActivateUser_90DI(User_90DI user)
        {
            bool response;
            if (user.Activo_90DI)
            {
                response = _dal.DesactivateUser_90DI(user.IdUsuario_90DI);

            }
            else
            {
                response = _dal.ActivateUser_90DI(user.IdUsuario_90DI);

            }
            if (response)
                if (!_integridad.RecalcularFilas_90DI(TablasDV_90DI.User, TablasDV_90DI.ColIdUsuario, user.IdUsuario_90DI))
                    throw new InvalidOperationException("USER_SAVED_INTEGRITY_FAILED");
            if (response) CreateLogEvent_90DI("Estado de usuario actualizado: " + user.NombreUsuario_90DI, 1, verificarResultado: true);
            return response;
        }

        private void CreateLogEvent_90DI(string evento, byte criticidad = 3, bool verificarResultado = false)
        {
            var registrado = _bitacora.CreateLogEvent_90DI(new Event_90DI
            {
                Login_90DI = SessionManager_90DI.Instancia_90DI.userActual_90DI.NombreUsuario_90DI,
                Fecha_90DI = DateTime.Now,
                Hora_90DI = DateTime.Now.TimeOfDay,
                Modulo_90DI = Modulos_90DI.Usuarios,
                Evento_90DI = evento,
                Criticidad_90DI = criticidad
            });
            if (verificarResultado && !registrado)
                throw new InvalidOperationException("USER_SAVED_LOG_FAILED");
        }

    }
}
