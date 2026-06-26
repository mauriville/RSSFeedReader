namespace RSSFeedReader.Api.Models;

/// <summary>Request body for adding a new feed subscription.</summary>
public class AddSubscriptionRequest
{
    /// <summary>Gets or sets the feed URL to subscribe to.</summary>
    public string Url { get; set; } = string.Empty;
}
