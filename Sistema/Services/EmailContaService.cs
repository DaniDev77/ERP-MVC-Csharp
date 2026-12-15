using System.Text;
using System.Text.Encodings.Web;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Identity.UI.Services;
using Microsoft.AspNetCore.WebUtilities;

namespace Sistema.Services
{
    // Novo (auditoria A1/A2/A3): e-mails da conta (confirmação, troca de e-mail, nova senha) num lugar só.
    // - O link só sai por e-mail: nenhuma tela mostra o link nem o token.
    // - O endereço do link vem de Sistema:UrlPublica quando configurado, e não do Host da requisição
    //   (com envio real, um Host forjado faria o link de "esqueci a senha" apontar para outro site).
    // - Falha no envio não derruba a tela: vira log e retorno false.
    public class EmailContaService(
        UserManager<IdentityUser> userManager,
        IEmailSender emailSender,
        LinkGenerator links,
        IConfiguration configuracao,
        ILogger<EmailContaService> log)
    {
        // Link absoluto para uma página do Identity (ex.: "/Account/ConfirmEmail")
        public string MontarLink(HttpContext http, string pagina, object valores)
        {
            var caminho = links.GetPathByPage(http, pagina, handler: null, values: valores)
                ?? throw new InvalidOperationException($"Página não encontrada: {pagina}");
            var urlPublica = configuracao["Sistema:UrlPublica"]?.Trim().TrimEnd('/');
            var origem = string.IsNullOrEmpty(urlPublica) ? $"{http.Request.Scheme}://{http.Request.Host}" : urlPublica;
            return origem + caminho;
        }

        // Envia o link de confirmação para o e-mail da conta. O link só confirma com a própria conta logada (ConfirmEmail)
        public async Task<bool> EnviarConfirmacaoAsync(IdentityUser conta, HttpContext http)
        {
            if (string.IsNullOrEmpty(conta.Email))
                return false;

            var codigo = await userManager.GenerateEmailConfirmationTokenAsync(conta);
            codigo = WebEncoders.Base64UrlEncode(Encoding.UTF8.GetBytes(codigo));
            var link = MontarLink(http, "/Account/ConfirmEmail", new { area = "Identity", userId = conta.Id, code = codigo });

            return await EnviarAsync(conta.Email, "Confirme seu e-mail",
                "<p>Para confirmar o e-mail da sua conta no Sistema, abra o link abaixo.</p>" +
                $"<p><a href=\"{HtmlEncoder.Default.Encode(link)}\">Confirmar meu e-mail</a></p>" +
                "<p>Se o sistema pedir, entre com esta mesma conta: o link só vale para ela. " +
                "Se você não criou uma conta, ignore este e-mail.</p>");
        }

        // Envio com tratamento de erro: o destinatário não vai para o log (dado pessoal), só o assunto
        public async Task<bool> EnviarAsync(string para, string assunto, string html)
        {
            try
            {
                await emailSender.SendEmailAsync(para, assunto, html);
                return true;
            }
            catch (Exception ex)
            {
                log.LogError(ex, "Falha ao enviar o e-mail \"{Assunto}\"", assunto);
                return false;
            }
        }
    }
}
