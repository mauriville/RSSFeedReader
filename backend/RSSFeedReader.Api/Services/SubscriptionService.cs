using RSSFeedReader.Api.Models;

namespace RSSFeedReader.Api.Services;

/// <summary>Manages the in-memory list of feed subscriptions.</summary>
public class SubscriptionService
{
    private readonly List<FeedSubscription> _subscriptions = new();

    /// <summary>Returns all current subscriptions.</summary>
    public IReadOnlyList<FeedSubscription> GetAll()
        => _subscriptions.AsReadOnly();

    /// <summary>Returns the subscription with the given ID, or null if not found.</summary>
    public FeedSubscription? GetById(Guid id)
        => _subscriptions.FirstOrDefault(s => s.Id == id);

    /// <summary>Adds a new subscription with the given URL and returns the updated list.</summary>
    public IReadOnlyList<FeedSubscription> Add(string url)
    {
        var subscription = new FeedSubscription { Url = url };
        _subscriptions.Add(subscription);
        return _subscriptions.AsReadOnly();
    }

    /// <summary>Removes the subscription with the given ID. Returns false if not found.</summary>
    public bool Remove(Guid id)
    {
        var item = _subscriptions.FirstOrDefault(s => s.Id == id);
        if (item is null) return false;
        _subscriptions.Remove(item);
        return true;
    }
}
