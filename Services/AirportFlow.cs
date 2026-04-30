using AirportSimulator.Models;

namespace AirportSimulator.Services;

public class AirportFlow
{
    private readonly List<Flight> flights = new();
    private readonly List<Passenger> passengers = new();
    private readonly Queue<Passenger> checkInQueue = new();
    private readonly Queue<Passenger> securityQueue = new();

    private readonly List<string> eventLog = new();

    private readonly Random random = new();
    private int currentTick = 1;

    private const int checkInCounters = 3;
    private const int securityCounters = 2;
    private const int boardingPerTick = 5;

    private readonly string[] firstNames =
    [
        "Artem", "Vlad", "Denis", "Ihor", "Stepan",
        "Oksana", "Daria", "Nadia", "Irina", "Lilia"
    ];

    private readonly string[] lastNames =
    [
        "Koval", "Melnyk", "Shevchenko", "Bondar", "Tkachenko",
        "Kravets", "Boyko", "Savchuk", "Marchenko", "Polishchuk"
    ];

    public AirportFlow()
    {
        AddFlight("PS101", "Kyiv", 10, 12);
        AddFlight("PS202", "Lviv", 8, 10);
        AddFlight("PS303", "Odesa", 5, 2);
        AddFlight("PS404", "Kharkiv", 6, 4);
        AddFlight("PS505", "Warsaw", 12, 3);
    }

    private void AddFlight(string flightNumber, string destination, int departureTime, int capacity)
    {
        flights.Add(new Flight(flightNumber, destination, departureTime, capacity));
    }

    public void Run()
    {
        while (flights.Any(flight => flight.Status != FlightStatus.Departed) ||
               checkInQueue.Count > 0 || securityQueue.Count > 0)
        {
            eventLog.Clear();

            GeneratePassenger();
            ProcessCheckIn();
            ProcessSecurity();
            ProcessFlights();

            RenderInterface();

            currentTick++;
            Thread.Sleep(2000);
        }
    }

    private void GeneratePassenger()
    {
        if (random.NextDouble() > 0.6) return;

        var activeFlights = flights.Where(flight => flight.Status != FlightStatus.Departed).ToList();
        if (!activeFlights.Any()) return;

        var selectedFlight = activeFlights[random.Next(activeFlights.Count)];

        var passenger = new Passenger(
            $"{firstNames[random.Next(firstNames.Length)]} {lastNames[random.Next(lastNames.Length)]}",
            selectedFlight.FlightNumber
        );

        passengers.Add(passenger);
        checkInQueue.Enqueue(passenger);

        Log($"Passenger {passenger.Name} has arrived at the airport for flight {selectedFlight.FlightNumber}.");
    }

    private void ProcessCheckIn()
    {
        for (int counter = 0; counter < checkInCounters && checkInQueue.Count > 0; counter++)
        {
            var passenger = checkInQueue.Dequeue();
            passenger.HasTicket = true;
            securityQueue.Enqueue(passenger);

            Log($"Passenger {passenger.Name} has successfully completed check-in.");
        }
    }

    private void ProcessSecurity()
    {
        for (int gate = 0; gate < securityCounters && securityQueue.Count > 0; gate++)
        {
            var passenger = securityQueue.Dequeue();
            passenger.PassedSecurity = true;

            Log($"Passenger {passenger.Name} has passed the security control.");
        }
    }

    private void ProcessFlights()
    {
        foreach (var flight in flights)
        {
            if (currentTick == flight.DepartureTime - 3 && flight.Status == FlightStatus.OnTime)
            {
                if (random.NextDouble() > 0.5)
                {
                    flight.Status = FlightStatus.Delayed;
                    flight.DepartureTime += 2;

                    Log($"Flight {flight.FlightNumber} has been delayed. New departure time is {flight.DepartureTime}.");
                }
            }

            if (currentTick == flight.DepartureTime - 2 &&
                (flight.Status == FlightStatus.OnTime || flight.Status == FlightStatus.Delayed))
            {
                flight.Status = FlightStatus.Boarding;
                Log($"Boarding has started for flight {flight.FlightNumber}.");
            }

            if (flight.Status == FlightStatus.Boarding)
            {
                int freeSeats = flight.Capacity - flight.PassengersOnBoard.Count;

                var readyPassengers = passengers
                    .Where(passenger => passenger.FlightNumber == flight.FlightNumber &&
                                        passenger.HasTicket &&
                                        passenger.PassedSecurity &&
                                        !passenger.IsOnBoard)
                    .Take(Math.Min(boardingPerTick, freeSeats))
                    .ToList();

                foreach (var passenger in readyPassengers)
                {
                    passenger.IsOnBoard = true;
                    flight.PassengersOnBoard.Add(passenger);

                    Log($"Passenger {passenger.Name} has boarded flight {flight.FlightNumber}.");
                }
            }

            if (currentTick >= flight.DepartureTime && flight.Status != FlightStatus.Departed)
            {
                flight.Status = FlightStatus.Departed;

                Log($"Flight {flight.FlightNumber} has departed.");

                var missedPassengers = passengers
                    .Where(passenger => passenger.FlightNumber == flight.FlightNumber && !passenger.IsOnBoard)
                    .ToList();

                foreach (var missedPassenger in missedPassengers)
                {
                    Log($"Passenger {missedPassenger.Name} did not manage to board flight {flight.FlightNumber} in time.");
                    passengers.Remove(missedPassenger);
                }

                foreach (var onboardPassenger in flight.PassengersOnBoard)
                    passengers.Remove(onboardPassenger);
            }
        }
    }

    private void RenderInterface()
    {
        Console.Clear();

        Console.WriteLine("======================================================");
        Console.WriteLine($"               AIRPORT TERMINAL  |  TICK {currentTick}");
        Console.WriteLine("======================================================\n");

        Console.WriteLine("FLIGHT INFORMATION:");
        Console.WriteLine("------------------------------------------------------");
        Console.WriteLine("Code   | Destination | Time | Status     | Seats");
        Console.WriteLine("------------------------------------------------------");

        foreach (var flight in flights)
        {
            Console.ForegroundColor = flight.Status switch
            {
                FlightStatus.OnTime => ConsoleColor.Green,
                FlightStatus.Delayed => ConsoleColor.Yellow,
                FlightStatus.Boarding => ConsoleColor.Magenta,
                FlightStatus.Departed => ConsoleColor.DarkGray,
                _ => ConsoleColor.White
            };

            Console.WriteLine(
                $"{flight.FlightNumber,-6} | {flight.Destination,-11} | {flight.DepartureTime,-4} | {flight.Status,-10} | {flight.PassengersOnBoard.Count}/{flight.Capacity}"
            );

            Console.ResetColor();
        }

        Console.WriteLine("\nQUEUE STATUS:");
        Console.WriteLine("------------------------------------------------------");
        Console.WriteLine($"Passengers waiting for check-in: {checkInQueue.Count}");
        Console.WriteLine($"Passengers waiting for security control: {securityQueue.Count}");

        int waitingForBoarding = passengers.Count(p => p.HasTicket && p.PassedSecurity && !p.IsOnBoard);
        Console.WriteLine($"Passengers waiting for boarding: {waitingForBoarding}");

        Console.WriteLine("\nRECENT EVENTS:");
        Console.WriteLine("------------------------------------------------------");

        foreach (var logEntry in eventLog)
            Console.WriteLine(logEntry);

        Console.WriteLine("======================================================");
    }

    private void Log(string message)
    {
        eventLog.Add(message);
    }
}