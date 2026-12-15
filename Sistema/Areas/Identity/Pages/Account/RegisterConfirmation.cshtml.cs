// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.

using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;

namespace Sistema.Areas.Identity.Pages.Account;

// Alterado (auditoria A3): antes a página procurava a conta pelo e-mail da URL, respondia 404 quando não existia
// (enumeração de e-mails) e mostrava o link de confirmação de QUALQUER conta (confirmação forjada).
// Agora não consulta nada nem gera token: a resposta é sempre a mesma, e o link só sai por e-mail
[AllowAnonymous]
public class RegisterConfirmationModel : PageModel
{
    // O parâmetro "email" da URL é aceito e ignorado (links antigos continuam abrindo a página)
    public IActionResult OnGet()
    {
        return Page();
    }
}
