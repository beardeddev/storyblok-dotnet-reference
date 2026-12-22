using System.Net;
using BlokForge.Storyblok.Tests.Infrastructure;
using BlokForge.Storyblok.Tests.TestModels;
using Microsoft.Extensions.DependencyInjection;

namespace BlokForge.Storyblok.Tests;

public sealed class StoryblokClientTimeoutTests
{
    private static readonly TimeSpan ConfiguredTimeout = TimeSpan.FromSeconds(1);
    private static readonly TimeSpan TestDeadline = TimeSpan.FromSeconds(10);

    [Fact]
    public async Task ConfiguredTimeoutCancelsRequestWhileWaitingForHeaders()
    {
        var handlerEntered = new TaskCompletionSource<CancellationToken>(TaskCreationOptions.RunContinuationsAsynchronously);
        var headers = new TaskCompletionSource<HttpResponseMessage>(TaskCreationOptions.RunContinuationsAsynchronously);
        using var handler = new StubHttpHandler(token =>
        {
            handlerEntered.SetResult(token);
            return headers.Task.WaitAsync(token);
        });
        using var provider = BuildProvider(handler, ConfiguredTimeout);
        var client = provider.GetRequiredService<IStoryblokClient>();

        var load = client.Story<TestPage>().WithSlug("home").LoadAsync();
        var transportToken = await handlerEntered.Task.WaitAsync(TestDeadline);

        try
        {
            var exception = await Assert.ThrowsAsync<TaskCanceledException>(() => load.WaitAsync(TestDeadline));
            Assert.IsType<TimeoutException>(exception.InnerException);
            Assert.True(transportToken.IsCancellationRequested);
            Assert.Single(handler.Requests);
        }
        finally
        {
            headers.TrySetCanceled();
        }
    }

    [Fact]
    public async Task ConfiguredTimeoutCancelsResponseBodyTransfer()
    {
        using var content = new ControlledHttpContent(TestResponses.Read("home"));
        using var handler = new StubHttpHandler(_ => Task.FromResult(
            new HttpResponseMessage(HttpStatusCode.OK) { Content = content }));
        using var provider = BuildProvider(handler, ConfiguredTimeout);
        var client = provider.GetRequiredService<IStoryblokClient>();

        var load = client.Story<TestPage>().WithSlug("home").LoadAsync();
        var transferToken = await content.TransferStarted.WaitAsync(TestDeadline);

        var exception = await Assert.ThrowsAsync<TaskCanceledException>(() => load.WaitAsync(TestDeadline));
        Assert.IsType<TimeoutException>(exception.InnerException);
        Assert.True(transferToken.IsCancellationRequested);
        Assert.Single(handler.Requests);
    }

    [Fact]
    public async Task CallerCancellationDuringBodyTransferIsNotAnHttpTimeout()
    {
        using var content = new ControlledHttpContent(TestResponses.Read("home"));
        using var handler = new StubHttpHandler(_ => Task.FromResult(
            new HttpResponseMessage(HttpStatusCode.OK) { Content = content }));
        using var provider = BuildProvider(handler, TimeSpan.FromSeconds(30));
        using var callerCancellation = new CancellationTokenSource();
        var client = provider.GetRequiredService<IStoryblokClient>();

        var load = client.Story<TestPage>().WithSlug("home").LoadAsync(callerCancellation.Token);
        var transferToken = await content.TransferStarted.WaitAsync(TestDeadline);
        callerCancellation.Cancel();

        var exception = await Assert.ThrowsAnyAsync<OperationCanceledException>(() => load.WaitAsync(TestDeadline));
        Assert.Equal(callerCancellation.Token, exception.CancellationToken);
        Assert.IsNotType<TimeoutException>(exception.InnerException);
        Assert.True(transferToken.IsCancellationRequested);
        Assert.True(load.IsCanceled);
        Assert.Single(handler.Requests);
    }

    [Fact]
    public async Task CompletedBodyTransferReturnsStoryWithinConfiguredTimeout()
    {
        using var content = new ControlledHttpContent(TestResponses.Read("home"));
        using var handler = new StubHttpHandler(_ => Task.FromResult(
            new HttpResponseMessage(HttpStatusCode.OK) { Content = content }));
        using var provider = BuildProvider(handler, TimeSpan.FromSeconds(30));
        var client = provider.GetRequiredService<IStoryblokClient>();

        var load = client.Story<TestPage>().WithSlug("home").LoadAsync();
        await content.TransferStarted.WaitAsync(TestDeadline);
        Assert.False(load.IsCompleted);
        content.CompleteTransfer();
        var story = await load.WaitAsync(TestDeadline);

        Assert.NotNull(story);
        Assert.Equal("home", story.FullSlug);
        Assert.IsType<TestHero>(story.Content.Body[0]);
        Assert.Single(handler.Requests);
    }

    private static ServiceProvider BuildProvider(StubHttpHandler handler, TimeSpan timeout)
    {
        var services = new ServiceCollection();
        services.AddStoryblok(options =>
        {
            options.AccessToken = "fake-token";
            options.BaseUrl = "https://delivery.example.test/v2/cdn/";
            options.Timeout = timeout;
            TestComponentRegistration.RegisterPageComponents(options);
        });
        services.AddHttpClient(nameof(IStoryblokClient))
            .ConfigurePrimaryHttpMessageHandler(() => handler);

        return services.BuildServiceProvider();
    }
}
