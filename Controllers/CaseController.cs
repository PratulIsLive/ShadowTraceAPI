
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Authorization;
using ShadowTraceAPI.DTOs.Case;
using ShadowTraceAPI.DTOs.Common;
using ShadowTraceAPI.Services;

namespace ShadowTraceAPI.Controllers;

[Authorize]
[ApiController]
[Route("api/cases")]
public class CaseController : ControllerBase
{
    private readonly CaseService _caseService;

    public CaseController(CaseService caseService)
    {
        _caseService = caseService;
    }

    // Admin and Investigator can create cases
    [Authorize(Roles = "Admin,Investigator")]
    [HttpPost]
    public async Task<ActionResult<CaseResponse>> Create(
        CreateCaseRequest request)
    {
        var response = await _caseService.CreateAsync(request);

        return CreatedAtAction(
            nameof(GetById),
            new { id = response.Id },
            response);
    }

    // All authenticated roles can view all cases
    [HttpGet]
    public async Task<ActionResult<List<CaseSummaryResponse>>> GetAll(
        [FromQuery] PaginationRequest request)
    {
        var response = await _caseService.GetAllAsync(request);

        return Ok(response);
    }

    // All authenticated roles can view a case by ID
    [HttpGet("{id:int}")]
    public async Task<ActionResult<CaseResponse>> GetById(int id)
    {
        var response = await _caseService.GetByIdAsync(id);

        if (response == null)
            return NotFound();

        return Ok(response);
    }

    // Admin and Supervisor can update cases
    [Authorize(Roles = "Admin,Supervisor")]
    [HttpPut("{id:int}")]
    public async Task<IActionResult> Update(
        int id,
        UpdateCaseRequest request)
    {
        var updated = await _caseService.UpdateAsync(id, request);

        if (!updated)
            return NotFound();

        return NoContent();
    }

    // Only Admin can delete cases
    [Authorize(Roles = "Admin")]
    [HttpDelete("{id:int}")]
    public async Task<IActionResult> Delete(int id)
    {
        var deleted = await _caseService.DeleteAsync(id);

        if (!deleted)
            return NotFound();

        return NoContent();
    }
}
