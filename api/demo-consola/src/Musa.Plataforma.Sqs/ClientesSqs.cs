using Amazon.Runtime;
using Amazon.SimpleNotificationService;
using Amazon.SQS;

namespace Musa.Plataforma.Sqs;

/// <summary>
/// Escena 41 · de dónde salen los clientes, sin una sola clave en el código:
///   - «aws»: AWS real con la cadena estándar de credenciales (perfil en ~/.aws, variables AWS_*, rol de la máquina) y la
///     región de AWS_REGION o del perfil. Con SNS.
///   - una URL (ElasticMQ, LocalStack): credenciales de RELLENO, que esos emuladores no validan. SNS solo si se da su URL.
/// </summary>
public static class ClientesSqs
{
    public static (IAmazonSQS Sqs, IAmazonSimpleNotificationService? Sns) Desde(string sqs, string? sns)
    {
        if (sqs.Equals("aws", StringComparison.OrdinalIgnoreCase))
            return (new AmazonSQSClient(), new AmazonSimpleNotificationServiceClient());

        var relleno = new BasicAWSCredentials("relleno", "relleno");
        var region = Environment.GetEnvironmentVariable("AWS_REGION") ?? "us-east-1";
        return (new AmazonSQSClient(relleno, new AmazonSQSConfig { ServiceURL = sqs, AuthenticationRegion = region }),
                string.IsNullOrWhiteSpace(sns) ? null
                    : new AmazonSimpleNotificationServiceClient(relleno, new AmazonSimpleNotificationServiceConfig { ServiceURL = sns, AuthenticationRegion = region }));
    }
}
