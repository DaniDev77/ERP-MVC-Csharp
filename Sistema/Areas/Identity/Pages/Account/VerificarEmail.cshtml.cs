using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.Extensions.Caching.Memory;
using Sistema.Authorization;
using Sistema.Services;

namespace Sistema.Areas.Identity.Pages.Account;

// Novo (auditoria A1/A2): tela "Confirme seu e-mail". Qualquer conta logada abre; ADM e Vendedor com o e-mail pendente
// caem aqui pelo ExigirEmailConfirmadoFilter. Mostra o e-mail da conta, reenvia o link e leva para a troca de e-mail.
// É a saída do bloqueio (inclusive para o ADM atual): ninguém precisa mexer no banco para confirmar
[Authorize]
[PermiteEmailNaoConfirmado]
public class VerificarEmailModel : PageModel
{
    // Intervalo mínimo entre dois reenvios da mesma conta (evita usar a tela para encher a caixa de alguém)
    private static readonly TimeSpan IntervaloReenvio = TimeSpan.FromMinutes(1);

    private readonly UserManager<IdentityUser> _userManager;
    private readonly EmailContaService _emailConta;
    private readonly SituacaoContaService _situacao;
    private readonly IMemoryCache _cache;

    public VerificarEmailModel(UserManager<IdentityUser> userManager, EmailContaService emailConta, SituacaoContaService situacao, IMemoryCache cache)
    {
        _userManager = userManager;
        _emailConta = emailConta;
        _situacao = situacao;
        _cache = cache;
    }

    // E-mail da conta logada (para onde o link vai)
    public string? Email { get; private set; }
    public bool EmailConfirmado { get; private set; }
    // ADM ou Vendedor com o e-mail pendente: as telas da função ficam pausadas até confirmar
    public bool AcessoPausado { get; private set; }

    public async Task<IActionResult> OnGetAsync()
    {
        var conta = await _userManager.GetUserAsync(User);
        if (conta == null)
            return Challenge();

        Email = conta.Email;
        EmailConfirmado = conta.EmailConfirmed;
        AcessoPausado = (await _situacao.ObterAsync(User))?.PrecisaConfirmarEmail == true;
        return Page();
    }

    // POST: reenviar o link para o e-mail da conta logada (nunca para um e-mail digitado)
    public async Task<IActionResult> OnPostReenviarAsync()
    {
        var conta = await _userManager.GetUserAsync(User);
        if (conta == null)
            return Challenge();

        if (conta.EmailConfirmed)
        {
            TempData["Sucesso"] = "Seu e-mail já está confirmado.";
            return RedirectToPage();
        }

        var chave = "reenvio-confirmacao:" + conta.Id;
        if (_cache.TryGetValue(chave, out _))
        {
            TempData["Erro"] = "Já enviamos um link há menos de um minuto. Confira a caixa de entrada e o spam antes de pedir outro.";
            return RedirectToPage();
        }

        if (await _emailConta.EnviarConfirmacaoAsync(conta, HttpContext))
        {
            _cache.Set(chave, true, IntervaloReenvio);
            TempData["Sucesso"] = $"Enviamos um novo link para {conta.Email}. Ele vale por 24 horas.";
        }
        else
        {
            TempData["Erro"] = "Não foi possível enviar o e-mail agora. Tente de novo em alguns minutos ou avise o administrador.";
        }
        return RedirectToPage();
    }
}
