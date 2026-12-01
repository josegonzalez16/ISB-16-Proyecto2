using ISB_16_Proyecto2.Data;
using ISB_16_Proyecto2.Models;
using ISB_16_Proyecto2.ViewModels;
using Microsoft.AspNetCore.Identity;

namespace ISB_16_Proyecto2.Services
{
    public class AuthService : IAuthService
    {
        private readonly UserManager<Usuario> _gestorUsuarios;
        private readonly SignInManager<Usuario> _gestorSesion;
        private readonly PagoDigitalContext _contexto;

        public AuthService(
            UserManager<Usuario> gestorUsuarios,
            SignInManager<Usuario> gestorSesion,
            PagoDigitalContext contexto)
        {
            _gestorUsuarios = gestorUsuarios;
            _gestorSesion = gestorSesion;
            _contexto = contexto;
        }

        public async Task<ResultadoAuth> RegistrarUsuarioAsync(RegistroViewModel modelo)
        {
            var resultado = new ResultadoAuth();


            if (modelo.Rol != "Cliente" && modelo.Rol != "Conductor")
            {
                resultado.Errores.Add("El rol seleccionado no es válido.");
                return resultado;
            }


            await using var transaccion = await _contexto.Database.BeginTransactionAsync();
            try
            {
                var usuario = new Usuario
                {
                    UserName = modelo.Correo,
                    Email = modelo.Correo,
                    NombreCompleto = modelo.NombreCompleto,
                    FechaRegistro = DateTime.UtcNow
                };

 
                var resultadoCreacion = await _gestorUsuarios.CreateAsync(usuario, modelo.Contrasena);
                if (!resultadoCreacion.Succeeded)
                {
                    await transaccion.RollbackAsync();
                    resultado.Errores.AddRange(resultadoCreacion.Errors.Select(e => e.Description));
                    return resultado;
                }


                var resultadoRol = await _gestorUsuarios.AddToRoleAsync(usuario, modelo.Rol);
                if (!resultadoRol.Succeeded)
                {
                    await transaccion.RollbackAsync();
                    resultado.Errores.AddRange(resultadoRol.Errors.Select(e => e.Description));
                    return resultado;
                }


                var cuenta = new Cuenta
                {
                    UsuarioId = usuario.Id,
                    Saldo = 0m,
                    FechaUltimaActualizacion = DateTime.UtcNow
                };

                _contexto.Cuentas.Add(cuenta);
                await _contexto.SaveChangesAsync();


                await transaccion.CommitAsync();


                await _gestorSesion.SignInAsync(usuario, isPersistent: false);

                resultado.Exito = true;
                resultado.Rol = modelo.Rol;
                return resultado;
            }
            catch
            {
                await transaccion.RollbackAsync();
                resultado.Errores.Add("Ocurrió un error al registrar la cuenta. Intente nuevamente.");
                return resultado;
            }
        }

        public async Task<ResultadoAuth> IniciarSesionAsync(LoginViewModel modelo)
        {
            var resultado = new ResultadoAuth();

            var inicio = await _gestorSesion.PasswordSignInAsync(modelo.Correo, modelo.Contrasena, modelo.Recordarme, lockoutOnFailure: false);
            if (!inicio.Succeeded)
            {
                resultado.Errores.Add("Correo o contraseña incorrectos.");
                return resultado;
            }
            else
            {
                var usuario = await _gestorUsuarios.FindByEmailAsync(modelo.Correo);
                if (usuario is null)
                {
                    resultado.Errores.Add("No se pudo iniciar sesión. Intente nuevamente.");
                    return resultado;
                }
                var roles = await _gestorUsuarios.GetRolesAsync(usuario);
                resultado.Exito = true;
                resultado.Rol = roles.FirstOrDefault();
            }

            return resultado;
        }


        public async Task CerrarSesionAsync()
        {
            await _gestorSesion.SignOutAsync();
        }
    }
}   

