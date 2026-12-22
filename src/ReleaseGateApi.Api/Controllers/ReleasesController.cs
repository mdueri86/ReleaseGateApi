using Microsoft.AspNetCore.Mvc;
using ReleaseGateApi.Api.Contracts;
using ReleaseGateApi.Api.Mapping;
using ReleaseGateApi.Domain.Services;

namespace ReleaseGateApi.Api.Controllers;

[ApiController]
[Route("api/releases")]
public sealed class ReleasesController : ControllerBase
{
    private readonly ReleaseService _releaseService;
    private readonly ILogger<ReleasesController> _logger;

    public ReleasesController(ReleaseService releaseService, ILogger<ReleasesController> logger)
    {
        _releaseService = releaseService;
        _logger = logger;
    }

    [HttpPost]
    [ProducesResponseType(typeof(ReleaseResponse), StatusCodes.Status201Created)]
    [ProducesResponseType(typeof(ValidationProblemDetails), StatusCodes.Status400BadRequest)]
    public async Task<ActionResult<ReleaseResponse>> Create(
        [FromBody] CreateReleaseRequest request,
        CancellationToken cancellationToken)
    {
        var release = await _releaseService.CreateAsync(
            request.ServiceName!,
            request.Version!,
            request.CommitSha!,
            cancellationToken);

        _logger.LogInformation(
            "Created release {ReleaseId} for service {ServiceName} version {Version}",
            release.Id,
            release.ServiceName,
            release.Version);

        var response = ReleaseMappings.ToResponse(release, includeChecks: false);
        return Created($"/api/releases/{release.Id}", response);
    }

    [HttpGet]
    [ProducesResponseType(typeof(IReadOnlyList<ReleaseResponse>), StatusCodes.Status200OK)]
    public async Task<ActionResult<IReadOnlyList<ReleaseResponse>>> List(
        [FromQuery] string? serviceName,
        CancellationToken cancellationToken)
    {
        var releases = await _releaseService.ListAsync(serviceName, cancellationToken);
        _logger.LogInformation(
            "Listed {ReleaseCount} releases for service filter {ServiceName}",
            releases.Count,
            serviceName);

        return Ok(releases.Select(release => ReleaseMappings.ToResponse(release, includeChecks: false)).ToList());
    }

    [HttpGet("{id:guid}")]
    [ProducesResponseType(typeof(ReleaseResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
    public async Task<ActionResult<ReleaseResponse>> GetById(Guid id, CancellationToken cancellationToken)
    {
        var release = await _releaseService.GetByIdAsync(id, cancellationToken);
        if (release is null)
        {
            _logger.LogInformation("Release {ReleaseId} was not found", id);
            return ReleaseNotFound(id);
        }

        return Ok(ReleaseMappings.ToResponse(release, includeChecks: true));
    }

    [HttpPost("{id:guid}/checks")]
    [ProducesResponseType(typeof(ReleaseResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ValidationProblemDetails), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
    public async Task<ActionResult<ReleaseResponse>> RecordCheck(
        Guid id,
        [FromBody] RecordGateCheckRequest request,
        CancellationToken cancellationToken)
    {
        var release = await _releaseService.RecordCheckAsync(
            id,
            request.GateName!.Value,
            request.Passed!.Value,
            request.Details,
            cancellationToken);

        if (release is null)
        {
            _logger.LogInformation("Cannot record gate check because release {ReleaseId} was not found", id);
            return ReleaseNotFound(id);
        }

        _logger.LogInformation(
            "Recorded gate {GateName} for release {ReleaseId} with passed {Passed} and status {Status}",
            request.GateName,
            release.Id,
            request.Passed,
            release.Status);

        return Ok(ReleaseMappings.ToResponse(release, includeChecks: true));
    }

    private ActionResult ReleaseNotFound(Guid id)
    {
        return Problem(
            title: "Release not found",
            detail: $"No release exists with id {id}.",
            statusCode: StatusCodes.Status404NotFound);
    }
}
