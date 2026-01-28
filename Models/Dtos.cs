namespace TravelAgencyAPI.Models;


/// Response model for trip information
public class TripDto
{
    public int IdTrip { get; set; }
    public string Name { get; set; } = string.Empty;
    public string Description { get; set; } = string.Empty;
    public DateTime DateFrom { get; set; }
    public DateTime DateTo { get; set; }
    public int MaxPeople { get; set; }
    public List<string> Countries { get; set; } = new();
}


/// Response model for client's trip information including registration details

public class ClientTripDto
{
    public int IdTrip { get; set; }
    public string Name { get; set; } = string.Empty;
    public string Description { get; set; } = string.Empty;
    public DateTime DateFrom { get; set; }
    public DateTime DateTo { get; set; }
    public int MaxPeople { get; set; }
    public List<string> Countries { get; set; } = new();
    public DateTime RegisteredAt { get; set; }
    public DateTime? PaymentDate { get; set; }
}


/// Request model for creating a new client

public class CreateClientDto
{
    public string FirstName { get; set; } = string.Empty;
    public string LastName { get; set; } = string.Empty;
    public string Email { get; set; } = string.Empty;
    public string Telephone { get; set; } = string.Empty;
    public string Pesel { get; set; } = string.Empty;
}


/// Response model for successful client creation

public class ClientCreatedDto
{
    public int IdClient { get; set; }
    public string Message { get; set; } = string.Empty;
}


/// Generic API response model

public class ApiResponse
{
    public bool Success { get; set; }
    public string Message { get; set; } = string.Empty;
    public object? Data { get; set; }
}