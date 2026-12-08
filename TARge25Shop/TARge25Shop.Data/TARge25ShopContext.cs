using Microsoft.EntityFrameworkCore;
using TARge25Shop.Core.Domain;
using Microsoft.AspNetCore.Identity.EntityFrameworkCore;
using Microsoft.AspNetCore.Identity;


namespace TARge25Shop.Data
{
    //nimetasime classi TARge25ShopContext, mis pärib DbContext klassi
    public class TARge25ShopContext : IdentityDbContext<ApplicationUser>
    {
        //tegime konteksti, mis pärib DbContext klassi
        public TARge25ShopContext(DbContextOptions<TARge25ShopContext> options)
            : base(options) { }


        //vaja lisada dbSet, mis on seotud meie domain klassiga Spaceship
        public DbSet<Spaceship> Spaceships { get; set; }
        public DbSet<FileToApi> FileToApis { get; set; }
        public DbSet<RealEstate> RealEstates { get; set; }
        public DbSet<FileToDatabase> FileToDatabases { get; set; }
        public DbSet<Book> Books { get; set; }
        public DbSet<Reader> Readers { get; set; }
        public DbSet<Loan> Loans { get; set; }

        //public DbSet<IdentityRole> ApplicationUsers { get; set; }
    }
}
