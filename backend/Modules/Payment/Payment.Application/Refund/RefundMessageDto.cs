namespace Payment.Application.Refund;

public sealed record RefundMessageDto(Guid Id, string Content, Guid SenderId, DateTime SentAt);
