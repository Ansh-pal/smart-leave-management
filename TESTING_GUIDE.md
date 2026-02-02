# Quick Testing Guide - Manager Employee Visibility Fix

## ?? What Was Fixed
- **Before**: Manager only saw employees with matching ManagerId
- **After**: Manager sees ALL employees regardless of ManagerId
- **Bonus**: Handles inconsistent Role values (' Employee', 'employee', etc.)

## ? Quick Verification Steps

### Step 1: Login as Manager
```bash
POST http://localhost:5000/api/auth/login
Content-Type: application/json

{
  "email": "manager@example.com",
  "password": "Password123!"
}
```

**Expected Response:**
```json
{
  "token": "eyJhbGciOiJIUzI1NiIsInR5cCI6IkpXVCJ9...",
  "email": "manager@example.com",
  "role": "Manager"
}
```

### Step 2: Get All Employees
```bash
GET http://localhost:5000/api/manager/employees
Authorization: Bearer {token_from_step_1}
```

**Expected Response:**
```json
{
  "count": 3,
  "message": "Successfully retrieved 3 employee(s)",
  "employees": [
    {
      "id": 2,
      "email": "employee@example.com",
      "fullName": "Employee User",
      "role": "Employee",
      "managerId": 1,
      "createdAt": "2024-01-15T10:30:00Z"
    },
    {
      "id": 5,
      "email": "newemployee@example.com",
      "fullName": "New Employee",
      "role": "Employee",
      "managerId": 1,
      "createdAt": "2024-01-20T14:45:00Z"
    },
    {
      "id": 7,
      "email": "test@example.com",
      "fullName": "Test User",
      "role": "Employee",
      "managerId": null,
      "createdAt": "2024-01-22T09:15:00Z"
    }
  ]
}
```

### Step 3: Register a New Employee
```bash
POST http://localhost:5000/api/auth/register
Content-Type: application/json

{
  "email": "newhire@example.com",
  "password": "SecurePass123!",
  "fullName": "New Hire"
}
```

### Step 4: Verify New Employee Appears
```bash
GET http://localhost:5000/api/manager/employees
Authorization: Bearer {manager_token}
```

**Expected**: New employee should appear in the list with `managerId: 1`

## ?? What to Check

### ? Success Indicators
1. **Count Increased**: Employee count should include ALL employees
2. **ManagerId Visible**: Each employee shows their managerId (can be null)
3. **No Passwords**: Response should NOT contain passwordHash or password fields
4. **Consistent Format**: All employees have: id, email, fullName, role, managerId, createdAt

### ? Failure Indicators
1. **Empty List**: If no employees are returned, check database for Role inconsistencies
2. **Missing Employees**: If count is lower than expected, verify Role values in database
3. **Password Leak**: If response contains passwordHash, DO NOT deploy

## ?? Advanced Testing

### Test with Inconsistent Role Data
```sql
-- Create test employee with space in role
INSERT INTO Users (Email, PasswordHash, FullName, Role, ManagerId, CreatedAt)
VALUES ('spacetest@example.com', '$2a$11$...', 'Space Test', ' Employee', NULL, GETDATE());

-- Create test employee with lowercase role
INSERT INTO Users (Email, PasswordHash, FullName, Role, ManagerId, CreatedAt)
VALUES ('lowertest@example.com', '$2a$11$...', 'Lower Test', 'employee', 2, GETDATE());
```

**Then verify both appear in GET /api/manager/employees**

## ?? Postman Collection

### Create Collection: "Manager Employee Visibility Test"

**Collection Variables:**
- `baseUrl`: `http://localhost:5000`
- `managerToken`: (set after login)

**Requests:**

1. **Login as Manager**
   - Method: POST
   - URL: `{{baseUrl}}/api/auth/login`
   - Body:
     ```json
     {
       "email": "manager@example.com",
       "password": "Password123!"
     }
     ```
   - Tests Script:
     ```javascript
     pm.test("Login successful", function () {
         pm.response.to.have.status(200);
         var jsonData = pm.response.json();
         pm.collectionVariables.set("managerToken", jsonData.token);
     });
     ```

2. **Get All Employees**
   - Method: GET
   - URL: `{{baseUrl}}/api/manager/employees`
   - Headers: `Authorization: Bearer {{managerToken}}`
   - Tests Script:
     ```javascript
     pm.test("Status is 200", function () {
         pm.response.to.have.status(200);
     });
     
     pm.test("Response has employees array", function () {
         var jsonData = pm.response.json();
         pm.expect(jsonData).to.have.property('employees');
         pm.expect(jsonData.employees).to.be.an('array');
     });
     
     pm.test("No password fields in response", function () {
         var jsonData = pm.response.json();
         var responseStr = JSON.stringify(jsonData).toLowerCase();
         pm.expect(responseStr).to.not.include('password');
         pm.expect(responseStr).to.not.include('passwordhash');
     });
     
     pm.test("All employees have required fields", function () {
         var jsonData = pm.response.json();
         jsonData.employees.forEach(function(employee) {
             pm.expect(employee).to.have.property('id');
             pm.expect(employee).to.have.property('email');
             pm.expect(employee).to.have.property('role');
             pm.expect(employee).to.have.property('managerId');
             pm.expect(employee).to.have.property('createdAt');
         });
     });
     ```

3. **Register New Employee**
   - Method: POST
   - URL: `{{baseUrl}}/api/auth/register`
   - Body:
     ```json
     {
       "email": "test{{$randomInt}}@example.com",
       "password": "Test123!@#",
       "fullName": "Test Employee"
     }
     ```

4. **Verify New Employee Appears**
   - Method: GET
   - URL: `{{baseUrl}}/api/manager/employees`
   - Headers: `Authorization: Bearer {{managerToken}}`
   - Tests Script:
     ```javascript
     pm.test("Employee count increased", function () {
         var jsonData = pm.response.json();
         pm.expect(jsonData.count).to.be.above(0);
     });
     ```

## ?? Troubleshooting

### Issue: "No employees found in the system"
**Possible Causes:**
1. No users with Role = "Employee" exist
2. All Role values have typos beyond normalization ('Employe', 'Staff', etc.)

**Solution:**
```sql
-- Check what role values exist
SELECT DISTINCT Role FROM Users;

-- Create a test employee if none exist
INSERT INTO Users (Email, PasswordHash, FullName, Role, ManagerId, CreatedAt)
VALUES ('test@example.com', '$2a$11$...hash...', 'Test', 'Employee', 1, GETDATE());
```

### Issue: Some employees missing from list
**Possible Cause:** Role value is completely different

**Solution:**
```sql
-- Find users who should be employees
SELECT Id, Email, Role FROM Users WHERE Email LIKE '%employee%';

-- Update their role
UPDATE Users SET Role = 'Employee' WHERE Email = 'specific@example.com';
```

### Issue: Seeing passwordHash in response
**Severity:** ?? CRITICAL SECURITY ISSUE

**Solution:**
1. DO NOT deploy to production
2. Check EmployeeDto does NOT have PasswordHash property
3. Verify ManagerService.GetAllEmployeesAsync() uses .Select() projection
4. Rebuild and test again

## ?? Performance Check

### Expected Query (EF Core logs)
```sql
SELECT [u].[Id], [u].[Email], [u].[FullName], [u].[Role], [u].[ManagerId], [u].[CreatedAt]
FROM [Users] AS [u]
WHERE LOWER(RTRIM(LTRIM([u].[Role]))) = N'employee'
ORDER BY [u].[FullName]
```

### Enable SQL Logging (appsettings.json)
```json
{
  "Logging": {
    "LogLevel": {
      "Default": "Information",
      "Microsoft.EntityFrameworkCore.Database.Command": "Information"
    }
  }
}
```

Then check console output for SQL queries when calling the endpoint.

## ? Success Criteria

- ? Build successful (no compilation errors)
- ? All employees returned regardless of ManagerId
- ? No password data in response
- ? ManagerId field present in response
- ? Handles ' Employee', 'employee' variations
- ? New employee registrations automatically appear
- ? Response includes count and message
- ? Proper authorization (Manager role required)

## ?? Expected Results

**Before Fix:**
- Returned only employees with `ManagerId = 1`
- Missed employees with `ManagerId = NULL` or other values
- Failed on inconsistent Role values

**After Fix:**
- Returns ALL employees in the system
- Includes employees with any ManagerId value (1, 2, NULL, etc.)
- Handles Role variations automatically
- Shows which manager each employee is assigned to

## ?? Support

If issues persist:
1. Check console logs for `[ManagerController]` and `[ManagerService]` messages
2. Run diagnostic endpoint: `GET /api/manager/debug/all-users-roles`
3. Review database with provided SQL scripts in `Scripts/CleanupEmployeeRoleData.sql`
4. Verify build output shows no warnings

---

**Last Updated:** 2024
**Related Files:** 
- MANAGER_ALL_EMPLOYEES_FIX_SUMMARY.md (detailed documentation)
- Scripts/CleanupEmployeeRoleData.sql (optional database cleanup)
