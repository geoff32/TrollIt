using Microsoft.AspNetCore.Mvc;
using TrollIt.Application.Auth;
using TrollIt.Application.Auth.UseCases;
using TrollIt.Domain.Auth;
using static TrollIt.WebApi.Auth.AuthResponses;

namespace TrollIt.WebApi.Auth;

[ApiController]
[Route("api/auth")]
public sealed class AuthController(LoginUseCase login) : ControllerBase
{
    [HttpPost("login")]
    public async Task<IActionResult> Login(
        LoginRequest request,
        CancellationToken cancellationToken)
    {
        UserAccount user;
        try
        {
            user = await login.ExecuteAsync(request.TrollNumber, request.Password, cancellationToken);
        }
        catch (AuthenticationFailedException)
        {
            return Unauthorized(new ApiMessage("Numéro de troll ou mot de passe TrollIt incorrect."));
        }

        await SignInAsync(user);
        return Ok(ToAuthenticatedUser(user));
    }

    private Task SignInAsync(UserAccount user) => AuthSession.SignInAsync(HttpContext, user);

    private static AuthenticatedUser ToAuthenticatedUser(UserAccount user) => AuthSession.ToAuthenticatedUser(user);
}
