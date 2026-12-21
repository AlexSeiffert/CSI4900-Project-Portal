using System.Security.Claims;

namespace API.Auth;

public static class ClaimsPrincipalExtensions
{
    // "sub" is the user's id. Supabase sets it when the user signs up, and it is the same id
    // used in the users and profile tables in the database.
    public const string SubjectClaim = "sub";

    // "user_role" is student, supervisor or admin. The login hook in db/migrations adds it to the token.
    public const string UserRoleClaim = "user_role";

    public static Guid? GetUserId(this ClaimsPrincipal? user)
    {
        return Guid.TryParse(user?.FindFirstValue(SubjectClaim), out var id) ? id : null;
    }

    public static bool IsAdmin(this ClaimsPrincipal? user)
    {
        return user?.FindFirstValue(UserRoleClaim) == "admin";
    }

    public static Guid GetRequiredUserId(this ClaimsPrincipal? user)
    {
        return user.GetUserId() ?? throw new InvalidOperationException("The authenticated token has no valid 'sub' claim.");
    }
}
