using System.Buffers.Binary;
using System.Diagnostics;
using System.Net;
using System.Net.Http.Headers;
using System.Net.Sockets;

namespace Insta360.AutoEdit.Stitching;

public sealed record StudioExportReply(
    string Uuid,
    float Progress,
    int StateCode,
    int ErrorCode,
    string ErrorInfo,
    string LogPath);

/// <summary>
/// Minimal client for the exporter service installed with Insta360 Studio.
/// It intentionally accepts only contracts whose fields were recovered from
/// ExportModule.proto; policy and defaults stay with the caller.
/// </summary>
public sealed class StudioExporterServiceClient : IDisposable
{
    private const string StartExportingMethod =
        "service.Export.Export/StartExporting";

    private readonly StudioExporterOptions _options;
    private readonly SemaphoreSlim _gate = new(1, 1);
    private Process? _service;
    private HttpClient? _client;
    private int _port;
    private bool _disposed;

    public StudioExporterServiceClient(StudioExporterOptions? options = null)
    {
        _options = options ?? new StudioExporterOptions();
    }

    public bool IsAvailable => File.Exists(_options.ServiceExecutablePath);

    public async Task<IReadOnlyList<StudioExportReply>> ExportAsync(
        StudioExportRequestContract request,
        CancellationToken cancellationToken = default)
    {
        ObjectDisposedException.ThrowIf(_disposed, this);
        ArgumentNullException.ThrowIfNull(request);
        byte[] protobuf = StudioExportContractSerializer.Serialize(request);

        await _gate.WaitAsync(cancellationToken).ConfigureAwait(false);
        try
        {
            await EnsureStartedAsync(cancellationToken).ConfigureAwait(false);
            using var message = new HttpRequestMessage(
                HttpMethod.Post,
                $"http://127.0.0.1:{_port}/{StartExportingMethod}")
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
            byte[] payload = await response.Content.ReadAsByteArrayAsync(cancellationToken).ConfigureAwait(false);
            response.EnsureSuccessStatusCode();

            StudioExportReply[] replies = ParseReplies(payload);
            if (replies.Length == 0)
            {
                throw new InvalidDataException("Insta360 Studio exporter returned no gRPC messages.");
            }

            StudioExportReply failed = replies.LastOrDefault(reply => reply.ErrorCode != 0)
                ?? new StudioExportReply(string.Empty, 0, 0, 0, string.Empty, string.Empty);
            if (failed.ErrorCode != 0)
            {
                throw new InvalidOperationException(
                    $"Insta360 Studio exporter failed ({failed.ErrorCode}): {failed.ErrorInfo}");
            }

            return replies;
        }
        catch (HttpRequestException ex) when (_service is { HasExited: true })
        {
            ResetService();
            throw new InvalidOperationException($"Служба экспорта Insta360 Studio неожиданно завершилась: {ex.Message}");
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
                "Не найден studio-exporter-service.exe. Проверьте комплект DLL в папке приложения.",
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
        }) ?? throw new InvalidOperationException("Не удалось запустить службу экспорта Insta360 Studio.");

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
        if (_service is null)
        {
            return;
        }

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

    private static StudioExportReply[] ParseReplies(ReadOnlySpan<byte> payload)
    {
        var replies = new List<StudioExportReply>();
        int frameOffset = 0;
        while (frameOffset < payload.Length)
        {
            if (payload.Length - frameOffset < 5 || payload[frameOffset] != 0)
            {
                throw new InvalidDataException("Unsupported gRPC exporter response frame.");
            }

            int length = BinaryPrimitives.ReadInt32BigEndian(payload.Slice(frameOffset + 1, 4));
            frameOffset += 5;
            if (length < 0 || length > payload.Length - frameOffset)
            {
                throw new InvalidDataException("Incomplete gRPC exporter response frame.");
            }

            replies.Add(ParseReply(payload.Slice(frameOffset, length)));
            frameOffset += length;
        }

        return [.. replies];
    }

    private static StudioExportReply ParseReply(ReadOnlySpan<byte> payload)
    {
        string uuid = string.Empty;
        float progress = 0;
        int stateCode = 0;
        int errorCode = 0;
        string errorInfo = string.Empty;
        string logPath = string.Empty;
        int offset = 0;
        while (offset < payload.Length)
        {
            ulong tag = ProtoWire.ReadVarint(payload, ref offset);
            int field = checked((int)(tag >> 3));
            int wireType = (int)(tag & 7);
            switch (field)
            {
                case 1 when wireType == 2:
                    uuid = ProtoWire.ReadString(payload, ref offset);
                    break;
                case 2 when wireType == 5:
                    progress = BinaryPrimitives.ReadSingleLittleEndian(payload.Slice(offset, sizeof(float)));
                    offset += sizeof(float);
                    break;
                case 3 when wireType == 0:
                    stateCode = unchecked((int)ProtoWire.ReadVarint(payload, ref offset));
                    break;
                case 4 when wireType == 0:
                    errorCode = unchecked((int)ProtoWire.ReadVarint(payload, ref offset));
                    break;
                case 5 when wireType == 2:
                    errorInfo = ProtoWire.ReadString(payload, ref offset);
                    break;
                case 6 when wireType == 2:
                    logPath = ProtoWire.ReadString(payload, ref offset);
                    break;
                default:
                    ProtoWire.Skip(payload, ref offset, wireType);
                    break;
            }
        }

        return new StudioExportReply(uuid, progress, stateCode, errorCode, errorInfo, logPath);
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
                    $"Служба экспорта Insta360 завершилась с кодом {process.ExitCode}.");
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

        throw new TimeoutException("Служба экспорта Insta360 не запустилась вовремя.");
    }
}
