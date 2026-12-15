using System.Security.Claims;
using Microsoft.EntityFrameworkCore;
using Sistema.Authorization;
using Sistema.Data;

namespace Sistema.Services
{
    // Novo (auditoria A1/A2): função do cadastro e e-mail confirmado da conta logada, numa consulta de cada por
    // requisição (o serviço é Scoped). Usado pelos handlers de autorização e pelo filtro "Confirme seu e-mail"
    public class SituacaoContaService(ApplicationDbContext context)
    {
        private SituacaoConta? cache;

        public async Task<SituacaoConta?> ObterAsync(ClaimsPrincipal user)
        {
            var userId = user.FindFirstValue(ClaimTypes.NameIdentifier);
            if (!Guid.TryParse(userId, out var appUserId))
                return null;
            if (cache != null && cache.UserId == userId)
                return cache;

            // Nulo = conta sem cadastro de Usuario ou cadastro sem função
            var funcaoId = await context.Usuarios
                .Where(u => u.AppUserId == appUserId)
                .Select(u => u.FuncaoId)
                .FirstOrDefaultAsync();
            var emailConfirmado = await context.Users
                .Where(a => a.Id == userId)
                .Select(a => a.EmailConfirmed)
                .FirstOrDefaultAsync();

            cache = new SituacaoConta(userId, funcaoId, emailConfirmado);
            return cache;
        }
    }

    public record SituacaoConta(string UserId, int? FuncaoId, bool EmailConfirmado)
    {
        // ADM ou Vendedor com o e-mail ainda não confirmado: o acesso da função fica pausado até confirmar
        public bool PrecisaConfirmarEmail => Politicas.ExigeEmailConfirmado(FuncaoId) && !EmailConfirmado;

        // A função está entre as permitidas e, se for ADM ou Vendedor, o e-mail está confirmado
        public bool FuncaoLiberada(params int[] permitidas)
        {
            return FuncaoId.HasValue && permitidas.Contains(FuncaoId.Value) && !PrecisaConfirmarEmail;
        }
    }
}
