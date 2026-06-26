namespace RSSFeedReader.UI.Models;

/// <summary>
/// Client-side representation of a feed subscription.
/// Local copy required because Blazor WASM cannot reference the backend project directly.
/// </summary>
public class FeedSubscription
{
    /// <summary>Gets the unique identifier for this subscription.</summary>
    public Guid Id { get; init; }

    /// <summary>Gets the feed URL for this subscription.</summary>
    public string Url { get; init; } = string.Empty;
}
