# Cozy Comfort – Order Management System

A service-oriented web application for Cozy Comfort, a blanket company whose sellers, distributors and manufacturer coordinate orders through one system instead of email, phone calls and spreadsheets. The system provides a REST API and a role-based web client.

## User Roles
- Seller: browse products, place and track orders
- Distributor: manage inventory, handle seller orders, reorder from the manufacturer
- Manufacturer: manage products, production capacity and production orders

## Features
- Registration and login with role-based access (ASP.NET Core Identity, JWT)
- Product management
- Inventory management with low-stock alerts
- Order placement and tracking across sellers, distributors and the manufacturer
- Role-specific dashboards
- Swagger UI for API testing

## Tech Stack
ASP.NET Core Web API, Entity Framework Core (migrations), SQL Server (LocalDB), JWT, HTML, CSS, JavaScript

## Project Structure
- `CozyComfortAPI/`: Web API (Controllers, Services, Models, Data, Migrations)
- `FrontendUI/`: web client pages for sellers, distributors and the manufacturer

## Screenshots
| Home | Role Selection |
|---|---|
| <img src="screenshots/home.png" width="400"> | <img src="screenshots/role-select.png" width="400"> |

| Seller Dashboard | Distributor Dashboard |
|---|---|
| <img src="screenshots/seller-dashboard.png" width="400"> | <img src="screenshots/distributor-dashboard.png" width="400"> |

## How to Run
1. Install Visual Studio (ASP.NET workload) and SQL Server LocalDB
2. Open `CozyComfortAPI.sln`
3. Set your own JWT secret in `appsettings.Development.json`
4. Create the database: `dotnet ef database update` (run inside `CozyComfortAPI/`)
5. Run the API, then open the pages in `FrontendUI/`
6. Make sure the API address used in the frontend scripts matches the address the API runs on

## About
Developed as an HND Computing & Software Engineering assignment (Service-Oriented Computing module) at ICBT Campus, Cardiff Metropolitan University.
