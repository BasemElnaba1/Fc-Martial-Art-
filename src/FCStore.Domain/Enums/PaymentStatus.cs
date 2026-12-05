namespace FCStore.Domain.Enums;

public enum PaymentStatus
{
    Pending = 0,
    AwaitingReview = 1,
    Approved = 2,
    Paid = 3,
    Rejected = 4,
    Failed = 5,
    Refunded = 6
}
