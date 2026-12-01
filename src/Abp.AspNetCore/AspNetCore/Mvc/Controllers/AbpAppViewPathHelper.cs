using System;
using System.Collections.Generic;
using System.Linq;

namespace Abp.AspNetCore.Mvc.Controllers;

/// <summary>
/// Validates and normalizes view paths requested from <see cref="AbpAppViewController"/>.
/// </summary>
public static class AbpAppViewPathHelper
{
    public const string ViewExtension = ".cshtml";

    /// <summary>
    /// Converts given <paramref name="viewUrl"/> to an application relative view path (like "~/App/Main/views/home.cshtml").
    /// Returns false if the path is not a Razor view (.cshtml), tries to navigate out of its directory
    /// or is not under one of the <paramref name="allowedPathPrefixes"/> (if any is given).
    /// </summary>
    public static bool TryNormalize(string viewUrl, IEnumerable<string> allowedPathPrefixes, out string viewPath)
    {
        viewPath = null;

        if (string.IsNullOrWhiteSpace(viewUrl))
        {
            return false;
        }

        // Only Razor views can be loaded. Without this check, any file under the content root
        // (appsettings.json, web.config...) could be served when Razor runtime compilation is enabled.
        if (!viewUrl.EndsWith(ViewExtension, StringComparison.OrdinalIgnoreCase))
        {
            return false;
        }

        if (viewUrl.Any(c => c == '\\' || char.IsControl(c)))
        {
            return false;
        }

        var path = viewUrl;
        if (path.StartsWith("~", StringComparison.Ordinal))
        {
            path = path.Substring(1);
        }

        if (!path.StartsWith("/", StringComparison.Ordinal))
        {
            path = "/" + path;
        }

        if (path.Split('/').Any(segment => segment == ".." || segment == "."))
        {
            return false;
        }

        var prefixes = allowedPathPrefixes?.ToList();
        if (prefixes != null && prefixes.Count > 0)
        {
            // Blank entries are ignored. If no usable prefix remains, nothing is allowed (instead of everything).
            // Comparison is case-sensitive since "/App/" and "/app/" can be different directories on case-sensitive file systems.
            var isAllowed = prefixes
                .Where(prefix => !string.IsNullOrWhiteSpace(prefix))
                .Select(NormalizePrefix)
                .Any(prefix => path.StartsWith(prefix, StringComparison.Ordinal));

            if (!isAllowed)
            {
                return false;
            }
        }

        viewPath = "~" + path;
        return true;
    }

    private static string NormalizePrefix(string prefix)
    {
        prefix = prefix.Trim().Replace('\\', '/');

        if (prefix.StartsWith("~", StringComparison.Ordinal))
        {
            prefix = prefix.Substring(1);
        }

        if (!prefix.StartsWith("/", StringComparison.Ordinal))
        {
            prefix = "/" + prefix;
        }

        if (!prefix.EndsWith("/", StringComparison.Ordinal))
        {
            prefix += "/";
        }

        return prefix;
    }
}
