using ErpMes.API.Authorization;
using ErpMes.Application.Authorization;
using ErpMes.Application.Common.Models;
using ErpMes.Application.Mes.Processes;
using ErpMes.Application.Mes.Processes.Models;
using Microsoft.AspNetCore.Mvc;

namespace ErpMes.API.Controllers.Mes;

/// <summary>
/// Process maintenance: the production process master with performance benchmarks, setup time,
/// and the operators qualified for each process. Read requires <c>mes.processes.read</c>; write
/// requires <c>mes.processes.write</c>.
/// </summary>
[ApiController]
[Route("api/processes")]
public sealed class ProcessesController(IProcessService service) : ControllerBase
{
    /// <summary>
    /// Lists processes with paging and a text search.
    /// </summary>
    /// <param name="request">Search, page, and page size.</param>
    [HttpGet]
    [HasEntitlement(Entitlements.ProcessesRead)]
    [ProducesResponseType<PagedResult<ProcessListItemDto>>(StatusCodes.Status200OK)]
    public async Task<ActionResult<PagedResult<ProcessListItemDto>>> GetProcesses(
        [FromQuery] ProcessListRequest request,
        CancellationToken cancellationToken
    )
    {
        return Ok(await service.GetProcessesAsync(request, cancellationToken));
    }

    /// <summary>
    /// Returns the active operators available for the operator picker.
    /// </summary>
    [HttpGet("operators")]
    [HasEntitlement(Entitlements.ProcessesRead)]
    [ProducesResponseType<IReadOnlyList<OperatorDto>>(StatusCodes.Status200OK)]
    public async Task<ActionResult<IReadOnlyList<OperatorDto>>> GetOperators(
        CancellationToken cancellationToken
    )
    {
        return Ok(await service.GetOperatorsAsync(cancellationToken));
    }

    /// <summary>
    /// Returns a process with its assigned operators.
    /// </summary>
    /// <param name="id">The process id.</param>
    [HttpGet("{id:int}")]
    [HasEntitlement(Entitlements.ProcessesRead)]
    [ProducesResponseType<ProcessDto>(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<ProcessDto>> GetProcess(
        int id,
        CancellationToken cancellationToken
    )
    {
        return Ok(await service.GetProcessAsync(id, cancellationToken));
    }

    /// <summary>
    /// Creates a process with its operator assignments. The code is trimmed, upper-cased, and
    /// unique among non-deleted processes.
    /// </summary>
    /// <param name="request">The process and its operator assignments.</param>
    [HttpPost]
    [HasEntitlement(Entitlements.ProcessesWrite)]
    [ProducesResponseType<ProcessDto>(StatusCodes.Status201Created)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status409Conflict)]
    public async Task<ActionResult<ProcessDto>> CreateProcess(
        CreateProcessRequest request,
        CancellationToken cancellationToken
    )
    {
        var process = await service.CreateProcessAsync(request, cancellationToken);

        return Created($"/api/processes/{process.Id}", process);
    }

    /// <summary>
    /// Updates a process and its operator assignments.
    /// </summary>
    /// <param name="id">The process id.</param>
    /// <param name="request">The process and its operator assignments.</param>
    [HttpPut("{id:int}")]
    [HasEntitlement(Entitlements.ProcessesWrite)]
    [ProducesResponseType<ProcessDto>(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    [ProducesResponseType(StatusCodes.Status409Conflict)]
    public async Task<ActionResult<ProcessDto>> UpdateProcess(
        int id,
        UpdateProcessRequest request,
        CancellationToken cancellationToken
    )
    {
        return Ok(await service.UpdateProcessAsync(id, request, cancellationToken));
    }

    /// <summary>
    /// Soft-deletes a process and its operator assignments; the code can then be reused.
    /// </summary>
    /// <param name="id">The process id.</param>
    [HttpDelete("{id:int}")]
    [HasEntitlement(Entitlements.ProcessesWrite)]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> DeleteProcess(int id, CancellationToken cancellationToken)
    {
        await service.DeleteProcessAsync(id, cancellationToken);

        return NoContent();
    }
}
