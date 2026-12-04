namespace PostalTracking.Infrastructure.Messaging;

public class RabbitMQSettings
{
    public const string SectionName = "RabbitMQ";

    public string HostName { get; set; } = "localhost";
    public int Port { get; set; } = 5672;
    public string UserName { get; set; } = "guest";
    public string Password { get; set; } = "guest";
    public string VirtualHost { get; set; } = "/";
    public string ExchangeName { get; set; } = "postal.events";
    public string QueueName { get; set; } = "postal.shipment.status.changed";
    public string RoutingKey { get; set; } = "shipment.status.changed";
    public bool Enabled { get; set; } = true;
}
