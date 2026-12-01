using System.Net;
using System.Threading.Tasks;
using Abp.AspNetCore.Configuration;
using Abp.AspNetCore.Mvc.Controllers;
using Shouldly;
using Xunit;

namespace Abp.AspNetCore.Tests;

public class AbpAppViewController_Tests : AppTestBase
{
    [Theory]
    [InlineData("/Views/Home/Index.cshtml", "~/Views/Home/Index.cshtml")]
    [InlineData("~/Views/Home/Index.cshtml", "~/Views/Home/Index.cshtml")]
    [InlineData("App/Main/views/home.CSHTML", "~/App/Main/views/home.CSHTML")]
    public void Should_Normalize_Valid_View_Paths(string viewUrl, string expectedViewPath)
    {
        AbpAppViewPathHelper.TryNormalize(viewUrl, null, out var viewPath).ShouldBeTrue();
        viewPath.ShouldBe(expectedViewPath);
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData(" ")]
    [InlineData("/appsettings.json")]
    [InlineData("/web.config")]
    [InlineData("/Startup.cs")]
    [InlineData("/appsettings.json\0.cshtml")]
    [InlineData("/Views/../Secret/Index.cshtml")]
    [InlineData("~/../Other/Index.cshtml")]
    [InlineData("/Views/./Index.cshtml")]
    [InlineData("/Views\\..\\Secret\\Index.cshtml")]
    [InlineData("/Views/Home/Index.cshtml ")]
    public void Should_Reject_Invalid_View_Paths(string viewUrl)
    {
        AbpAppViewPathHelper.TryNormalize(viewUrl, null, out var viewPath).ShouldBeFalse();
        viewPath.ShouldBeNull();
    }

    [Theory]
    [InlineData("/App/Main/home.cshtml", true)]
    [InlineData("~/App/Main/home.cshtml", true)]
    [InlineData("/app/main/home.cshtml", false)]
    [InlineData("/views/Shared/Error.cshtml", false)]
    [InlineData("/Views/Shared/Error.cshtml", true)]
    [InlineData("/Application/home.cshtml", false)]
    [InlineData("/Uploads/evil.cshtml", false)]
    [InlineData("/Uploads/App/evil.cshtml", false)]
    public void Should_Check_Allowed_Path_Prefixes(string viewUrl, bool expected)
    {
        AbpAppViewPathHelper
            .TryNormalize(viewUrl, new[] { "/App", "~/Views/" }, out _)
            .ShouldBe(expected);
    }

    [Fact]
    public void Should_Reject_All_Paths_If_Allowed_Path_Prefixes_Has_No_Usable_Entry()
    {
        AbpAppViewPathHelper.TryNormalize("/Views/Home/Index.cshtml", new[] { " " }, out _).ShouldBeFalse();
        AbpAppViewPathHelper.TryNormalize("/Views/Home/Index.cshtml", new string[] { null, "" }, out _).ShouldBeFalse();
        AbpAppViewPathHelper.TryNormalize("/Views/Home/Index.cshtml", new string[0], out _).ShouldBeTrue();
    }

    [Theory]
    [InlineData("/appsettings.json")]
    [InlineData("/web.config")]
    [InlineData("/Views/../appsettings.cshtml")]
    [InlineData("")]
    public async Task Should_Return_NotFound_For_Invalid_View_Paths(string viewUrl)
    {
        Resolve<IAbpAspNetCoreConfiguration>().IsAppViewLoadingEnabled = true;

        await GetResponseAsync(
            "/AbpAppView/Load?viewUrl=" + WebUtility.UrlEncode(viewUrl),
            HttpStatusCode.NotFound
        );
    }

    [Fact]
    public async Task Should_Return_NotFound_If_View_Is_Not_Under_Allowed_Path_Prefixes()
    {
        Resolve<IAbpAspNetCoreConfiguration>().IsAppViewLoadingEnabled = true;
        Resolve<IAbpAspNetCoreConfiguration>().AppViewAllowedPathPrefixes.Add("/App/");

        await GetResponseAsync(
            "/AbpAppView/Load?viewUrl=" + WebUtility.UrlEncode("/Views/Home/Index.cshtml"),
            HttpStatusCode.NotFound
        );
    }

    [Fact]
    public async Task Should_Return_NotFound_By_Default_Since_App_View_Loading_Is_Disabled()
    {
        Resolve<IAbpAspNetCoreConfiguration>().IsAppViewLoadingEnabled.ShouldBeFalse();

        await GetResponseAsync(
            "/AbpAppView/Load?viewUrl=" + WebUtility.UrlEncode("/Views/Home/Index.cshtml"),
            HttpStatusCode.NotFound
        );
    }
}
