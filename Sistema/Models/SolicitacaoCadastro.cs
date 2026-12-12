using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc.ModelBinding.Validation;

namespace Sistema.Models
{
    // Novo (auditoria A1/A6): pedido de cadastro feito pela própria pessoa. Fica nesta tabela até o ADM
    // aprovar (aí vira um Usuario com função) ou recusar (aí é apagado e nenhum Usuario é criado).
    // O e-mail não é guardado aqui: é sempre o da conta de acesso, lido de AspNetUsers na hora de mostrar e de aprovar
    public class SolicitacaoCadastro
    {
        // Limites da tabela (o formulário é o mesmo do Usuario, que não tem limite de tamanho)
        public const int TamanhoNome = 150;
        public const int TamanhoTelefone = 30;
        public const int TamanhoCpf = 20;

        public int SolicitacaoCadastroId { get; set; }

        // Conta de acesso (AspNetUsers.Id) que pediu o cadastro. Uma solicitação por conta (índice único)
        [Required]
        [MaxLength(450)]
        public string AppUserId { get; set; } = string.Empty;

        // Apagar a conta apaga a solicitação (cascata)
        [ValidateNever]
        public IdentityUser? Conta { get; set; }

        // Mesmos nomes de campo do Usuario: o formulário de "Completar cadastro" continua igual
        [Display(Name = "Nome")]
        [Required(ErrorMessage = "O Nome é obrigatório.")]
        [StringLength(TamanhoNome, ErrorMessage = "O Nome pode ter até {1} caracteres.")]
        public string Name { get; set; } = string.Empty;

        [Display(Name = "Telefone")]
        [Required(ErrorMessage = "O Telefone é obrigatório.")]
        [StringLength(TamanhoTelefone, ErrorMessage = "O Telefone pode ter até {1} caracteres.")]
        public string Phone { get; set; } = string.Empty;

        [Display(Name = "CPF")]
        [Required(ErrorMessage = "O CPF é obrigatório.")]
        [StringLength(TamanhoCpf, ErrorMessage = "O CPF pode ter até {1} caracteres.")]
        public string CPF { get; set; } = string.Empty;

        // Quando a pessoa enviou o pedido (a lista do ADM mostra o mais antigo primeiro)
        public DateTime CriadaEm { get; set; }
    }

    // Novo: linha da lista de solicitações do ADM. Só o que a tela mostra (nada de hash de senha da conta)
    public class SolicitacaoPendente
    {
        public int SolicitacaoCadastroId { get; set; }
        public string Name { get; set; } = string.Empty;
        public string Phone { get; set; } = string.Empty;
        public string CPF { get; set; } = string.Empty;
        public DateTime CriadaEm { get; set; }
        // E-mail da conta de acesso (nunca um e-mail digitado no formulário)
        public string? EmailConta { get; set; }
        // ADM e Vendedor só podem ser liberados com o e-mail da conta confirmado
        public bool EmailConfirmado { get; set; }
    }

    // Novo: e-mail da conta de acesso ligada a um Usuario e se ele foi confirmado (lista e edição de usuários)
    public record ContaAcesso(string? Email, bool EmailConfirmado);
}
