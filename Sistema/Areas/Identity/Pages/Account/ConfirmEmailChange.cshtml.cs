// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.

using System;
using System.Text;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.AspNetCore.WebUtilities;
using Sistema.Data;
// Novo: atributo PermiteEmailNaoConfirmado
using Sistema.Authorization;
namespace Sistema.Areas.Identity.Pages.Account;

// Alterado (auditoria A1/A2): trocar o e-mail também confirma o novo; por isso o link só vale com a própria conta logada.
// Antes, alguém podia pedir a troca da PRÓPRIA conta para o e-mail de outra pessoa e, se ela clicasse no link,
// ficava com uma conta confirmada no e-mail dela. ADM e Vendedor com e-mail pendente podem abrir (corrigem o e-mail por aqui)
[Authorize]
[PermiteEmailNaoConfirmado]
public class ConfirmEmailChangeModel : PageModel
{
    private readonly UserManager<IdentityUser> _userManager;
    private readonly SignInManager<IdentityUser> _signInManager;

    public ConfirmEmailChangeModel(UserManager<IdentityUser> userManager, SignInManager<IdentityUser> signInManager)
    {
        _userManager = userManager;
        _signInManager = signInManager;
    }

    /// <summary>
    ///     This API supports the ASP.NET Core Identity default UI infrastructure and is not intended to be used
    ///     directly from your code. This API may change or be removed in future releases.
    /// </summary>
    [TempData]
    public string? StatusMessage { get; set; }

    public async Task<IActionResult> OnGetAsync(string userId, string email, string code)
    {
        if (userId == null || email == null || code == null)
        {
            return RedirectToPage("/Index");
        }

        // Alterado: só a conta logada, e só se o link for dela (antes buscava qualquer conta pelo userId da URL)
        var user = await _userManager.GetUserAsync(User);
        if (user == null || !string.Equals(user.Id, userId, StringComparison.OrdinalIgnoreCase))
        {
            StatusMessage = "Error: este link é de outra conta. Saia e entre com a conta que pediu a troca de e-mail.";
            return Page();
        }

        code = Encoding.UTF8.GetString(WebEncoders.Base64UrlDecode(code));
        var result = await _userManager.ChangeEmailAsync(user, email, code);
        if (!result.Succeeded)
        {
            StatusMessage = "Error changing email.";
            return Page();
        }

        // In our UI email and user name are one and the same, so when we update the email
        // we need to update the user name.
        var setUserNameResult = await _userManager.SetUserNameAsync(user, email);
        if (!setUserNameResult.Succeeded)
        {
            StatusMessage = "Error changing user name.";
            return Page();
        }

        await _signInManager.RefreshSignInAsync(user);
        StatusMessage = "Thank you for confirming your email change.";
        return Page();
    }
}
