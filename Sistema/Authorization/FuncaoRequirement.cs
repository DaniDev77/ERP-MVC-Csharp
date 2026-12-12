using Microsoft.AspNetCore.Authorization;
// Alterado: o handler lê a situação da conta pelo SituacaoContaService (função + e-mail confirmado)
using Sistema.Services;

namespace Sistema.Authorization
{
    // Exige que a FuncaoId do usuário esteja na lista de funções permitidas
    public class FuncaoRequirement(params int[] funcoesPermitidas) : IAuthorizationRequirement
    {
        public int[] FuncoesPermitidas { get; } = funcoesPermitidas;
    }

    // Igual ao AdminHandler: consulta o banco a cada requisição.
    // Alterado (auditoria A1/A2): ADM e Vendedor sem e-mail confirmado não passam (conta sem função também não)
    public class FuncaoHandler(SituacaoContaService situacao) : AuthorizationHandler<FuncaoRequirement>
    {
        protected override async Task HandleRequirementAsync(AuthorizationHandlerContext authContext, FuncaoRequirement requirement)
        {
            var conta = await situacao.ObterAsync(authContext.User);
            if (conta != null && conta.FuncaoLiberada(requirement.FuncoesPermitidas))
                authContext.Succeed(requirement);
        }
    }
}
