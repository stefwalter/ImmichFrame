using System.Net;
using System.Net.Http.Headers;
using ImmichFrame.Core.Interfaces;
using ImmichFrame.WebApi.Models;
using ImmichFrame.WebApi.Tests.Mocks;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.AspNetCore.TestHost;
using Microsoft.Extensions.DependencyInjection;
using Moq;
using NUnit.Framework;

namespace ImmichFrame.WebApi.Tests.Controllers
{
    [TestFixture]
    public class AuthenticationTests
    {
        private const string Secret = "test-auth-secret";

        private WebApplicationFactory<Program> _factory;

        [SetUp]
        public void Setup()
        {
            var versionHandler = new Mock<HttpMessageHandler>().WithServerVersion();

            var generalSettings = new GeneralSettings
            {
                AuthenticationSecret = Secret,
                ShowWeatherDescription = false,
                WeatherIconUrl = "https://openweathermap.org/img/wn/{IconId}.png",
                ShowClock = true,
                ClockFormat = "HH:mm",
                ClockDateFormat = "eee, MMM d",
                Language = "en",
                PhotoDateFormat = "MM/dd/yyyy",
                ImageLocationFormat = "City,State,Country",
                DownloadImages = false,
                RenewImagesDuration = 30,
                PrimaryColor = "#FFFFFF",
                SecondaryColor = "#000000",
                Style = "none",
                BaseFontSize = "16px",
                WeatherApiKey = "",
                UnitSystem = "imperial",
                WeatherLatLong = "0,0"
            };

            var serverSettings = new ServerSettings
            {
                GeneralSettingsImpl = generalSettings,
                AccountsImpl = new List<ServerAccountSettings>
                {
                    new()
                    {
                        ImmichServerUrl = "http://mock-immich-server.com",
                        ApiKey = "test-api-key",
                        ShowMemories = false,
                        ShowFavorites = true,
                        ShowArchived = false,
                        Albums = new List<Guid>(),
                        ExcludedAlbums = new List<Guid>(),
                        People = new List<Guid>()
                    }
                }
            };

            _factory = new WebApplicationFactory<Program>()
                .WithWebHostBuilder(builder =>
                {
                    builder.ConfigureTestServices(services =>
                    {
                        services.UseMockHandler(versionHandler);
                        services.AddSingleton<ISettingsProvider>(new StaticSettingsProvider(serverSettings));
                        services.AddSingleton<IServerSettings>(serverSettings);
                        services.AddSingleton<IGeneralSettings>(generalSettings);
                    });
                });
        }

        [TearDown]
        public void TearDown()
        {
            _factory.Dispose();
        }

        [Test]
        public async Task AuthorizedEndpoint_WithoutCredentials_ReturnsUnauthorized()
        {
            var client = _factory.CreateClient();

            var response = await client.GetAsync("/api/Asset");

            Assert.That(response.StatusCode, Is.EqualTo(HttpStatusCode.Unauthorized));
        }

        [Test]
        public async Task AuthorizedEndpoint_WithBearerHeader_IsAccepted()
        {
            var client = _factory.CreateClient();
            client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", Secret);

            var response = await client.GetAsync("/api/Asset");

            Assert.That(response.StatusCode, Is.Not.EqualTo(HttpStatusCode.Unauthorized));
        }

        [Test]
        public async Task AuthorizedEndpoint_WithAuthSecretQuery_IsAccepted()
        {
            var client = _factory.CreateClient();

            var response = await client.GetAsync($"/api/Asset?authsecret={Uri.EscapeDataString(Secret)}");

            Assert.That(response.StatusCode, Is.Not.EqualTo(HttpStatusCode.Unauthorized));
        }

        [Test]
        public async Task AuthorizedEndpoint_WithWrongAuthSecretQuery_ReturnsUnauthorized()
        {
            var client = _factory.CreateClient();

            var response = await client.GetAsync("/api/Asset?authsecret=wrong-secret");

            Assert.That(response.StatusCode, Is.EqualTo(HttpStatusCode.Unauthorized));
        }

        [Test]
        public async Task AuthorizedEndpoint_WithWrongBearerHeader_IgnoresQuerySecret()
        {
            var client = _factory.CreateClient();
            client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", "wrong-secret");

            var response = await client.GetAsync($"/api/Asset?authsecret={Uri.EscapeDataString(Secret)}");

            Assert.That(response.StatusCode, Is.EqualTo(HttpStatusCode.Unauthorized));
        }
    }
}
