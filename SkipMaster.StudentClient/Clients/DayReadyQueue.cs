using System.Text.Json;
using RabbitMQ.Client;
using RabbitMQ.Client.Events;
using StudentClient.Contract;

namespace StudentClient;

public static class DayReadyQueue
{
    public static async Task<(int Day, ulong DeliveryTag)> WaitAsync(IChannel channel, Guid sessionId, int day, CancellationToken ct)
    {
        string queue = $"day-ready-{sessionId}";
        await channel.QueueDeclareAsync(queue, durable: true, exclusive: false, autoDelete: false, arguments: null, cancellationToken: ct);
        await channel.BasicQosAsync(0, 1, false, ct);

        var ready = new TaskCompletionSource<(int Day, ulong DeliveryTag)>(TaskCreationOptions.RunContinuationsAsynchronously);
        var consumer = new AsyncEventingBasicConsumer(channel);

        consumer.ReceivedAsync += async (_, delivery) =>
        {
            try
            {
                var message = JsonSerializer.Deserialize<DayReady>(delivery.Body.Span) ?? throw new JsonException("Пустое уведомление о готовности дня");
                if (message.Day < day)
                    await channel.BasicAckAsync(delivery.DeliveryTag, false, ct);
                else
                    ready.TrySetResult((message.Day, delivery.DeliveryTag));
            }
            catch (Exception error){ready.TrySetException(error);}
        };

        await channel.BasicConsumeAsync(queue, false, consumer, ct);
        return await ready.Task.WaitAsync(ct);
    }
}
