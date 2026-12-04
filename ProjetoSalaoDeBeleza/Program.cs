using ProjetoSalaoDeBeleza.Components;
using ProjetoSalaoDeBeleza.Data;
using ProjetoSalaoDeBeleza.Services;

AppContext.SetSwitch("Npgsql.EnableLegacyTimestampBehavior", true);

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddRazorComponents(options =>
    options.DetailedErrors = true)
    .AddInteractiveServerComponents();

builder.Services.AddSingleton<Conexao>();
builder.Services.AddScoped<PaisesService>();
builder.Services.AddScoped<EstadosService>();
builder.Services.AddScoped<CidadesService>();
builder.Services.AddScoped<ClientesService>();
builder.Services.AddScoped<FuncionariosService>();
builder.Services.AddScoped<CondicaoPagamentoService>();
builder.Services.AddScoped<CategoriasService>();
builder.Services.AddScoped<ProdutosService>();
builder.Services.AddScoped<FornecedoresService>();
builder.Services.AddScoped<TransportadoresService>();
builder.Services.AddScoped<VeiculosService>();
builder.Services.AddScoped<MarcasVeiculosService>();
builder.Services.AddScoped<TiposVeiculoService>();
builder.Services.AddScoped<FormasPagamentoService>();
builder.Services.AddScoped<ComprasService>();
builder.Services.AddScoped<TiposServicosService>();
builder.Services.AddScoped<ServicosService>();
builder.Services.AddScoped<AgendamentosService>();
builder.Services.AddScoped<CargosService>();

var app = builder.Build();

if (!app.Environment.IsDevelopment())
{
    app.UseExceptionHandler("/Error", createScopeForErrors: true);
    app.UseHsts();
}
app.UseStatusCodePagesWithReExecute("/not-found", createScopeForStatusCodePages: true);
app.UseHttpsRedirection();

app.UseAntiforgery();

app.MapStaticAssets();
app.MapRazorComponents<App>()
    .AddInteractiveServerRenderMode();

app.Run();
