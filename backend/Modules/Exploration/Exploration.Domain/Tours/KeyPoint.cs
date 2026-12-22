using Shared.Domain;
using Shared.Domain.Exceptions;

namespace Exploration.Domain.Tours;

public sealed class KeyPoint : Entity
{
    private const int MaximumDetails = 5;

    // Key points stored before details existed have no details in their JSON, and loading such a
    // key point leaves this field null. Every member below treats null as an empty list.
    private List<KeyPointDetail>? _details = [];

    public string Name { get; private set; }
    public string Description { get; private set; }
    public string ImageAddress { get; private set; }
    public string? Secret { get; private set; }
    public Location Location { get; private set; }
    public bool IsVisibleWithoutPurchase { get; private set; }

    // At most one challenge from Games, whose completion earns the key point's story.
    public KeyPointChallenge? Challenge { get; private set; }

    // A detail's number is its place in this list, so removing one leaves no gap.
    public IReadOnlyList<KeyPointDetail> Details => _details ?? [];

    private KeyPoint()
    {
        Name = null!;
        Description = null!;
        ImageAddress = null!;
        Location = null!;
    }

    public KeyPoint(string name, string description, string imageAddress, string? secret,
        Location location, bool isVisibleWithoutPurchase)
        : base(Guid.NewGuid())
    {
        if (string.IsNullOrWhiteSpace(name))
        {
            throw new DomainException("A key point requires a name.");
        }
        if (string.IsNullOrWhiteSpace(description))
        {
            throw new DomainException("A key point requires a description.");
        }
        if (string.IsNullOrWhiteSpace(imageAddress))
        {
            throw new DomainException("A key point requires an image.");
        }
        if (location is null)
        {
            throw new DomainException("A key point requires a location.");
        }

        Name = name;
        Description = description;
        ImageAddress = imageAddress;
        Secret = string.IsNullOrWhiteSpace(secret) ? null : secret;
        Location = location;
        IsVisibleWithoutPurchase = isVisibleWithoutPurchase;
    }

    internal void ChangeTo(KeyPoint changes)
    {
        // The frames of the details mark places on the old image, so a new image clears them.
        if (changes.ImageAddress != ImageAddress)
        {
            _details?.Clear();
        }

        Name = changes.Name;
        Description = changes.Description;
        ImageAddress = changes.ImageAddress;
        Secret = changes.Secret;
        Location = changes.Location;
        IsVisibleWithoutPurchase = changes.IsVisibleWithoutPurchase;
    }

    internal void AddDetail(string name, string story, DetailFrame frame)
    {
        if (Details.Count >= MaximumDetails)
        {
            throw new DomainException($"A key point can have at most {MaximumDetails} details.");
        }

        _details ??= [];
        _details.Add(new KeyPointDetail(name, story, frame));
    }

    internal void ChangeDetail(Guid detailId, string name, string story, DetailFrame frame)
    {
        GetDetail(detailId).ChangeTo(name, story, frame);
    }

    internal void RemoveDetail(Guid detailId)
    {
        _details?.Remove(GetDetail(detailId));
    }

    public bool HasDetail(Guid detailId) =>
        Details.Any(detail => detail.Id == detailId);

    internal void AttachChallenge(KeyPointChallenge challenge)
    {
        Challenge = challenge;
    }

    internal void DetachChallenge()
    {
        Challenge = null;
    }

    private KeyPointDetail GetDetail(Guid detailId) =>
        Details.SingleOrDefault(detail => detail.Id == detailId)
        ?? throw new NotFoundException("The detail does not exist.");
}
