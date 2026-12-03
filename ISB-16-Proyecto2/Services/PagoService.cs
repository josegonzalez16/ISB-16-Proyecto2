using ISB_16_Proyecto2.Data;
using ISB_16_Proyecto2.Models;
using ISB_16_Proyecto2.Models.Enums;
using ISB_16_Proyecto2.ViewModels;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Caching.Memory;

namespace ISB_16_Proyecto2.Services
{
    public class PagoService : IPagoService
    {
        private const int _maximoIntentosFallidos = 5;
        private static readonly TimeSpan _duracionBloqueo = TimeSpan.FromMinutes(5);

        private readonly PagoDigitalContext _contexto;
        private readonly UserManager<Usuario> _gestorUsuarios;
        private readonly IMemoryCache _cache;
        private readonly ILogger<PagoService> _logger;

        public PagoService(
            PagoDigitalContext contexto,
            UserManager<Usuario> gestorUsuarios,
            IMemoryCache cache,
            ILogger<PagoService> logger)
        {
            _contexto = contexto;
            _gestorUsuarios = gestorUsuarios;
            _cache = cache;
            _logger = logger;
        }

        public async Task<(ResultadoOperacion Resultado, DetalleCobroPagoViewModel? Detalle)> ConsultarCodigoAsync(
            string clienteId, string codigo)
        {
            if (EstaBloqueadoPorIntentos(clienteId))
            {
                return (new ResultadoOperacion
                {
                    Exito = false,
                    Mensaje = "Demasiados intentos fallidos. Espere unos minutos antes de volver a intentar."
                }, null);
            }

            var codigoNormalizado = codigo.Trim();
            var cobro = await _contexto.Cobros
                .Include(c => c.Conductor)
                .FirstOrDefaultAsync(c => c.Codigo == codigoNormalizado);

            if (cobro is null
                || cobro.Estado != EstadoCobro.Pendiente
                || cobro.FechaExpiracion <= DateTime.UtcNow)
            {
                if (cobro is not null
                    && cobro.Estado == EstadoCobro.Pendiente
                    && cobro.FechaExpiracion <= DateTime.UtcNow)
                {
                    cobro.Estado = EstadoCobro.Expirado;
                    await _contexto.SaveChangesAsync();
                }

                RegistrarIntentoFallido(clienteId);
                return (new ResultadoOperacion
                {
                    Exito = false,
                    Mensaje = "El código ingresado no es válido, ya fue utilizado o ha expirado."
                }, null);
            }

            var esAutopago = cobro.ConductorId == clienteId;
            var conductorTieneRolValido = cobro.Conductor is not null
                && await _gestorUsuarios.IsInRoleAsync(cobro.Conductor, "Conductor");
            if (esAutopago || !conductorTieneRolValido)
            {
                _logger.LogWarning(
                    "Intento de pago restringido. ClienteId: {ClienteId}, CobroId: {CobroId}, Autopago: {EsAutopago}, ConductorConRolValido: {ConductorTieneRolValido}",
                    clienteId, cobro.Id, esAutopago, conductorTieneRolValido);
                RegistrarIntentoFallido(clienteId);
                return (new ResultadoOperacion
                {
                    Exito = false,
                    Mensaje = "El código ingresado no es válido, ya fue utilizado o ha expirado."
                }, null);
            }

            var cuenta = await _contexto.Cuentas
                .AsNoTracking()
                .FirstOrDefaultAsync(c => c.UsuarioId == clienteId);
            if (cuenta is null)
            {
                return (new ResultadoOperacion
                {
                    Exito = false,
                    Mensaje = "No se encontró una cuenta para consultar el pago."
                }, null);
            }

            LimpiarIntentosFallidos(clienteId);
            var detalle = new DetalleCobroPagoViewModel
            {
                Codigo = cobro.Codigo,
                NombreConductor = cobro.Conductor!.NombreCompleto,
                Descripcion = cobro.Descripcion,
                Monto = cobro.Monto,
                FechaExpiracion = cobro.FechaExpiracion,
                SaldoActualCliente = cuenta.Saldo
            };

            return (new ResultadoOperacion
            {
                Exito = true,
                Mensaje = "Código consultado correctamente."
            }, detalle);
        }

        public async Task<ResultadoOperacion> EjecutarPagoAsync(string clienteId, string codigo)
        {
            if (EstaBloqueadoPorIntentos(clienteId))
            {
                return new ResultadoOperacion
                {
                    Exito = false,
                    Mensaje = "Demasiados intentos fallidos. Espere unos minutos antes de volver a intentar."
                };
            }

            Microsoft.EntityFrameworkCore.Storage.IDbContextTransaction? transaccion = null;
            try
            {
                transaccion = await _contexto.Database.BeginTransactionAsync();
                var ahoraUtc = DateTime.UtcNow;
                var codigoNormalizado = codigo.Trim();

                var filasReclamadas = await _contexto.Cobros
                    .Where(c => c.Codigo == codigoNormalizado
                        && c.Estado == EstadoCobro.Pendiente
                        && c.FechaExpiracion > ahoraUtc)
                    .ExecuteUpdateAsync(s => s.SetProperty(c => c.Estado, EstadoCobro.Pagado));

                if (filasReclamadas == 0)
                {
                    await transaccion.RollbackAsync();
                    RegistrarIntentoFallido(clienteId);
                    return new ResultadoOperacion
                    {
                        Exito = false,
                        Mensaje = "El código no es válido, ya fue pagado o ha expirado."
                    };
                }

                var cobro = await _contexto.Cobros
                    .AsNoTracking()
                    .Include(c => c.Conductor)
                    .FirstOrDefaultAsync(c => c.Codigo == codigoNormalizado);

                if (cobro is null)
                {
                    await transaccion.RollbackAsync();
                    RegistrarIntentoFallido(clienteId);
                    return new ResultadoOperacion
                    {
                        Exito = false,
                        Mensaje = "El código no es válido, ya fue pagado o ha expirado."
                    };
                }

                var esAutopago = cobro.ConductorId == clienteId;
                var conductorTieneRolValido = cobro.Conductor is not null
                    && await _gestorUsuarios.IsInRoleAsync(cobro.Conductor, "Conductor");
                if (esAutopago || !conductorTieneRolValido)
                {
                    _logger.LogWarning(
                        "Intento de pago restringido. ClienteId: {ClienteId}, CobroId: {CobroId}, Autopago: {EsAutopago}, ConductorConRolValido: {ConductorTieneRolValido}",
                        clienteId, cobro.Id, esAutopago, conductorTieneRolValido);
                    await transaccion.RollbackAsync();
                    RegistrarIntentoFallido(clienteId);
                    return new ResultadoOperacion
                    {
                        Exito = false,
                        Mensaje = "No se pudo procesar el pago. Verifique el código e inténtelo de nuevo."
                    };
                }

                var cuentaCliente = await _contexto.Cuentas
                    .FirstOrDefaultAsync(c => c.UsuarioId == clienteId);
                var cuentaConductor = await _contexto.Cuentas
                    .FirstOrDefaultAsync(c => c.UsuarioId == cobro.ConductorId);

                if (cuentaCliente is null || cuentaConductor is null)
                {
                    await transaccion.RollbackAsync();
                    return new ResultadoOperacion
                    {
                        Exito = false,
                        Mensaje = "No se encontraron las cuentas necesarias para procesar el pago."
                    };
                }

                if (cuentaCliente.Saldo < cobro.Monto)
                {
                    await transaccion.RollbackAsync();
                    return new ResultadoOperacion
                    {
                        Exito = false,
                        Mensaje = "Saldo insuficiente para realizar el pago."
                    };
                }

                cuentaCliente.Saldo -= cobro.Monto;
                cuentaCliente.FechaUltimaActualizacion = ahoraUtc;
                cuentaConductor.Saldo += cobro.Monto;
                cuentaConductor.FechaUltimaActualizacion = ahoraUtc;

                _contexto.Pagos.Add(new Pago
                {
                    CobroId = cobro.Id,
                    ClienteId = clienteId,
                    Monto = cobro.Monto,
                    FechaPago = ahoraUtc
                });

                _contexto.Movimientos.AddRange(
                    new Movimiento
                    {
                        CuentaId = cuentaCliente.Id,
                        Tipo = TipoMovimiento.PagoRealizado,
                        Descripcion = cobro.Descripcion,
                        Monto = cobro.Monto,
                        SaldoResultante = cuentaCliente.Saldo,
                        Fecha = ahoraUtc
                    },
                    new Movimiento
                    {
                        CuentaId = cuentaConductor.Id,
                        Tipo = TipoMovimiento.CobroRecibido,
                        Descripcion = cobro.Descripcion,
                        Monto = cobro.Monto,
                        SaldoResultante = cuentaConductor.Saldo,
                        Fecha = ahoraUtc
                    });

                await _contexto.SaveChangesAsync();
                await transaccion.CommitAsync();
                LimpiarIntentosFallidos(clienteId);

                return new ResultadoOperacion
                {
                    Exito = true,
                    Mensaje = "El pago se realizó correctamente."
                };
            }
            catch (Exception excepcion)
            {
                if (transaccion is not null)
                {
                    await transaccion.RollbackAsync();
                }

                _logger.LogError(excepcion, "Error al procesar un pago para el cliente {ClienteId}.", clienteId);
                return new ResultadoOperacion
                {
                    Exito = false,
                    Mensaje = "Ocurrió un error al procesar el pago. Inténtelo de nuevo más tarde."
                };
            }
            finally
            {
                if (transaccion is not null)
                {
                    await transaccion.DisposeAsync();
                }
            }
        }

        public async Task<ValidarPagoViewModel?> ObtenerCobroParaValidarAsync(string conductorId, int cobroId)
        {
            return await _contexto.Cobros
                .AsNoTracking()
                .Where(c => c.Id == cobroId && c.ConductorId == conductorId)
                .Include(c => c.Pago)
                    .ThenInclude(p => p!.Cliente)
                .Select(c => c.Pago == null
                    ? null
                    : new ValidarPagoViewModel
                    {
                        CobroId = c.Id,
                        Codigo = c.Codigo,
                        Descripcion = c.Descripcion,
                        NombreCliente = c.Pago.Cliente != null
                            ? c.Pago.Cliente.NombreCompleto
                            : string.Empty,
                        Monto = c.Pago.Monto,
                        Estado = c.Estado,
                        FechaPago = c.Pago.FechaPago,
                        FechaValidacion = c.FechaValidacion
                    })
                .FirstOrDefaultAsync();
        }

        public async Task<ResultadoOperacion> ValidarPagoAsync(string conductorId, int cobroId)
        {
            var cobro = await _contexto.Cobros
                .FirstOrDefaultAsync(c => c.Id == cobroId && c.ConductorId == conductorId);

            if (cobro is null)
            {
                return new ResultadoOperacion
                {
                    Exito = false,
                    Mensaje = "No se encontró el cobro solicitado."
                };
            }

            if (cobro.Estado != EstadoCobro.Pagado)
            {
                return new ResultadoOperacion
                {
                    Exito = false,
                    Mensaje = "Solo un cobro en estado Pagado puede marcarse como Validado."
                };
            }

            cobro.Estado = EstadoCobro.Validado;
            cobro.FechaValidacion = DateTime.UtcNow;
            try
            {
                await _contexto.SaveChangesAsync();
            }
            catch (DbUpdateException excepcion)
            {
                _logger.LogError(excepcion, "Error al validar el cobro {CobroId} del conductor {ConductorId}.", cobroId, conductorId);
                return new ResultadoOperacion
                {
                    Exito = false,
                    Mensaje = "No se pudo validar el pago. Inténtelo de nuevo más tarde."
                };
            }

            return new ResultadoOperacion
            {
                Exito = true,
                Mensaje = "El pago se validó correctamente."
            };
        }

        private bool EstaBloqueadoPorIntentos(string clienteId)
        {
            return _cache.TryGetValue(ObtenerClaveIntentos(clienteId), out int intentos)
                && intentos >= _maximoIntentosFallidos;
        }

        private void RegistrarIntentoFallido(string clienteId)
        {
            var clave = ObtenerClaveIntentos(clienteId);
            var intentos = _cache.TryGetValue(clave, out int intentosActuales)
                ? intentosActuales + 1
                : 1;

            _cache.Set(clave, intentos, new MemoryCacheEntryOptions
            {
                AbsoluteExpirationRelativeToNow = _duracionBloqueo
            });
        }

        private void LimpiarIntentosFallidos(string clienteId)
        {
            _cache.Remove(ObtenerClaveIntentos(clienteId));
        }

        private static string ObtenerClaveIntentos(string clienteId)
        {
            return $"PagoService:IntentosFallidos:{clienteId}";
        }
    }
}
