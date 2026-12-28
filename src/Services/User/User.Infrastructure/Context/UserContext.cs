using CrossCutting.EF.Common.Context;
using Microsoft.EntityFrameworkCore;
using User.Domain.Entities;

namespace User.Infrastructure.Context;

public sealed class UserContext(DbContextOptions<UserContext> options) : DbContextBase<UserContext>(options)
{
    #region [Users]
    public DbSet<Users> Users { get; set; }
    public DbSet<UsersProfile> UsersProfile { get; set; }
    public DbSet<UsersSession> UsersSession { get; set; }
    public DbSet<UsersReputation> UsersReputations { get; set; }
    public DbSet<UsersRestriction> UsersRestrictions { get; set; }
    public DbSet<UsersVerification> UsersVerifications { get; set; }
    public DbSet<SellersApplication> SellersApplications { get; set; }
    #endregion
}
