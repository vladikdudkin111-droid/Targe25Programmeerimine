using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using TARge25Shop.Data;

namespace TARge25Shop.LibraryTest
{
    internal static class LibraryTestDatabase
    {
        public static void AddLibraryTestDatabase(this IServiceCollection services)
        {
            // Ühendus kuulub ühele testile. Selle sulgemisel kustub ka mälus olev baas.
            services.AddSingleton<SqliteConnection>(_ =>
            {
                var connection = new SqliteConnection("Data Source=:memory:");
                connection.Open();
                return connection;
            });

            // SQLite toetab teenuses kasutatavaid tehinguid, ExecuteUpdate ja ExecuteDelete.
            services.AddDbContext<TARge25ShopContext>((provider, options) =>
                options.UseSqlite(provider.GetRequiredService<SqliteConnection>()));
        }
    }
}
