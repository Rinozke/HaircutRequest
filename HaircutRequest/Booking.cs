using System.Security.Cryptography;

public class Booking
{
    public string Master{get; set;}
    public DateTime Start{get; set;}
    public TimeSpan Duraction{get; set;}
    public DateTime End => Start + Duraction;
}