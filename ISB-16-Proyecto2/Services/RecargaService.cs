using ISB_16_Proyecto2.Data;
using ISB_16_Proyecto2.Models;
using ISB_16_Proyecto2.Models.Enums;
using ISB_16_Proyecto2.ViewModels;
using Microsoft.EntityFrameworkCore;

namespace ISB_16_Proyecto2.Services
{
    public class RecargaService : IRecargaService
    {
        private const decimal _montoMinimo = 1m;
        private const decimal _montoMaximo = 50000m;

        private readonly PagoDigitalContext _contexto;

        public RecargaService(PagoDigitalContext contexto)
        {
            _contexto = contexto;
        }

        public async Task<PanelClienteViewModel?> ObtenerPanelClienteAsync(string usuarioId)
        {
            var cuenta = await _contexto.Cuentas
                .AsNoTracking()
                .Include(c => c.Usuario)
                .FirstOrDefaultAsync(c => c.UsuarioId == usuarioId);

            if (cuenta is null)
            {
                return null;
            }

            var movimientos = await _contexto.Movimientos
                .AsNoTracking()
                .Where(m => m.CuentaId == cuenta.Id)
                .OrderByDescending(m => m.Fecha)
                .Take(5)
                .Select(m => new MovimientoItemViewModel
                {
                    Fecha = m.Fecha,
                    Tipo = m.Tipo,
                    Descripcion = m.Descripcion,
                    Monto = m.Monto,
                    SaldoResultante = m.SaldoResultante
                })
                .ToListAsync();

            return new PanelClienteViewModel
            {
                NombreCompleto = cuenta.Usuario?.NombreCompleto ?? string.Empty,
                SaldoActual = cuenta.Saldo,
                UltimosMovimientos = movimientos
            };
        }

        public async Task<List<MovimientoItemViewModel>> ObtenerHistorialAsync(string usuarioId)
        {
            var cuenta = await _contexto.Cuentas
                .AsNoTracking()
                .FirstOrDefaultAsync(c => c.UsuarioId == usuarioId);

            if (cuenta is null)
            {
                return new List<MovimientoItemViewModel>();
            }

            return await _contexto.Movimientos
                .AsNoTracking()
                .Where(m => m.CuentaId == cuenta.Id)
                .OrderByDescending(m => m.Fecha)
                .Select(m => new MovimientoItemViewModel
                {
                    Fecha = m.Fecha,
                    Tipo = m.Tipo,
                    Descripcion = m.Descripcion,
                    Monto = m.Monto,
                    SaldoResultante = m.SaldoResultante
                })
                .ToListAsync();
        }

        public async Task<ResultadoOperacion> ProcesarRecargaSimuladaAsync(string usuarioId, decimal monto, bool aprobar)
        {
            if (monto < _montoMinimo || monto > _montoMaximo)
            {
                return new ResultadoOperacion
                {
                    Exito = false,
                    Mensaje = $"El monto de la recarga debe estar entre {_montoMinimo} y {_montoMaximo}."
                };
            }

            await using var transaccion = await _contexto.Database.BeginTransactionAsync();
            try
            {
                var cuenta = await _contexto.Cuentas
                    .FirstOrDefaultAsync(c => c.UsuarioId == usuarioId);

                if (cuenta is null)
                {
                    await transaccion.RollbackAsync();
                    return new ResultadoOperacion
                    {
                        Exito = false,
                        Mensaje = "No se encontró una cuenta para realizar la recarga."
                    };
                }

                var fecha = DateTime.UtcNow;
                var recarga = new Recarga
                {
                    CuentaId = cuenta.Id,
                    Monto = monto,
                    Estado = aprobar ? EstadoRecarga.Aprobada : EstadoRecarga.Rechazada,
                    Fecha = fecha
                };

                _contexto.Recargas.Add(recarga);

                if (!aprobar)
                {
                    await _contexto.SaveChangesAsync();
                    await transaccion.CommitAsync();
                    return new ResultadoOperacion
                    {
                        Exito = false,
                        Mensaje = "La recarga fue rechazada y el saldo no cambió."
                    };
                }

                cuenta.Saldo += monto;
                cuenta.FechaUltimaActualizacion = fecha;
                _contexto.Movimientos.Add(new Movimiento
                {
                    CuentaId = cuenta.Id,
                    Tipo = TipoMovimiento.Recarga,
                    Descripcion = "Recarga de saldo",
                    Monto = monto,
                    SaldoResultante = cuenta.Saldo,
                    Fecha = fecha
                });

                await _contexto.SaveChangesAsync();
                await transaccion.CommitAsync();

                return new ResultadoOperacion
                {
                    Exito = true,
                    Mensaje = "La recarga se realizó correctamente."
                };
            }
            catch
            {
                await transaccion.RollbackAsync();
                return new ResultadoOperacion
                {
                    Exito = false,
                    Mensaje = "Ocurrió un error al procesar la recarga. Intente nuevamente."
                };
            }
        }
    }
}
