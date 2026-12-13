using Microsoft.Extensions.DependencyInjection;
using TARge25Shop.ApplicationServices.Services;
using TARge25Shop.Core.ServiceInterface;
using TARge25Shop.Data;
using TARge25Shop.LibraryTest.Macros;
using TARge25Shop.LibraryTest.Mock;

namespace TARge25Shop.LibraryTest
{
    public abstract class TestBase : IDisposable
    {
        private readonly ServiceProvider _provider;
        private readonly IServiceScope _scope;
        protected MockLibraryData Data { get; }

        protected TestBase()
        {
            // xUnit loob iga testi jaoks uue klassi, teenusepakkuja ja testibaasi.
            var services = new ServiceCollection();
            SetupServices(services);
            _provider = services.BuildServiceProvider();
            _scope = _provider.CreateScope();

            Svc<TARge25ShopContext>().Database.EnsureCreated();
            Data = Svc<LibraryMacros>().AddLibraryData();
        }

        private void SetupServices(IServiceCollection services)
        {
            services.AddScoped<IBookServices, BookServices>();
            services.AddLibraryTestDatabase();
            RegisterMacros(services);
        }

        private void RegisterMacros(IServiceCollection services)
        {
            var macroBaseType = typeof(IMacros);
            var macros = macroBaseType.Assembly.GetTypes()
                .Where(t => macroBaseType.IsAssignableFrom(t)
                    && !t.IsInterface && !t.IsAbstract);

            foreach (var macro in macros)
            {
                services.AddScoped(macro);
            }
        }

        protected T Svc<T>() where T : notnull
        {
            return _scope.ServiceProvider.GetRequiredService<T>();
        }

        public void Dispose()
        {
            _scope.Dispose();
            _provider.Dispose();
        }
    }
}
