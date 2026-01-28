#!/bin/bash

#section 1, the cleanup 
DB_NAME="TravelAgencyDB"
SERVER="localhost,1433"
USER="sa"
PASSWORD="VeryStrong!Passw0rd"

echo "Dropping all tables in database"

sqlcmd -S $SERVER -U $USER -P "$PASSWORD" -C -d $DB_NAME -Q "
-- Drop all foreign key constraints first
DECLARE @sql NVARCHAR(MAX) = N'';

SELECT @sql += 'ALTER TABLE ' + QUOTENAME(SCHEMA_NAME(schema_id)) + '.' + QUOTENAME(OBJECT_NAME(parent_object_id)) + 
               ' DROP CONSTRAINT ' + QUOTENAME(name) + ';'
FROM sys.foreign_keys;

EXEC sp_executesql @sql;

-- Now drop all tables
DECLARE @sql2 NVARCHAR(MAX) = N'';
SELECT @sql2 += 'DROP TABLE ' + QUOTENAME(SCHEMA_NAME(schema_id)) + '.' + QUOTENAME(name) + ';'
FROM sys.tables;
EXEC sp_executesql @sql2;

-- Drop all views (if any)
DECLARE @sql3 NVARCHAR(MAX) = N'';
SELECT @sql3 += 'DROP VIEW ' + QUOTENAME(SCHEMA_NAME(schema_id)) + '.' + QUOTENAME(name) + ';'
FROM sys.views;
EXEC sp_executesql @sql3;

-- Drop all stored procedures (if any)
DECLARE @sql4 NVARCHAR(MAX) = N'';
SELECT @sql4 += 'DROP PROCEDURE ' + QUOTENAME(SCHEMA_NAME(schema_id)) + '.' + QUOTENAME(name) + ';'
FROM sys.procedures;
EXEC sp_executesql @sql4;
"

if [ $? -ne 0 ]; then
    echo "Failed to clean database!"
    exit 1
fi

echo "All tables dropped "


#section 2
echo "Creating tables..."


sqlcmd -S localhost,1433 -U sa -P 'VeryStrong!Passw0rd' -C -d TravelAgencyDB -Q "
CREATE TABLE Country (
    IdCountry INT PRIMARY KEY IDENTITY(1,1),
    Name NVARCHAR(120) NOT NULL
);

CREATE TABLE Trip (
    IdTrip INT PRIMARY KEY IDENTITY(1,1),
    Name NVARCHAR(120) NOT NULL,
    Description NVARCHAR(220),
    DateFrom DATETIME NOT NULL,
    DateTo DATETIME NOT NULL,
    MaxPeople INT NOT NULL
);

CREATE TABLE Client (
    IdClient INT PRIMARY KEY IDENTITY(1,1),
    FirstName NVARCHAR(120) NOT NULL,
    LastName NVARCHAR(120) NOT NULL,
    Email NVARCHAR(120) NOT NULL,
    Telephone NVARCHAR(120) NOT NULL,
    Pesel NVARCHAR(120) NOT NULL
);

CREATE TABLE Country_Trip (
    IdCountry INT NOT NULL,
    IdTrip INT NOT NULL,
    PRIMARY KEY (IdCountry, IdTrip),
    FOREIGN KEY (IdCountry) REFERENCES Country(IdCountry),
    FOREIGN KEY (IdTrip) REFERENCES Trip(IdTrip)
);

CREATE TABLE Client_Trip (
    IdClient INT NOT NULL,
    IdTrip INT NOT NULL,
    RegisteredAt DATETIME NOT NULL,
    PaymentDate DATETIME NULL,
    PRIMARY KEY (IdClient, IdTrip),
    FOREIGN KEY (IdClient) REFERENCES Client(IdClient),
    FOREIGN KEY (IdTrip) REFERENCES Trip(IdTrip)
);

INSERT INTO Country (Name) VALUES
('Poland'),('Germany'),('France'),('Italy'),('Spain'),('Japan'),('USA');

INSERT INTO Trip (Name, Description, DateFrom, DateTo, MaxPeople) VALUES
('Warsaw City Tour', 'Explore the capital of Poland', '2025-03-01', '2025-03-05', 20),
('Berlin Adventure', 'Discover Berlin history', '2025-04-10', '2025-04-15', 15),
('Paris Romance', 'Experience the city of love', '2025-05-01', '2025-05-07', 25),
('Rome Ancient History', 'Walk through ancient Rome', '2025-06-15', '2025-06-22', 30),
('Barcelona Beach', 'Relax on Spanish beaches', '2025-07-01', '2025-07-10', 40),
('Tokyo Experience', 'Modern meets ancient', '2025-08-01', '2025-08-10', 15),
('New York City', 'The Big Apple', '2025-09-01', '2025-09-07', 25);

INSERT INTO Country_Trip (IdCountry, IdTrip) VALUES
(1,1),(2,2),(3,3),(4,4),(5,5),(6,6),(7,7);

INSERT INTO Client (FirstName, LastName, Email, Telephone, Pesel) VALUES
('Jan', 'Kowalski', 'jan.kowalski@example.com', '123456789', '12345678901'),
('Anna', 'Nowak', 'anna.nowak@example.com', '987654321', '98765432109'),
('Piotr', 'Wiśniewski', 'piotr.w@example.com', '555666777', '55566677788');

INSERT INTO Client_Trip (IdClient, IdTrip, RegisteredAt, PaymentDate) VALUES
(1,1,'2025-01-15','2025-01-20'),
(1,3,'2025-01-16',NULL),
(2,5,'2025-01-20','2025-01-22'),
(3,2,'2025-01-18',NULL);
"

if [ $? -eq 0 ]; then
    echo ""
    echo "Database setup complete!"
    echo "Test: curl http://localhost:5000/api/trips"
else
    echo ""
    echo "Something went wrong!"
fi