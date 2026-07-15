namespace TransportLogisticsManagement.Enums;

public enum TransportOrderStatus
{
    PendingConfirmation = 1,
    Confirmed = 2,
    AwaitingPickup = 3,
    PickingUp = 4,
    InTransit = 5,
    Delivered = 6,
    Cancelled = 7
}
