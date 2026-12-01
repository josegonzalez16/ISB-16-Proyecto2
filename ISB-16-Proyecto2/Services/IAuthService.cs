using ISB_16_Proyecto2.ViewModels;

namespace ISB_16_Proyecto2.Services
{
    public interface IAuthService
    {
        Task<ResultadoAuth> RegistrarUsuarioAsync(RegistroViewModel modelo);
        Task<ResultadoAuth> IniciarSesionAsync(LoginViewModel modelo);
        Task CerrarSesionAsync();
    }
}