# 📋 Smart Leave Management System

A production-grade, enterprise-level full-stack Leave Management System 
built with ASP.NET Core Web API and Angular — featuring dual-role access, 
JWT authentication, and RBAC-enforced endpoints.

---

## 🚀 Features

### 👨‍💼 Employee Panel
- Apply for leave with type, dates, and reason
- Track leave status in real-time (Submitted → Approved/Rejected/Cancelled)
- View complete leave history with audit trail

### 🧑‍💼 Manager Panel
- View and manage all employee leave requests
- Approve or reject with role-enforced access
- Role-based dashboard with filtered data views

### ⚙️ Core Functionalities
- 12+ JWT-authenticated, RBAC-enforced REST API endpoints
- Zero unauthorized cross-role data access (verified in integration testing)
- 5+ leave-state transitions with full audit history
- Optimized relational data models via Entity Framework Core

---

## 🛠️ Tech Stack

**Frontend:**
- Angular
- TypeScript
- HTML5, CSS3

**Backend:**
- ASP.NET Core Web API
- C#
- JWT Authentication
- RBAC (Role-Based Access Control)

**Database:**
- SQL Server
- Entity Framework Core

**Tools:**
- Postman (API testing)
- Swagger UI
- Git & GitHub

## 📂 Project Structure

```
smart-leave-management/
│── LeaveManagement.API/      # ASP.NET Core Web API
│   │── Controllers/          # API endpoints
│   │── Models/               # Entity models
│   │── DTOs/                 # Data Transfer Objects
│   │── Services/             # Business logic
│   │── Middleware/           # Auth & error handling
│── LeaveManagement.UI/       # Angular frontend
│   │── src/app/
│   │   │── employee/         # Employee module
│   │   │── manager/          # Manager module
│   │   │── auth/             # Login & guards
```

---

## ⚡ Setup Instructions

### 1. Clone the Repository
```bash
git clone https://github.com/Ansh-pal/smart-leave-management.git
```

### 2. Backend Setup
```bash
cd LeaveManagement.API
# Update connection string in appsettings.json
dotnet ef database update
dotnet run
```

### 3. Frontend Setup
```bash
cd LeaveManagement.UI
npm install
ng serve
```

---

## 🔑 Key Highlights

- ✔ Enterprise-grade RBAC — zero unauthorized cross-role access in testing
- ✔ 12+ secure REST API endpoints with JWT auth
- ✔ Full leave lifecycle management with audit-ready history
- ✔ Clean Angular UI with role-based dashboards
- ✔ Optimized SQL Server schema via Entity Framework Core

---

## 🎯 Future Enhancements

- 📧 Email notifications for leave status updates
- 📊 HR analytics dashboard
- 📅 Calendar view for leave tracking
- ☁️ Azure deployment

---

## 📬 Contact

👤 **Ansh Pal**  
🔗 [LinkedIn](https://www.linkedin.com/in/anshpal-ap)  
💻 [GitHub](https://github.com/Ansh-pal)  
📧 pansh2004@gmail.com

---

⭐ If you found this useful, give it a star!
```
