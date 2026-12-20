namespace PetMatchApi.Dtos
{
    // TODO: agregar aquí las propiedades que pide la actividad
    // (ver documento de la actividad para la lista completa).
public class LoginDto
{
    public string Email { get; set; } = "";
    public string Password { get; set; } = "";
    public string TipoUsuario { get; set; } = "";
}
}