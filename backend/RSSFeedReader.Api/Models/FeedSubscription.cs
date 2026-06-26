namespace RSSFeedReader.Api.Models;

/// <summary>
/// Represents a user's subscription to a single RSS or Atom feed.
/// </summary>
public class FeedSubscription
{
    /// <summary>Gets the unique identifier for this subscription.</summary>
    public Guid Id { get; init; } = Guid.NewGuid();

    /// <summary>Gets the feed URL for this subscription.</summary>
    public string Url { get; init; } = string.Empty;
}
