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
// Novo: EmailContaService (link de confirmação)
using Sistema.Services;

namespace Sistema.Areas.Identity.Pages.Account;

[AllowAnonymous]
public class ResendEmailConfirmationModel : PageModel
{
    private readonly UserManager<IdentityUser> _userManager;
    // Alterado: o envio do link passou para o EmailContaService (antes IEmailSender direto)
    private readonly EmailContaService _emailConta;

    public ResendEmailConfirmationModel(UserManager<IdentityUser> userManager, EmailContaService emailConta)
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

    public void OnGet()
    {
    }

    public async Task<IActionResult> OnPostAsync()
    {
        if (!ModelState.IsValid)
        {
            return Page();
        }

        // Alterado (auditoria A3): a resposta é a mesma exista a conta ou não, e o link sai só por e-mail
        // (pelo EmailContaService). Conta já confirmada não recebe outro link
        var user = await _userManager.FindByEmailAsync(Input.Email);
        if (user != null && !user.EmailConfirmed)
        {
            await _emailConta.EnviarConfirmacaoAsync(user, HttpContext);
        }

        ModelState.AddModelError(string.Empty, "Se este e-mail tiver uma conta não confirmada, enviamos um novo link. Abra o link e, se o sistema pedir, entre com a mesma conta.");
        return Page();
    }
}
