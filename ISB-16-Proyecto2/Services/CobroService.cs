using System.Security.Cryptography;
using ISB_16_Proyecto2.Data;
using ISB_16_Proyecto2.Models;
using ISB_16_Proyecto2.Models.Enums;
using ISB_16_Proyecto2.ViewModels;
using Microsoft.EntityFrameworkCore;

namespace ISB_16_Proyecto2.Services
{
    public class CobroService : ICobroService
    {
        private const decimal _montoMinimo = 1m;
        private const decimal _montoMaximo = 50000m;
        private readonly PagoDigitalContext _contexto;

        public CobroService(PagoDigitalContext contexto)
        {
            _contexto = contexto;
        }

        public async Task<PanelConductorViewModel> ObtenerPanelConductorAsync(string conductorId)
        {
            await ActualizarCobrosExpiradosAsync(conductorId);

            var inicioDelDia = DateTime.Today.ToUniversalTime();
            var inicioDelDiaSiguiente = DateTime.Today.AddDays(1).ToUniversalTime();

            var cobrosHoy = await _contexto.Cobros
                .CountAsync(c => c.ConductorId == conductorId
                    && c.FechaCreacion >= inicioDelDia
                    && c.FechaCreacion < inicioDelDiaSiguiente);

            var recaudadoHoy = await _contexto.Pagos
                .Where(p => p.Cobro != null
                    && p.Cobro.ConductorId == conductorId
                    && p.FechaPago >= inicioDelDia
                    && p.FechaPago < inicioDelDiaSiguiente)
                .SumAsync(p => (decimal?)p.Monto) ?? 0m;

            var pendientes = await _contexto.Cobros
                .CountAsync(c => c.ConductorId == conductorId && c.Estado == EstadoCobro.Pendiente);

            var ultimosCobros = await _contexto.Cobros
                .AsNoTracking()
                .Where(c => c.ConductorId == conductorId)
                .OrderByDescending(c => c.FechaCreacion)
                .Take(5)
                .Select(c => new CobroItemViewModel
                {
                    Id = c.Id,
                    Codigo = c.Codigo,
                    Descripcion = c.Descripcion,
                    Monto = c.Monto,
                    Estado = c.Estado,
                    FechaCreacion = c.FechaCreacion,
                    FechaExpiracion = c.FechaExpiracion,
                    NombreCliente = c.Pago != null && c.Pago.Cliente != null
                        ? c.Pago.Cliente.NombreCompleto
                        : null
                })
                .ToListAsync();

            var usuario = await _contexto.Users
                .AsNoTracking()
                .Where(u => u.Id == conductorId)
                .Select(u => u.NombreCompleto)
                .FirstOrDefaultAsync();

            return new PanelConductorViewModel
            {
                NombreCompleto = usuario ?? string.Empty,
                CobrosHoy = cobrosHoy,
                RecaudadoHoy = recaudadoHoy,
                Pendientes = pendientes,
                UltimosCobros = ultimosCobros
            };
        }

        public async Task<(ResultadoOperacion Resultado, int? CobroId)> CrearCobroAsync(
            string conductorId, decimal monto, string descripcion)
        {
            await ActualizarCobrosExpiradosAsync(conductorId);

            if (monto < _montoMinimo || monto > _montoMaximo)
            {
                return (new ResultadoOperacion
                {
                    Exito = false,
                    Mensaje = $"El monto del cobro debe estar entre {_montoMinimo} y {_montoMaximo}."
                }, null);
            }

            if (string.IsNullOrWhiteSpace(descripcion) || descripcion.Trim().Length is < 3 or > 200)
            {
                return (new ResultadoOperacion
                {
                    Exito = false,
                    Mensaje = "La descripción debe tener entre 3 y 200 caracteres."
                }, null);
            }

            var existeConductor = await _contexto.Users.AnyAsync(u => u.Id == conductorId);
            if (!existeConductor)
            {
                return (new ResultadoOperacion
                {
                    Exito = false,
                    Mensaje = "No se encontró el conductor para crear el cobro."
                }, null);
            }

            var codigo = await GenerarCodigoUnicoAsync();
            var fechaCreacion = DateTime.UtcNow;
            var cobro = new Cobro
            {
                ConductorId = conductorId,
                Descripcion = descripcion.Trim(),
                Monto = monto,
                Codigo = codigo,
                FechaCreacion = fechaCreacion,
                FechaExpiracion = fechaCreacion.AddMinutes(2),
                Estado = EstadoCobro.Pendiente
            };

            _contexto.Cobros.Add(cobro);
            try
            {
                await _contexto.SaveChangesAsync();
            }
            catch (DbUpdateException)
            {
                return (new ResultadoOperacion
                {
                    Exito = false,
                    Mensaje = "No se pudo crear el cobro. Inténtalo de nuevo más tarde."
                }, null);
            }

            return (new ResultadoOperacion
            {
                Exito = true,
                Mensaje = "El cobro se creó correctamente."
            }, cobro.Id);
        }

        public async Task<CobroItemViewModel?> ObtenerCobroPorIdAsync(string conductorId, int cobroId)
        {
            await ActualizarCobrosExpiradosAsync(conductorId);

            return await _contexto.Cobros
                .AsNoTracking()
                .Where(c => c.ConductorId == conductorId && c.Id == cobroId)
                .Select(c => new CobroItemViewModel
                {
                    Id = c.Id,
                    Codigo = c.Codigo,
                    Descripcion = c.Descripcion,
                    Monto = c.Monto,
                    Estado = c.Estado,
                    FechaCreacion = c.FechaCreacion,
                    FechaExpiracion = c.FechaExpiracion,
                    NombreCliente = c.Pago != null && c.Pago.Cliente != null
                        ? c.Pago.Cliente.NombreCompleto
                        : null
                })
                .FirstOrDefaultAsync();
        }

        public async Task<ResultadoOperacion> CancelarCobroAsync(string conductorId, int cobroId)
        {
            await ActualizarCobrosExpiradosAsync(conductorId);

            var cobro = await _contexto.Cobros
                .FirstOrDefaultAsync(c => c.ConductorId == conductorId && c.Id == cobroId);

            if (cobro is null)
            {
                return new ResultadoOperacion
                {
                    Exito = false,
                    Mensaje = "No se encontró el cobro solicitado."
                };
            }

            if (cobro.Estado != EstadoCobro.Pendiente)
            {
                return new ResultadoOperacion
                {
                    Exito = false,
                    Mensaje = "Solo se pueden cancelar cobros pendientes."
                };
            }

            cobro.Estado = EstadoCobro.Cancelado;
            try
            {
                await _contexto.SaveChangesAsync();
            }
            catch (DbUpdateException)
            {
                return new ResultadoOperacion
                {
                    Exito = false,
                    Mensaje = "No se pudo cancelar el cobro. Inténtalo de nuevo más tarde."
                };
            }

            return new ResultadoOperacion
            {
                Exito = true,
                Mensaje = "El cobro se canceló correctamente."
            };
        }

        public async Task<List<CobroItemViewModel>> ConsultarCobrosAsync(
            string conductorId, EstadoCobro? estado, DateTime? fechaDesde, DateTime? fechaHasta)
        {
            await ActualizarCobrosExpiradosAsync(conductorId);

            var consulta = _contexto.Cobros
                .AsNoTracking()
                .Where(c => c.ConductorId == conductorId);

            if (estado.HasValue)
            {
                consulta = consulta.Where(c => c.Estado == estado.Value);
            }

            if (fechaDesde.HasValue)
            {
                var inicioUtc = fechaDesde.Value.Date.ToUniversalTime();
                consulta = consulta.Where(c => c.FechaCreacion >= inicioUtc);
            }

            if (fechaHasta.HasValue)
            {
                var finExclusivoUtc = fechaHasta.Value.Date.AddDays(1).ToUniversalTime();
                consulta = consulta.Where(c => c.FechaCreacion < finExclusivoUtc);
            }

            return await consulta
                .OrderByDescending(c => c.FechaCreacion)
                .Select(c => new CobroItemViewModel
                {
                    Id = c.Id,
                    Codigo = c.Codigo,
                    Descripcion = c.Descripcion,
                    Monto = c.Monto,
                    Estado = c.Estado,
                    FechaCreacion = c.FechaCreacion,
                    FechaExpiracion = c.FechaExpiracion,
                    NombreCliente = c.Pago != null && c.Pago.Cliente != null
                        ? c.Pago.Cliente.NombreCompleto
                        : null
                })
                .ToListAsync();
        }

        private async Task ActualizarCobrosExpiradosAsync(string conductorId)
        {
            var ahoraUtc = DateTime.UtcNow;
            var cobrosExpirados = await _contexto.Cobros
                .Where(c => c.ConductorId == conductorId
                    && c.Estado == EstadoCobro.Pendiente
                    && c.FechaExpiracion <= ahoraUtc)
                .ToListAsync();

            if (cobrosExpirados.Count == 0)
            {
                return;
            }

            foreach (var cobro in cobrosExpirados)
            {
                cobro.Estado = EstadoCobro.Expirado;
            }

            await _contexto.SaveChangesAsync();
        }

        private async Task<string> GenerarCodigoUnicoAsync()
        {
            string codigo;
            do
            {
                codigo = RandomNumberGenerator.GetInt32(0, 1_000_000).ToString("D6");
            }
            while (await _contexto.Cobros.AnyAsync(c => c.Codigo == codigo));

            return codigo;
        }
    }
}
