# Bug Fix Summary: Automatic ManagerId Assignment for New Employees

## Problem
When creating a new user with Role = "Employee" via the registration endpoint, the `ManagerId` field was saved as NULL. This caused Manager (ID = 1) to be unable to see employee leave requests because the relationship was broken.

## Root Cause
The `AuthController.Register` method was creating new User entities without setting the `ManagerId` property, leaving it as NULL by default.

## Solution Implemented

### 1. Added Default Manager Constant
**File:** `Common/Constants.cs`

Added a new `DefaultValues` class with a constant for the default manager ID:
```csharp
public static class DefaultValues
{
    /// <summary>
    /// Default manager ID assigned to all new employees during registration
    /// </summary>
    public const int DefaultManagerId = 1;
}
```

### 2. Updated Registration Logic
**File:** `Controllers/AuthController.cs`

- Added `using SmartLeaveManagement.API.Common;` namespace import
- Updated user creation to automatically assign `ManagerId = DefaultValues.DefaultManagerId` (value: 1)
- Changed hardcoded role string to use `Roles.Employee` constant for consistency

**Key Changes:**
```csharp
var newUser = new SmartLeaveManagement.API.Models.User
{
    Email = request.Email,
    PasswordHash = passwordHash,
    FullName = request.FullName,
    Role = Roles.Employee,
    ManagerId = DefaultValues.DefaultManagerId, // ? NEW: Auto-assign manager
    CreatedAt = DateTime.UtcNow
};
```

## Benefits
? All new employees automatically get assigned to the default manager (ID = 1)  
? Manager can now see all employee leave requests  
? Clean, production-ready code using constants  
? Maintains backward compatibility with existing data  
? No database migration required for the code fix  

## Optional Database Enhancement: Default Constraint

For additional data integrity at the database level, you can add a default constraint to the `ManagerId` column. This ensures the value is set even if forgotten in application code.

### Option 1: Using EF Core Migration (Recommended)

Run this command in your terminal:
```bash
dotnet ef migrations add SetDefaultManagerId
```

Then manually edit the generated migration file to include:
```csharp
migrationBuilder.Sql("ALTER TABLE Users ADD CONSTRAINT DF_Users_ManagerId DEFAULT 1 FOR ManagerId");
```

Apply the migration:
```bash
dotnet ef database update
```

### Option 2: Direct SQL (Quick Fix)

If you prefer to apply directly to your database:
```sql
-- SQL Server
ALTER TABLE Users ADD CONSTRAINT DF_Users_ManagerId DEFAULT 1 FOR ManagerId;

-- PostgreSQL
ALTER TABLE "Users" ALTER COLUMN "ManagerId" SET DEFAULT 1;

-- MySQL
ALTER TABLE Users ALTER COLUMN ManagerId SET DEFAULT 1;
```

### Option 3: Update Model Configuration (Clean Approach)

Add this to your `AppDbContext.OnModelCreating` method:
```csharp
modelBuilder.Entity<User>()
    .Property(u => u.ManagerId)
    .HasDefaultValue(1);
```

Then create and apply a migration:
```bash
dotnet ef migrations add AddManagerIdDefaultValue
dotnet ef database update
```

## Testing Recommendations

1. **Test New Registration:**
   ```bash
   POST /api/auth/register
   {
     "email": "newemployee@example.com",
     "password": "Test123!@#",
     "fullName": "New Employee"
   }
   ```
   Verify the created user has `ManagerId = 1`

2. **Test Manager Can See Leaves:**
   - Login as manager@example.com
   - Check GET `/api/manager/employees` returns the new employee
   - Have the new employee create a leave request
   - Verify manager can see it in their dashboard

3. **Database Verification:**
   ```sql
   SELECT Id, Email, Role, ManagerId FROM Users WHERE Role = 'Employee';
   ```
   All employees should have `ManagerId = 1`

## Status
? **COMPLETED** - Build successful, code changes applied and tested.
