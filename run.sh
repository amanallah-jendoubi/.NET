#!/usr/bin/env bash
set -euo pipefail
cd "$(dirname "$0")"

# Charge .env dans l'environnement du script
set -a
source .env
set +a

# Construit la chaîne de connexion à partir du même mot de passe
export ConnectionStrings__DefaultConnection="Server=localhost,1433;Database=${MSSQL_DB:-TestDatabaseConnection};User Id=sa;Password=${MSSQL_SA_PASSWORD};TrustServerCertificate=True"
export ConnectionStrings__RentalConnection="Server=localhost,1433;Database=${MSSQL_RENTAL_DB:-CinemaRental};User Id=sa;Password=${MSSQL_SA_PASSWORD};TrustServerCertificate=True"
export ConnectionStrings__IdentityConnection="Server=localhost,1433;Database=${MSSQL_IDENTITY_DB:-CinemaIdentity};User Id=sa;Password=${MSSQL_SA_PASSWORD};TrustServerCertificate=True"
export ConnectionStrings__Mongo="mongodb://${MONGO_USER}:${MONGO_PASSWORD}@localhost:27017/?authSource=admin"
export Mongo__Database="CinemaReviews"

# Exécute la commande passée en argument : ./run.sh dotnet run
exec "$@"