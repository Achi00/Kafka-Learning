namespace Trips.Worker.Trips
{
    public enum TripStatus 
    { 
        AwaitingDriver,
        DriverAssigned, 
        InProgress, 
        Completed, 
        Cancelled 
    }
}
