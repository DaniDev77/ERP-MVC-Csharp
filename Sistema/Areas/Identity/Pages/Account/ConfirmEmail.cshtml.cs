// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.

using System;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.AspNetCore.WebUtilities;
using Sistema.Authorization;
using Sistema.Data;

namespace Sistema.Areas.Identity.Pages.Account;

// Alterado (auditoria A1/A2): o link de confirmação só vale com a PRÓPRIA conta logada. Sem login, o sistema pede o
// login e volta para cá. Assim "e-mail confirmado" prova que quem sabe a senha também recebe os e-mails: quem registra
// antes o e-mail de outra pessoa nunca recebe o link, e a dona do e-mail não consegue confirmar uma conta que não é dela.
// ADM e Vendedor com e-mail pendente podem abrir esta página (é a saída do bloqueio)
[Authorize]
[PermiteEmailNaoConfirmado]
public class ConfirmEmailModel : PageModel
{
    private readonly UserManager<IdentityUser> _userManager;

    public ConfirmEmailModel(UserManager<IdentityUser> userManager)
    {
        _userManager = userManager;
    }

    // Alterado: mensagem só desta resposta (antes era TempData e reaparecia na tela seguinte) e o tipo dela
    public string? StatusMessage { get; set; }
    public bool Sucesso { get; set; }

    public async Task<IActionResult> OnGetAsync(string userId, string code)
    {
        if (userId == null || code == null)
        {
            // Alterado: "/Index" não existe na área Identity; volta para o início do sistema
            return LocalRedirect("~/");
        }

        // Novo: o link precisa ser da conta que está logada
        var user = await _userManager.GetUserAsync(User);
        if (user == null || !string.Equals(user.Id, userId, StringComparison.OrdinalIgnoreCase))
        {
            StatusMessage = "Este link de confirmação é de outra conta. Saia e entre com a conta que recebeu o e-mail.";
            return Page();
        }

        if (user.EmailConfirmed)
        {
            Sucesso = true;
            StatusMessage = "Seu e-mail já estava confirmado.";
            return Page();
        }

        // Novo: código adulterado não derruba a página com erro 500
        string codigo;
        try
        {
            codigo = Encoding.UTF8.GetString(WebEncoders.Base64UrlDecode(code));
        }
        catch (FormatException)
        {
            StatusMessage = "Link de confirmação inválido. Peça outro na tela \"Confirme seu e-mail\".";
            return Page();
        }

        var result = await _userManager.ConfirmEmailAsync(user, codigo);
        Sucesso = result.Succeeded;
        StatusMessage = result.Succeeded
            ? "Obrigado! Seu e-mail foi confirmado."
            : "Não foi possível confirmar o e-mail: o link pode ter expirado ou já ter sido trocado por um mais novo. Peça outro na tela \"Confirme seu e-mail\".";
        return Page();
    }
}
