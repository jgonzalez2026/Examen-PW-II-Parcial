namespace PetMatchApi.Dtos
{
    // TODO: agregar aquí las propiedades que pide la actividad
    // (ver documento de la actividad para la lista completa).
public class RegistroDto
{
    public string Nombre { get; set; } = "";
    public string Email { get; set; } = "";
    public string Password { get; set; } = "";
    public string Telefono { get; set; } = "";
    public string Ciudad { get; set; } = "";
 // adoptante o refugio
    public string TipoUsuario { get; set; } = "";
}
}