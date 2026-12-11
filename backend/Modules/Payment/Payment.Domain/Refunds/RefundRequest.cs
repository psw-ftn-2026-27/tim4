using Shared.Domain;
using Shared.Domain.Exceptions;

namespace Payment.Domain.Refunds;

public sealed class RefundRequest : AggregateRoot
{
    private readonly List<RefundMessage> _messages = [];
    public Guid PurchaseId { get; private set; }
    public Guid PurchaseItemId { get; private set; }
    public Guid BuyerId { get; private set; }
    public DateTime SubmittedAt { get; private set; }
    public DateTime PurchaseDeadline { get; private set; }
    public RefundReason Reason { get; private set; }
    public string Description { get; private set; } = null!;
    public RefundStatus Status { get; private set; }
    public Guid Version { get; private set; }
    public Guid? DecidedBy { get; private set; }
    public DateTime? DecidedAt { get; private set; }
    public string? DecisionExplanation { get; private set; }
    public DateTime? LastAdministratorMessageAt { get; private set; }
    public IReadOnlyList<RefundMessage> Messages => _messages.AsReadOnly();

    private RefundRequest() { }

    internal RefundRequest(Guid purchaseId, Guid itemId, Guid buyerId, RefundReason reason, string description,
        DateTime purchaseDeadline, DateTime submittedAt) : base(Guid.NewGuid())
    {
        if (!Enum.IsDefined(reason) || string.IsNullOrWhiteSpace(description))
            throw new DomainException("Izaberite razlog povracaja i unesite opis problema.");
        PurchaseId = purchaseId;
        PurchaseItemId = itemId;
        BuyerId = buyerId;
        Reason = reason;
        Description = description.Trim();
        PurchaseDeadline = purchaseDeadline;
        SubmittedAt = submittedAt;
        Status = RefundStatus.Pending;
        Version = Guid.NewGuid();
    }

    public DateTime ResponseDeadline => LastAdministratorMessageAt is { } sentAt
        && sentAt.AddHours(24) > PurchaseDeadline ? sentAt.AddHours(24) : PurchaseDeadline;

    public void AskForClarification(Guid administratorId, string content, DateTime now)
    {
        EnsurePending();
        _messages.Add(new RefundMessage(administratorId, content, now));
        LastAdministratorMessageAt = now;
        Version = Guid.NewGuid();
    }

    public bool CanDecideAt(DateTime now) => Status == RefundStatus.Pending
        && (LastAdministratorMessageAt is null || now >= ResponseDeadline
            || _messages.Any(message => message.SenderId == BuyerId && message.SentAt >= LastAdministratorMessageAt));

    public void EnsureCanDecide(DateTime now)
    {
        EnsurePending();
        if (!CanDecideAt(now))
            throw new DomainException("Sacekajte odgovor kupca ili istek roka za odgovor.");
    }

    public void RecordDecision(Guid administratorId, RefundStatus decision, string explanation, DateTime now)
    {
        EnsureCanDecide(now);
        if (administratorId == Guid.Empty || decision == RefundStatus.Pending || !Enum.IsDefined(decision)
            || string.IsNullOrWhiteSpace(explanation))
            throw new DomainException("Odluka mora da ima administratora, konacan status i obrazlozenje.");
        Status = decision;
        DecidedBy = administratorId;
        DecidedAt = now;
        DecisionExplanation = explanation.Trim();
        Version = Guid.NewGuid();
    }

    private void EnsurePending()
    {
        if (Status != RefundStatus.Pending)
            throw new DomainException("Zahtev je vec zavrsen.");
    }

    public void AddMessage(Guid buyerId, string content, DateTime now)
    {
        if (buyerId != BuyerId)
            throw new NotFoundException("Zahtev ne postoji.");
        if (Status != RefundStatus.Pending || now > ResponseDeadline)
            throw new DomainException("Odgovor nije moguc jer je zahtev zavrsen ili je rok za odgovor istekao.");
        _messages.Add(new RefundMessage(buyerId, content, now));
        Version = Guid.NewGuid();
    }
}
