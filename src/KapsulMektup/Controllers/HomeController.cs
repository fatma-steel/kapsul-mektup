using KapsulMektup.Models;
using KapsulMektup.Services;
using Microsoft.AspNetCore.Mvc;

namespace KapsulMektup.Controllers;

public class HomeController(LetterService letterService) : Controller
{
    [HttpGet("/")]
    public IActionResult Index()
    {
        var tomorrow = TurkeyTime.ToTurkey(letterService.UtcNow.AddDays(1));
        var model = new LetterFormModel
        {
            UnlockAtLocal = new DateTime(tomorrow.Year, tomorrow.Month, tomorrow.Day, tomorrow.Hour, tomorrow.Minute, 0, DateTimeKind.Unspecified),
        };
        return View(model);
    }

    [HttpPost("/")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Index(LetterFormModel model, CancellationToken cancellationToken)
    {
        if (!ModelState.IsValid || model.UnlockAtLocal is null)
        {
            return View(model);
        }

        var input = new NewLetter(
            model.SenderName,
            model.RecipientEmail,
            model.Title,
            model.Body,
            TurkeyTime.ToUtc(model.UnlockAtLocal.Value));

        var result = await letterService.CreateAsync(input, cancellationToken);
        if (!result.Succeeded)
        {
            foreach (var (field, messages) in result.Errors)
            {
                var key = field == "UnlockAt" ? nameof(LetterFormModel.UnlockAtLocal) : field;
                foreach (var message in messages)
                {
                    ModelState.AddModelError(key, message);
                }
            }

            return View(model);
        }

        return RedirectToAction(nameof(Created), new { id = result.Letter!.Id });
    }

    [HttpGet("/olusturuldu/{id:guid}")]
    public async Task<IActionResult> Created(Guid id, CancellationToken cancellationToken)
    {
        var lookup = await letterService.FindAsync(id, cancellationToken);
        if (lookup.Letter is null)
        {
            return NotFound();
        }

        var letter = lookup.Letter;
        var link = $"{Request.Scheme}://{Request.Host}/m/{letter.Id}";
        return View(new LetterCreatedViewModel(letter.Id, letter.Title, link, letter.UnlockAtUtc, letter.RecipientEmail is not null));
    }

    [HttpGet("/nasil-calisir")]
    public IActionResult About() => View();
}
