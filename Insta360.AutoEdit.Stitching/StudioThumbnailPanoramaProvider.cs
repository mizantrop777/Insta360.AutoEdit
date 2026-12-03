using System.Buffers;
using System.Diagnostics;
using System.Net;
using System.Net.Http.Headers;
using System.Net.Sockets;
using Insta360.AutoEdit.Core.Models;
using Insta360.AutoEdit.MediaRuntime;

namespace Insta360.AutoEdit.Stitching;

/// <summary>
/// Uses the thumbnail service installed with Insta360 Studio to obtain an
/// equirectangular preview. The recovered public request has no accessory
/// calibration field, so manual calibration is intentionally rejected.
/// </summary>
public sealed class StudioThumbnailPanoramaProvider : IStitchedPanoramaProvider
{
    private const string ServiceMethod =
        "service.Thumbnail.ThumbnailService/SendRequest";

    private readonly StudioThumbnailOptions _options;
    private readonly SemaphoreSlim _gate = new(1, 1);
    private Process? _service;
    private HttpClient? _client;
    private int _port;
    private bool _disposed;

    public StudioThumbnailPanoramaProvider(StudioThumbnailOptions? options = null)
    {
        _options = options ?? new StudioThumbnailOptions();
    }

    public bool IsAvailable => File.Exists(_options.ServiceExecutablePath);

    public bool SupportsCalibration(StitchCalibrationSelection selection) =>
        selection.Source != StitchCalibrationSelectionSource.User;

    public async Task<RgbFrame> ReadAsync(
        StitchedPanoramaRequest request,
        CancellationToken cancellationToken = default)
    {
        ObjectDisposedException.ThrowIf(_disposed, this);
        ArgumentNullException.ThrowIfNull(request);
        if (!request.Bundle.HasCompleteDualLensOriginal)
        {
            throw new InvalidOperationException(
                "Для сшивки X3 нужны оба оригинала VID_00 и VID_10.");
        }

        if (!SupportsCalibration(request.Calibration))
        {
            throw new NotSupportedException(
                "Установленный thumbnail-сервис не принимает профиль защитных линз. " +
                "Для ручной калибровки нужен MediaSDK или screenshot-export backend.");
        }

        return await ReadSourceGroupAsync(
            request.Bundle.OriginalPaths,
            request.Position,
            request.Width,
            request.Height,
            cancellationToken).ConfigureAwait(false);
    }

    /// <summary>
    /// Sends an explicit source group to Studio's thumbnail service. This is
    /// primarily useful for reproducing the mobile APEI path, which analyzes a
    /// single LRV proxy instead of the dual-lens originals.
    /// </summary>
    public async Task<RgbFrame> ReadSourceGroupAsync(
        IReadOnlyList<string> sourcePaths,
        TimeSpan position,
        int width,
        int height,
        CancellationToken cancellationToken = default)
    {
        ObjectDisposedException.ThrowIf(_disposed, this);
        ArgumentNullException.ThrowIfNull(sourcePaths);
        if (sourcePaths.Count == 0)
        {
            throw new ArgumentException("At least one media source is required.", nameof(sourcePaths));
        }

        foreach (string sourcePath in sourcePaths)
        {
            if (!File.Exists(sourcePath))
            {
                throw new FileNotFoundException("A Studio thumbnail source was not found.", sourcePath);
            }
        }

        int panoramaWidth = Math.Max(2, width & ~1);
        int panoramaHeight = Math.Max(1, height);
        if (panoramaWidth != panoramaHeight * 2)
        {
            throw new ArgumentException("Панорама для сшивки должна иметь соотношение 2:1.", nameof(width));
        }

        await _gate.WaitAsync(cancellationToken).ConfigureAwait(false);
        try
        {
            await EnsureStartedAsync(cancellationToken).ConfigureAwait(false);
            byte[] protobuf = BuildRequest(
                DateTimeOffset.UtcNow.ToUnixTimeMilliseconds(),
                sourcePaths,
                panoramaWidth,
                panoramaHeight,
                Math.Max(0, (long)position.TotalMilliseconds));
            using var message = new HttpRequestMessage(
                HttpMethod.Post,
                $"http://127.0.0.1:{_port}/{ServiceMethod}")
            {
                Version = HttpVersion.Version20,
                VersionPolicy = HttpVersionPolicy.RequestVersionExact,
                Content = new ByteArrayContent(ProtoWire.FrameGrpc(protobuf))
            };
            message.Content.Headers.ContentType = new MediaTypeHeaderValue("application/grpc");
            message.Headers.TE.Add(new TransferCodingWithQualityHeaderValue("trailers"));

            using HttpResponseMessage response = await _client!.SendAsync(
                message,
                HttpCompletionOption.ResponseHeadersRead,
                cancellationToken).ConfigureAwait(false);
            byte[] grpcFrame = await response.Content.ReadAsByteArrayAsync(cancellationToken).ConfigureAwait(false);
            response.EnsureSuccessStatusCode();
            ThumbnailReply reply = ParseReply(ProtoWire.ReadGrpcMessage(grpcFrame));
            if (reply.ErrorCode != 0)
            {
                throw new InvalidOperationException(
                    $"Insta360 Studio не смог сшить кадр ({reply.ErrorCode}): {reply.ErrorInfo}");
            }

            string? imagePath = reply.Paths.FirstOrDefault(File.Exists);
            if (imagePath is null)
            {
                throw new FileNotFoundException("Insta360 Studio не вернул файл сшитого кадра.");
            }

            cancellationToken.ThrowIfCancellationRequested();
            using NativeMediaFile image = NativeMediaFile.Open(imagePath);
            byte[] pixels = image.ReadRgb24(TimeSpan.Zero, panoramaWidth, panoramaHeight);
            cancellationToken.ThrowIfCancellationRequested();
            return new RgbFrame(pixels, panoramaWidth, panoramaHeight);
        }
        catch (HttpRequestException ex) when (_service is { HasExited: true })
        {
            ResetService();
            throw new InvalidOperationException($"Служба предпросмотра Insta360 Studio неожиданно завершилась: {ex.Message}");
        }
        finally
        {
            _gate.Release();
        }
    }

    public void Dispose()
    {
        if (_disposed)
        {
            return;
        }

        _disposed = true;
        ResetService();
        _gate.Dispose();
    }

    private async Task EnsureStartedAsync(CancellationToken cancellationToken)
    {
        if (!IsAvailable)
        {
            throw new FileNotFoundException(
                "Не найден studio-thumbnail-service.exe. Проверьте комплект DLL и MediaSDK в папке приложения.",
                _options.ServiceExecutablePath);
        }

        if (_service is { HasExited: false } && _client is not null)
        {
            return;
        }

        ResetService();
        Directory.CreateDirectory(_options.LogDirectory);
        _port = ReservePort();
        _service = Process.Start(new ProcessStartInfo
        {
            FileName = _options.ServiceExecutablePath,
            Arguments =
                $"--server_port={_port} \"--process_name=Insta360AutoEdit\" " +
                $"--pid={Environment.ProcessId} \"--log_dir={_options.LogDirectory}\"",
            WorkingDirectory = _options.WorkingDirectory,
            UseShellExecute = false,
            CreateNoWindow = true
        }) ?? throw new InvalidOperationException("Не удалось запустить службу предпросмотра Insta360 Studio.");

        await WaitForPortAsync(_port, _service, _options.StartTimeout, cancellationToken).ConfigureAwait(false);
        _client = new HttpClient(new SocketsHttpHandler
        {
            ConnectTimeout = TimeSpan.FromSeconds(10),
            EnableMultipleHttp2Connections = true
        })
        {
            Timeout = _options.RequestTimeout
        };
    }

    private void ResetService()
    {
        _client?.Dispose();
        _client = null;
        if (_service is not null)
        {
            try
            {
                if (!_service.HasExited)
                {
                    _service.Kill(true);
                    _service.WaitForExit(3_000);
                }
            }
            catch (InvalidOperationException)
            {
            }
            finally
            {
                _service.Dispose();
                _service = null;
            }
        }
    }

    private static int ReservePort()
    {
        var listener = new TcpListener(IPAddress.Loopback, 0);
        listener.Start();
        int port = ((IPEndPoint)listener.LocalEndpoint).Port;
        listener.Stop();
        return port;
    }

    private static async Task WaitForPortAsync(
        int port,
        Process process,
        TimeSpan timeout,
        CancellationToken cancellationToken)
    {
        var stopwatch = Stopwatch.StartNew();
        while (stopwatch.Elapsed < timeout)
        {
            cancellationToken.ThrowIfCancellationRequested();
            if (process.HasExited)
            {
                throw new InvalidOperationException(
                    $"Служба предпросмотра Insta360 завершилась с кодом {process.ExitCode}.");
            }

            try
            {
                using var socket = new TcpClient();
                await socket.ConnectAsync(IPAddress.Loopback, port, cancellationToken).ConfigureAwait(false);
                return;
            }
            catch (SocketException)
            {
                await Task.Delay(100, cancellationToken).ConfigureAwait(false);
            }
        }

        throw new TimeoutException("Служба предпросмотра Insta360 не запустилась вовремя.");
    }

    private static byte[] BuildRequest(
        long id,
        IReadOnlyList<string> sourcePaths,
        int width,
        int height,
        long timeMs)
    {
        var sourceGroup = new ArrayBufferWriter<byte>();
        foreach (string path in sourcePaths)
        {
            ProtoWire.WriteString(sourceGroup, 1, path);
        }

        var output = new ArrayBufferWriter<byte>();
        ProtoWire.WriteInt64(output, 1, id);
        ProtoWire.WriteBytes(output, 2, sourceGroup.WrittenSpan);
        ProtoWire.WriteInt32(output, 3, width);
        ProtoWire.WriteInt32(output, 4, height);
        ProtoWire.WriteInt32(output, 6, 2); // kSphere
        ProtoWire.WriteInt32(output, 7, 2); // kQuickSeekTask
        ProtoWire.WriteInt32(output, 9, 100);
        ProtoWire.WriteInt64(output, 11, timeMs);
        ProtoWire.WriteBool(output, 17, true);
        return output.WrittenSpan.ToArray();
    }

    private static ThumbnailReply ParseReply(ReadOnlySpan<byte> payload)
    {
        var reply = new ThumbnailReply();
        int offset = 0;
        while (offset < payload.Length)
        {
            ulong tag = ProtoWire.ReadVarint(payload, ref offset);
            int field = checked((int)(tag >> 3));
            int wireType = (int)(tag & 7);
            switch (field)
            {
                case 2 when wireType == 2:
                    reply.Paths.Add(ParseThumbnailPath(ProtoWire.ReadLengthDelimited(payload, ref offset)));
                    break;
                case 3 when wireType == 0:
                    reply.ErrorCode = checked((int)ProtoWire.ReadVarint(payload, ref offset));
                    break;
                case 4 when wireType == 2:
                    reply.ErrorInfo = ProtoWire.ReadString(payload, ref offset);
                    break;
                default:
                    ProtoWire.Skip(payload, ref offset, wireType);
                    break;
            }
        }

        reply.Paths.RemoveAll(string.IsNullOrWhiteSpace);
        return reply;
    }

    private static string ParseThumbnailPath(ReadOnlySpan<byte> payload)
    {
        int offset = 0;
        while (offset < payload.Length)
        {
            ulong tag = ProtoWire.ReadVarint(payload, ref offset);
            int field = checked((int)(tag >> 3));
            int wireType = (int)(tag & 7);
            if (field == 1 && wireType == 2)
            {
                return ProtoWire.ReadString(payload, ref offset);
            }

            ProtoWire.Skip(payload, ref offset, wireType);
        }

        return string.Empty;
    }

    private sealed class ThumbnailReply
    {
        public List<string> Paths { get; } = [];
        public int ErrorCode { get; set; }
        public string ErrorInfo { get; set; } = string.Empty;
    }
}
