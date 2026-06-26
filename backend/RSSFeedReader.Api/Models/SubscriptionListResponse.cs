namespace RSSFeedReader.Api.Models;

/// <summary>Response envelope containing the list of feed subscriptions.</summary>
public class SubscriptionListResponse
{
    /// <summary>Gets the collection of current subscriptions.</summary>
    public IReadOnlyList<FeedSubscription> Subscriptions { get; init; }
        = Array.Empty<FeedSubscription>();
}
