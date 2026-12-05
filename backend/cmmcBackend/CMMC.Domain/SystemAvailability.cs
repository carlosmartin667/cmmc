namespace CMMC.Domain;

public sealed record SystemAvailability(Availability Api, Availability Database)
{
    public Availability Overall => Api == Availability.Available && Database == Availability.Available
        ? Availability.Available
        : Availability.Unavailable;
}
