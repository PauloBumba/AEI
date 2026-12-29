using Microsoft.AspNetCore.Mvc;

namespace AEI.Api.Controllers;

/// <summary>
/// Base dos controllers — mesmo padrão do InfraControl: controllers finos
/// que delegam no mediator/serviços e respondem com o envelope ApiResponse.
/// </summary>
[ApiController]
public abstract class BaseController : ControllerBase
{
}
