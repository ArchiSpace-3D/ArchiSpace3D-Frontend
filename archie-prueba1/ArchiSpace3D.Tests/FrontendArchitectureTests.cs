using System.Net;
using System.Text;
using ArchiSpace3D.Helpers;
using ArchiSpace3D.Models;
using ArchiSpace3D.Services;
using ArchiSpace3D.ViewModels;

namespace ArchiSpace3D.Frontend.Tests;

internal sealed class FakeHttpHandler : HttpMessageHandler
{
    private readonly Func<HttpRequestMessage, int, HttpResponseMessage> _handler;
    private int _calls;

    public int CallCount => _calls;

    public FakeHttpHandler(Func<HttpRequestMessage, int, HttpResponseMessage> handler)
    {
        _handler = handler;
    }

    protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
    {
        int n = Interlocked.Increment(ref _calls);
        return Task.FromResult(_handler(request, n));
    }
}

internal sealed class TestViewModel : BaseViewModel { }

[CollectionDefinition("LocalCache", DisableParallelization = true)]
public sealed class LocalCacheCollection { }

[Collection("LocalCache")]
public class FrontendArchitectureTests
{
    [Theory]
    [InlineData("architect@archie.app", true)]
    [InlineData("user.name+1@dominio.co", true)]
    [InlineData("invalido", false)]
    [InlineData("a@b", false)]
    [InlineData("con espacio@test.com", false)]
    public void ValidacionArchie_ValidatesEmails(string email, bool expected)
    {
        Assert.Equal(expected, ValidacionArchie.EsEmailValido(email));
    }

    [Fact]
    public void ValidacionArchie_ValidatesFloorplanJsonAndCalculations()
    {
        Assert.False(ValidacionArchie.EsJsonPlanoValido(null));
        Assert.False(ValidacionArchie.EsJsonPlanoValido("{}"));
        Assert.True(ValidacionArchie.EsJsonPlanoValido("{\"walls\":[{\"a\":0}]}"));

        Assert.Equal(5.0, ValidacionArchie.CalcularDistancia2D(0, 0, 3, 4), 4);
        Assert.Equal(15.75m, ValidacionArchie.CalcularAreaRectangulo(4.5m, 3.5m));
        Assert.Equal("3 mediciones · 2 sugerencias · 1 aprobada",
            ValidacionArchie.FormatearResumenActividad(3, 2, 1, estiloArquitecto: false));
    }

    [Fact]
    public async Task LocalCacheService_PersistsProjectsAndPlansPerUser()
    {
        string tempDir = Path.Combine(Path.GetTempPath(), $"archie_cache_test_{Guid.NewGuid():N}");
        LocalCacheService.ConfigureStorageDirectoryForTests(tempDir);

        try
        {
            var items = new List<ProyectoDto>
            {
                new() { Idproyecto = 10, Nombre = "Casa Bosque", Estado = "En Proceso", Presupuesto = 120_000m }
            };

            await LocalCacheService.SaveProjectsAsync(userId: 7, items);
            await LocalCacheService.SavePlanJsonAsync(userId: 7, projectId: 10, "{\"walls\":[1]}");

            var (found, loaded, syncUtc) = await LocalCacheService.LoadProjectsAsync(7);
            var loadedPlan = await LocalCacheService.LoadPlanJsonAsync(7, 10);

            Assert.True(found);
            Assert.Single(loaded);
            Assert.Equal("Casa Bosque", loaded[0].Nombre);
            Assert.NotEqual(DateTime.MinValue, syncUtc);
            Assert.Equal("{\"walls\":[1]}", loadedPlan);

            // Aislamiento entre usuarios
            var (foundOther, _, _) = await LocalCacheService.LoadProjectsAsync(999);
            Assert.False(foundOther);

            LocalCacheService.InvalidateUserCache(7);
            var (foundAfterClear, _, _) = await LocalCacheService.LoadProjectsAsync(7);
            Assert.False(foundAfterClear);
        }
        finally
        {
            LocalCacheService.ConfigureStorageDirectoryForTests(null);
            if (Directory.Exists(tempDir)) Directory.Delete(tempDir, recursive: true);
        }
    }

    [Fact]
    public async Task ResilientHttpHelper_RetriesTransientErrorsOnGetOnly()
    {
        var getHandler = new FakeHttpHandler((_, attempt) =>
            attempt < 3
                ? new HttpResponseMessage(HttpStatusCode.ServiceUnavailable)
                : new HttpResponseMessage(HttpStatusCode.OK) { Content = new StringContent("ok") });

        var helper = new ResilientHttpHelper(new HttpClient(getHandler), [0, 0]);
        using var getResp = await helper.SendWithResilienceAsync(
            () => new HttpRequestMessage(HttpMethod.Get, "https://api.test/projects"),
            () => "jwt",
            tryRefreshTokenAsync: null,
            requiresAuth: true,
            allowRetry: true);

        Assert.Equal(HttpStatusCode.OK, getResp.StatusCode);
        Assert.Equal(3, getHandler.CallCount);

        var postHandler = new FakeHttpHandler((_, _) => new HttpResponseMessage(HttpStatusCode.ServiceUnavailable));
        var postHelper = new ResilientHttpHelper(new HttpClient(postHandler), [0, 0]);
        using var postResp = await postHelper.SendWithResilienceAsync(
            () => new HttpRequestMessage(HttpMethod.Post, "https://api.test/projects"),
            () => "jwt",
            tryRefreshTokenAsync: null,
            requiresAuth: true,
            allowRetry: false);

        Assert.Equal(HttpStatusCode.ServiceUnavailable, postResp.StatusCode);
        Assert.Equal(1, postHandler.CallCount);
    }

    [Fact]
    public async Task ResilientHttpHelper_RefreshesJwtOnceAcrossConcurrent401s()
    {
        string currentToken = "expired_token";
        int refreshCalls = 0;

        var handler = new FakeHttpHandler((req, _) =>
        {
            var bearer = req.Headers.Authorization?.Parameter;
            return bearer == "fresh_token"
                ? new HttpResponseMessage(HttpStatusCode.OK)
                : new HttpResponseMessage(HttpStatusCode.Unauthorized);
        });

        var helper = new ResilientHttpHelper(new HttpClient(handler), [0]);

        Task<bool> RefreshAsync()
        {
            Interlocked.Increment(ref refreshCalls);
            currentToken = "fresh_token";
            return Task.FromResult(true);
        }

        var tasks = Enumerable.Range(0, 4).Select(_ => helper.SendWithResilienceAsync(
            () => new HttpRequestMessage(HttpMethod.Get, "https://api.test/me"),
            () => currentToken,
            RefreshAsync,
            requiresAuth: true,
            allowRetry: true));

        var responses = await Task.WhenAll(tasks);

        Assert.All(responses, r => Assert.Equal(HttpStatusCode.OK, r.StatusCode));
        Assert.Equal(1, refreshCalls);
        foreach (var r in responses) r.Dispose();
    }

    [Fact]
    public void BaseViewModel_RaisesPropertyChanged()
    {
        var vm = new TestViewModel();
        var changed = new List<string?>();
        vm.PropertyChanged += (_, e) => changed.Add(e.PropertyName);

        vm.IsBusy = true;
        vm.IsOfflineMode = true;
        vm.StatusMessage = "Sin conexión";

        Assert.Contains(nameof(BaseViewModel.IsBusy), changed);
        Assert.Contains(nameof(BaseViewModel.IsOfflineMode), changed);
        Assert.Contains(nameof(BaseViewModel.StatusMessage), changed);
    }
}
