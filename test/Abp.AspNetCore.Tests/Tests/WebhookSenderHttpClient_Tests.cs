using System;
using System.Net;
using System.Net.Http;
using System.Net.Sockets;
using System.Threading.Tasks;
using Abp.AspNetCore.Webhook;
using Abp.Webhooks;
using Microsoft.AspNetCore.Hosting;
using Microsoft.Extensions.DependencyInjection;
using NSubstitute;
using Shouldly;
using Xunit;

namespace Abp.AspNetCore.Tests;

public class WebhookSenderHttpClient_Tests : AppTestBase
{
    [Fact]
    public void Should_Use_Protected_Handler()
    {
        var handler = WebhookSenderHttpClientTestHelper.GetPrimaryHandler(ServiceProvider)
            .ShouldBeOfType<SocketsHttpHandler>();

        handler.ConnectCallback.ShouldNotBeNull();
        handler.UseProxy.ShouldBeFalse();
    }

    [Fact]
    public async Task Should_Not_Connect_To_Private_Network_Address()
    {
        using var listener = new TcpListener(IPAddress.Loopback, 0);
        listener.Start();
        var port = ((IPEndPoint)listener.LocalEndpoint).Port;

        using var client = ServiceProvider.GetRequiredService<IHttpClientFactory>()
            .CreateClient(AspNetCoreWebhookSender.WebhookSenderHttpClientName);

        var exception = await Should.ThrowAsync<HttpRequestException>(() => client.PostAsync($"http://localhost:{port}/", new StringContent("")));

        exception.Message.ShouldContain(WebhookHttpMessageHandlerFactory.PrivateNetworkAddressNotAllowedMessage);
        listener.Pending().ShouldBeFalse();
    }

    [Fact]
    public void Should_Not_Change_Default_Handler_When_Protection_Is_Disabled()
    {
        Resolve<IWebhooksConfiguration>().IsPrivateNetworkProtectionEnabled = false;

        // The default primary handler of IHttpClientFactory is a SocketsHttpHandler since .NET 9
        var handler = WebhookSenderHttpClientTestHelper.GetPrimaryHandler(ServiceProvider)
            .ShouldBeOfType<SocketsHttpHandler>();

        handler.ConnectCallback.ShouldBeNull();
        handler.UseProxy.ShouldBeTrue();
    }
}

/// <summary>
/// The application configures the primary handler of the webhook sender client before calling AddAbp.
/// </summary>
public class WebhookSenderHttpClient_Application_Handler_Tests : AppTestBase
{
    protected override IWebHostBuilder CreateWebHostBuilder()
    {
        return base.CreateWebHostBuilder()
            .ConfigureServices(services => services
                .AddHttpClient(AspNetCoreWebhookSender.WebhookSenderHttpClientName)
                .ConfigurePrimaryHttpMessageHandler(WebhookSenderHttpClientTestHelper.CreateApplicationHandler));
    }

    [Fact]
    public void Should_Keep_Application_Handler_And_Enable_Protection()
    {
        var handler = WebhookSenderHttpClientTestHelper.GetPrimaryHandler(ServiceProvider)
            .ShouldBeOfType<SocketsHttpHandler>();

        handler.MaxConnectionsPerServer.ShouldBe(WebhookSenderHttpClientTestHelper.ApplicationMaxConnectionsPerServer);
        handler.ConnectCallback.ShouldNotBeNull();
        handler.UseProxy.ShouldBeFalse();
    }

    [Fact]
    public void Should_Not_Change_Application_Handler_When_Protection_Is_Disabled()
    {
        Resolve<IWebhooksConfiguration>().IsPrivateNetworkProtectionEnabled = false;

        var handler = WebhookSenderHttpClientTestHelper.GetPrimaryHandler(ServiceProvider)
            .ShouldBeOfType<SocketsHttpHandler>();

        handler.MaxConnectionsPerServer.ShouldBe(WebhookSenderHttpClientTestHelper.ApplicationMaxConnectionsPerServer);
        handler.ConnectCallback.ShouldBeNull();
        handler.UseProxy.ShouldBeTrue();
    }
}

/// <summary>
/// The application configures the primary handler of the webhook sender client after ABP registered it.
/// </summary>
public class WebhookSenderHttpClient_Registration_Order_Tests
{
    [Fact]
    public void Should_Enable_Protection_On_Socket_Handler_Configured_After_Abp()
    {
        using var serviceProvider = BuildServiceProvider(WebhookSenderHttpClientTestHelper.CreateApplicationHandler);

        var handler = WebhookSenderHttpClientTestHelper.GetPrimaryHandler(serviceProvider)
            .ShouldBeOfType<SocketsHttpHandler>();

        handler.MaxConnectionsPerServer.ShouldBe(WebhookSenderHttpClientTestHelper.ApplicationMaxConnectionsPerServer);
        handler.ConnectCallback.ShouldNotBeNull();
        handler.UseProxy.ShouldBeFalse();
    }

    [Fact]
    public void Should_Replace_Other_Handler_Configured_After_Abp()
    {
        using var serviceProvider = BuildServiceProvider(() => new HttpClientHandler());

        var handler = WebhookSenderHttpClientTestHelper.GetPrimaryHandler(serviceProvider)
            .ShouldBeOfType<SocketsHttpHandler>();

        handler.ConnectCallback.ShouldNotBeNull();
        handler.UseProxy.ShouldBeFalse();
    }

    private static ServiceProvider BuildServiceProvider(Func<HttpMessageHandler> configureHandler)
    {
        var webhooksConfiguration = Substitute.For<IWebhooksConfiguration>();
        webhooksConfiguration.IsPrivateNetworkProtectionEnabled.Returns(true);

        var services = new ServiceCollection();
        services.AddSingleton(webhooksConfiguration);

        AbpServiceCollectionExtensions.AddWebhookSenderHttpClient(services);

        services.AddHttpClient(AspNetCoreWebhookSender.WebhookSenderHttpClientName)
            .ConfigurePrimaryHttpMessageHandler(configureHandler);

        return services.BuildServiceProvider();
    }
}

internal static class WebhookSenderHttpClientTestHelper
{
    public const int ApplicationMaxConnectionsPerServer = 7;

    public static HttpMessageHandler CreateApplicationHandler()
    {
        return new SocketsHttpHandler
        {
            UseProxy = true,
            MaxConnectionsPerServer = ApplicationMaxConnectionsPerServer
        };
    }

    public static HttpMessageHandler GetPrimaryHandler(IServiceProvider serviceProvider)
    {
        HttpMessageHandler handler = serviceProvider.GetRequiredService<IHttpMessageHandlerFactory>()
            .CreateHandler(AspNetCoreWebhookSender.WebhookSenderHttpClientName);

        while (handler is DelegatingHandler delegatingHandler)
        {
            handler = delegatingHandler.InnerHandler;
        }

        return handler;
    }
}
