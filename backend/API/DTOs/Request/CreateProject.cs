namespace API.DTOs.Request;

/// <summary>
/// The project fields and topic selection supplied when creating a listing.
/// </summary>
/// <remarks>
/// Bound from POST /api/v1/projects. It shares UpdateProject's validation; the controller assigns the
/// caller as owner unless an administrator explicitly selects a supervisor.
/// </remarks>
public class CreateProject : UpdateProject
{
}
