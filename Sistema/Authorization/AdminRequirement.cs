using Microsoft.AspNetCore.Authorization;
// Alterado: o handler lê a situação da conta pelo SituacaoContaService (função + e-mail confirmado)
using Sistema.Services;

namespace Sistema.Authorization
{
    public static class Politicas
    {
        // Nome da política usada em [Authorize(Policy = Politicas.Admin)]
        public const string Admin = "Admin";

        // Usuários com esta FuncaoId controlam o sistema inteiro
        public const int FuncaoAdminId = 1;

        // Funções de venda e compra, com os ids já cadastrados na tabela Funcao ("VENDEDOR" e "USUARIO PADRÃO")
        public const int FuncaoVendedorId = 2;
        public const int FuncaoPadraoId = 1002;

        // Nomes das políticas de venda, compra e desempenho do vendedor
        // ADM passa em todas as políticas de venda e compra
        public const string Vendedor = "Vendedor";
        public const string Padrao = "Padrao";
        public const string SomenteVendedor = "SomenteVendedor";

        // Novo (auditoria A1/A2): ADM e Vendedor só valem com o e-mail da conta confirmado
        public static bool ExigeEmailConfirmado(int? funcaoId)
        {
            return funcaoId == FuncaoAdminId || funcaoId == FuncaoVendedorId;
        }
    }

    public class AdminRequirement : IAuthorizationRequirement { }

    // Consulta o banco a cada requisição, então mudar a função de alguém vale na hora.
    // Alterado (auditoria A1/A2): passa pelo SituacaoContaService, que também exige o e-mail confirmado do ADM
    // e guarda a resposta da requisição (o menu checa várias políticas na mesma página)
    public class AdminHandler(SituacaoContaService situacao) : AuthorizationHandler<AdminRequirement>
    {
        protected override async Task HandleRequirementAsync(AuthorizationHandlerContext authContext, AdminRequirement requirement)
        {
            var conta = await situacao.ObterAsync(authContext.User);
            if (conta != null && conta.FuncaoLiberada(Politicas.FuncaoAdminId))
                authContext.Succeed(requirement);
        }
    }
}
