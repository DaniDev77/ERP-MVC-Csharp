using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Filters;
using Sistema.Services;

namespace Sistema.Authorization
{
    // Novo (auditoria A1/A2): marca as telas que um ADM ou Vendedor com e-mail pendente ainda pode abrir
    // (confirmar o e-mail, pedir outro link, trocar o e-mail, sair). Sem esta marca, ele é levado para "Confirme seu e-mail"
    [AttributeUsage(AttributeTargets.Class | AttributeTargets.Method)]
    public class PermiteEmailNaoConfirmadoAttribute : Attribute { }

    // Novo (auditoria A1/A2): filtro global (controllers e Razor Pages). Os handlers de autorização já negam ADM e Vendedor
    // sem e-mail confirmado; este filtro só leva a pessoa para a tela que explica o motivo e reenvia o link, em vez de
    // "Acesso negado" ou de uma tela inicial de conta pendente. Ninguém fica trancado: a tela de destino sempre abre
    public class ExigirEmailConfirmadoFilter(SituacaoContaService situacao) : IAsyncAuthorizationFilter
    {
        public async Task OnAuthorizationAsync(AuthorizationFilterContext context)
        {
            if (context.HttpContext.User.Identity?.IsAuthenticated != true)
                return;
            if (context.ActionDescriptor.EndpointMetadata.OfType<PermiteEmailNaoConfirmadoAttribute>().Any())
                return;

            var conta = await situacao.ObterAsync(context.HttpContext.User);
            if (conta?.PrecisaConfirmarEmail == true)
                context.Result = new RedirectToPageResult("/Account/VerificarEmail", new { area = "Identity" });
        }
    }
}
