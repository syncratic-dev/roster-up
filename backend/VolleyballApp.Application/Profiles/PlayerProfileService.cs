using VolleyballApp.Application.Common;
using VolleyballApp.Domain.Profiles;

namespace VolleyballApp.Application.Profiles;

public sealed class PlayerProfileService(
    ICurrentUserService currentUserService,
    IPlayerProfileStore profileStore)
{
    public async Task<PlayerProfileResponse?> GetCurrentAsync(CancellationToken cancellationToken)
    {
        var profile = await profileStore.GetByApplicationUserIdAsync(
            currentUserService.UserId,
            cancellationToken);

        return profile is null ? null : ToResponse(profile);
    }

    public async Task<PlayerProfileResponse?> GetByIdAsync(
        Guid id,
        CancellationToken cancellationToken)
    {
        var profile = await profileStore.GetByApplicationUserIdAsync(
            currentUserService.UserId,
            cancellationToken);

        if (profile?.Id != id)
        {
            return null;
        }

        return profile is null ? null : ToResponse(profile);
    }

    public async Task<PlayerProfileResponse> UpsertCurrentAsync(
        UpsertPlayerProfileRequest request,
        CancellationToken cancellationToken)
    {
        var now = DateTime.UtcNow;
        var profile = await profileStore.GetByApplicationUserIdAsync(
            currentUserService.UserId,
            cancellationToken);

        if (profile is null)
        {
            profile = PlayerProfile.Create(
                currentUserService.UserId,
                request.DisplayName,
                request.Location,
                request.Bio,
                now);

            await profileStore.AddAsync(profile, cancellationToken);
        }
        else
        {
            profile.Update(request.DisplayName, request.Location, request.Bio, now);
        }

        await profileStore.SaveChangesAsync(cancellationToken);
        return ToResponse(profile);
    }

    private static PlayerProfileResponse ToResponse(PlayerProfile profile)
    {
        return new PlayerProfileResponse(
            profile.Id,
            profile.ApplicationUserId,
            profile.DisplayName,
            profile.Location,
            profile.Bio,
            profile.CreatedAtUtc,
            profile.UpdatedAtUtc);
    }
}
