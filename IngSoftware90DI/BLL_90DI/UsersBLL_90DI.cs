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

        // Intentos fallidos por IdUsuario. Es estático para que no se reinicie al probar con otro
        // usuario ni al abrir otro login; se pierde al cerrar la aplicación.
        private static readonly Dictionary<int, int> _intentosFallidos = new();

        public UsersBLL_90DI() { }

        public User_90DI? GetUserByUsername_90DI(string Username)
        {
            return _dal.GetUserByUsername_90DI(Username);
        }

        public User_90DI? Login_90DI(string username, string password)
        {
            var user = GetUserByUsername_90DI(username);

            if(user != null && user.Bloqueo_90DI)
            {
                _intentosFallidos.Remove(user.IdUsuario_90DI);
                return new User_90DI { Bloqueo_90DI = true };
            }

            if (user != null)
            {
                if (SecurityService_90DI.Verify_90DI(password, user.Password_90DI))
                {
                    _intentosFallidos.Remove(user.IdUsuario_90DI); // entró bien, reseteamos los intentos

                    // Un inactivo no llega a entrar (lo rechaza la sesión): no se registra como inicio.
                    if (!user.Activo_90DI)
                        return user;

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
                    var intentos = _intentosFallidos.GetValueOrDefault(user.IdUsuario_90DI) + 1;
                    _intentosFallidos[user.IdUsuario_90DI] = intentos;

                    if (intentos >= MAX_INTENTOS)
                    {
                        _integridad.EjecutarABMYRegistrarPosibleProblemaIntegridad_90DI(() => _dal.BlockUser_90DI(user.IdUsuario_90DI),
                                                          Modulos_90DI.Login, user.NombreUsuario_90DI);
                        _intentosFallidos.Remove(user.IdUsuario_90DI);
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
            var result = EjecutarABMYRegistrarPosibleProblemaIntegridad_90DI(() => _dal.UpdatePassword_90DI(idUsuario, hashPassword));
            if (result)
                CreateLogEvent_90DI("Contraseña actualizada para el usuario ID: " + idUsuario, 2);
            return result;
        }

        public bool UpdateIdioma_90DI(int idUsuario, string idioma, bool registrarBitacora = true)
        {
            var result = EjecutarABMYRegistrarPosibleProblemaIntegridad_90DI(() => _dal.UpdateIdioma_90DI(idUsuario, idioma));
            if (result && registrarBitacora)
                CreateLogEvent_90DI($"Cambio de idioma a '{idioma}' para usuario ID: {idUsuario}", 3);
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

        // Login a partir de nombre y apellido. Si ya lo usa otro, le suma un número (juanperez2).
        public static string GenerarLogin_90DI(string nombre, string apellido, IEnumerable<string> usados)
        {
            var baseLogin = (nombre.Trim() + apellido.Trim()).Replace(" ", "").ToLower();
            if (baseLogin.Length == 0) return "";

            var tomados = new HashSet<string>(usados.Select(u => u.Trim()), StringComparer.OrdinalIgnoreCase);
            var login = baseLogin;
            for (int i = 2; tomados.Contains(login); i++)
                login = baseLogin + i;
            return login;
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

                var response = EjecutarABMYRegistrarPosibleProblemaIntegridad_90DI(() => _dal.CreateUser_90DI(user));
                if (response)
                    CreateLogEvent_90DI("Usuario creado exitosamente: " + user.NombreUsuario_90DI, 2, verificarResultado: true);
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

            // El desbloqueo y la clave inicial (DNI + Apellido) se guardan en una sola operación.
            var hashInicial = getHashPassword_90DI(actual.DNI_90DI + actual.Apellidos_90DI);
            var response = EjecutarABMYRegistrarPosibleProblemaIntegridad_90DI(() => _dal.UnblockUser_90DI(actual.IdUsuario_90DI, hashInicial));
            if (response)
            {
                _intentosFallidos.Remove(actual.IdUsuario_90DI);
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

                var response = EjecutarABMYRegistrarPosibleProblemaIntegridad_90DI(() => _dal.UpdateUser_90DI(user));
                if (response)
                    CreateLogEvent_90DI("Usuario actualizado exitosamente: " + user.NombreUsuario_90DI, 2, verificarResultado: true);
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
                response = EjecutarABMYRegistrarPosibleProblemaIntegridad_90DI(() => _dal.DesactivateUser_90DI(user.IdUsuario_90DI));
            }
            else
            {
                response = EjecutarABMYRegistrarPosibleProblemaIntegridad_90DI(() => _dal.ActivateUser_90DI(user.IdUsuario_90DI));
            }
            if (response) CreateLogEvent_90DI("Estado de usuario actualizado: " + user.NombreUsuario_90DI, 1, verificarResultado: true);
            return response;
        }

        private bool EjecutarABMYRegistrarPosibleProblemaIntegridad_90DI(Func<bool> abm) =>
            _integridad.EjecutarABMYRegistrarPosibleProblemaIntegridad_90DI(abm, Modulos_90DI.Usuarios);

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
