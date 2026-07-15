namespace TransportLogisticsManagement.ViewModels.Trips;

public sealed record TripActionViewModel(
    int Id,
    string TripCode,
    bool CanStart,
    bool CanComplete,
    bool CanCancel,
    string ReturnUrl);
