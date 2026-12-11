# CoffeeNChill – Cloud Development (Part 3 / POE)

## Live Production Deployment
* **Production Gateway Swagger UI:** `https://YOUR-LIVE-URL-HERE/swagger`](http://20.87.208.98:5000/swagger/index.html
* **Docker Hub Repository:** [`https://hub.docker.com/r/YOUR-DOCKERHUB-USERNAME/coffeenchill-gateway`](https://hub.docker.com/r/guzman70/coffeenchill-gateway)
* **Video Demonstration (YouTube):** https://youtu.be/YOUR-VIDEO-ID`](https://youtu.be/8blugNcKy8c
* **Github:**

---

## Project Overview
CoffeeNChill is a cloud-based coffee shop management system developed for the **CLDV6212 Cloud Development** module. It provides a unified RESTful API for managing coffee shop menu items, operational staff documents, and an asynchronous order-processing queue workflow.

In **Part 3**, access to all CoffeeNChill backend services is consolidated behind an **ASP.NET Core Web API Gateway (.NET 10)** secured with **JWT Bearer Token authentication** and **Role-Based Access Control (RBAC)**, persisting hashed user credentials in **Azure Table Storage** and deploying the containerized stack to a live public host.

---

## Technologies Used
* **Backend & Gateway:** C#, .NET 10, ASP.NET Core Web API, Azure Functions v4 (Isolated Worker)
* **Cloud Storage & Emulation:** Azure Table Storage (`MenuItems`, `Orders`, `Users`), Azure Blob Storage (`staff-docs`), Azure Storage Queues (`order-processing-queue`), Azurite
* **Security & Documentation:** JWT Bearer Authentication, BCrypt Password Hashing, Swashbuckle (Swagger / OpenAPI with XML comments)
* **DevOps & Testing:** Docker, Docker Hub, Docker Compose, GitHub Actions CI/CD, Postman

---

## System Architecture & Unified Gateway Workflow
Client applications (Swagger UI, Postman, web/mobile portals) communicate exclusively with the **ASP.NET Core Web API Gateway**, which enforces authentication and authorization before routing requests to storage services and background Azure Functions:

* **Public Access (`[AllowAnonymous]`):** Customers can register, log in, view the menu, and submit orders to the queue without a token.
* **Staff & Admin Access (`[Authorize(Roles = "Admin,Staff")]`):** Authenticated baristas and managers holding a valid JWT Bearer token can create/update/delete menu items, upload/list/download staff documents, and update order statuses.

### User Profiles Schema (`Users` Azure Table)
| Property | Type | Description |
| :--- | :--- | :--- |
| `PartitionKey` | `string` | User role (`"Admin"`, `"Staff"`, or `"Customer"`) |
| `RowKey` | `string` | User email address (e.g., `barista@coffeenchill.ac.za`) |
| `PasswordHash` | `string` | BCrypt-hashed user password |
| `FullName` | `string` | User's full display name |
| `CreatedDate` | `DateTime` | UTC account creation timestamp |

---

## API Endpoints & RBAC Policies

### Authentication (`/api/auth`)
* `POST /api/auth/register` (`[AllowAnonymous]`) — Hashes the password with BCrypt and stores the user entity in the `Users` table.
* `POST /api/auth/login` (`[AllowAnonymous]`) — Verifies credentials and returns a signed JWT containing `ClaimTypes.Name`, `ClaimTypes.Email`, and `ClaimTypes.Role`.

### Menu Management (`/api/menu`)
* `GET /api/menu` & `GET /api/menu/category/{category}` (`[AllowAnonymous]`) — Retrieves all menu items or filters by category (`PartitionKey`).
* `POST /api/menu` (`[Authorize(Roles = "Admin,Staff")]`) — Creates a new menu item (validates against negative pricing).
* `PUT /api/menu/{category}/{id}` (`[Authorize(Roles = "Admin,Staff")]`) — Updates item price or availability.
* `DELETE /api/menu/{category}/{id}` (`[Authorize(Roles = "Admin,Staff")]`) — Deletes a menu item.

### Staff Documents (`/api/documents` — Azure Blob Storage `staff-docs`)
* `POST /api/documents/upload` (`[Authorize(Roles = "Admin,Staff")]`) — Streams multipart/form-data file uploads to the `staff-docs` blob container.
* `GET /api/documents` (`[Authorize(Roles = "Admin,Staff")]`) — Lists stored operational documents with file name, size, and last modified timestamp.
* `GET /api/documents/download/{fileName}` (`[Authorize(Roles = "Admin,Staff")]`) — Streams the requested file back to the client.

### Order Queue (`/api/orders`)
* `POST /api/orders/queue` (`[AllowAnonymous]`) — Enqueues customer orders into `order-processing-queue`.
* `PUT /api/orders/status` (`[Authorize(Roles = "Admin,Staff")]`) — Updates order lifecycle status (`Received` → `Preparing` → `Ready` → `Collected`).

---

## Local Setup & Containerized Deployment

### 1. Clone the Repository
```bash
git clone [https://github.com/YOUR-USERNAME/YOUR-REPO-NAME.git](https://github.com/YOUR-USERNAME/YOUR-REPO-NAME.git)
cd YOUR-REPO-NAME
