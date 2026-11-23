using JAM.IntegrationTests.Abstractions;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using System.Net;
using System.Net.Http.Json;
using System.Text;

namespace JAM.IntegrationTests.Webhooks;

public class StripeWebhookTests(CustomWebApplicationFactory factory) : BaseIntegrationTest(factory)
{
    [Fact]
    public async Task StripeWebhook_Should_ReturnOk_When_SignatureIsValid()
    {
        var payload = """
                      {
                        "id":"evt_test_123",
                        "object":"event",
                        "type":"checkout.session.completed",
                        "data":{"object":{"id":"cs_test_123","object":"checkout.session","customer":"cus_test_123"}}
                      }
                      """;

        var request = new HttpRequestMessage(HttpMethod.Post, "/api/webhooks/stripe")
        {
            Content = new StringContent(payload, Encoding.UTF8, "application/json")
        };
        request.Headers.Add("Stripe-Signature", "valid_signature");

        var response = await Client.SendAsync(request);

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
    }

    [Fact]
    public async Task StripeWebhook_Should_ReturnBadRequest_When_SignatureIsInvalid()
    {
        var payload = """
                      {
                        "id":"evt_test_invalid",
                        "object":"event",
                        "type":"checkout.session.completed",
                        "data":{"object":{"id":"cs_test_invalid","object":"checkout.session","customer":"cus_test_invalid"}}
                      }
                      """;

        var request = new HttpRequestMessage(HttpMethod.Post, "/api/webhooks/stripe")
        {
            Content = new StringContent(payload, Encoding.UTF8, "application/json")
        };
        request.Headers.Add("Stripe-Signature", "invalid_signature");

        var response = await Client.SendAsync(request);

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        Assert.Equal("application/problem+json", response.Content.Headers.ContentType?.MediaType);

        var problem = await response.Content.ReadFromJsonAsync<ProblemDetails>();
        Assert.NotNull(problem);
        Assert.Equal("Bad Request", problem.Title);
        Assert.Equal(StatusCodes.Status400BadRequest, problem.Status);
    }

    [Fact]
    public async Task StripeWebhook_Should_ReturnServerError_When_ProcessingFailsAfterValidation()
    {
        ThrowOnStripeWebhookProcessing(new InvalidOperationException("Simulated downstream failure."));

        var payload = """
                      {
                        "id":"evt_test_processing_failure",
                        "object":"event",
                        "type":"checkout.session.completed",
                        "data":{"object":{"id":"cs_test_failure","object":"checkout.session","customer":"cus_test_failure"}}
                      }
                      """;

        var request = new HttpRequestMessage(HttpMethod.Post, "/api/webhooks/stripe")
        {
            Content = new StringContent(payload, Encoding.UTF8, "application/json")
        };
        request.Headers.Add("Stripe-Signature", "valid_signature");

        var response = await Client.SendAsync(request);

        Assert.Equal(HttpStatusCode.InternalServerError, response.StatusCode);
        Assert.Equal("application/problem+json", response.Content.Headers.ContentType?.MediaType);

        var problem = await response.Content.ReadFromJsonAsync<ProblemDetails>();
        Assert.NotNull(problem);
        Assert.Equal("Server Error", problem.Title);
        Assert.Equal(StatusCodes.Status500InternalServerError, problem.Status);
    }
}
