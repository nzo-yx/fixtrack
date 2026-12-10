# FixTrack

## Development Status

**Status: Currently Under Development**

The features tested so far have passed their respective tests. However, the overall FixTrack system is not yet complete, as development and integration of the remaining components are still ongoing.

Further improvements, updates, and testing will be conducted as development progresses. The repository will be updated once the remaining development tasks have been completed and the system is finalized.

Please note that the current version represents an ongoing development build and not the final release.

### Community-Based Issue Reporting and Monitoring System

FixTrack is a web-based platform designed to help communities report, track, and monitor local infrastructure problems and public facility concerns. It aims to provide a centralized system for documenting community issues and improving coordination between citizens and responsible authorities.

## Project Overview

Community concerns such as damaged roads, clogged drainage systems, and damaged public facilities require proper reporting and monitoring. FixTrack aims to streamline this process through a digital platform where reported issues can be organized and monitored.

## Objectives

- Provide a centralized platform for community issue reporting.
- Organize reported infrastructure and public facility concerns.
- Support the monitoring and tracking of reported issues.
- Improve communication and coordination regarding community concerns.

## Technologies Used

- ASP.NET Core MVC
- C#
- Entity Framework Core
- Microsoft SQL Server / LocalDB
- HTML, CSS, and JavaScript
- Razor Views

## Project Structure

| Directory / File | Description |
|---|---|
| Controllers | Handles application requests and processes. |
| Data | Contains database-related configurations and context. |
| Migrations | Stores database schema migration files. |
| Models | Defines application data models. |
| Services | Contains application services and business logic. |
| ViewModels | Organizes data passed between controllers and views. |
| Views | Contains the application's user interface. |
| wwwroot | Stores static frontend resources. |
| Program.cs | Configures application startup and services. |
| appsettings.json | Contains application configuration settings. |

## Installation and Setup

### Prerequisites

- .NET SDK compatible with the project target framework
- Visual Studio or another compatible .NET IDE
- Microsoft SQL Server or SQL Server LocalDB

### Setup Instructions

1. Clone the repository:

   ```bash
   git clone YOUR_REPOSITORY_URL
   ```

2. Navigate to the project directory:

   ```bash
   cd FixTrack
   ```

3. Configure the database connection string in `appsettings.json`.

4. Apply database migrations:

   ```bash
   dotnet ef database update
   ```

5. Run the application:

   ```bash
   dotnet run
   ```

6. Open the local URL displayed in your terminal.

## Project Status

FixTrack is under development.

## License

This project is developed for academic purposes.
