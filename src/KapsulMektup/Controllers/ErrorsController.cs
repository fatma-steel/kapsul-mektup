using KapsulMektup.Models;
using Microsoft.AspNetCore.Mvc;

namespace KapsulMektup.Controllers;

[ApiExplorerSettings(IgnoreApi = true)]
public class ErrorsController : Controller
{
    [Route("/hata/{code:int?}")]
    public IActionResult Index(int? code)
    {
        var statusCode = code ?? StatusCodes.Status500InternalServerError;
        var message = statusCode switch
        {
            StatusCodes.Status404NotFound => "Aradığınız mektup ya da sayfa bulunamadı.",
            StatusCodes.Status400BadRequest => "İstek geçersiz.",
            _ => "Beklenmeyen bir hata oluştu. Lütfen daha sonra tekrar deneyin.",
        };

        Response.StatusCode = statusCode;
        return View(new ErrorViewModel(statusCode, message));
    }
}
