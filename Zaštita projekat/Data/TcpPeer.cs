using System.Buffers.Binary;
using System.Net;
using System.Net.Sockets;

namespace Zaštita_projekat.Data;

public sealed record ReceivedPacket(MessageMetadata Metadata, byte[] Payload);

public sealed class TcpPeer : IAsyncDisposable
{
    private readonly TcpClient client;
    private readonly NetworkStream stream;
    private readonly SemaphoreSlim sendLock = new(1, 1);
    private int disposed;

    private TcpPeer(TcpClient client)
    {
        this.client = client;
        stream = client.GetStream();
    }

    public EndPoint? RemoteEndPoint => client.Client.RemoteEndPoint;

    public bool Connected => client.Connected && Volatile.Read(ref disposed) == 0;

    public static async Task<TcpPeer> ConnectAsync(
        string host,
        int port,
        CancellationToken cancellationToken = default)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(host);

        TcpClient client = new();
        await client.ConnectAsync(host, port, cancellationToken);
        return new TcpPeer(client);
    }

    public static async Task<TcpPeer> AcceptAsync(
        TcpListener listener,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(listener);
        TcpClient client = await listener.AcceptTcpClientAsync(cancellationToken);
        return new TcpPeer(client);
    }

    public async Task SendAsync(
        MessageMetadata metadata,
        ReadOnlyMemory<byte> payload,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(metadata);

        if (payload.Length != metadata.EncryptedSizeBytes)
        {
            throw new InvalidDataException(
                "Veličina payload-a se ne podudara sa encryptedSizeBytes vrednošću.");
        }

        byte[] header = MessageMetadataSerializer.Serialize(metadata);

        if (header.Length > TcpProtocol.MaxHeaderSize)
        {
            throw new InvalidDataException("Metadata header je prevelik.");
        }

        await sendLock.WaitAsync(cancellationToken);

        try
        {
            byte[] headerLength = new byte[TcpProtocol.LengthPrefixSize];
            BinaryPrimitives.WriteInt64LittleEndian(headerLength, header.Length);

            await stream.WriteAsync(headerLength, cancellationToken);
            await stream.WriteAsync(header, cancellationToken);
            await stream.WriteAsync(payload, cancellationToken);
            await stream.FlushAsync(cancellationToken);
        }
        finally
        {
            sendLock.Release();
        }
    }

    public async Task<ReceivedPacket> ReceiveAsync(
        CancellationToken cancellationToken = default)
    {
        byte[] headerLengthBuffer = new byte[TcpProtocol.LengthPrefixSize];
        await stream.ReadExactlyAsync(headerLengthBuffer, cancellationToken);

        long headerLength = BinaryPrimitives.ReadInt64LittleEndian(headerLengthBuffer);

        if (headerLength <= 0 || headerLength > TcpProtocol.MaxHeaderSize)
        {
            throw new InvalidDataException("Primljena dužina metadata headera nije validna.");
        }

        byte[] header = new byte[checked((int)headerLength)];
        await stream.ReadExactlyAsync(header, cancellationToken);
        MessageMetadata metadata = MessageMetadataSerializer.Deserialize(header);

        if (metadata.EncryptedSizeBytes < 0 ||
            metadata.EncryptedSizeBytes > TcpProtocol.MaxPayloadSize)
        {
            throw new InvalidDataException("Primljena veličina payload-a nije validna.");
        }

        int payloadLength = checked((int)metadata.EncryptedSizeBytes);
        byte[] payload = new byte[payloadLength];
        await stream.ReadExactlyAsync(payload, cancellationToken);

        return new ReceivedPacket(metadata, payload);
    }

    public void Disconnect()
    {
        Dispose();
    }

    public ValueTask DisposeAsync()
    {
        Dispose();
        return ValueTask.CompletedTask;
    }

    private void Dispose()
    {
        if (Interlocked.Exchange(ref disposed, 1) != 0)
        {
            return;
        }

        stream.Dispose();
        client.Dispose();
        sendLock.Dispose();
    }
}
