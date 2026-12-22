using System.Net;
using System.Text;

namespace BlokForge.Storyblok.Tests.Infrastructure;

internal sealed class ControlledHttpContent(string json) : HttpContent
{
    private readonly byte[] _body = Encoding.UTF8.GetBytes(json);

    private readonly TaskCompletionSource<CancellationToken> _transferStarted =
        new(TaskCreationOptions.RunContinuationsAsynchronously);

    private readonly TaskCompletionSource _allowTransfer =
        new(TaskCreationOptions.RunContinuationsAsynchronously);

    public Task<CancellationToken> TransferStarted => _transferStarted.Task;

    public void CompleteTransfer() => _allowTransfer.SetResult();

    protected override Task SerializeToStreamAsync(Stream stream, TransportContext? context) =>
        SerializeToStreamAsync(stream, context, CancellationToken.None);

    protected override async Task SerializeToStreamAsync(
        Stream stream, TransportContext? context, CancellationToken cancellationToken)
    {
        var prefixLength = Math.Min(1, _body.Length);
        await stream.WriteAsync(_body.AsMemory(0, prefixLength), cancellationToken);
        _transferStarted.SetResult(cancellationToken);

        await _allowTransfer.Task.WaitAsync(cancellationToken);
        await stream.WriteAsync(_body.AsMemory(prefixLength), cancellationToken);
    }

    protected override bool TryComputeLength(out long length)
    {
        length = 0;
        return false;
    }

    protected override void Dispose(bool disposing)
    {
        if (disposing)
        {
            _allowTransfer.TrySetCanceled();
        }

        base.Dispose(disposing);
    }
}
