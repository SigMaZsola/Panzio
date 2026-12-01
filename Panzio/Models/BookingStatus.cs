namespace Panzio.Models
{
    public enum BookingStatus
    {
        Pending,     // függő
        Confirmed,   // megerősített
        CheckedIn,   // bejelentkezett
        CheckedOut,  // kijelentkezett
        Cancelled    // lemondott
    }
}
