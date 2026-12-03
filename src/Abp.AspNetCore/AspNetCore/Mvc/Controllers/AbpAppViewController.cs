using Abp.AspNetCore.Configuration;
using Abp.Auditing;
using Abp.Domain.Uow;
using Abp.Runtime.Validation;
using Microsoft.AspNetCore.Mvc;

namespace Abp.AspNetCore.Mvc.Controllers;

/// <summary>
/// Renders Razor views (.cshtml) requested by the client side (used by the AngularJS integration, see abp.ng.js).
/// It is disabled by default. It can be enabled and restricted using <see cref="IAbpAspNetCoreConfiguration.IsAppViewLoadingEnabled"/>
/// and <see cref="IAbpAspNetCoreConfiguration.AppViewAllowedPathPrefixes"/>.
/// </summary>
public class AbpAppViewController : AbpController
{
    private readonly IAbpAspNetCoreConfiguration _configuration;

    public AbpAppViewController(IAbpAspNetCoreConfiguration configuration)
    {
        _configuration = configuration;
    }

    [DisableAuditing]
    [DisableValidation]
    [UnitOfWork(IsDisabled = true)]
    public ActionResult Load(string viewUrl)
    {
        if (!_configuration.IsAppViewLoadingEnabled)
        {
            return NotFound();
        }

        if (!AbpAppViewPathHelper.TryNormalize(viewUrl, _configuration.AppViewAllowedPathPrefixes, out var viewPath))
        {
            return NotFound();
        }

        return View(viewPath);
    }
}
