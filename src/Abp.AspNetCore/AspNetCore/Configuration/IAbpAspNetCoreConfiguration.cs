using System;
using System.Collections.Generic;
using System.Reflection;
using Abp.Domain.Uow;
using Abp.Web.Models;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Routing;

namespace Abp.AspNetCore.Configuration;

public interface IAbpAspNetCoreConfiguration
{
    WrapResultAttribute DefaultWrapResultAttribute { get; }

    ResponseCacheAttribute DefaultResponseCacheAttributeForControllers { get; set; }

    ResponseCacheAttribute DefaultResponseCacheAttributeForAppServices { get; set; }

    UnitOfWorkAttribute DefaultUnitOfWorkAttribute { get; }

    List<Type> FormBodyBindingIgnoredTypes { get; }

    /// <summary>
    /// Default: true.
    /// </summary>
    bool IsValidationEnabledForControllers { get; set; }

    /// <summary>
    /// Used to enable/disable auditing for MVC controllers.
    /// Default: true.
    /// </summary>
    bool IsAuditingEnabled { get; set; }

    /// <summary>
    /// Default: true.
    /// </summary>
    bool SetNoCacheForAjaxResponses { get; set; }

    /// <summary>
    /// Default: false.
    /// </summary>
    bool UseMvcDateTimeFormatForAppServices { get; [Obsolete("Use InputDateTimeFormats and OutputDateTimeFormat instead.")] set; }

    /// <summary>
    /// Formats of input JSON date, Empty string means default format.
    /// </summary>
    List<string> InputDateTimeFormats { get; set; }

    /// <summary>
    /// Format of output json date, Null or empty string means default format.
    /// </summary>
    string OutputDateTimeFormat { get; set; }

    /// <summary>
    /// Used to enable/disable <see cref="Abp.AspNetCore.Mvc.Controllers.AbpAppViewController"/> (/AbpAppView/Load),
    /// which renders Razor views (.cshtml) requested by the client side (used by the AngularJS integration).
    /// This endpoint does not require authentication, so enable it only if your application loads views from the client side.
    /// Default: false.
    /// </summary>
    bool IsAppViewLoadingEnabled { get; set; }

    /// <summary>
    /// Path prefixes (like "/App/" or "~/Views/") that are allowed to be loaded
    /// by <see cref="Abp.AspNetCore.Mvc.Controllers.AbpAppViewController"/>.
    /// Prefixes are compared case-sensitively.
    /// If this list is empty, all Razor views (.cshtml) of the application can be loaded.
    /// Default: empty.
    /// </summary>
    List<string> AppViewAllowedPathPrefixes { get; }

    /// <summary>
    /// Used to add route config for modules.
    /// </summary>
    List<Action<IEndpointRouteBuilder>> EndpointConfiguration { get; }

    AbpControllerAssemblySettingBuilder CreateControllersForAppServices(
        Assembly assembly,
        string moduleName = AbpControllerAssemblySetting.DefaultServiceModuleName,
        bool useConventionalHttpVerbs = true
    );
}