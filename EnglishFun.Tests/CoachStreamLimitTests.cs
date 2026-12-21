using System.Net;
using EnglishFun.Web.Models;
using EnglishFun.Web.Services;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.FileProviders;
using Microsoft.Extensions.Hosting;

namespace EnglishFun.Tests;

public class CoachStreamLimitTests
{
    private sealed class TestEnvironment : IHostEnvironment
    {
        public string EnvironmentName { get; set; } = Environments.Development;
        public string ApplicationName { get; set; } = "EnglishFun.Tests";
        public string ContentRootPath { get; set; } = AppContext.BaseDirectory;
        public IFileProvider ContentRootFileProvider { get; set; } = null!;
    }

    private sealed class CountingStream(int size) : Stream
    {
        private int _remaining = size;
        public int BytesRead { get; private set; }
        public override bool CanRead => true;
        public override bool CanSeek => false;
        public override bool CanWrite => false;
        public override long Length => throw new NotSupportedException();
        public override long Position { get => throw new NotSupportedException(); set => throw new NotSupportedException(); }
        public override int Read(byte[] buffer, int offset, int count)
        {
            var read = Math.Min(count, _remaining);
            Array.Fill(buffer, (byte)'x', offset, read);
            _remaining -= read;
            BytesRead += read;
            return read;
        }
        public override ValueTask<int> ReadAsync(Memory<byte> buffer, CancellationToken cancellationToken = default)
        {
            var read = Math.Min(buffer.Length, _remaining);
            buffer.Span[..read].Fill((byte)'x');
            _remaining -= read;
            BytesRead += read;
            return ValueTask.FromResult(read);
        }
        public override void Flush() => throw new NotSupportedException();
        public override long Seek(long offset, SeekOrigin origin) => throw new NotSupportedException();
        public override void SetLength(long value) => throw new NotSupportedException();
        public override void Write(byte[] buffer, int offset, int count) => throw new NotSupportedException();
    }

    private sealed class OversizedResponseHandler(CountingStream stream, long? contentLength) : HttpMessageHandler
    {
        protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
        {
            var content = new StreamContent(stream);
            content.Headers.ContentLength = contentLength;
            return Task.FromResult(new HttpResponseMessage(HttpStatusCode.OK) { Content = content });
        }
    }

    [Theory]
    [InlineData(false, null)]
    [InlineData(false, 8L)]
    [InlineData(false, 204800L)]
    [InlineData(true, null)]
    [InlineData(true, 8L)]
    [InlineData(true, 204800L)]
    public async Task WritingAndAudioStopAtActualStreamLimit(bool audio, long? advertisedLength)
    {
        const int limit = 100 * 1024;
        var responseStream = new CountingStream(200 * 1024);
        var config = new ConfigurationBuilder().AddInMemoryCollection(new Dictionary<string, string?>
        {
            ["Database:Demo"] = "false", ["Ai:BaseUrl"] = "http://127.0.0.1:9999/",
            ["Ai:ServiceKey"] = "fixture-only"
        }).Build();
        var service = new CoachService(new HttpClient(new OversizedResponseHandler(responseStream, advertisedLength)),
            config, new TestEnvironment());

        if (audio)
        {
            await Assert.ThrowsAsync<HttpRequestException>(() => service.AudioStreamAsync(
                new MemoryStream([1, 2, 3]), "audio/webm", "general", CancellationToken.None));
        }
        else
        {
            await Assert.ThrowsAsync<HttpRequestException>(() => service.EvaluateAsync(new CoachInput
            {
                Kind = "writing", Exam = "general", Text = "Practice English every day."
            }, CancellationToken.None));
        }

        Assert.True(responseStream.BytesRead <= limit + 1,
            $"Downloaded {responseStream.BytesRead} bytes for a {limit}-byte limit.");
        if (advertisedLength is > limit) Assert.Equal(0, responseStream.BytesRead);
        else Assert.Equal(limit + 1, responseStream.BytesRead);
    }
}
