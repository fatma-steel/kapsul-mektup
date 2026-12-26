using System.Security.Cryptography;
using System.Text;
using KapsulMektup.Models;
using KapsulMektup.Services;
using Microsoft.AspNetCore.Mvc;

namespace KapsulMektup.Controllers.Api;

[ApiController]
[Route("api/deliveries")]
[Produces("application/json")]
public class DeliveriesApiController(DeliveryService deliveryService, IConfiguration configuration) : ControllerBase
{
    public const string SecretHeaderName = "X-Cron-Secret";

    [HttpPost("run")]
    [ProducesResponseType<DeliveryRunResponse>(StatusCodes.Status200OK)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status503ServiceUnavailable)]
    public async Task<IActionResult> Run(CancellationToken cancellationToken)
    {
        var expected = configuration["CRON_SECRET"];
        if (string.IsNullOrWhiteSpace(expected))
        {
            return Problem(statusCode: StatusCodes.Status503ServiceUnavailable, title: "CRON_SECRET ayarlanmamış.");
        }

        var provided = Request.Headers[SecretHeaderName].ToString();
        if (!SecretsMatch(expected, provided))
        {
            return Problem(statusCode: StatusCodes.Status401Unauthorized, title: "Geçersiz anahtar.");
        }

        var baseUrl = $"{Request.Scheme}://{Request.Host}";
        var result = await deliveryService.DeliverDueLettersAsync(baseUrl, cancellationToken);
        return Ok(result);
    }

    internal static bool SecretsMatch(string expected, string provided) =>
        CryptographicOperations.FixedTimeEquals(Encoding.UTF8.GetBytes(expected), Encoding.UTF8.GetBytes(provided));
}
