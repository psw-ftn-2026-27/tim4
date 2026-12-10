using Shared.Domain;
using Shared.Domain.Exceptions;

namespace Payment.Domain.Refunds;

public sealed class RefundMessage : Entity
{
    public string Content { get; private set; } = null!;
    public DateTime SentAt { get; private set; }
    public Guid SenderId { get; private set; }

    private RefundMessage() { }

    internal RefundMessage(Guid senderId, string content, DateTime sentAt) : base(Guid.NewGuid())
    {
        if (senderId == Guid.Empty || string.IsNullOrWhiteSpace(content))
            throw new DomainException("Poruka mora da ima posiljaoca i sadrzaj.");
        SenderId = senderId;
        Content = content.Trim();
        SentAt = sentAt;
    }
}
