using System.Data;
using System.Text.Json;
using RabbitMQ.Client;
using TeacherService.Contracts;

namespace TeacherService;

public sealed class TeacherRabbitPublicsher(string host, string user, string password) : IResultPublisher, IAsyncDisposable
{
    private readonly SemaphoreSlim _gate = new(1, 1);
    private IConnection? _connection;

    public async Task PublishAsync(AttendanceDecisionResult result, CancellationToken ct)
    {
        IConnection connection = await GetConnectionAsync(ct);

        await using var channel = await connection.CreateChannelAsync(new CreateChannelOptions(true, true), ct);
        await channel.QueueDeclareAsync(QueueNames.HistoryResults, durable: true, exclusive: false, autoDelete: false, arguments: null, cancellationToken: ct);

        var props = new BasicProperties { Persistent = true };
        byte[] body = JsonSerializer.SerializeToUtf8Bytes(result);

        await channel.BasicPublishAsync("", QueueNames.HistoryResults, mandatory: true, props, body, ct);
    }

    private async Task<IConnection> GetConnectionAsync(CancellationToken ct)
    {
        await _gate.WaitAsync(ct);
        try
        {
            if (_connection is null || !_connection.IsOpen)
            {
                if (_connection is not null) await _connection.DisposeAsync();
                _connection = await new ConnectionFactory { HostName = host, UserName = user, Password = password }
                    .CreateConnectionAsync(ct);
                //освобождаем старый объект и создаем новый
            }
            return _connection;
        } finally { _gate.Release(); }
    }

    public async ValueTask DisposeAsync()
    {
        if (_connection is not null) await _connection.DisposeAsync();
        _gate.Dispose();
    }
}
