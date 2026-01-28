using Microsoft.AspNetCore.Mvc;
using Microsoft.Data.SqlClient;
using TravelAgencyAPI.Models;
using System.Data;

namespace TravelAgencyAPI.Controllers;

[ApiController]
[Route("api")]
public class TravelAgencyController : ControllerBase
{
    private readonly string _connectionString;
    private readonly ILogger<TravelAgencyController> _logger;

    public TravelAgencyController(IConfiguration configuration, ILogger<TravelAgencyController> logger)
    {
        _connectionString = configuration.GetConnectionString("DefaultConnection") 
            ?? throw new InvalidOperationException("Connection string not found");
        _logger = logger;
    }
    
    /// GET /api/trips
    /// Retrieves all available trips with their basic information and associated countries
    [HttpGet("trips")]
    public async Task<ActionResult<List<TripDto>>> GetAllTrips()
    {
        var trips = new List<TripDto>();

        try
        {
            using var connection = new SqlConnection(_connectionString);
            await connection.OpenAsync();

            // SQL query to get all trips with their countries
            var query = @"
                SELECT 
                    t.IdTrip,
                    t.Name,
                    t.Description,
                    t.DateFrom,
                    t.DateTo,
                    t.MaxPeople,
                    c.Name AS CountryName
                FROM Trip t
                LEFT JOIN Country_Trip ct ON t.IdTrip = ct.IdTrip
                LEFT JOIN Country c ON ct.IdCountry = c.IdCountry
                ORDER BY t.IdTrip";

            using var command = new SqlCommand(query, connection);
            using var reader = await command.ExecuteReaderAsync();

            var tripDict = new Dictionary<int, TripDto>();

            while (await reader.ReadAsync())
            {
                var tripId = reader.GetInt32(0);

                if (!tripDict.ContainsKey(tripId))
                {
                    tripDict[tripId] = new TripDto
                    {
                        IdTrip = tripId,
                        Name = reader.GetString(1),
                        Description = reader.IsDBNull(2) ? string.Empty : reader.GetString(2),
                        DateFrom = reader.GetDateTime(3),
                        DateTo = reader.GetDateTime(4),
                        MaxPeople = reader.GetInt32(5),
                        Countries = new List<string>()
                    };
                }

                // Add country if it exists
                if (!reader.IsDBNull(6))
                {
                    var countryName = reader.GetString(6);
                    if (!tripDict[tripId].Countries.Contains(countryName))
                    {
                        tripDict[tripId].Countries.Add(countryName);
                    }
                }
            }

            trips = tripDict.Values.ToList();
            _logger.LogInformation("Retrieved {Count} trips", trips.Count);
            return Ok(trips);
        }
        catch (SqlException ex)
        {
            _logger.LogError(ex, "Database error while retrieving trips");
            return StatusCode(500, new ApiResponse 
            { 
                Success = false, 
                Message = "Database error occurred while retrieving trips" 
            });
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Unexpected error while retrieving trips");
            return StatusCode(500, new ApiResponse 
            { 
                Success = false, 
                Message = "An unexpected error occurred" 
            });
        }
    }


    /// GET /api/clients/{id}/trips
    /// Retrieves all trips associated with a specific client, including registration details
    [HttpGet("clients/{id}/trips")]
    public async Task<ActionResult<List<ClientTripDto>>> GetClientTrips(int id)
    {
        var clientTrips = new List<ClientTripDto>();

        try
        {
            using var connection = new SqlConnection(_connectionString);
            await connection.OpenAsync();

            // First check if client exists
            var checkClientQuery = "SELECT COUNT(*) FROM Client WHERE IdClient = @ClientId";
            using (var checkCommand = new SqlCommand(checkClientQuery, connection))
            {
                checkCommand.Parameters.AddWithValue("@ClientId", id);
                var clientExists = (int)await checkCommand.ExecuteScalarAsync() > 0;

                if (!clientExists)
                {
                    return NotFound(new ApiResponse 
                    { 
                        Success = false, 
                        Message = $"Client with ID {id} does not exist" 
                    });
                }
            }

            // SQL query to get all trips for a specific client with registration info
            var query = @"
                SELECT 
                    t.IdTrip,
                    t.Name,
                    t.Description,
                    t.DateFrom,
                    t.DateTo,
                    t.MaxPeople,
                    ct_client.RegisteredAt,
                    ct_client.PaymentDate,
                    c.Name AS CountryName
                FROM Client_Trip ct_client
                INNER JOIN Trip t ON ct_client.IdTrip = t.IdTrip
                LEFT JOIN Country_Trip ct ON t.IdTrip = ct.IdTrip
                LEFT JOIN Country c ON ct.IdCountry = c.IdCountry
                WHERE ct_client.IdClient = @ClientId
                ORDER BY t.IdTrip";

            using var command = new SqlCommand(query, connection);
            command.Parameters.AddWithValue("@ClientId", id);
            
            using var reader = await command.ExecuteReaderAsync();

            var tripDict = new Dictionary<int, ClientTripDto>();

            while (await reader.ReadAsync())
            {
                var tripId = reader.GetInt32(0);

                if (!tripDict.ContainsKey(tripId))
                {
                    tripDict[tripId] = new ClientTripDto
                    {
                        IdTrip = tripId,
                        Name = reader.GetString(1),
                        Description = reader.IsDBNull(2) ? string.Empty : reader.GetString(2),
                        DateFrom = reader.GetDateTime(3),
                        DateTo = reader.GetDateTime(4),
                        MaxPeople = reader.GetInt32(5),
                        RegisteredAt = reader.GetDateTime(6),
                        PaymentDate = reader.IsDBNull(7) ? null : reader.GetDateTime(7),
                        Countries = new List<string>()
                    };
                }

                // Add country if it exists
                if (!reader.IsDBNull(8))
                {
                    var countryName = reader.GetString(8);
                    if (!tripDict[tripId].Countries.Contains(countryName))
                    {
                        tripDict[tripId].Countries.Add(countryName);
                    }
                }
            }

            clientTrips = tripDict.Values.ToList();

            if (clientTrips.Count == 0)
            {
                return Ok(new ApiResponse 
                { 
                    Success = true, 
                    Message = $"Client with ID {id} has no registered trips",
                    Data = clientTrips
                });
            }

            _logger.LogInformation("Retrieved {Count} trips for client {ClientId}", clientTrips.Count, id);
            return Ok(clientTrips);
        }
        catch (SqlException ex)
        {
            _logger.LogError(ex, "Database error while retrieving trips for client {ClientId}", id);
            return StatusCode(500, new ApiResponse 
            { 
                Success = false, 
                Message = "Database error occurred" 
            });
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Unexpected error while retrieving trips for client {ClientId}", id);
            return StatusCode(500, new ApiResponse 
            { 
                Success = false, 
                Message = "An unexpected error occurred" 
            });
        }
    }
    
    /// POST /api/clients
    /// Creates a new client record with validation
    [HttpPost("clients")]
    public async Task<ActionResult<ClientCreatedDto>> CreateClient([FromBody] CreateClientDto clientDto)
    {
        // Validate input data
        if (string.IsNullOrWhiteSpace(clientDto.FirstName))
            return BadRequest(new ApiResponse { Success = false, Message = "FirstName is required" });
        
        if (string.IsNullOrWhiteSpace(clientDto.LastName))
            return BadRequest(new ApiResponse { Success = false, Message = "LastName is required" });
        
        if (string.IsNullOrWhiteSpace(clientDto.Email) || !clientDto.Email.Contains('@'))
            return BadRequest(new ApiResponse { Success = false, Message = "Valid Email is required" });
        
        if (string.IsNullOrWhiteSpace(clientDto.Telephone))
            return BadRequest(new ApiResponse { Success = false, Message = "Telephone is required" });
        
        if (string.IsNullOrWhiteSpace(clientDto.Pesel) || clientDto.Pesel.Length != 11)
            return BadRequest(new ApiResponse { Success = false, Message = "Pesel must be 11 characters" });

        try
        {
            using var connection = new SqlConnection(_connectionString);
            await connection.OpenAsync();

            // Check if client with same email or PESEL already exists
            var checkQuery = "SELECT COUNT(*) FROM Client WHERE Email = @Email OR Pesel = @Pesel";
            using (var checkCommand = new SqlCommand(checkQuery, connection))
            {
                checkCommand.Parameters.AddWithValue("@Email", clientDto.Email);
                checkCommand.Parameters.AddWithValue("@Pesel", clientDto.Pesel);
                
                var existingCount = (int)await checkCommand.ExecuteScalarAsync();
                if (existingCount > 0)
                {
                    return Conflict(new ApiResponse 
                    { 
                        Success = false, 
                        Message = "Client with this email or PESEL already exists" 
                    });
                }
            }

            // Insert new client and get the generated ID
            var insertQuery = @"
                INSERT INTO Client (FirstName, LastName, Email, Telephone, Pesel)
                OUTPUT INSERTED.IdClient
                VALUES (@FirstName, @LastName, @Email, @Telephone, @Pesel)";

            using var insertCommand = new SqlCommand(insertQuery, connection);
            insertCommand.Parameters.AddWithValue("@FirstName", clientDto.FirstName);
            insertCommand.Parameters.AddWithValue("@LastName", clientDto.LastName);
            insertCommand.Parameters.AddWithValue("@Email", clientDto.Email);
            insertCommand.Parameters.AddWithValue("@Telephone", clientDto.Telephone);
            insertCommand.Parameters.AddWithValue("@Pesel", clientDto.Pesel);

            var newClientId = (int)await insertCommand.ExecuteScalarAsync();

            _logger.LogInformation("Created new client with ID {ClientId}", newClientId);

            return CreatedAtAction(
                nameof(GetClientTrips),
                new { id = newClientId },
                new ClientCreatedDto 
                { 
                    IdClient = newClientId, 
                    Message = "Client created successfully" 
                });
        }
        catch (SqlException ex)
        {
            _logger.LogError(ex, "Database error while creating client");
            return StatusCode(500, new ApiResponse 
            { 
                Success = false, 
                Message = "Database error occurred while creating client" 
            });
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Unexpected error while creating client");
            return StatusCode(500, new ApiResponse 
            { 
                Success = false, 
                Message = "An unexpected error occurred" 
            });
        }
    }
    
    /// PUT /api/clients/{id}/trips/{tripId}
    /// Registers a client for a specific trip with validation
    [HttpPut("clients/{id}/trips/{tripId}")]
    public async Task<ActionResult> RegisterClientForTrip(int id, int tripId)
    {
        try
        {
            using var connection = new SqlConnection(_connectionString);
            await connection.OpenAsync();

            // Check if client exists
            var checkClientQuery = "SELECT COUNT(*) FROM Client WHERE IdClient = @ClientId";
            using (var checkClientCommand = new SqlCommand(checkClientQuery, connection))
            {
                checkClientCommand.Parameters.AddWithValue("@ClientId", id);
                var clientExists = (int)await checkClientCommand.ExecuteScalarAsync() > 0;

                if (!clientExists)
                {
                    return NotFound(new ApiResponse 
                    { 
                        Success = false, 
                        Message = $"Client with ID {id} does not exist" 
                    });
                }
            }

            // Check if trip exists and get max people
            int maxPeople;
            var checkTripQuery = "SELECT MaxPeople FROM Trip WHERE IdTrip = @TripId";
            using (var checkTripCommand = new SqlCommand(checkTripQuery, connection))
            {
                checkTripCommand.Parameters.AddWithValue("@TripId", tripId);
                var result = await checkTripCommand.ExecuteScalarAsync();

                if (result == null)
                {
                    return NotFound(new ApiResponse 
                    { 
                        Success = false, 
                        Message = $"Trip with ID {tripId} does not exist" 
                    });
                }

                maxPeople = (int)result;
            }

            // Check if client is already registered for this trip
            var checkRegistrationQuery = @"
                SELECT COUNT(*) 
                FROM Client_Trip 
                WHERE IdClient = @ClientId AND IdTrip = @TripId";
            
            using (var checkRegCommand = new SqlCommand(checkRegistrationQuery, connection))
            {
                checkRegCommand.Parameters.AddWithValue("@ClientId", id);
                checkRegCommand.Parameters.AddWithValue("@TripId", tripId);
                
                var alreadyRegistered = (int)await checkRegCommand.ExecuteScalarAsync() > 0;
                if (alreadyRegistered)
                {
                    return Conflict(new ApiResponse 
                    { 
                        Success = false, 
                        Message = "Client is already registered for this trip" 
                    });
                }
            }

            // Check if maximum number of participants has been reached
            var checkCapacityQuery = @"
                SELECT COUNT(*) 
                FROM Client_Trip 
                WHERE IdTrip = @TripId";
            
            using (var checkCapacityCommand = new SqlCommand(checkCapacityQuery, connection))
            {
                checkCapacityCommand.Parameters.AddWithValue("@TripId", tripId);
                var currentParticipants = (int)await checkCapacityCommand.ExecuteScalarAsync();

                if (currentParticipants >= maxPeople)
                {
                    return BadRequest(new ApiResponse 
                    { 
                        Success = false, 
                        Message = $"Trip has reached maximum capacity ({maxPeople} participants)" 
                    });
                }
            }

            // Register client for trip
            var insertQuery = @"
                INSERT INTO Client_Trip (IdClient, IdTrip, RegisteredAt, PaymentDate)
                VALUES (@ClientId, @TripId, @RegisteredAt, NULL)";

            using var insertCommand = new SqlCommand(insertQuery, connection);
            insertCommand.Parameters.AddWithValue("@ClientId", id);
            insertCommand.Parameters.AddWithValue("@TripId", tripId);
            insertCommand.Parameters.AddWithValue("@RegisteredAt", DateTime.Now);

            await insertCommand.ExecuteNonQueryAsync();

            _logger.LogInformation("Client {ClientId} registered for trip {TripId}", id, tripId);

            return Ok(new ApiResponse 
            { 
                Success = true, 
                Message = $"Client successfully registered for trip" 
            });
        }
        catch (SqlException ex)
        {
            _logger.LogError(ex, "Database error while registering client {ClientId} for trip {TripId}", id, tripId);
            return StatusCode(500, new ApiResponse 
            { 
                Success = false, 
                Message = "Database error occurred" 
            });
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Unexpected error while registering client {ClientId} for trip {TripId}", id, tripId);
            return StatusCode(500, new ApiResponse 
            { 
                Success = false, 
                Message = "An unexpected error occurred" 
            });
        }
    }

    /// DELETE /api/clients/{id}/trips/{tripId}
    /// Removes a client's registration from a trip
    [HttpDelete("clients/{id}/trips/{tripId}")]
    public async Task<ActionResult> UnregisterClientFromTrip(int id, int tripId)
    {
        try
        {
            using var connection = new SqlConnection(_connectionString);
            await connection.OpenAsync();

            // Check if the registration exists
            var checkQuery = @"
                SELECT COUNT(*) 
                FROM Client_Trip 
                WHERE IdClient = @ClientId AND IdTrip = @TripId";

            using (var checkCommand = new SqlCommand(checkQuery, connection))
            {
                checkCommand.Parameters.AddWithValue("@ClientId", id);
                checkCommand.Parameters.AddWithValue("@TripId", tripId);
                
                var registrationExists = (int)await checkCommand.ExecuteScalarAsync() > 0;

                if (!registrationExists)
                {
                    return NotFound(new ApiResponse 
                    { 
                        Success = false, 
                        Message = $"Registration not found for client {id} and trip {tripId}" 
                    });
                }
            }

            // Delete the registration
            var deleteQuery = @"
                DELETE FROM Client_Trip 
                WHERE IdClient = @ClientId AND IdTrip = @TripId";

            using var deleteCommand = new SqlCommand(deleteQuery, connection);
            deleteCommand.Parameters.AddWithValue("@ClientId", id);
            deleteCommand.Parameters.AddWithValue("@TripId", tripId);

            var rowsAffected = await deleteCommand.ExecuteNonQueryAsync();

            _logger.LogInformation("Client {ClientId} unregistered from trip {TripId}", id, tripId);

            return Ok(new ApiResponse 
            { 
                Success = true, 
                Message = "Client successfully unregistered from trip" 
            });
        }
        catch (SqlException ex)
        {
            _logger.LogError(ex, "Database error while unregistering client {ClientId} from trip {TripId}", id, tripId);
            return StatusCode(500, new ApiResponse 
            { 
                Success = false, 
                Message = "Database error occurred" 
            });
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Unexpected error while unregistering client {ClientId} from trip {TripId}", id, tripId);
            return StatusCode(500, new ApiResponse 
            { 
                Success = false, 
                Message = "An unexpected error occurred" 
            });
        }
    }
}
