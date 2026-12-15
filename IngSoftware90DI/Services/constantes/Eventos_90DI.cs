namespace Services_90DI.constantes
{
    // Comienzo de cada texto que se graba en la bitácora. Lo usa el filtro "Evento";
    // si se agrega un evento nuevo, hay que sumarlo acá.
    public static class Eventos_90DI
    {
        public static readonly string[] Todos =
        {
            "Inicio de sesion exitoso",
            "Cierre de sesion",
            "Usuario creado",
            "Usuario actualizado",
            "Usuario desbloqueado",
            "Estado de usuario actualizado",
            "Contraseña actualizada",
            "Cambio de idioma",
            "Alta rol",
            "Modificación rol",
            "Baja rol",
            "Alta familia",
            "Modificación familia",
            "Baja familia",
            "Backup de base de datos generado",
            "Recálculo total de integridad completado",
            "ABM rechazado por integridad"
        };
    }
}
