// Necessário para registrar a política de autorização de ADM
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
// AdminRequirement, AdminHandler e Politicas (Authorization/AdminRequirement.cs)
using Sistema.Authorization;
using Microsoft.EntityFrameworkCore;
using Sistema.Data;
// PedidoService (registra vendas/compras) e UsuarioLogadoService (usuário logado)
using Sistema.Services;
// Novo: envio de e-mail (SMTP ou arquivo .eml) e a interface IEmailSender do Identity
using Sistema.Services.Email;
using Microsoft.AspNetCore.Identity.UI.Services;
using Microsoft.Extensions.Options;

var builder = WebApplication.CreateBuilder(args);

// Add services to the container.
var connectionString = builder.Configuration.GetConnectionString("DefaultConnection") ?? throw new InvalidOperationException("Connection string 'DefaultConnection' not found.");
builder.Services.AddDbContext<ApplicationDbContext>(options =>
    options.UseSqlServer(connectionString));
builder.Services.AddDatabaseDeveloperPageExceptionFilter();

// Novo (auditoria A1/A2/A3): envio real de e-mail. Registrado antes do Identity para ele não pôr o NoOpEmailSender.
// Credenciais SMTP só por user-secrets ou variável de ambiente (seção "Email"); sem SMTP, Development grava .eml em App_Data/emails
builder.Services.Configure<OpcoesEmail>(builder.Configuration.GetSection(OpcoesEmail.Secao));
builder.Services.AddTransient<IEmailSender, EmailSender>();

// Regras de senha e bloqueio da conta. O padrão do Identity aceita senha de 6 caracteres
builder.Services.AddDefaultIdentity<IdentityUser>(options =>
{
    // Alterado (auditoria A1/A2): o login continua sem exigir e-mail confirmado, porque o cliente (Padrão) não precisa
    // confirmar e ligar isto trancaria todas as contas antigas. A confirmação é exigida só de ADM e Vendedor,
    // pelos handlers de autorização e pelo filtro ExigirEmailConfirmadoFilter
    options.SignIn.RequireConfirmedAccount = false;
    // Novo: duas contas não podem ter o mesmo e-mail (o e-mail identifica a pessoa no vínculo e no primeiro ADM)
    options.User.RequireUniqueEmail = true;
    // Senha de no mínimo 8 caracteres
    options.Password.RequiredLength = 8;
    // Após 5 senhas erradas, a conta fica bloqueada por 5 minutos
    options.Lockout.AllowedForNewUsers = true;
    options.Lockout.MaxFailedAccessAttempts = 5;
    options.Lockout.DefaultLockoutTimeSpan = TimeSpan.FromMinutes(5);
})
    .AddRoles<IdentityRole>()
    //AddSignInManager()
    .AddEntityFrameworkStores<ApplicationDbContext>()
    .AddDefaultTokenProviders();
// Separado em outra linha (antes estava colado no AddDefaultTokenProviders)
// Alterado (auditoria A1/A2): filtro global (controllers e Razor Pages) que leva ADM e Vendedor sem e-mail confirmado
// para "Confirme seu e-mail"
builder.Services.AddControllersWithViews(options => options.Filters.Add<ExigirEmailConfirmadoFilter>());

// Política de ADM: apenas usuários com FuncaoId = 1
builder.Services.AddScoped<IAuthorizationHandler, AdminHandler>();
builder.Services.AddAuthorization(options =>
{
    options.AddPolicy(Politicas.Admin, policy =>
        policy.RequireAuthenticatedUser().AddRequirements(new AdminRequirement()));
});

// Políticas de venda, compra e desempenho do vendedor (ADM também passa nas de venda e compra)
builder.Services.AddScoped<IAuthorizationHandler, FuncaoHandler>();
builder.Services.AddAuthorizationBuilder()
    .AddPolicy(Politicas.Vendedor, policy =>
        policy.RequireAuthenticatedUser().AddRequirements(new FuncaoRequirement(Politicas.FuncaoAdminId, Politicas.FuncaoVendedorId)))
    .AddPolicy(Politicas.Padrao, policy =>
        policy.RequireAuthenticatedUser().AddRequirements(new FuncaoRequirement(Politicas.FuncaoAdminId, Politicas.FuncaoPadraoId)))
    .AddPolicy(Politicas.SomenteVendedor, policy =>
        policy.RequireAuthenticatedUser().AddRequirements(new FuncaoRequirement(Politicas.FuncaoVendedorId)));

// Serviços de venda/compra, busca do comprador por CPF/código e de usuário logado
builder.Services.AddScoped<PedidoService>();
// Novo: venda direta (sem pedido) e a lista de municípios do IBGE (singleton: o arquivo é lido uma vez)
builder.Services.AddScoped<VendaService>();
builder.Services.AddSingleton<MunicipioService>();
builder.Services.AddScoped<BuscaCompradorService>();
builder.Services.AddScoped<UsuarioLogadoService>();
// Novo (auditoria A1/A2): função + e-mail confirmado da conta logada (autorização) e os e-mails da conta (links seguros)
builder.Services.AddScoped<SituacaoContaService>();
builder.Services.AddScoped<EmailContaService>();
// Novo (lote B10): cache em memória do catálogo público da vitrine (registro explícito, não por efeito
// colateral de outro serviço — RV4) e o serviço que monta esse catálogo (RV5)
builder.Services.AddMemoryCache();
builder.Services.AddScoped<VitrineService>();



var app = builder.Build();

// Novo: o log de inicialização diz como os e-mails saem (SMTP, arquivo .eml ou desligado), sem mostrar senha
app.Logger.LogInformation("Envio de e-mail: {Modo}",
    EmailSender.DescreverModo(app.Services.GetRequiredService<IOptions<OpcoesEmail>>().Value, app.Environment));

// Configure the HTTP request pipeline.
if (app.Environment.IsDevelopment())
{
    app.UseMigrationsEndPoint();
}
else
{
    app.UseExceptionHandler("/Home/Error");
    // The default HSTS value is 30 days. You may want to change this for production scenarios, see https://aka.ms/aspnetcore-hsts.
    app.UseHsts();
}

// Cabeçalhos de segurança em todas as respostas: impedem que o sistema seja aberto dentro de um iframe
// (clickjacking), que o navegador "adivinhe" o tipo de arquivo e que a URL vaze para outros sites
app.Use(async (context, next) =>
{
    context.Response.Headers["X-Content-Type-Options"] = "nosniff";
    context.Response.Headers["X-Frame-Options"] = "DENY";
    context.Response.Headers["Referrer-Policy"] = "strict-origin-when-cross-origin";
    context.Response.Headers["Permissions-Policy"] = "camera=(), microphone=(), geolocation=()";
    // Política de conteúdo: scripts só do próprio site (bloqueia script injetado por XSS).
    // Estilos inline ficam liberados porque algumas views usam style="...".
    // Alterado (redesign Fase 1, R4): as fontes (Geist) agora ficam em wwwroot/fonts; o Google Fonts saiu da CSP
    context.Response.Headers["Content-Security-Policy"] =
        "default-src 'self'; script-src 'self'; style-src 'self' 'unsafe-inline'; " +
        "font-src 'self'; img-src 'self' data:; form-action 'self'; " +
        "base-uri 'self'; frame-ancestors 'none'";
    await next();
});

app.UseHttpsRedirection();
app.UseRouting();

app.UseAuthentication();
app.UseAuthorization();

app.MapStaticAssets();

app.MapControllerRoute(
    name: "default",
    pattern: "{controller=Home}/{action=Index}/{id?}")
    .WithStaticAssets();

app.MapRazorPages()
   .WithStaticAssets();

app.Run();
