// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.

using System;
using System.ComponentModel.DataAnnotations;
using System.Text;
using System.Text.Encodings.Web;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Identity.UI.Services;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.AspNetCore.WebUtilities;
using Sistema.Data;
// Novo: PermiteEmailNaoConfirmado e EmailContaService
using Sistema.Authorization;
using Sistema.Services;

namespace Sistema.Areas.Identity.Pages.Account.Manage;

// Alterado (auditoria A1/A2): ADM e Vendedor com e-mail pendente podem abrir esta página, para pedir o link
// ou corrigir um e-mail digitado errado (a troca confirma o e-mail novo)
[PermiteEmailNaoConfirmado]
public class EmailModel : PageModel
{
    private readonly UserManager<IdentityUser> _userManager;
    private readonly SignInManager<IdentityUser> _signInManager;
    // Alterado: os links saem pelo EmailContaService (envio real e endereço de Sistema:UrlPublica)
    private readonly EmailContaService _emailConta;

    public EmailModel(
        UserManager<IdentityUser> userManager,
        SignInManager<IdentityUser> signInManager,
        EmailContaService emailConta)
    {
        _userManager = userManager;
        _signInManager = signInManager;
        _emailConta = emailConta;
    }

    /// <summary>
    ///     This API supports the ASP.NET Core Identity default UI infrastructure and is not intended to be used
    ///     directly from your code. This API may change or be removed in future releases.
    /// </summary>
    public string? Email { get; set; }

    /// <summary>
    ///     This API supports the ASP.NET Core Identity default UI infrastructure and is not intended to be used
    ///     directly from your code. This API may change or be removed in future releases.
    /// </summary>
    public bool IsEmailConfirmed { get; set; }

    /// <summary>
    ///     This API supports the ASP.NET Core Identity default UI infrastructure and is not intended to be used
    ///     directly from your code. This API may change or be removed in future releases.
    /// </summary>
    [TempData]
    public string? StatusMessage { get; set; }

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
        [Display(Name = "New email")]
        public string NewEmail { get; set; } = default!;
    }

    private async Task LoadAsync(IdentityUser user)
    {
        var email = await _userManager.GetEmailAsync(user);
        Email = email;

        Input = new InputModel
        {
            NewEmail = email!,
        };

        IsEmailConfirmed = await _userManager.IsEmailConfirmedAsync(user);
    }

    public async Task<IActionResult> OnGetAsync()
    {
        var user = await _userManager.GetUserAsync(User);
        if (user == null)
        {
            return NotFound($"Unable to load user with ID '{_userManager.GetUserId(User)}'.");
        }

        await LoadAsync(user);
        return Page();
    }

    public async Task<IActionResult> OnPostChangeEmailAsync()
    {
        var user = await _userManager.GetUserAsync(User);
        if (user == null)
        {
            return NotFound($"Unable to load user with ID '{_userManager.GetUserId(User)}'.");
        }

        if (!ModelState.IsValid)
        {
            await LoadAsync(user);
            return Page();
        }

        var email = await _userManager.GetEmailAsync(user);
        if (Input.NewEmail != email)
        {
            var userId = await _userManager.GetUserIdAsync(user);
            var code = await _userManager.GenerateChangeEmailTokenAsync(user, Input.NewEmail);
            code = WebEncoders.Base64UrlEncode(Encoding.UTF8.GetBytes(code));
            // Alterado (auditoria A1/A2): link montado e enviado pelo EmailContaService; o link só vale com esta conta logada
            var callbackUrl = _emailConta.MontarLink(HttpContext, "/Account/ConfirmEmailChange",
                new { area = "Identity", userId = userId, email = Input.NewEmail, code = code });
            var enviado = await _emailConta.EnviarAsync(
                Input.NewEmail,
                "Confirme o novo e-mail",
                $"<p>Para trocar o e-mail da sua conta no Sistema para este endereço, abra o link abaixo.</p><p><a href=\"{HtmlEncoder.Default.Encode(callbackUrl)}\">Confirmar o novo e-mail</a></p><p>Se o sistema pedir, entre com a sua conta. Se não foi você, ignore este e-mail.</p>");

            StatusMessage = enviado
                ? "Enviamos um link de confirmação para o novo e-mail. O e-mail só muda depois que você abrir o link."
                : "Error: não foi possível enviar o e-mail agora. Tente de novo em alguns minutos.";
            return RedirectToPage();
        }

        StatusMessage = "Your email is unchanged.";
        return RedirectToPage();
    }

    public async Task<IActionResult> OnPostSendVerificationEmailAsync()
    {
        var user = await _userManager.GetUserAsync(User);
        if (user == null)
        {
            return NotFound($"Unable to load user with ID '{_userManager.GetUserId(User)}'.");
        }

        if (!ModelState.IsValid)
        {
            await LoadAsync(user);
            return Page();
        }

        // Alterado (auditoria A1/A2): o mesmo envio da tela "Confirme seu e-mail" (EmailContaService)
        var enviado = await _emailConta.EnviarConfirmacaoAsync(user, HttpContext);

        StatusMessage = enviado
            ? "Enviamos o link de confirmação. Confira a caixa de entrada (e o spam)."
            : "Error: não foi possível enviar o e-mail agora. Tente de novo em alguns minutos.";
        return RedirectToPage();
    }
}
