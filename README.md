## 0. Requirements

- .NET 9 SDK
- Docker (for SQL Server)
- `sqlcmd` (for database setup)
```bash
  brew install microsoft/mssql-release/mssql-tools
```

## 1. Setup

SQL Server container running with these exact settings:
```bash
docker run -e "ACCEPT_EULA=Y" \
  -e "MSSQL_SA_PASSWORD=VeryStrong!Passw0rd" \
  -p 1433:1433 \
  --name dev-sqlserver \
  -d mcr.microsoft.com/mssql/server:2022-latest
```

**Important:** The API expects:
- Port: `1433`
- User: `sa`
- Password: `VeryStrong!Passw0rd`

### 2. Setup Database

Run the setup script to create the database and tables:
```bash
chmod +x setup-db.sh
./setup-db.sh
```

### 3. Run the API
```bash
dotnet run
```

```
chmod +x test-api.sh  
./test-api.sh
```

api test enpoints:
```
curl -s http://localhost:5000/api/trips | jq '.'
curl -s -X POST http://localhost:5000/api/clients \
curl -s http://localhost:5000/api/clients/1/trips | jq '.'
  -H "Content-Type: application/json" \
  -d '{"firstName":"Maria","lastName":"Garcia","email":"maria@example.com","telephone":"999888777","pesel":"99988877766"}' | jq '.'
curl -s -X PUT http://localhost:5000/api/clients/1/trips/4 | jq '.'
curl -s http://localhost:5000/api/clients/1/trips | jq '.'
curl -s -X DELETE http://localhost:5000/api/clients/1/trips/4 | jq '.'
```



