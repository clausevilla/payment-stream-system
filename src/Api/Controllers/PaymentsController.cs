using Api.Models; // Imports payment data models 
using Api.Services;
using Microsoft.AspNetCore.Mvc; // Provides HTTP/routing attributes, framework handles serialization 
using Microsoft.Extensions.Logging;

namespace Api.Controllers;

[ApiController] //returns 400 (bad request) if req fails validation

// api/payments
[Route("api/[controller]")] // ASP.NET Core replaces [] with controller's name - "Controller" suffix
public class PaymentsController(PaymentStore store, IPaymentEventPublisher publisher, ILogger<PaymentsController> logger) : ControllerBase
{
    [HttpGet]
    public ActionResult<IEnumerable<Payment>> GetAll() => Ok(store.GetAll()); // OkObjectResult for HTTP 200 status

    [HttpGet("{id:guid}")]
    public ActionResult<Payment> GetById(Guid id)
    {
        var payment = store.Get(id);
        return payment is null ? NotFound() : Ok(payment);
    }

    [HttpPost]
    public async Task<ActionResult<Payment>> Create(CreatePaymentRequest request)
    {
       var payment = store.Add(request);
        try {
            await publisher.PublishPaymentCreatedAsync(payment);
        }
        catch (Exception ex) when (ex is not OperationCanceledException) {
            logger.LogError(ex, "Could not publish PaymentCreated for {PaymentId}", payment.Id);
            store.Remove(payment.Id); // compensate: don't leave a payment that will never be processed
            return StatusCode(StatusCodes.Status503ServiceUnavailable,
                new { error = "Payment could not be queued for processing. Please retry." });
        }

        return CreatedAtAction(nameof(GetById), new { id = payment.Id }, payment);
    }
}