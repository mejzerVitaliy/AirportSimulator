namespace AirportSimulator.Models;

public class Passenger(string name, string flightNumber)
{
    public string Name { get; set; } = name;
    public string FlightNumber { get; set; } = flightNumber;
    public bool HasTicket { get; set; }
    public bool PassedSecurity { get; set; }
    public bool IsOnBoard { get; set; }
}