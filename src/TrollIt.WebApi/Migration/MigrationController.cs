using System.Security.Cryptography;
using System.Text;
using Microsoft.AspNetCore.Mvc;
using TrollIt.Application.Auth;
using TrollIt.Application.Auth.UseCases;
using TrollIt.Domain.Auth;
using TrollIt.Domain.Profiles;
using TrollIt.Domain.ScriptCalls;
using TrollIt.WebApi.Auth;
using static TrollIt.WebApi.Auth.AuthResponses;

namespace TrollIt.WebApi.Migration;

[ApiController]
[Route("api/migration")]
public sealed class MigrationController(
    ImportMigrationAccountUseCase importMigrationAccount,
    IConfiguration configuration) : ControllerBase
{
    [HttpPost]
    public async Task<IActionResult> ImportAccount(
        ImportMigrationAccountRequest request,
        [FromHeader(Name = "X-TrollIt-Migration-Key")] string? suppliedKey,
        CancellationToken cancellationToken)
    {
        var configuredKey = configuration["Migration:Secret"];
        if (string.IsNullOrWhiteSpace(configuredKey) || configuredKey.Length < 32 ||
            string.IsNullOrEmpty(suppliedKey) ||
            !CryptographicOperations.FixedTimeEquals(
                SHA256.HashData(Encoding.UTF8.GetBytes(configuredKey)),
                SHA256.HashData(Encoding.UTF8.GetBytes(suppliedKey))))
        {
            return NotFound();
        }

        ImportMigrationAccountResult result;
        try
        {
            result = await importMigrationAccount.ExecuteAsync(
                new ImportMigrationAccountCommand(
                    request.TrollNumber,
                    request.RestrictedPassword,
                    request.Password,
                    request.PasswordConfirmation),
                cancellationToken);
        }
        catch (PasswordConfirmationMismatchException exception)
        {
            return BadRequest(new ApiMessage(exception.Message));
        }
        catch (TrollScriptCallLimitExceededException exception)
        {
            return TooManyRequests(exception);
        }

        await AuthSession.SignInAsync(HttpContext, result.User);
        return Ok(new ImportMigrationAccountResponse(
            AuthSession.ToAuthenticatedUser(result.User),
            result.AccountExisting,
            result.ProfileAvailable));
    }
}
