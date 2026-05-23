using System.Net.Http.Headers;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using Microsoft.Extensions.Options;
using Reservas.Application.Contracts;
using Reservas.Application.Models;
using Reservas.Infrastructure.Options;

namespace Reservas.Infrastructure.Services;

public class WompiPaymentService(
    IHttpClientFactory httpClientFactory,
    IOptions<WompiOptions> wompiOptions) : IPaymentService
{
    private readonly WompiOptions _options = wompiOptions.Value;

    public string NombrePasarela => "Wompi Sandbox";
    public bool UsaPasarelaExterna => true;

    public async Task<PagoResultadoDto> ProcesarPagoAsync(int reservaId, decimal valorTotal, PagoSolicitudDto solicitud, CancellationToken ct = default)
    {
        if (string.IsNullOrWhiteSpace(_options.PrivateKey))
        {
            throw new InvalidOperationException("Wompi esta habilitado pero no tiene llave privada configurada.");
        }

        if (string.IsNullOrWhiteSpace(solicitud.UrlRetorno))
        {
            throw new InvalidOperationException("No se recibio una URL de retorno para Wompi.");
        }

        var apiBase = _options.UseSandbox ? "https://sandbox.wompi.co/v1" : "https://production.wompi.co/v1";
        var client = httpClientFactory.CreateClient();
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", _options.PrivateKey);

        var payload = new
        {
            name = $"Reserva #{reservaId}",
            description = $"Pago de reserva #{reservaId} en el sistema de reservas",
            single_use = true,
            collect_shipping = false,
            currency = "COP",
            amount_in_cents = Decimal.ToInt32(decimal.Round(valorTotal * 100m, 0, MidpointRounding.AwayFromZero)),
            redirect_url = solicitud.UrlRetorno,
            customer_data = new
            {
                customer_references = new[]
                {
                    new { label = "ReservaId", is_required = true },
                    new { label = "Metodo", is_required = true }
                }
            }
        };

        using var request = new HttpRequestMessage(HttpMethod.Post, $"{apiBase}/payment_links");
        request.Content = new StringContent(JsonSerializer.Serialize(payload), Encoding.UTF8, "application/json");
        using var response = await client.SendAsync(request, ct);
        var responseContent = await response.Content.ReadAsStringAsync(ct);

        if (!response.IsSuccessStatusCode)
        {
            throw new InvalidOperationException($"Wompi respondio {response.StatusCode}: {responseContent}");
        }

        using var doc = JsonDocument.Parse(responseContent);
        var data = doc.RootElement.GetProperty("data");
        var linkId = data.GetProperty("id").GetString() ?? string.Empty;
        var checkoutUrl = $"https://checkout.wompi.co/l/{linkId}";

        return new PagoResultadoDto
        {
            EstadoPago = "Pendiente",
            MetodoPago = "WompiSandbox",
            ReferenciaPago = linkId,
            ReferenciaRelacionada = linkId,
            ObservacionPago = "Link de pago creado en Wompi Sandbox. El pago queda pendiente hasta confirmacion externa.",
            FechaProcesoUtc = DateTime.UtcNow,
            RequiereRedireccion = true,
            UrlRedireccion = checkoutUrl
        };
    }

    public async Task<PagoResultadoDto?> ConsultarEstadoAsync(string referenciaExterna, CancellationToken ct = default)
    {
        if (string.IsNullOrWhiteSpace(referenciaExterna))
        {
            return null;
        }

        var apiBase = _options.UseSandbox ? "https://sandbox.wompi.co/v1" : "https://production.wompi.co/v1";
        var authKey = string.IsNullOrWhiteSpace(_options.PublicKey) ? _options.PrivateKey : _options.PublicKey;
        if (string.IsNullOrWhiteSpace(authKey))
        {
            throw new InvalidOperationException("Wompi no tiene llave publica o privada configurada para consultar transacciones.");
        }

        var client = httpClientFactory.CreateClient();
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", authKey);

        using var request = new HttpRequestMessage(HttpMethod.Get, $"{apiBase}/transactions/{Uri.EscapeDataString(referenciaExterna)}");
        using var response = await client.SendAsync(request, ct);
        var responseContent = await response.Content.ReadAsStringAsync(ct);

        if (!response.IsSuccessStatusCode)
        {
            throw new InvalidOperationException($"Wompi respondio {response.StatusCode} al consultar la transaccion {referenciaExterna}: {responseContent}");
        }

        using var doc = JsonDocument.Parse(responseContent);
        var data = doc.RootElement.GetProperty("data");
        return MapearResultadoTransaccion(data);
    }

    public Task<PagoResultadoDto?> InterpretarEventoAsync(string payload, string? checksumHeader, CancellationToken ct = default)
    {
        if (string.IsNullOrWhiteSpace(payload))
        {
            return Task.FromResult<PagoResultadoDto?>(null);
        }

        using var doc = JsonDocument.Parse(payload);
        var root = doc.RootElement;
        var eventName = root.GetProperty("event").GetString();
        if (!string.Equals(eventName, "transaction.updated", StringComparison.OrdinalIgnoreCase))
        {
            return Task.FromResult<PagoResultadoDto?>(null);
        }

        ValidarFirmaEvento(root, checksumHeader);

        var transaction = root.GetProperty("data").GetProperty("transaction");
        var resultado = MapearResultadoTransaccion(transaction);
        return Task.FromResult<PagoResultadoDto?>(resultado);
    }

    private void ValidarFirmaEvento(JsonElement root, string? checksumHeader)
    {
        if (string.IsNullOrWhiteSpace(_options.EventsSecret))
        {
            throw new InvalidOperationException("Wompi requiere EventsSecret para validar la firma del webhook.");
        }

        var signature = root.GetProperty("signature");
        var properties = signature.GetProperty("properties").EnumerateArray().Select(x => x.GetString() ?? string.Empty).ToList();
        var payloadChecksum = signature.GetProperty("checksum").GetString() ?? string.Empty;
        var checksumEsperado = string.IsNullOrWhiteSpace(checksumHeader) ? payloadChecksum : checksumHeader;
        var timestamp = root.GetProperty("timestamp").GetInt64();

        var data = root.GetProperty("data");
        var builder = new StringBuilder();
        foreach (var property in properties)
        {
            builder.Append(ResolverPropiedad(data, property));
        }

        builder.Append(timestamp);
        builder.Append(_options.EventsSecret);

        using var sha = SHA256.Create();
        var hash = sha.ComputeHash(Encoding.UTF8.GetBytes(builder.ToString()));
        var calculado = Convert.ToHexString(hash);

        if (!string.Equals(calculado, checksumEsperado, StringComparison.OrdinalIgnoreCase))
        {
            throw new InvalidOperationException("La firma del evento de Wompi no es valida.");
        }
    }

    private static string ResolverPropiedad(JsonElement data, string propertyPath)
    {
        var actual = data;
        foreach (var segment in propertyPath.Split('.', StringSplitOptions.RemoveEmptyEntries))
        {
            if (actual.ValueKind != JsonValueKind.Object || !actual.TryGetProperty(segment, out actual))
            {
                return string.Empty;
            }
        }

        return actual.ValueKind switch
        {
            JsonValueKind.String => actual.GetString() ?? string.Empty,
            JsonValueKind.Number => actual.GetRawText(),
            JsonValueKind.True => bool.TrueString.ToLowerInvariant(),
            JsonValueKind.False => bool.FalseString.ToLowerInvariant(),
            JsonValueKind.Null => string.Empty,
            _ => actual.GetRawText()
        };
    }

    private static PagoResultadoDto MapearResultadoTransaccion(JsonElement transaction)
    {
        var status = transaction.TryGetProperty("status", out var statusEl) ? statusEl.GetString() ?? "PENDING" : "PENDING";
        var paymentMethodType = transaction.TryGetProperty("payment_method_type", out var paymentTypeEl) ? paymentTypeEl.GetString() ?? "WOMPI" : "WOMPI";
        var transactionId = transaction.TryGetProperty("id", out var transactionIdEl) ? transactionIdEl.GetString() ?? string.Empty : string.Empty;
        var paymentLinkId = transaction.TryGetProperty("payment_link_id", out var paymentLinkIdEl) ? paymentLinkIdEl.GetString() ?? string.Empty : string.Empty;
        var statusMessage = transaction.TryGetProperty("status_message", out var statusMessageEl) ? statusMessageEl.GetString() ?? string.Empty : string.Empty;

        return new PagoResultadoDto
        {
            EstadoPago = status switch
            {
                "APPROVED" => "Pagado",
                "DECLINED" => "Fallido",
                "ERROR" => "Fallido",
                "VOIDED" => "Anulado",
                _ => "Pendiente"
            },
            MetodoPago = string.IsNullOrWhiteSpace(paymentMethodType) ? "WompiSandbox" : $"Wompi-{paymentMethodType}",
            ReferenciaPago = string.IsNullOrWhiteSpace(paymentLinkId) ? transactionId : paymentLinkId,
            ReferenciaRelacionada = string.IsNullOrWhiteSpace(paymentLinkId) ? null : paymentLinkId,
            ReferenciaTransaccion = transactionId,
            ObservacionPago = string.IsNullOrWhiteSpace(statusMessage)
                ? $"Transaccion Wompi {transactionId} en estado {status}."
                : $"Transaccion Wompi {transactionId} en estado {status}: {statusMessage}",
            FechaProcesoUtc = DateTime.UtcNow
        };
    }
}
