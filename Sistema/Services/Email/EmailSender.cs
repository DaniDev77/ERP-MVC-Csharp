using System.Net;
using System.Net.Mail;
using System.Text;
using Microsoft.AspNetCore.Identity.UI.Services;
using Microsoft.Extensions.Options;

namespace Sistema.Services.Email
{
    // Novo (auditoria A1/A2/A3): configuração do envio de e-mail, seção "Email".
    // Host, usuário e senha NUNCA vão para appsettings*.json: use user-secrets (desenvolvimento) ou variáveis de
    // ambiente (Email__Smtp__Host, Email__Smtp__Senha...). Sem Host, em Development os e-mails viram arquivos .eml
    public class OpcoesEmail
    {
        public const string Secao = "Email";

        // Endereço que aparece em "De:". Vazio = o usuário do SMTP
        public string? Remetente { get; set; }
        public string NomeRemetente { get; set; } = "Sistema";
        public OpcoesSmtp Smtp { get; set; } = new();
        // Pasta dos .eml. Vazio = App_Data/emails dentro do projeto, só em Development.
        // Fora de Development, preencher liga o modo arquivo de propósito (o operador lê os e-mails no servidor)
        public string? PastaArquivos { get; set; }
    }

    public class OpcoesSmtp
    {
        public string? Host { get; set; }
        // 587 com STARTTLS (o SmtpClient do .NET não fala TLS implícito da porta 465)
        public int Porta { get; set; } = 587;
        public string? Usuario { get; set; }
        public string? Senha { get; set; }
        public bool UsarSsl { get; set; } = true;
    }

    // Novo: IEmailSender real (antes o Identity usava o NoOpEmailSender, que não enviava nada).
    // SMTP quando Email:Smtp:Host existe; senão, arquivo .eml (Development ou Email:PastaArquivos); senão, falha com log claro
    public class EmailSender(IOptions<OpcoesEmail> opcoes, IWebHostEnvironment ambiente, ILogger<EmailSender> log) : IEmailSender
    {
        public async Task SendEmailAsync(string email, string subject, string htmlMessage)
        {
            var o = opcoes.Value;
            if (!string.IsNullOrWhiteSpace(o.Smtp.Host))
            {
                await EnviarSmtpAsync(o, email, subject, htmlMessage);
                return;
            }

            var pasta = PastaDosArquivos(o, ambiente);
            if (pasta != null)
            {
                await GravarArquivoAsync(o, pasta, email, subject, htmlMessage);
                return;
            }

            throw new InvalidOperationException(
                "Envio de e-mail não configurado: defina Email:Smtp:Host (user-secrets ou variável de ambiente) ou Email:PastaArquivos.");
        }

        // Texto para o log de inicialização: como os e-mails saem neste ambiente (sem mostrar senha)
        public static string DescreverModo(OpcoesEmail o, IWebHostEnvironment ambiente)
        {
            if (!string.IsNullOrWhiteSpace(o.Smtp.Host))
                return $"SMTP {o.Smtp.Host}:{o.Smtp.Porta}";
            var pasta = PastaDosArquivos(o, ambiente);
            return pasta != null
                ? $"arquivos .eml em {pasta} (sem SMTP configurado)"
                : "DESLIGADO: configure Email:Smtp:Host. Confirmação de e-mail e recuperação de senha não vão funcionar";
        }

        // Pasta do modo arquivo, ou nulo se o modo arquivo não vale neste ambiente
        private static string? PastaDosArquivos(OpcoesEmail o, IWebHostEnvironment ambiente)
        {
            if (!string.IsNullOrWhiteSpace(o.PastaArquivos))
                return Path.GetFullPath(o.PastaArquivos, ambiente.ContentRootPath);
            return ambiente.IsDevelopment() ? Path.Combine(ambiente.ContentRootPath, "App_Data", "emails") : null;
        }

        private static async Task EnviarSmtpAsync(OpcoesEmail o, string para, string assunto, string html)
        {
            var remetente = !string.IsNullOrWhiteSpace(o.Remetente) ? o.Remetente : o.Smtp.Usuario;
            if (string.IsNullOrWhiteSpace(remetente))
                throw new InvalidOperationException("Configure Email:Remetente (ou Email:Smtp:Usuario) para enviar e-mails.");

            using var mensagem = new MailMessage
            {
                From = new MailAddress(remetente, o.NomeRemetente),
                Subject = assunto,
                Body = html,
                IsBodyHtml = true,
                BodyEncoding = Encoding.UTF8,
                SubjectEncoding = Encoding.UTF8
            };
            mensagem.To.Add(new MailAddress(para));

            using var cliente = new SmtpClient(o.Smtp.Host, o.Smtp.Porta)
            {
                EnableSsl = o.Smtp.UsarSsl,
                DeliveryMethod = SmtpDeliveryMethod.Network
            };
            if (!string.IsNullOrWhiteSpace(o.Smtp.Usuario))
                cliente.Credentials = new NetworkCredential(o.Smtp.Usuario, o.Smtp.Senha);

            // Servidor SMTP lento não prende a requisição por mais de 20 segundos
            using var limite = new CancellationTokenSource(TimeSpan.FromSeconds(20));
            await cliente.SendMailAsync(mensagem, limite.Token);
        }

        // Grava um .eml legível (HTML em 8bit, sem quebra de linha no link) para abrir no cliente de e-mail ou copiar o link
        private async Task GravarArquivoAsync(OpcoesEmail o, string pasta, string para, string assunto, string html)
        {
            Directory.CreateDirectory(pasta);
            var remetente = !string.IsNullOrWhiteSpace(o.Remetente) ? o.Remetente : "sistema@localhost";
            var arquivo = Path.Combine(pasta, $"{DateTime.Now:yyyyMMdd-HHmmss-fff}-{Guid.NewGuid():N}.eml");

            var conteudo = new StringBuilder()
                .Append("From: ").Append(SemQuebra(o.NomeRemetente)).Append(" <").Append(SemQuebra(remetente)).Append(">\r\n")
                .Append("To: ").Append(SemQuebra(para)).Append("\r\n")
                .Append("Subject: =?utf-8?B?").Append(Convert.ToBase64String(Encoding.UTF8.GetBytes(SemQuebra(assunto)))).Append("?=\r\n")
                .Append("Date: ").Append(DateTimeOffset.UtcNow.ToString("R")).Append("\r\n")
                .Append("MIME-Version: 1.0\r\n")
                .Append("Content-Type: text/html; charset=utf-8\r\n")
                .Append("Content-Transfer-Encoding: 8bit\r\n\r\n")
                .Append(html).Append("\r\n");

            await File.WriteAllTextAsync(arquivo, conteudo.ToString(), new UTF8Encoding(false));
            log.LogWarning("E-mail gravado em arquivo, não enviado (modo sem SMTP): {Arquivo}", arquivo);
        }

        // Cabeçalho com quebra de linha permitiria injetar outros cabeçalhos
        private static string SemQuebra(string texto) => texto.Replace("\r", string.Empty).Replace("\n", string.Empty);
    }
}
