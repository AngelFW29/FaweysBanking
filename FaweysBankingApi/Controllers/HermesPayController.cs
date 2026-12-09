using System.Security.Claims;
using FaweysBankingApp.Core.Application.Dtos.Operations;
using FaweysBankingApp.Core.Application.Features.HermesPay.Commands;
using FaweysBankingApp.Core.Application.Features.HermesPay.Queries;
using FaweysBankingApp.Core.Application.Interfaces;
using FaweysBankingApp.Core.Domain.Entities;
using FaweysBankingApp.Core.Domain.Interfaces;
using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace FaweysBankingApi.Controllers;

/// <summary>
/// Procesador de pagos Hermes Pay. Permite a los comercios cobrar con tarjeta de crédito
/// y consultar sus transacciones. Los administradores pueden operar cualquier comercio.
/// </summary>
[ApiController]
[Route("pay")]
[Authorize(Roles = "Comercio,Administrador")]
[Produces("application/json")]
public sealed class HermesPayController : ControllerBase
{
    private readonly IMediator _mediator;
    private readonly IGenericRepository<Commerce> _commerces;

    public HermesPayController(IMediator mediator, IGenericRepository<Commerce> commerces)
    {
        _mediator = mediator;
        _commerces = commerces;
    }

    /// <summary>
    /// Procesa un pago con tarjeta de crédito en el comercio indicado.
    /// </summary>
    /// <remarks>
    /// Reglas:
    /// - Rol Comercio: <paramref name="commerceId"/> debe coincidir con el comercio del JWT; si no, 403.
    /// - Rol Administrador: puede operar cualquier <paramref name="commerceId"/>.
    /// - Valida tarjeta activa, expiración, CVC por hash y crédito disponible.
    /// - Registra el consumo (aprobado/rechazado) y acredita el monto en la cuenta principal del comercio.
    /// </remarks>
    /// <param name="ct">Token de cancelación.</param>
    /// <param name="commerceId">Identificador del comercio.</param>
    /// <param name="request">Datos de la tarjeta y monto.</param>
    /// <response code="204">Pago aprobado.</response>
    /// <response code="400">Datos inválidos o pago rechazado.</response>
    /// <response code="401">No autenticado.</response>
    /// <response code="403">El comercio no coincide con el JWT.</response>
    /// <response code="404">Comercio no encontrado.</response>
    [HttpPost("process-payment/{commerceId:int}")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
    public async Task<IActionResult> ProcessPayment(int commerceId, [FromBody] HermesPaymentRequest request, CancellationToken ct)
    {
        var (resolvedId, error) = await ResolveCommerceIdAsync(commerceId, ct);
        if (error is not null) return error;

        await _mediator.Send(new ProcessPaymentCommand(resolvedId, request), ct);
        return NoContent();
    }

    /// <summary>
    /// Lista las transacciones (consumos) del comercio, paginadas.
    /// </summary>
    /// <param name="ct">Token de cancelación.</param>
    /// <param name="commerceId">Identificador del comercio.</param>
    /// <param name="page">Página (1-based). Default 1.</param>
    /// <param name="pageSize">Tamaño de página (máx 20). Default 20.</param>
    /// <response code="200">Listado paginado.</response>
    /// <response code="401">No autenticado.</response>
    /// <response code="403">El comercio no coincide con el JWT.</response>
    /// <response code="404">Comercio no encontrado.</response>
    [HttpGet("get-transactions/{commerceId:int}")]
    [ProducesResponseType(typeof(HermesTransactionsDto), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
    public async Task<IActionResult> GetTransactions(int commerceId, [FromQuery] int page = 1, [FromQuery] int pageSize = 20, CancellationToken ct = default)
    {
        var (resolvedId, error) = await ResolveCommerceIdAsync(commerceId, ct);
        if (error is not null) return error;

        var result = await _mediator.Send(new GetTransactionsQuery(resolvedId, page, pageSize), ct);
        return Ok(result);
    }

    /// <summary>
    /// Resuelve el commerceId efectivo según el rol:
    /// - Administrador: usa el de la URL.
    /// - Comercio: usa el del JWT (ignora el de la URL, según PDF).
    /// </summary>
    private async Task<(int CommerceId, IActionResult? Error)> ResolveCommerceIdAsync(
        int urlCommerceId, CancellationToken ct)
    {
        if (User.IsInRole("Administrador"))
            return (urlCommerceId, null);

        var userId = User.FindFirstValue(ClaimTypes.NameIdentifier);
        if (string.IsNullOrEmpty(userId)) return (0, Unauthorized());

        var owned = await _commerces.FindAsync(c => c.UserId == userId && c.IsActive, ct);
        var commerce = owned.FirstOrDefault();
        if (commerce is null) return (0, Forbid());

        return (commerce.Id, null);   // ignora urlCommerceId
    }
}
