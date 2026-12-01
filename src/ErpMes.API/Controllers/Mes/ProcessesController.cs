using ErpMes.API.Authorization;
using ErpMes.Application.Authorization;
using ErpMes.Application.Common.Models;
using ErpMes.Application.Mes.Processes;
using ErpMes.Application.Mes.Processes.Models;
using Microsoft.AspNetCore.Mvc;

namespace ErpMes.API.Controllers.Mes;

[ApiController]
[Route("api/processes")]
public sealed class ProcessesController(IProcessService service) : ControllerBase
{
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

    [HttpGet("operators")]
    [HasEntitlement(Entitlements.ProcessesRead)]
    [ProducesResponseType<IReadOnlyList<OperatorDto>>(StatusCodes.Status200OK)]
    public async Task<ActionResult<IReadOnlyList<OperatorDto>>> GetOperators(
        CancellationToken cancellationToken
    )
    {
        return Ok(await service.GetOperatorsAsync(cancellationToken));
    }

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
