namespace Payment.Application.Refunds;

public sealed record RefundMessageDto(Guid Id, string Content, Guid SenderId, DateTime SentAt);
