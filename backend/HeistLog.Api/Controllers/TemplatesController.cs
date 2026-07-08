using HeistLog.Application.Interfaces;
using HeistLog.Application.Schema;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace HeistLog.Api.Controllers;

public record UploadTemplateRequest(string Yaml);

[ApiController]
[Route("api/templates")]
[Authorize]
public class TemplatesController(ITemplateService templates, IBundledTemplateProvider bundled) : GameHubControllerBase
{
    [HttpGet("bundled")]
    public IActionResult ListBundled() => Ok(bundled.List());

    [HttpGet("bundled/{fileName}")]
    public IActionResult DownloadBundled(string fileName)
    {
        var yaml = bundled.ReadYaml(fileName);
        return yaml == null ? NotFound() : Content(yaml, "text/yaml");
    }

    [HttpPost]
    public async Task<IActionResult> Upload([FromBody] UploadTemplateRequest req)
    {
        if (string.IsNullOrWhiteSpace(req.Yaml))
            return BadRequest("YAML body is required.");
        try
        {
            return Ok(await templates.UploadAsync(UserId, req.Yaml));
        }
        catch (SchemaValidationException ex)
        {
            return BadRequest(ex.Message);
        }
    }

    [HttpPost("preview")]
    public IActionResult Preview([FromBody] UploadTemplateRequest req)
    {
        if (string.IsNullOrWhiteSpace(req.Yaml))
            return BadRequest("YAML body is required.");
        try
        {
            return Content(templates.PreviewSchemaJson(req.Yaml), "application/json");
        }
        catch (SchemaValidationException ex)
        {
            return BadRequest(ex.Message);
        }
    }

    [HttpGet]
    public async Task<IActionResult> List() => Ok(await templates.ListAsync(UserId));

    [HttpDelete("{id:guid}")]
    public async Task<IActionResult> Delete(Guid id)
    {
        try
        {
            await templates.DeleteAsync(UserId, id);
            return NoContent();
        }
        catch (KeyNotFoundException) { return NotFound(); }
        catch (InvalidOperationException ex) { return Conflict(ex.Message); }
    }

    [HttpGet("{id:guid}/preview")]
    public async Task<IActionResult> Preview(Guid id)
    {
        try
        {
            return Content(await templates.GetSchemaJsonAsync(UserId, id), "application/json");
        }
        catch (KeyNotFoundException) { return NotFound(); }
    }
}
