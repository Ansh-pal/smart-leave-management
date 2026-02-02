using SmartLeaveManagement.API.Models;
using Microsoft.EntityFrameworkCore;
using BCrypt.Net;

namespace SmartLeaveManagement.API.Data
{
    public static class SeedData
    {
        // Logging helper - uses Console for visibility in all environments
        private static class Logger
        {
            private static readonly string Prefix = "[SeedData]";

            public static void Info(string message) => 
                Console.WriteLine($"{Prefix} ??  {message}");

            public static void Success(string message) => 
                Console.WriteLine($"{Prefix} ? {message}");

            public static void Warning(string message) => 
                Console.WriteLine($"{Prefix} ??  {message}");

            public static void Error(string message) => 
                Console.WriteLine($"{Prefix} ? {message}");

            public static void Debug(string message) => 
                System.Diagnostics.Debug.WriteLine($"{Prefix} ?? {message}");
        }

        private static bool IsBcryptHash(string? hash)
        {
            if (string.IsNullOrWhiteSpace(hash)) return false;
            return (hash.StartsWith("$2a$") || hash.StartsWith("$2b$") || hash.StartsWith("$2y$")) && hash.Length >= 60;
        }

        public static async Task EnsureSeedAsync(AppDbContext db)
        {
            try
            {
                Logger.Info("Starting database seeding...");

                // Run pending migrations safely
                await db.Database.MigrateAsync();
                Logger.Info("Database migrations completed successfully.");

                const string defaultPassword = "Password123!";

                // Seed manager user (must exist before employee can be linked)
                Logger.Info("Seeding default users...");
                await SeedDefaultUserAsync(db, "manager@example.com", "Manager User", "Manager", defaultPassword);

                // Seed employee user and link to manager
                await SeedEmployeeUserAsync(db, defaultPassword);

                Logger.Success("Database seeding completed successfully!");
            }
            catch (Exception ex)
            {
                Logger.Error($"Critical error during seeding: {ex.Message}");
                Logger.Debug($"Stack trace: {ex.StackTrace}");
                throw;
            }
        }

        /// <summary>
        /// Seeds a default user (manager) if it doesn't already exist by email.
        /// Safe to run multiple times - won't create duplicates.
        /// </summary>
        private static async Task SeedDefaultUserAsync(
            AppDbContext db,
            string email,
            string fullName,
            string role,
            string defaultPassword)
        {
            try
            {
                // Check if user already exists by email (unique identifier)
                bool userExists = await db.Users.AnyAsync(u => u.Email == email);

                if (userExists)
                {
                    Logger.Info($"User '{email}' already exists in database. Verifying data integrity...");
                    
                    // User already exists - verify and repair if needed
                    await VerifyAndRepairUserAsync(db, email, defaultPassword);
                }
                else
                {
                    Logger.Info($"Creating new user: '{email}' with role '{role}'");
                    
                    // Create new user with BCrypt hashed password
                    var newUser = new User
                    {
                        Email = email,
                        FullName = fullName,
                        PasswordHash = BCrypt.Net.BCrypt.HashPassword(defaultPassword),
                        Role = role,
                        CreatedAt = DateTime.UtcNow
                    };

                    db.Users.Add(newUser);
                    await db.SaveChangesAsync();
                    
                    Logger.Success($"Successfully created user '{email}' (Role: {role})");
                }
            }
            catch (DbUpdateException ex) when (ex.InnerException?.Message.Contains("duplicate") == true || 
                                               ex.InnerException?.Message.Contains("Unique") == true)
            {
                // Email uniqueness violation - expected if user was created by registration endpoint
                Logger.Warning($"User '{email}' constraint violation (already registered, likely via registration endpoint): {ex.InnerException?.Message}");
                Logger.Debug($"Full exception: {ex.Message}");
            }
            catch (DbUpdateException ex)
            {
                Logger.Error($"Database error seeding user '{email}': {ex.Message}");
                Logger.Debug($"Inner exception: {ex.InnerException?.Message}");
            }
            catch (Exception ex)
            {
                Logger.Error($"Unexpected error seeding user '{email}': {ex.Message}");
                Logger.Debug($"Full exception: {ex.StackTrace}");
                throw;
            }
        }

        /// <summary>
        /// Seeds the default employee user and links to manager.
        /// Handles case where manager exists and finds it by email.
        /// </summary>
        private static async Task SeedEmployeeUserAsync(AppDbContext db, string defaultPassword)
        {
            const string employeeEmail = "employee@example.com";
            const string managerEmail = "manager@example.com";

            try
            {
                // Check if employee already exists
                bool employeeExists = await db.Users.AnyAsync(u => u.Email == employeeEmail);

                if (employeeExists)
                {
                    Logger.Info($"Employee '{employeeEmail}' already exists. Verifying data integrity...");
                    
                    // Employee exists - verify and repair if needed
                    await VerifyAndRepairEmployeeAsync(db, employeeEmail, managerEmail, defaultPassword);
                }
                else
                {
                    Logger.Info($"Creating employee user '{employeeEmail}'...");
                    
                    // Get manager by email (unique lookup)
                    var manager = await db.Users.FirstOrDefaultAsync(u => u.Email == managerEmail);

                    if (manager == null)
                    {
                        Logger.Error($"Cannot create employee: Manager user '{managerEmail}' not found in database");
                        return;
                    }

                    Logger.Debug($"Found manager user (ID: {manager.Id}) for employee link");

                    // Create new employee with BCrypt hashed password and manager link
                    var employee = new User
                    {
                        Email = employeeEmail,
                        FullName = "Employee User",
                        PasswordHash = BCrypt.Net.BCrypt.HashPassword(defaultPassword),
                        Role = "Employee",
                        ManagerId = manager.Id,
                        CreatedAt = DateTime.UtcNow
                    };

                    db.Users.Add(employee);
                    await db.SaveChangesAsync();
                    
                    Logger.Success($"Successfully created employee '{employeeEmail}' with manager link (Manager ID: {manager.Id})");
                }
            }
            catch (DbUpdateException ex) when (ex.InnerException?.Message.Contains("duplicate") == true || 
                                               ex.InnerException?.Message.Contains("Unique") == true)
            {
                // Email uniqueness violation - expected if employee was created by registration endpoint
                Logger.Warning($"Employee '{employeeEmail}' constraint violation (already registered, likely via registration endpoint): {ex.InnerException?.Message}");
                Logger.Debug($"Full exception: {ex.Message}");
            }
            catch (DbUpdateException ex)
            {
                Logger.Error($"Database error seeding employee: {ex.Message}");
                Logger.Debug($"Inner exception: {ex.InnerException?.Message}");
            }
            catch (Exception ex)
            {
                Logger.Error($"Unexpected error seeding employee: {ex.Message}");
                Logger.Debug($"Full exception: {ex.StackTrace}");
                throw;
            }
        }

        /// <summary>
        /// Verifies user password is properly hashed with BCrypt.
        /// Re-hashes password if stored as plain text.
        /// </summary>
        private static async Task VerifyAndRepairUserAsync(
            AppDbContext db,
            string email,
            string defaultPassword)
        {
            try
            {
                var user = await db.Users.FirstOrDefaultAsync(u => u.Email == email);

                if (user == null)
                {
                    Logger.Warning($"User '{email}' not found during verification");
                    return;
                }

                if (user.FullName != null)
                {
                    Logger.Debug($"User '{email}' details: FullName='{user.FullName}', Role='{user.Role}', CreatedAt={user.CreatedAt:O}");
                }

                if (!IsBcryptHash(user.PasswordHash))
                {
                    Logger.Warning($"User '{email}' password hash is invalid (not BCrypt). Auto-fixing...");
                    
                    // Password is not properly hashed - repair it
                    user.PasswordHash = BCrypt.Net.BCrypt.HashPassword(defaultPassword);
                    db.Users.Update(user);
                    await db.SaveChangesAsync();
                    
                    Logger.Success($"Successfully repaired password hash for user '{email}'");
                }
                else
                {
                    Logger.Debug($"User '{email}' password hash is valid (BCrypt)");
                }
            }
            catch (DbUpdateException ex)
            {
                Logger.Error($"Database error repairing user '{email}': {ex.Message}");
                Logger.Debug($"Inner exception: {ex.InnerException?.Message}");
            }
            catch (Exception ex)
            {
                Logger.Error($"Unexpected error verifying user '{email}': {ex.Message}");
                Logger.Debug($"Full exception: {ex.StackTrace}");
            }
        }

        /// <summary>
        /// Verifies employee password and manager link.
        /// Repairs if needed.
        /// </summary>
        private static async Task VerifyAndRepairEmployeeAsync(
            AppDbContext db,
            string employeeEmail,
            string managerEmail,
            string defaultPassword)
        {
            try
            {
                var employee = await db.Users.FirstOrDefaultAsync(u => u.Email == employeeEmail);

                if (employee == null)
                {
                    Logger.Warning($"Employee '{employeeEmail}' not found during verification");
                    return;
                }

                Logger.Debug($"Employee '{employeeEmail}' details: FullName='{employee.FullName}', ManagerId={employee.ManagerId}, CreatedAt={employee.CreatedAt:O}");

                bool needsUpdate = false;

                // Verify password is properly hashed
                if (!IsBcryptHash(employee.PasswordHash))
                {
                    Logger.Warning($"Employee '{employeeEmail}' password hash is invalid (not BCrypt). Auto-fixing...");
                    employee.PasswordHash = BCrypt.Net.BCrypt.HashPassword(defaultPassword);
                    needsUpdate = true;
                }
                else
                {
                    Logger.Debug($"Employee '{employeeEmail}' password hash is valid (BCrypt)");
                }

                // Verify manager link
                var manager = await db.Users.FirstOrDefaultAsync(u => u.Email == managerEmail);
                
                if (manager == null)
                {
                    Logger.Error($"Manager '{managerEmail}' not found for employee link");
                    return;
                }

                if (employee.ManagerId != manager.Id)
                {
                    Logger.Warning($"Employee '{employeeEmail}' manager link incorrect (Current: {employee.ManagerId}, Expected: {manager.Id}). Auto-fixing...");
                    employee.ManagerId = manager.Id;
                    needsUpdate = true;
                }
                else
                {
                    Logger.Debug($"Employee '{employeeEmail}' manager link is correct (Manager ID: {manager.Id})");
                }

                if (needsUpdate)
                {
                    db.Users.Update(employee);
                    await db.SaveChangesAsync();
                    Logger.Success($"Successfully repaired employee data for '{employeeEmail}'");
                }
                else
                {
                    Logger.Debug($"Employee '{employeeEmail}' data is valid, no repairs needed");
                }
            }
            catch (DbUpdateException ex)
            {
                Logger.Error($"Database error verifying/repairing employee: {ex.Message}");
                Logger.Debug($"Inner exception: {ex.InnerException?.Message}");
            }
            catch (Exception ex)
            {
                Logger.Error($"Unexpected error verifying/repairing employee: {ex.Message}");
                Logger.Debug($"Full exception: {ex.StackTrace}");
            }
        }
    }
}
