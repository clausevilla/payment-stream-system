using Api.Models; // Imports payment data models 
using Api.Services;
using Microsoft.AspNetCore.Mvc; // Provides HTTP/routing attributes, framework handles serialization 

namespace Api.Controllers;

[ApiController] //returns 400 (bad request) if req fails validation

// api/payments
[Route("api/[controller]")] // ASP.NET Core replaces [] with controller's name - "Controller" suffix
public class PaymentsController(PaymentService service) : ControllerBase
{
    [HttpGet]
    public ActionResult<IEnumerable<Payment>> GetAll() => Ok(service.GetAll()); // OkObjectResult for HTTP 200 status

    [HttpGet("{id:guid}")]
    public ActionResult<Payment> GetById(Guid id)
    {
        var payment = service.Get(id);
        return payment is null ? NotFound() : Ok(payment);
    }

    [HttpPost]
    public ActionResult<Payment> Create(CreatePaymentRequest request)
    {
        var payment = service.Add(request);
        // Returns a 201 and Location header pointing at the new payment
        return CreatedAtAction(nameof(GetById), new { id = payment.Id }, payment); 
    }
}