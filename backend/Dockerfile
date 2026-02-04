# # Stage 1: Build the application
# FROM mcr.microsoft.com/dotnet/sdk:9.0 AS build
# WORKDIR /src

# # Copy the solution file and project files.
# # This allows for caching of the restore step.
# COPY ["PCF.sln", "."]
# COPY ["PCF.API/PCF.API.csproj", "PCF.API/"]

# # Restore dependencies for the solution
# RUN dotnet restore "PCF.sln"

# # Copy the rest of the source code
# COPY . .

# # Publish the application
# WORKDIR "/src/PCF.API"
# RUN dotnet publish "PCF.API.csproj" -c Release -o /app/publish

# # Stage 2: Create the runtime image
# FROM mcr.microsoft.com/dotnet/aspnet:9.0 AS runtime
# WORKDIR /app

# # Copy the published application from the build stage
# COPY --from=build /app/publish .

# # Set the entry point for the container
# ENTRYPOINT ["dotnet", "PCF.API.dll"]

# Stage 1: Build the application
FROM mcr.microsoft.com/dotnet/sdk:9.0 AS build
WORKDIR /src

COPY ["PCF.sln", "."]
COPY ["PCF.API/PCF.API.csproj", "PCF.API/"]

RUN dotnet restore "PCF.sln"

COPY . .

WORKDIR "/src/PCF.API"
RUN dotnet publish "PCF.API.csproj" -c Release -o /app/publish /p:UseAppHost=false


# Stage 2: Create the runtime image
FROM mcr.microsoft.com/dotnet/aspnet:9.0 AS runtime
WORKDIR /app

# ✅ Install native dependencies needed by OpenCV (OpenCvSharp)
RUN apt-get update && apt-get install -y --no-install-recommends \
    libglib2.0-0 \
    libsm6 \
    libxext6 \
    libxrender1 \
    libstdc++6 \
    libgcc-s1 \
    && rm -rf /var/lib/apt/lists/*

RUN apt-get update && apt-get install -y --no-install-recommends \
    libfontconfig1 \
    libfreetype6 \
 && rm -rf /var/lib/apt/lists/*

# (Optional but recommended) If you ever hit libGL errors, uncomment:
# RUN apt-get update && apt-get install -y --no-install-recommends libgl1 && rm -rf /var/lib/apt/lists/*

COPY --from=build /app/publish .

ENTRYPOINT ["dotnet", "PCF.API.dll"]
