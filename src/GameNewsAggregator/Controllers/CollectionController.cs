using GameNewsAggregator.Features.Collection;
using GameNewsAggregator.Features.Content;
using GameNewsAggregator.Features.Games;
using GameNewsAggregator.Features.Summary;
using MediatR;
using Microsoft.AspNetCore.Mvc;

namespace GameNewsAggregator.Controllers;

/// <summary>
/// Контроллер сбора и получения контента.
/// </summary>
[ApiController]
[Route("api")]
public class CollectionController : ControllerBase
{
    private readonly IMediator _mediator;

    public CollectionController(IMediator mediator)
    {
        _mediator = mediator;
    }

    /// <summary>
    /// Получить выжимку по игре (основной endpoint для фронтенда).
    /// </summary>
    [HttpGet("summary/{gameName}")]
    [ProducesResponseType(typeof(GetSummaryResult), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    public async Task<IActionResult> GetSummary(string gameName, [FromQuery] bool force = false, CancellationToken ct = default)
    {
        try
        {
            var result = await _mediator.Send(new GetSummaryQuery(gameName, force), ct);
            return Ok(result);
        }
        catch (InvalidOperationException ex)
        {
            return BadRequest(new { error = ex.Message });
        }
    }

    /// <summary>
    /// Принудительно собрать данные и сгенерировать выжимку.
    /// </summary>
    [HttpPost("collect/{gameName}")]
    [ProducesResponseType(typeof(CollectGameResult), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    public async Task<IActionResult> Collect(string gameName, CancellationToken ct)
    {
        try
        {
            var result = await _mediator.Send(new CollectGameCommand(gameName), ct);
            return Ok(result);
        }
        catch (InvalidOperationException ex)
        {
            return BadRequest(new { error = ex.Message });
        }
    }

    /// <summary>
    /// Получить сырые материалы (для отладки).
    /// </summary>
    [HttpGet("content/{gameName}")]
    [ProducesResponseType(typeof(IReadOnlyList<Models.ContentItem>), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    public async Task<IActionResult> GetContent(string gameName, CancellationToken ct)
    {
        try
        {
            var result = await _mediator.Send(new GetContentQuery(gameName), ct);
            return Ok(result);
        }
        catch (InvalidOperationException ex)
        {
            return BadRequest(new { error = ex.Message });
        }
    }

    /// <summary>
    /// Получить белый список игр.
    /// </summary>
    [HttpGet("games")]
    [ProducesResponseType(typeof(IReadOnlyList<GameListItem>), StatusCodes.Status200OK)]
    public async Task<IActionResult> GetGames(CancellationToken ct)
    {
        var result = await _mediator.Send(new GetGamesQuery(), ct);
        return Ok(result);
    }
}
