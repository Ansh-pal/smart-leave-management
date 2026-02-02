-- =====================================================================
-- Employee Visibility Fix - Data Cleanup Scripts
-- =====================================================================
-- Optional scripts to normalize Role values in the database.
-- The application code now handles variations automatically,
-- but you may want to clean the data for consistency.
-- =====================================================================

-- =====================================================================
-- 1. DIAGNOSTIC: Check for inconsistent Role values
-- =====================================================================

-- Check all unique Role values in database
SELECT 
    Role,
    COUNT(*) AS UserCount,
    CASE 
        WHEN Role = 'Employee' THEN '? Correct'
        WHEN Role = 'Manager' THEN '? Correct'
        WHEN LTRIM(RTRIM(Role)) IN ('Employee', 'Manager') THEN '?? Has whitespace'
        WHEN LOWER(Role) IN ('employee', 'manager') THEN '?? Wrong case'
        ELSE '? Invalid value'
    END AS Status
FROM Users
GROUP BY Role
ORDER BY Role;

-- Show employees with role variations
SELECT 
    Id,
    Email,
    FullName,
    '[' + Role + ']' AS RoleWithBrackets,  -- Shows whitespace
    LEN(Role) AS RoleLength,
    ManagerId,
    CASE 
        WHEN Role = 'Employee' THEN '? Exact Match'
        WHEN LTRIM(RTRIM(Role)) = 'Employee' THEN '?? Has Spaces'
        WHEN LOWER(Role) = 'employee' THEN '?? Case Issue'
        ELSE '? Other Issue'
    END AS RoleStatus
FROM Users
WHERE LOWER(LTRIM(RTRIM(Role))) = 'employee'
ORDER BY Role, Email;

-- =====================================================================
-- 2. CLEANUP: Normalize Employee roles (SQL Server / Azure SQL)
-- =====================================================================

-- Preview what will be changed
SELECT 
    Id,
    Email,
    '[' + Role + ']' AS CurrentRole,
    'Employee' AS NewRole,
    CASE 
        WHEN Role = 'Employee' THEN 'No change needed'
        ELSE 'Will be updated'
    END AS Action
FROM Users
WHERE LOWER(LTRIM(RTRIM(Role))) = 'employee'
  AND Role != 'Employee';

-- Execute the update (run after reviewing preview)
UPDATE Users
SET Role = 'Employee'
WHERE LOWER(LTRIM(RTRIM(Role))) = 'employee'
  AND Role != 'Employee';

PRINT CONCAT('Updated ', @@ROWCOUNT, ' employee records');

-- =====================================================================
-- 3. CLEANUP: Normalize Manager roles (SQL Server / Azure SQL)
-- =====================================================================

-- Preview what will be changed
SELECT 
    Id,
    Email,
    '[' + Role + ']' AS CurrentRole,
    'Manager' AS NewRole,
    CASE 
        WHEN Role = 'Manager' THEN 'No change needed'
        ELSE 'Will be updated'
    END AS Action
FROM Users
WHERE LOWER(LTRIM(RTRIM(Role))) = 'manager'
  AND Role != 'Manager';

-- Execute the update (run after reviewing preview)
UPDATE Users
SET Role = 'Manager'
WHERE LOWER(LTRIM(RTRIM(Role))) = 'manager'
  AND Role != 'Manager';

PRINT CONCAT('Updated ', @@ROWCOUNT, ' manager records');

-- =====================================================================
-- 4. VERIFICATION: Confirm all roles are normalized
-- =====================================================================

SELECT 
    Role,
    COUNT(*) AS UserCount
FROM Users
GROUP BY Role
ORDER BY Role;

-- Expected output:
-- Role         | UserCount
-- -------------|----------
-- Employee     | X
-- Manager      | Y

-- =====================================================================
-- 5. DIAGNOSTIC: Check ManagerId assignments
-- =====================================================================

-- Show employee manager assignments
SELECT 
    u.Id,
    u.Email,
    u.Role,
    u.ManagerId,
    m.Email AS ManagerEmail,
    m.FullName AS ManagerName,
    CASE 
        WHEN u.ManagerId IS NULL THEN '?? No Manager Assigned'
        WHEN m.Id IS NULL THEN '? Invalid ManagerId (manager not found)'
        WHEN m.Role != 'Manager' THEN '? ManagerId points to non-manager'
        ELSE '? Valid Assignment'
    END AS AssignmentStatus
FROM Users u
LEFT JOIN Users m ON u.ManagerId = m.Id
WHERE LOWER(LTRIM(RTRIM(u.Role))) = 'employee'
ORDER BY AssignmentStatus, u.Email;

-- =====================================================================
-- 6. CLEANUP: Fix NULL ManagerId values (if desired)
-- =====================================================================
-- NOTE: This is optional. The application now shows all employees
-- regardless of ManagerId value.

-- Preview employees with NULL ManagerId
SELECT 
    Id,
    Email,
    FullName,
    Role,
    ManagerId,
    'Will set ManagerId = 1' AS Action
FROM Users
WHERE LOWER(LTRIM(RTRIM(Role))) = 'employee'
  AND ManagerId IS NULL;

-- Execute the update (run after reviewing preview)
-- This assigns all unassigned employees to manager ID 1
UPDATE Users
SET ManagerId = 1
WHERE LOWER(LTRIM(RTRIM(Role))) = 'employee'
  AND ManagerId IS NULL;

PRINT CONCAT('Updated ', @@ROWCOUNT, ' employees to have ManagerId = 1');

-- =====================================================================
-- 7. FINAL VERIFICATION: All employees visible to manager
-- =====================================================================

-- This query simulates what the API returns
SELECT 
    Id,
    Email,
    FullName,
    Role,
    ManagerId,
    CreatedAt
FROM Users
WHERE LOWER(LTRIM(RTRIM(Role))) = 'employee'
ORDER BY FullName;

PRINT CONCAT('Total employees visible to manager: ', @@ROWCOUNT);

-- =====================================================================
-- PostgreSQL Equivalent Scripts
-- =====================================================================
/*
-- For PostgreSQL, use these instead:

-- Normalize Employee roles
UPDATE "Users"
SET "Role" = 'Employee'
WHERE LOWER(TRIM("Role")) = 'employee'
  AND "Role" != 'Employee';

-- Normalize Manager roles
UPDATE "Users"
SET "Role" = 'Manager'
WHERE LOWER(TRIM("Role")) = 'manager'
  AND "Role" != 'Manager';

-- Fix NULL ManagerId
UPDATE "Users"
SET "ManagerId" = 1
WHERE LOWER(TRIM("Role")) = 'employee'
  AND "ManagerId" IS NULL;

-- Verification
SELECT 
    "Id",
    "Email",
    "FullName",
    "Role",
    "ManagerId",
    "CreatedAt"
FROM "Users"
WHERE LOWER(TRIM("Role")) = 'employee'
ORDER BY "FullName";
*/

-- =====================================================================
-- MySQL Equivalent Scripts
-- =====================================================================
/*
-- For MySQL, use these instead:

-- Normalize Employee roles
UPDATE Users
SET Role = 'Employee'
WHERE LOWER(TRIM(Role)) = 'employee'
  AND Role != 'Employee';

-- Normalize Manager roles
UPDATE Users
SET Role = 'Manager'
WHERE LOWER(TRIM(Role)) = 'manager'
  AND Role != 'Manager';

-- Fix NULL ManagerId
UPDATE Users
SET ManagerId = 1
WHERE LOWER(TRIM(Role)) = 'employee'
  AND ManagerId IS NULL;

-- Verification
SELECT 
    Id,
    Email,
    FullName,
    Role,
    ManagerId,
    CreatedAt
FROM Users
WHERE LOWER(TRIM(Role)) = 'employee'
ORDER BY FullName;
*/

-- =====================================================================
-- END OF SCRIPT
-- =====================================================================
