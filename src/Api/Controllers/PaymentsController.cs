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
        var payment = store.Add(request); //writes to PaymentStore as pending
        logger.LogInformation("Created pending payment {PaymentId}", payment.Id);
        await publisher.PublishPaymentCreatedAsync(payment); // then publishes PaymentCreated event to Kafka 
        // Returns a 201 and location header pointing at new payment
        return CreatedAtAction(nameof(GetById), new { id = payment.Id }, payment);
    }
}