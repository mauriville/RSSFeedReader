using Microsoft.AspNetCore.Mvc;
using RSSFeedReader.Api.Models;
using RSSFeedReader.Api.Services;

namespace RSSFeedReader.Api.Controllers;

/// <summary>API controller for managing feed subscriptions.</summary>
[ApiController]
[Route("api/[controller]")]
public class SubscriptionsController : ControllerBase
{
    private readonly SubscriptionService _subscriptionService;

    /// <summary>Initializes a new instance of <see cref="SubscriptionsController"/>.</summary>
    public SubscriptionsController(SubscriptionService subscriptionService)
        => _subscriptionService = subscriptionService;

    /// <summary>Returns all current feed subscriptions.</summary>
    [HttpGet]
    public ActionResult<SubscriptionListResponse> GetAll()
        => Ok(new SubscriptionListResponse { Subscriptions = _subscriptionService.GetAll() });

    /// <summary>Adds a new feed subscription.</summary>
    [HttpPost]
    public ActionResult<SubscriptionListResponse> Add(AddSubscriptionRequest request)
    {
        if (string.IsNullOrWhiteSpace(request.Url))
            return BadRequest(new { error = "URL must not be empty." });

        var updated = _subscriptionService.Add(request.Url);
        return CreatedAtAction(nameof(GetAll),
            new SubscriptionListResponse { Subscriptions = updated });
    }

    /// <summary>Removes the feed subscription with the given ID.</summary>
    [HttpDelete("{id:guid}")]
    public IActionResult Remove(Guid id)
    {
        if (!_subscriptionService.Remove(id))
            return NotFound(new { error = "Subscription not found." });
        return NoContent();
    }
}
