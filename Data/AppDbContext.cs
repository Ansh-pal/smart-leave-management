using Microsoft.EntityFrameworkCore;
using SmartLeaveManagement.API.Models;

namespace SmartLeaveManagement.API.Data
{
    public class AppDbContext : DbContext
    {
        public AppDbContext(DbContextOptions<AppDbContext> options) : base(options) { }

        public DbSet<User> Users { get; set; }
        public DbSet<LeaveRequest> LeaveRequests { get; set; }

        protected override void OnModelCreating(ModelBuilder modelBuilder)
        {
            base.OnModelCreating(modelBuilder);

            // ============================================
            // USER ENTITY CONFIGURATION
            // ============================================
            
            var userEntity = modelBuilder.Entity<User>();
            
            // Primary Key
            userEntity.HasKey(u => u.Id);
            
            // Properties with constraints
            userEntity.Property(u => u.Email)
                .IsRequired()
                .HasMaxLength(255);
            
            userEntity.Property(u => u.PasswordHash)
                .IsRequired()
                .HasMaxLength(255);
            
            userEntity.Property(u => u.FullName)
                .HasMaxLength(100)
                .IsRequired(false);
            
            userEntity.Property(u => u.Role)
                .IsRequired()
                .HasMaxLength(50)
                .HasDefaultValue("Employee");
            
            userEntity.Property(u => u.CreatedAt)
                .IsRequired()
                .HasDefaultValueSql("GETUTCDATE()");
            
            // Indexes for performance
            userEntity.HasIndex(u => u.Email)
                .IsUnique()
                .HasDatabaseName("IX_Users_Email");
            
            userEntity.HasIndex(u => u.Role)
                .HasDatabaseName("IX_Users_Role");
            
            // Self-referencing foreign key (Manager-Employee relationship)
            userEntity.HasOne(u => u.Manager)
                .WithMany()
                .HasForeignKey(u => u.ManagerId)
                .OnDelete(DeleteBehavior.Restrict)
                .HasConstraintName("FK_Users_ManagerId");

            // ============================================
            // LEAVE REQUEST ENTITY CONFIGURATION
            // ============================================
            
            var leaveEntity = modelBuilder.Entity<LeaveRequest>();
            
            // Primary Key
            leaveEntity.HasKey(l => l.Id);
            
            // Properties with constraints
            leaveEntity.Property(l => l.Reason)
                .IsRequired()
                .HasMaxLength(500);
            
            leaveEntity.Property(l => l.Status)
                .IsRequired()
                .HasMaxLength(50)
                .HasDefaultValue("Pending");
            
            leaveEntity.Property(l => l.AppliedAt)
                .IsRequired()
                .HasDefaultValueSql("GETUTCDATE()");
            
            // Foreign key to User
            leaveEntity.HasOne(l => l.User)
                .WithMany()
                .HasForeignKey(l => l.UserId)
                .OnDelete(DeleteBehavior.Cascade)
                .HasConstraintName("FK_LeaveRequests_UserId");
            
            // Indexes for performance
            leaveEntity.HasIndex(l => l.UserId)
                .HasDatabaseName("IX_LeaveRequests_UserId");
            
            leaveEntity.HasIndex(l => l.Status)
                .HasDatabaseName("IX_LeaveRequests_Status");
            
            leaveEntity.HasIndex(l => new { l.UserId, l.Status })
                .HasDatabaseName("IX_LeaveRequests_UserId_Status");
            
            leaveEntity.HasIndex(l => l.StartDate)
                .HasDatabaseName("IX_LeaveRequests_StartDate");
        }
    }
}
