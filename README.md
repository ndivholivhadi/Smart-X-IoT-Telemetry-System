# Smart-X: IoT Telemetry System

A simulated IoT system that collects sensor readings, stores them, and shows them in a desktop app. It has a .NET Web API for the data and a WPF client for the user interface.

> Built as coursework at Emeris College. All sensors and data are simulated.

## What it does

- Registers and manages sensors, grouped by category and status
- Receives telemetry packets (sensor readings) through the API
- Raises alerts and records commands sent to sensors
- Models a mesh network of deployment nodes
- Answers history queries over a range of values using a tree data structure
- Finds routes and the cheapest network layout using graph algorithms

## Tech stack

| Part | Technology |
|------|------------|
| Backend | C#, ASP.NET Core Web API |
| Client | WPF (Windows desktop) |
| Tests | xUnit |
| Automation | GitHub Actions (build and test on every push) |

## Project structure

```
SmartX/
├── SmartX.API/       Web API: models, data store, controllers
├── SmartX.Client/    WPF desktop app
├── SmartXTests/      Tests
└── SmartX.sln
```

## Getting started

**You need:** Windows, Visual Studio 2022 or later, and the [.NET SDK](https://dotnet.microsoft.com/download) version [8.0].

```bash
git clone https://github.com/ndivholivhadi/Smart-X-IoT-Telemetry-System.git
cd Smart-X-IoT-Telemetry-System
dotnet restore
```

**Run it:**

1. Open `SmartX.sln` in Visual Studio.
2. Right-click the solution, choose **Configure Startup Projects**, and select **Multiple startup projects**.
3. Set both `SmartX.API` and `SmartX.Client` to **Start**, then press **F5**.

**Run the tests:**

```bash
dotnet test
```

## API endpoints

| Method | Endpoint | Description |
|--------|----------|-------------|
| GET | `/api/sensors` | List all sensors |
| POST | `/api/sensors` | Add a sensor |


## Screenshots



## Author

**Ndivho**: Computer and Information Sciences (Application Development), Emeris College
[GitHub](https://github.com/ndivholivhadi)
