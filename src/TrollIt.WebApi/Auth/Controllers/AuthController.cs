using System.Globalization;
using System.Security.Claims;
using System.ComponentModel.DataAnnotations;
using System.Security.Cryptography;
using System.Text;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.DataProtection;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using TrollIt.Infrastructure.Auth;
using TrollIt.Infrastructure.Groups;
using TrollIt.Infrastructure.Mountyhall;
using TrollIt.Infrastructure.Profiles;
using TrollIt.WebApi.Mountyhall;

namespace TrollIt.WebApi.Auth.Controllers;

[ApiController]
[Route("api/auth")]
public sealed class AuthController(
    IUserRepository users,
    ITrollGroupRepository groups,
    ITrollProfileService trollProfiles,
    ITrollViewService trollViews,
    ITrollViewRepository trollViewRepository,
    ITrollDiplomacyRepository trollDiplomacyRepository,
    ITrollProfileRepository trollProfileRepository,
    ITrollScriptCallCounter scriptCallCounter,
    IPasswordHasher<UserRecord> passwordHasher,
    IDataProtectionProvider dataProtectionProvider,
    PublicTrollDirectory publicTrollDirectory,
    IConfiguration configuration) : ControllerBase
{
    private readonly IDataProtector restrictedPasswordProtector =
        dataProtectionProvider.CreateProtector("TrollIt.MountyHallRestrictedPassword.v1");

    [HttpPost("migration")]
    public async Task<IActionResult> ImportAccount(
        ImportMigrationAccountRequest request,
        CancellationToken cancellationToken)
    {
        var configuredKey = configuration["Migration:Secret"];
        var suppliedKey = Request.Headers["X-TrollIt-Migration-Key"].ToString();
        if (string.IsNullOrWhiteSpace(configuredKey) || configuredKey.Length < 32 ||
            string.IsNullOrEmpty(suppliedKey) ||
            !CryptographicOperations.FixedTimeEquals(
                SHA256.HashData(Encoding.UTF8.GetBytes(configuredKey)),
                SHA256.HashData(Encoding.UTF8.GetBytes(suppliedKey))))
        {
            return NotFound();
        }

        if (!string.Equals(request.Password, request.PasswordConfirmation, StringComparison.Ordinal))
        {
            return BadRequest(new { message = "Les mots de passe ne correspondent pas." });
        }

        var trollNumber = request.TrollNumber.Trim();
        var existingUser = await users.FindByTrollNumberAsync(trollNumber, cancellationToken);
        if (existingUser is not null)
        {
            await SignInAsync(existingUser);
            return Ok(new { user = ToAuthenticatedUser(existingUser), accountExisting = true, profileAvailable = (bool?)null });
        }

        var restrictedPassword = request.RestrictedPassword ?? string.Empty;
        TrollProfile? profile;
        try
        {
            if (string.IsNullOrEmpty(restrictedPassword))
            {
                throw new InvalidTrollCredentialsException();
            }
            profile = await trollProfiles.GetProfileAsync(
                trollNumber, restrictedPassword, cancellationToken);
        }
        catch (InvalidTrollCredentialsException)
        {
            profile = null;
        }
        catch (TrollScriptCallLimitExceededException exception)
        {
            return TooManyRequests(exception);
        }

        var user = new UserRecord(
            Guid.NewGuid(), trollNumber, profile?.Name ?? $"Troll {trollNumber}", string.Empty,
            restrictedPasswordProtector.Protect(restrictedPassword), DateTime.UtcNow);
        user = user with { PasswordHash = passwordHasher.HashPassword(user, request.Password) };
        var newUserId = user.Id;
        user = await users.ImportAsync(user, cancellationToken);
        var accountExisting = user.Id != newUserId;
        if (!accountExisting && profile is not null)
        {
            await trollProfileRepository.SaveAsync(user.Id, profile, cancellationToken);
        }

        await SignInAsync(user);
        return Ok(new
        {
            user = ToAuthenticatedUser(user),
            accountExisting,
            profileAvailable = accountExisting ? (bool?)null : profile is not null
        });
    }

    [HttpPost("register")]
    public async Task<IActionResult> Register(
        RegisterRequest request,
        CancellationToken cancellationToken)
    {
        if (!string.Equals(request.Password, request.PasswordConfirmation, StringComparison.Ordinal))
        {
            return BadRequest(new { message = "Les mots de passe ne correspondent pas." });
        }

        var trollNumber = request.TrollNumber.Trim();
        TrollProfile profile;
        try
        {
            profile = await trollProfiles.GetProfileAsync(
                trollNumber,
                request.RestrictedPassword,
                cancellationToken);
        }
        catch (InvalidTrollCredentialsException)
        {
            return Unauthorized(new
            {
                message = "Numéro de troll ou mot de passe restreint MountyHall incorrect."
            });
        }
        catch (TrollScriptCallLimitExceededException exception)
        {
            return TooManyRequests(exception);
        }

        var user = new UserRecord(
            Guid.NewGuid(),
            trollNumber,
            profile.Name,
            string.Empty,
            restrictedPasswordProtector.Protect(request.RestrictedPassword),
            DateTime.UtcNow);
        user = user with { PasswordHash = passwordHasher.HashPassword(user, request.Password) };

        try
        {
            await users.CreateAsync(user, trollNumber, profile, cancellationToken);
        }
        catch (UserAlreadyExistsException)
        {
            return Conflict(new { message = "Ce numéro de troll est déjà associé à un compte." });
        }

        await SignInAsync(user);
        return Ok(ToAuthenticatedUser(user));
    }

    [HttpPost("login")]
    public async Task<IActionResult> Login(
        LoginRequest request,
        CancellationToken cancellationToken)
    {
        var user = await users.FindByTrollNumberAsync(
            request.TrollNumber.Trim(),
            cancellationToken);

        if (user is null ||
            passwordHasher.VerifyHashedPassword(user, user.PasswordHash, request.Password)
            == PasswordVerificationResult.Failed)
        {
            return Unauthorized(new { message = "Numéro de troll ou mot de passe TrollIt incorrect." });
        }

        await SignInAsync(user);
        return Ok(ToAuthenticatedUser(user));
    }

    [HttpPost("reset-password")]
    public async Task<IActionResult> ResetPassword(
        ResetPasswordRequest request,
        CancellationToken cancellationToken)
    {
        if (!string.Equals(request.NewPassword, request.PasswordConfirmation, StringComparison.Ordinal))
        {
            return BadRequest(new { message = "Les mots de passe ne correspondent pas." });
        }

        var trollNumber = request.TrollNumber.Trim();
        TrollProfile resetProfile;
        try
        {
            resetProfile = await trollProfiles.GetProfileAsync(
                trollNumber,
                request.RestrictedPassword,
                cancellationToken);
        }
        catch (InvalidTrollCredentialsException)
        {
            return Unauthorized(new
            {
                message = "Vérifiez le numéro de troll, le mot de passe restreint MountyHall et l’existence du compte TrollIt."
            });
        }
        catch (TrollScriptCallLimitExceededException exception)
        {
            return TooManyRequests(exception);
        }

        var user = await users.FindByTrollNumberAsync(trollNumber, cancellationToken);
        if (user is null)
        {
            return Unauthorized(new
            {
                message = "Vérifiez le numéro de troll, le mot de passe restreint MountyHall et l’existence du compte TrollIt."
            });
        }

        var profileMissing = await trollProfileRepository.GetByUserIdAsync(user.Id, cancellationToken) is null;
        if (profileMissing)
        {
            await trollProfileRepository.SaveAsync(user.Id, resetProfile, cancellationToken);
        }

        var passwordHash = passwordHasher.HashPassword(user, request.NewPassword);
        var restrictedPasswordProtected = restrictedPasswordProtector.Protect(request.RestrictedPassword);
        if (!await users.UpdatePasswordAsync(
                user.Id,
                passwordHash,
                restrictedPasswordProtected,
                profileMissing ? resetProfile.Name : null,
                cancellationToken))
        {
            return Unauthorized(new
            {
                message = "Vérifiez le numéro de troll, le mot de passe restreint MountyHall et l’existence du compte TrollIt."
            });
        }

        return Ok(new { message = "Le mot de passe TrollIt a été réinitialisé." });
    }

    [Authorize]
    [HttpPost("password")]
    public async Task<IActionResult> ChangePassword(
        ChangePasswordRequest request,
        CancellationToken cancellationToken)
    {
        if (!string.Equals(request.NewPassword, request.PasswordConfirmation, StringComparison.Ordinal))
        {
            return BadRequest(new { message = "Les mots de passe ne correspondent pas." });
        }

        var user = await FindCurrentUserAsync(cancellationToken);
        if (user is null)
        {
            return Unauthorized();
        }

        if (passwordHasher.VerifyHashedPassword(user, user.PasswordHash, request.CurrentPassword)
            == PasswordVerificationResult.Failed)
        {
            return Unauthorized(new { message = "Le mot de passe TrollIt actuel est incorrect." });
        }

        var passwordHash = passwordHasher.HashPassword(user, request.NewPassword);
        if (!await users.UpdatePasswordAsync(
                user.Id,
                passwordHash,
                user.RestrictedPasswordProtected,
                null,
                cancellationToken))
        {
            return Unauthorized();
        }

        return Ok(new { message = "Votre mot de passe TrollIt a été modifié." });
    }

    [Authorize]
    [HttpPost("restricted-password")]
    public async Task<IActionResult> UpdateRestrictedPassword(
        UpdateRestrictedPasswordRequest request,
        CancellationToken cancellationToken)
    {
        var user = await FindCurrentUserAsync(cancellationToken);
        if (user is null)
        {
            return Unauthorized();
        }

        try
        {
            await trollProfiles.GetProfileAsync(user.TrollNumber, request.RestrictedPassword, cancellationToken);
        }
        catch (InvalidTrollCredentialsException)
        {
            return Unauthorized(new { message = "Le mot de passe restreint MountyHall est incorrect." });
        }
        catch (TrollScriptCallLimitExceededException exception)
        {
            return TooManyRequests(exception);
        }

        if (!await users.UpdatePasswordAsync(
                user.Id,
                user.PasswordHash,
                restrictedPasswordProtector.Protect(request.RestrictedPassword),
                null,
                cancellationToken))
        {
            return Unauthorized();
        }

        return Ok(new { message = "Le mot de passe restreint MountyHall a été mis à jour." });
    }

    private async Task<UserRecord?> FindCurrentUserAsync(CancellationToken cancellationToken)
    {
        var id = User.FindFirstValue(ClaimTypes.NameIdentifier);
        var trollNumber = User.FindFirstValue("troll_number");
        if (!Guid.TryParse(id, out var userId) || trollNumber is null)
        {
            return null;
        }

        var user = await users.FindByTrollNumberAsync(trollNumber, cancellationToken);
        return user?.Id == userId ? user : null;
    }

    [Authorize]
    [HttpGet("me")]
    public IActionResult Me()
    {
        var id = User.FindFirstValue(ClaimTypes.NameIdentifier);
        var trollNumber = User.FindFirstValue("troll_number");
        var displayName = User.Identity?.Name;

        if (!Guid.TryParse(id, out var userId) || trollNumber is null || displayName is null)
        {
            return Unauthorized();
        }

        return Ok(new AuthenticatedUser(userId, trollNumber, displayName));
    }

    [Authorize]
    [HttpGet("profile")]
    public async Task<IActionResult> Profile(CancellationToken cancellationToken)
    {
        var id = User.FindFirstValue(ClaimTypes.NameIdentifier);
        if (!Guid.TryParse(id, out var userId))
        {
            return Unauthorized();
        }

        var profile = await trollProfileRepository.GetByUserIdAsync(userId, cancellationToken);
        return profile is null ? NotFound() : Ok(profile);
    }

    [Authorize]
    [HttpGet("script-calls")]
    public async Task<IActionResult> ScriptCalls(CancellationToken cancellationToken)
    {
        var trollNumber = User.FindFirstValue("troll_number");
        return trollNumber is null
            ? Unauthorized()
            : Ok(await scriptCallCounter.GetUsageAsync(trollNumber, cancellationToken));
    }

    [Authorize]
    [HttpGet("script-calls/{trollId:int}")]
    public async Task<IActionResult> SharedScriptCalls(int trollId, CancellationToken cancellationToken)
    {
        var id = User.FindFirstValue(ClaimTypes.NameIdentifier);
        if (!Guid.TryParse(id, out var viewerUserId))
        {
            return Unauthorized();
        }

        var sharedProfile = await FindSharedProfileAsync(trollId, viewerUserId, cancellationToken);
        if (sharedProfile is null)
        {
            return NotFound(new { message = "Ce troll ne partage pas son profil avec vos groupes." });
        }

        var profileOwner = await users.FindByTrollNumberAsync(
            trollId.ToString(CultureInfo.InvariantCulture),
            cancellationToken);
        if (profileOwner is null || profileOwner.Id != sharedProfile.UserId)
        {
            return NotFound(new { message = "Ce profil n’est plus disponible." });
        }

        return Ok(await scriptCallCounter.GetUsageAsync(profileOwner.TrollNumber, cancellationToken));
    }

    [Authorize]
    [HttpPut("script-calls")]
    public async Task<IActionResult> UpdateScriptCallLimits(
        UpdateTrollScriptCallLimitsRequest request,
        CancellationToken cancellationToken)
    {
        var trollNumber = User.FindFirstValue("troll_number");
        if (trollNumber is null)
        {
            return Unauthorized();
        }

        var limits = new TrollScriptCallLimits(
            request.DynamicLimit,
            request.StaticLimit,
            request.CounterLimit);
        await scriptCallCounter.SetLimitsAsync(trollNumber, limits, cancellationToken);
        return Ok(await scriptCallCounter.GetUsageAsync(trollNumber, cancellationToken));
    }

    [Authorize]
    [HttpPost("profile/refresh")]
    public async Task<IActionResult> RefreshProfile(
        RefreshProfileRequest request,
        CancellationToken cancellationToken)
    {
        var id = User.FindFirstValue(ClaimTypes.NameIdentifier);
        var currentTrollNumber = User.FindFirstValue("troll_number");
        if (!Guid.TryParse(id, out var currentUserId) || currentTrollNumber is null)
        {
            return Unauthorized();
        }

        UserRecord? profileOwner;
        if (request.TrollId is null ||
            string.Equals(request.TrollId.Value.ToString(), currentTrollNumber, StringComparison.Ordinal))
        {
            profileOwner = await users.FindByTrollNumberAsync(currentTrollNumber, cancellationToken);
            if (profileOwner is null || profileOwner.Id != currentUserId)
            {
                return NotFound();
            }
        }
        else
        {
            var sharedProfile = await FindSharedProfileAsync(
                request.TrollId.Value,
                currentUserId,
                cancellationToken);
            if (sharedProfile is null)
            {
                return NotFound(new { message = "Ce troll ne partage pas son profil avec vos groupes." });
            }

            profileOwner = await users.FindByTrollNumberAsync(
                request.TrollId.Value.ToString(),
                cancellationToken);
            if (profileOwner is null || profileOwner.Id != sharedProfile.UserId)
            {
                return NotFound(new { message = "Ce profil n’est plus disponible." });
            }
        }

        TrollProfile refreshedProfile;
        try
        {
            var restrictedPassword = restrictedPasswordProtector.Unprotect(profileOwner.RestrictedPasswordProtected);
            refreshedProfile = await trollProfiles.GetProfileAsync(
                profileOwner.TrollNumber,
                restrictedPassword,
                cancellationToken);
        }
        catch (InvalidTrollCredentialsException)
        {
            return Conflict(new
            {
                message = "Le mot de passe restreint MountyHall enregistré n’est plus valide."
            });
        }
        catch (TrollScriptCallLimitExceededException exception)
        {
            return TooManyRequests(exception);
        }

        await trollProfileRepository.SaveAsync(profileOwner.Id, refreshedProfile, cancellationToken);
        var savedProfile = await trollProfileRepository.GetByUserIdAsync(profileOwner.Id, cancellationToken);
        return savedProfile is null ? NotFound() : Ok(savedProfile);
    }

    [Authorize]
    [HttpPost("profile/bonus-maluses/refresh")]
    public async Task<IActionResult> RefreshBonusMaluses(
        RefreshProfileRequest request,
        CancellationToken cancellationToken)
    {
        var id = User.FindFirstValue(ClaimTypes.NameIdentifier);
        var currentTrollNumber = User.FindFirstValue("troll_number");
        if (!Guid.TryParse(id, out var currentUserId) || currentTrollNumber is null)
        {
            return Unauthorized();
        }

        UserRecord? profileOwner;
        if (request.TrollId is null ||
            string.Equals(request.TrollId.Value.ToString(), currentTrollNumber, StringComparison.Ordinal))
        {
            profileOwner = await users.FindByTrollNumberAsync(currentTrollNumber, cancellationToken);
            if (profileOwner is null || profileOwner.Id != currentUserId)
            {
                return NotFound();
            }
        }
        else
        {
            var sharedProfile = await FindSharedProfileAsync(
                request.TrollId.Value,
                currentUserId,
                cancellationToken);
            if (sharedProfile is null)
            {
                return NotFound(new { message = "Ce troll ne partage pas son profil avec vos groupes." });
            }

            profileOwner = await users.FindByTrollNumberAsync(
                request.TrollId.Value.ToString(),
                cancellationToken);
            if (profileOwner is null || profileOwner.Id != sharedProfile.UserId)
            {
                return NotFound(new { message = "Ce profil n’est plus disponible." });
            }
        }

        IReadOnlyList<TrollBonusMalus> bonusMaluses;
        try
        {
            var restrictedPassword = restrictedPasswordProtector.Unprotect(profileOwner.RestrictedPasswordProtected);
            bonusMaluses = await trollProfiles.GetBonusMalusesAsync(
                profileOwner.TrollNumber,
                restrictedPassword,
                cancellationToken);
        }
        catch (InvalidTrollCredentialsException)
        {
            return Conflict(new
            {
                message = "Le mot de passe restreint MountyHall enregistré n’est plus valide."
            });
        }
        catch (TrollScriptCallLimitExceededException exception)
        {
            return TooManyRequests(exception);
        }

        await trollProfileRepository.SaveBonusMalusesAsync(profileOwner.Id, bonusMaluses, cancellationToken);
        return Ok(bonusMaluses);
    }

    [Authorize]
    [HttpPost("profile/flies/refresh")]
    public async Task<IActionResult> RefreshFlies(
        RefreshProfileRequest request,
        CancellationToken cancellationToken)
    {
        var id = User.FindFirstValue(ClaimTypes.NameIdentifier);
        var currentTrollNumber = User.FindFirstValue("troll_number");
        if (!Guid.TryParse(id, out var currentUserId) || currentTrollNumber is null)
        {
            return Unauthorized();
        }

        UserRecord? profileOwner;
        if (request.TrollId is null ||
            string.Equals(request.TrollId.Value.ToString(), currentTrollNumber, StringComparison.Ordinal))
        {
            profileOwner = await users.FindByTrollNumberAsync(currentTrollNumber, cancellationToken);
            if (profileOwner is null || profileOwner.Id != currentUserId)
            {
                return NotFound();
            }
        }
        else
        {
            var sharedProfile = await FindSharedProfileAsync(
                request.TrollId.Value,
                currentUserId,
                cancellationToken);
            if (sharedProfile is null)
            {
                return NotFound(new { message = "Ce troll ne partage pas son profil avec vos groupes." });
            }

            profileOwner = await users.FindByTrollNumberAsync(
                request.TrollId.Value.ToString(),
                cancellationToken);
            if (profileOwner is null || profileOwner.Id != sharedProfile.UserId)
            {
                return NotFound(new { message = "Ce profil n’est plus disponible." });
            }
        }

        IReadOnlyList<TrollFly> flies;
        try
        {
            var restrictedPassword = restrictedPasswordProtector.Unprotect(profileOwner.RestrictedPasswordProtected);
            flies = await trollProfiles.GetFliesAsync(
                profileOwner.TrollNumber,
                restrictedPassword,
                cancellationToken);
        }
        catch (InvalidTrollCredentialsException)
        {
            return Conflict(new
            {
                message = "Le mot de passe restreint MountyHall enregistré n’est plus valide."
            });
        }
        catch (TrollScriptCallLimitExceededException exception)
        {
            return TooManyRequests(exception);
        }

        var retrievedAt = DateTime.UtcNow;
        await trollProfileRepository.SaveFliesAsync(profileOwner.Id, flies, retrievedAt, cancellationToken);
        return Ok(new { flies, fliesRetrievedAt = retrievedAt });
    }

    [Authorize]
    [HttpPost("profile/equipment/refresh")]
    public async Task<IActionResult> RefreshEquipment(
        RefreshProfileRequest request,
        CancellationToken cancellationToken)
    {
        var id = User.FindFirstValue(ClaimTypes.NameIdentifier);
        var currentTrollNumber = User.FindFirstValue("troll_number");
        if (!Guid.TryParse(id, out var currentUserId) || currentTrollNumber is null)
        {
            return Unauthorized();
        }

        UserRecord? profileOwner;
        if (request.TrollId is null ||
            string.Equals(request.TrollId.Value.ToString(), currentTrollNumber, StringComparison.Ordinal))
        {
            profileOwner = await users.FindByTrollNumberAsync(currentTrollNumber, cancellationToken);
            if (profileOwner is null || profileOwner.Id != currentUserId)
            {
                return NotFound();
            }
        }
        else
        {
            var sharedProfile = await FindSharedProfileAsync(
                request.TrollId.Value,
                currentUserId,
                cancellationToken);
            if (sharedProfile is null)
            {
                return NotFound(new { message = "Ce troll ne partage pas son profil avec vos groupes." });
            }

            profileOwner = await users.FindByTrollNumberAsync(
                request.TrollId.Value.ToString(),
                cancellationToken);
            if (profileOwner is null || profileOwner.Id != sharedProfile.UserId)
            {
                return NotFound(new { message = "Ce profil n’est plus disponible." });
            }
        }

        IReadOnlyList<TrollEquipment> equipment;
        try
        {
            var restrictedPassword = restrictedPasswordProtector.Unprotect(profileOwner.RestrictedPasswordProtected);
            equipment = await trollProfiles.GetEquipmentAsync(
                profileOwner.TrollNumber,
                restrictedPassword,
                cancellationToken);
        }
        catch (InvalidTrollCredentialsException)
        {
            return Conflict(new
            {
                message = "Le mot de passe restreint MountyHall enregistré n’est plus valide."
            });
        }
        catch (TrollScriptCallLimitExceededException exception)
        {
            return TooManyRequests(exception);
        }

        var retrievedAt = DateTime.UtcNow;
        await trollProfileRepository.SaveEquipmentAsync(
            profileOwner.Id,
            equipment,
            retrievedAt,
            cancellationToken);
        return Ok(new { equipment, equipmentRetrievedAt = retrievedAt });
    }

    [Authorize]
    [HttpGet("view")]
    public async Task<IActionResult> View(CancellationToken cancellationToken)
    {
        var id = User.FindFirstValue(ClaimTypes.NameIdentifier);
        if (!Guid.TryParse(id, out var currentUserId))
        {
            return Unauthorized();
        }

        var view = await trollViewRepository.GetByUserIdAsync(currentUserId, cancellationToken);
        var customDiplomacy = await trollDiplomacyRepository.GetForUserAsync(currentUserId, cancellationToken);
        return new JsonResult(await publicTrollDirectory.EnrichWithPublicTrollDetailsAsync(
            view,
            ParseTrollId(User.FindFirstValue("troll_number")),
            customDiplomacy,
            cancellationToken));
    }

    [Authorize]
    [HttpGet("guilds")]
    public async Task<IActionResult> Guilds(CancellationToken cancellationToken)
    {
        return Ok(await publicTrollDirectory.GetPublicGuildNamesAsync(cancellationToken));
    }

    [Authorize]
    [HttpPost("view/refresh")]
    public async Task<IActionResult> RefreshView(CancellationToken cancellationToken)
    {
        var id = User.FindFirstValue(ClaimTypes.NameIdentifier);
        var currentTrollNumber = User.FindFirstValue("troll_number");
        if (!Guid.TryParse(id, out var currentUserId) || currentTrollNumber is null)
        {
            return Unauthorized();
        }

        var user = await users.FindByTrollNumberAsync(currentTrollNumber, cancellationToken);
        if (user is null || user.Id != currentUserId)
        {
            return NotFound();
        }

        try
        {
            var restrictedPassword = restrictedPasswordProtector.Unprotect(user.RestrictedPasswordProtected);
            var refreshedView = await trollViews.GetViewAsync(
                user.TrollNumber,
                restrictedPassword,
                cancellationToken);
            await trollViewRepository.SaveAsync(currentUserId, refreshedView, cancellationToken);
            var customDiplomacy = await trollDiplomacyRepository.GetForUserAsync(currentUserId, cancellationToken);
            return Ok(await publicTrollDirectory.EnrichWithPublicTrollDetailsAsync(
                refreshedView,
                ParseTrollId(user.TrollNumber),
                customDiplomacy,
                cancellationToken));
        }
        catch (InvalidTrollCredentialsException)
        {
            return Conflict(new
            {
                message = "Le mot de passe restreint MountyHall enregistré n’est plus valide."
            });
        }
        catch (TrollScriptCallLimitExceededException exception)
        {
            return TooManyRequests(exception);
        }
    }

    [Authorize]
    [HttpGet("view/shared/{trollId:int}")]
    public async Task<IActionResult> SharedView(int trollId, CancellationToken cancellationToken)
    {
        var id = User.FindFirstValue(ClaimTypes.NameIdentifier);
        if (!Guid.TryParse(id, out var viewerUserId))
        {
            return Unauthorized();
        }

        var sharedProfile = await FindSharedProfileAsync(trollId, viewerUserId, cancellationToken);
        if (sharedProfile is null)
        {
            return NotFound(new { message = "Ce troll ne partage pas son profil avec vos groupes." });
        }

        var view = await trollViewRepository.GetByUserIdAsync(sharedProfile.UserId, cancellationToken);
        var customDiplomacy = await trollDiplomacyRepository.GetForUserAsync(viewerUserId, cancellationToken);
        return new JsonResult(await publicTrollDirectory.EnrichWithPublicTrollDetailsAsync(
            view,
            trollId,
            customDiplomacy,
            cancellationToken));
    }

    [Authorize]
    [HttpPost("view/shared/{trollId:int}/refresh")]
    public async Task<IActionResult> RefreshSharedView(int trollId, CancellationToken cancellationToken)
    {
        var id = User.FindFirstValue(ClaimTypes.NameIdentifier);
        if (!Guid.TryParse(id, out var viewerUserId))
        {
            return Unauthorized();
        }

        var sharedProfile = await FindSharedProfileAsync(trollId, viewerUserId, cancellationToken);
        if (sharedProfile is null)
        {
            return NotFound(new { message = "Ce troll ne partage pas son profil avec vos groupes." });
        }

        var viewOwner = await users.FindByTrollNumberAsync(
            trollId.ToString(),
            cancellationToken);
        if (viewOwner is null || viewOwner.Id != sharedProfile.UserId)
        {
            return NotFound(new { message = "Ce profil n’est plus disponible." });
        }

        try
        {
            var restrictedPassword = restrictedPasswordProtector.Unprotect(viewOwner.RestrictedPasswordProtected);
            var refreshedView = await trollViews.GetViewAsync(
                viewOwner.TrollNumber,
                restrictedPassword,
                cancellationToken);
            await trollViewRepository.SaveAsync(viewOwner.Id, refreshedView, cancellationToken);
            var customDiplomacy = await trollDiplomacyRepository.GetForUserAsync(viewerUserId, cancellationToken);
            return Ok(await publicTrollDirectory.EnrichWithPublicTrollDetailsAsync(
                refreshedView,
                trollId,
                customDiplomacy,
                cancellationToken));
        }
        catch (InvalidTrollCredentialsException)
        {
            return Conflict(new
            {
                message = "Le mot de passe restreint MountyHall enregistré n’est plus valide."
            });
        }
        catch (TrollScriptCallLimitExceededException exception)
        {
            return TooManyRequests(exception);
        }
    }

    [Authorize]
    [HttpPost("logout")]
    public async Task<IActionResult> Logout()
    {
        await HttpContext.SignOutAsync(CookieAuthenticationDefaults.AuthenticationScheme);
        return NoContent();
    }

    private Task SignInAsync(UserRecord user)
    {
        var claims = new[]
        {
            new Claim(ClaimTypes.NameIdentifier, user.Id.ToString()),
            new Claim(ClaimTypes.Name, user.DisplayName),
            new Claim("troll_number", user.TrollNumber)
        };
        var identity = new ClaimsIdentity(claims, CookieAuthenticationDefaults.AuthenticationScheme);
        return HttpContext.SignInAsync(
            CookieAuthenticationDefaults.AuthenticationScheme,
            new ClaimsPrincipal(identity));
    }

    private static AuthenticatedUser ToAuthenticatedUser(UserRecord user) =>
        new(user.Id, user.TrollNumber, user.DisplayName);

    private IActionResult TooManyRequests(TrollScriptCallLimitExceededException exception)
    {
        var category = exception.Category switch
        {
            TrollScriptCallCategory.Dynamic => "dynamiques",
            TrollScriptCallCategory.Static => "statiques",
            TrollScriptCallCategory.Counters => "compteurs d’appels",
            _ => throw new ArgumentOutOfRangeException(nameof(exception))
        };
        return StatusCode(StatusCodes.Status429TooManyRequests, new
        {
            message = $"La limite d’appels aux scripts publics MountyHall pour la catégorie {category} est atteinte. Réessayez lorsque des appels auront quitté la fenêtre des dernières 24 heures."
        });
    }

    private static int? ParseTrollId(string? trollNumber) =>
        int.TryParse(trollNumber, NumberStyles.Integer, CultureInfo.InvariantCulture, out var trollId)
            ? trollId
            : null;

    private async Task<TrollGroupProfile?> FindSharedProfileAsync(
        int trollId,
        Guid viewerUserId,
        CancellationToken cancellationToken)
    {
        var memberships = await groups.GetForUserAsync(viewerUserId, cancellationToken);
        foreach (var group in memberships)
        {
            var profiles = await groups.GetProfilesAsync(group.Id, viewerUserId, cancellationToken);
            var profile = profiles.FirstOrDefault(candidate => candidate.Profile.TrollId == trollId);
            if (profile is not null)
            {
                return profile;
            }
        }

        return null;
    }
}

public sealed record RefreshProfileRequest(int? TrollId);

public sealed record UpdateTrollScriptCallLimitsRequest(
    [param: Range(0, 24)] int DynamicLimit,
    [param: Range(0, 10)] int StaticLimit,
    [param: Range(0, 4)] int CounterLimit);
