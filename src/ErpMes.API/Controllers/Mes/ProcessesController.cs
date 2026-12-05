using ErpMes.API.Authorization;
using ErpMes.Application.Authorization;
using ErpMes.Application.Common.Models;
using ErpMes.Application.Mes.Processes;
using ErpMes.Application.Mes.Processes.Models;
using Microsoft.AspNetCore.Mvc;
using Swashbuckle.AspNetCore.Annotations;

namespace ErpMes.API.Controllers.Mes;

[ApiController]
[Route("api/processes")]
[SwaggerTag(
    "Process maintenance: the production process master with performance benchmarks, setup time, "
        + "and the operators qualified for each process. Read requires mes.processes.read; write "
        + "requires mes.processes.write."
)]
public sealed class ProcessesController(IProcessService service) : ControllerBase
{
    [HttpGet]
    [HasEntitlement(Entitlements.ProcessesRead)]
    [SwaggerOperation(
        Summary = "List processes",
        Description = "Lists processes with paging and a text search."
    )]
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
    [SwaggerOperation(
        Summary = "List operators",
        Description = "Returns the active operators available for the operator picker."
    )]
    [ProducesResponseType<IReadOnlyList<OperatorDto>>(StatusCodes.Status200OK)]
    public async Task<ActionResult<IReadOnlyList<OperatorDto>>> GetOperators(
        CancellationToken cancellationToken
    )
    {
        return Ok(await service.GetOperatorsAsync(cancellationToken));
    }

    [HttpGet("{id:int}")]
    [HasEntitlement(Entitlements.ProcessesRead)]
    [SwaggerOperation(
        Summary = "Get process",
        Description = "Returns a process with its assigned operators."
    )]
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
    [SwaggerOperation(
        Summary = "Create process",
        Description = "Creates a process with its operator assignments. The code is trimmed, "
            + "upper-cased, and unique among non-deleted processes."
    )]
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
    [SwaggerOperation(
        Summary = "Update process",
        Description = "Updates a process and its operator assignments."
    )]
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
    [SwaggerOperation(
        Summary = "Delete process",
        Description = "Soft-deletes a process and its operator assignments; the code can then be "
            + "reused."
    )]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> DeleteProcess(int id, CancellationToken cancellationToken)
    {
        await service.DeleteProcessAsync(id, cancellationToken);

        return NoContent();
    }
}
