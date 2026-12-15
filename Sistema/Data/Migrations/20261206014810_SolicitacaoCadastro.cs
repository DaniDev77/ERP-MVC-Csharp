using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Sistema.Data.Migrations
{
    /// <inheritdoc />
    public partial class SolicitacaoCadastro : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "SolicitacaoCadastro",
                columns: table => new
                {
                    SolicitacaoCadastroId = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    AppUserId = table.Column<string>(type: "nvarchar(450)", maxLength: 450, nullable: false),
                    Name = table.Column<string>(type: "nvarchar(150)", maxLength: 150, nullable: false),
                    Phone = table.Column<string>(type: "nvarchar(30)", maxLength: 30, nullable: false),
                    CPF = table.Column<string>(type: "nvarchar(20)", maxLength: 20, nullable: false),
                    CriadaEm = table.Column<DateTime>(type: "datetime2", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_SolicitacaoCadastro", x => x.SolicitacaoCadastroId);
                    table.ForeignKey(
                        name: "FK_SolicitacaoCadastro_AspNetUsers_AppUserId",
                        column: x => x.AppUserId,
                        principalTable: "AspNetUsers",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateIndex(
                name: "IX_SolicitacaoCadastro_AppUserId",
                table: "SolicitacaoCadastro",
                column: "AppUserId",
                unique: true);

            // Novo (auditoria A1/A6): os cadastros próprios que ainda aguardavam função (Usuario com FuncaoId nulo) viram
            // solicitações, e o Usuario some. O e-mail digitado não é levado: a solicitação usa o da conta.
            // Só entram os que têm conta de acesso existente e nenhum pedido, compra ou venda ligado (por segurança;
            // pela regra atual, conta sem função não tem histórico). Quem não entrar continua como Usuario sem função
            // e o ADM libera pela edição, como antes. A data original não existe: fica a da migração
            migrationBuilder.Sql(@"
INSERT INTO [SolicitacaoCadastro] ([AppUserId], [Name], [Phone], [CPF], [CriadaEm])
SELECT a.[Id], LEFT(u.[Name], 150), LEFT(u.[Phone], 30), LEFT(u.[CPF], 20), GETDATE()
FROM [Usuario] u
INNER JOIN [AspNetUsers] a ON a.[Id] = LOWER(CONVERT(nvarchar(36), u.[AppUserId]))
WHERE u.[FuncaoId] IS NULL
  AND NOT EXISTS (SELECT 1 FROM [Pedido] p WHERE p.[CompradorId] = u.[UsuarioId] OR p.[DecididoPorId] = u.[UsuarioId])
  AND NOT EXISTS (SELECT 1 FROM [Compra] c WHERE c.[CompradorId] = u.[UsuarioId])
  AND NOT EXISTS (SELECT 1 FROM [Venda] v WHERE v.[CompradorId] = u.[UsuarioId] OR v.[VendedorId] = u.[UsuarioId]);

DELETE u
FROM [Usuario] u
INNER JOIN [SolicitacaoCadastro] s ON s.[AppUserId] = LOWER(CONVERT(nvarchar(36), u.[AppUserId]))
WHERE u.[FuncaoId] IS NULL;
");

            // Novo (auditoria A3): até aqui o sistema nunca enviou e-mail (NoOpEmailSender). A única forma de uma conta ter
            // EmailConfirmed = 1 era o link exposto pela RegisterConfirmation, que qualquer pessoa gerava para qualquer conta.
            // Essas confirmações não provam nada: todas voltam para 0, e ADM e Vendedor confirmam de novo pelo fluxo novo
            // (tela "Confirme seu e-mail"). O Down não restaura (não há como saber quem confirmou de verdade)
            migrationBuilder.Sql("UPDATE [AspNetUsers] SET [EmailConfirmed] = 0 WHERE [EmailConfirmed] = 1;");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            // Novo: desfazer devolve as solicitações para a tabela Usuario, sem função (como era antes), com o e-mail da conta
            migrationBuilder.Sql(@"
INSERT INTO [Usuario] ([Name], [Email], [Phone], [CPF], [FuncaoId], [Password], [AppUserId], [LocalizacaoRecusada])
SELECT s.[Name], ISNULL(a.[Email], ''), s.[Phone], s.[CPF], NULL, '', CONVERT(uniqueidentifier, s.[AppUserId]), 0
FROM [SolicitacaoCadastro] s
INNER JOIN [AspNetUsers] a ON a.[Id] = s.[AppUserId]
WHERE NOT EXISTS (SELECT 1 FROM [Usuario] u WHERE u.[AppUserId] = CONVERT(uniqueidentifier, s.[AppUserId]));
");

            migrationBuilder.DropTable(
                name: "SolicitacaoCadastro");
        }
    }
}
