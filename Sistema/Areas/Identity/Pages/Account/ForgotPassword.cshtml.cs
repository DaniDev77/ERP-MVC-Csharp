// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.

using System;
using System.ComponentModel.DataAnnotations;
using System.Text;
using System.Text.Encodings.Web;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Identity.UI.Services;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.AspNetCore.WebUtilities;
using Sistema.Data;
// Novo: EmailContaService (link de nova senha)
using Sistema.Services;

namespace Sistema.Areas.Identity.Pages.Account;

public class ForgotPasswordModel : PageModel
{
    private readonly UserManager<IdentityUser> _userManager;
    // Alterado: com envio real de e-mail, o link de nova senha passa a sair pelo EmailContaService
    private readonly EmailContaService _emailConta;

    public ForgotPasswordModel(UserManager<IdentityUser > userManager, EmailContaService emailConta)
    {
        _userManager = userManager;
        _emailConta = emailConta;
    }

    /// <summary>
    ///     This API supports the ASP.NET Core Identity default UI infrastructure and is not intended to be used
    ///     directly from your code. This API may change or be removed in future releases.
    /// </summary>
    [BindProperty]
    public InputModel Input { get; set; } = default!;

    /// <summary>
    ///     This API supports the ASP.NET Core Identity default UI infrastructure and is not intended to be used
    ///     directly from your code. This API may change or be removed in future releases.
    /// </summary>
    public class InputModel
    {
        /// <summary>
        ///     This API supports the ASP.NET Core Identity default UI infrastructure and is not intended to be used
        ///     directly from your code. This API may change or be removed in future releases.
        /// </summary>
        [Required]
        [EmailAddress]
        public string Email { get; set; } = default!;
    }

    public async Task<IActionResult> OnPostAsync()
    {
        if (ModelState.IsValid)
        {
            var user = await _userManager.FindByEmailAsync(Input.Email);
            if (user == null || !(await _userManager.IsEmailConfirmedAsync(user)))
            {
                // Don't reveal that the user does not exist or is not confirmed
                return RedirectToPage("./ForgotPasswordConfirmation");
            }

            // For more information on how to enable account confirmation and password reset please
            // visit https://go.microsoft.com/fwlink/?LinkID=532713
            var code = await _userManager.GeneratePasswordResetTokenAsync(user);
            code = WebEncoders.Base64UrlEncode(Encoding.UTF8.GetBytes(code));
            // Alterado (auditoria A1/A2/A3): agora que o e-mail é enviado de verdade, o endereço do link vem de
            // Sistema:UrlPublica (quando configurado), e não do Host da requisição, que um atacante pode forjar para
            // receber o código de nova senha de outra pessoa. Falha no envio não muda a resposta (não revela a conta)
            var callbackUrl = _emailConta.MontarLink(HttpContext, "/Account/ResetPassword", new { area = "Identity", code });

            await _emailConta.EnviarAsync(
                Input.Email,
                "Criar uma nova senha",
                $"<p>Para criar uma nova senha no Sistema, abra o link abaixo.</p><p><a href=\"{HtmlEncoder.Default.Encode(callbackUrl)}\">Criar nova senha</a></p><p>Se você não pediu, ignore este e-mail: sua senha continua a mesma.</p>");

            return RedirectToPage("./ForgotPasswordConfirmation");
        }

        return Page();
    }
}
