using KapsulMektup.Models;
using KapsulMektup.Services;
using Microsoft.AspNetCore.Mvc;

namespace KapsulMektup.Controllers.Api;

[ApiController]
[Route("api/letters")]
[Produces("application/json")]
public class LettersApiController(LetterService letterService) : ControllerBase
{
    [HttpPost]
    [ProducesResponseType<LetterCreatedResponse>(StatusCodes.Status201Created)]
    [ProducesResponseType<ValidationProblemDetails>(StatusCodes.Status400BadRequest)]
    public async Task<IActionResult> Create(CreateLetterRequest request, CancellationToken cancellationToken)
    {
        var input = new NewLetter(
            request.SenderName,
            request.RecipientEmail,
            request.Title,
            request.Body,
            request.UnlockAt!.Value.UtcDateTime);

        var result = await letterService.CreateAsync(input, cancellationToken);
        if (!result.Succeeded)
        {
            return ValidationProblem(new ValidationProblemDetails(result.Errors.ToDictionary(pair => pair.Key, pair => pair.Value)));
        }

        var letter = result.Letter!;
        var url = $"{Request.Scheme}://{Request.Host}/m/{letter.Id}";
        return Created($"/api/letters/{letter.Id}", new LetterCreatedResponse(letter.Id, TurkeyTime.ToOffset(letter.UnlockAtUtc), url));
    }

    [HttpGet("{id:guid}")]
    [ProducesResponseType<OpenLetterResponse>(StatusCodes.Status200OK)]
    [ProducesResponseType<LockedLetterResponse>(StatusCodes.Status423Locked)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> Get(Guid id, CancellationToken cancellationToken)
    {
        var lookup = await letterService.FindAsync(id, cancellationToken);

        return lookup.State switch
        {
            LetterState.Locked => StatusCode(StatusCodes.Status423Locked, new LockedLetterResponse(
                lookup.Letter!.Id,
                "locked",
                lookup.Letter.Title,
                TurkeyTime.ToOffset(lookup.Letter.UnlockAtUtc),
                (long)Math.Ceiling(lookup.Remaining.TotalSeconds))),
            LetterState.Open => Ok(new OpenLetterResponse(
                lookup.Letter!.Id,
                "open",
                lookup.Letter.Title,
                lookup.Letter.SenderName,
                lookup.Letter.Body,
                TurkeyTime.ToOffset(lookup.Letter.CreatedAtUtc),
                TurkeyTime.ToOffset(lookup.Letter.UnlockAtUtc))),
            _ => Problem(statusCode: StatusCodes.Status404NotFound, title: "Mektup bulunamadı."),
        };
    }
}
