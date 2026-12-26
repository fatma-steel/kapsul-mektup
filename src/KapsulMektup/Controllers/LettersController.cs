using KapsulMektup.Models;
using KapsulMektup.Services;
using Microsoft.AspNetCore.Mvc;

namespace KapsulMektup.Controllers;

public class LettersController(LetterService letterService) : Controller
{
    [HttpGet("/m/{id:guid}")]
    public async Task<IActionResult> Show(Guid id, CancellationToken cancellationToken)
    {
        var lookup = await letterService.FindAsync(id, cancellationToken);

        switch (lookup.State)
        {
            case LetterState.Locked:
                var locked = lookup.Letter!;
                Response.StatusCode = StatusCodes.Status423Locked;
                return View("Locked", new LockedLetterViewModel(
                    locked.Title,
                    locked.SenderName,
                    locked.CreatedAtUtc,
                    locked.UnlockAtUtc,
                    (long)Math.Ceiling(lookup.Remaining.TotalSeconds)));

            case LetterState.Open:
                var open = lookup.Letter!;
                return View("Open", new OpenLetterViewModel(
                    open.Title,
                    open.SenderName,
                    open.Body,
                    open.CreatedAtUtc,
                    open.UnlockAtUtc));

            default:
                return NotFound();
        }
    }
}
