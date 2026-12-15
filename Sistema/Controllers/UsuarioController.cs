using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore;
using Sistema.Authorization;
using Sistema.Data;
// Novo: Visual.NomeFuncao na mensagem de aprovação da solicitação
using Sistema.Helpers;
using Sistema.Models;
using System.Security.Claims;

// Gestão de usuários. Só o ADM lista, edita, exclui e define a função (vendedor ou padrão).
// Alterado (auditoria A1/A6): o cadastro próprio vira uma SolicitacaoCadastro; o Usuario só é criado quando o ADM
// aprova e escolhe a função. ADM e Vendedor exigem o e-mail da conta confirmado.
[Authorize]
public class UsuarioController : Controller
{
    // Novo: situação do bootstrap do primeiro ADM para a conta logada
    private enum PrimeiroAdmin { NaoSeAplica, PrecisaConfirmarEmail, Pode }

    private readonly ApplicationDbContext _context;
    private readonly UserManager<IdentityUser> _userManager;
    private readonly IAuthorizationService _authorizationService;
    private readonly IConfiguration _configuracao;

    public UsuarioController(ApplicationDbContext context, UserManager<IdentityUser> userManager, IAuthorizationService authorizationService, IConfiguration configuracao)
    {
        _context = context;
        _userManager = userManager;
        _authorizationService = authorizationService;
        _configuracao = configuracao;
    }

    // GET: USUARIO
    [Authorize(Policy = Politicas.Admin)]
    public async Task<IActionResult> Index()
    {
        var usuarios = await _context.Usuarios
            .Include(u => u.Funcao)
            .OrderBy(u => u.Name)
            .ToListAsync();

        // Novo (auditoria A6): e-mail da conta de acesso de cada um (não o digitado) e se ele foi confirmado,
        // numa consulta só. Chave = AppUserId do Usuario
        var ids = usuarios.Where(u => u.AppUserId != null).Select(u => u.AppUserId!.Value.ToString()).ToList();
        var contas = await _context.Users
            .Where(a => ids.Contains(a.Id))
            .Select(a => new { a.Id, a.Email, a.EmailConfirmed })
            .ToListAsync();
        ViewBag.Contas = contas.ToDictionary(c => Guid.Parse(c.Id), c => new ContaAcesso(c.Email, c.EmailConfirmed));
        // Novo: quantas solicitações de cadastro aguardam o ADM (aviso com link para a lista)
        ViewBag.SolicitacoesPendentes = await _context.SolicitacoesCadastro.CountAsync();

        return View(usuarios);
    }

    // Novo — GET: USUARIO/Solicitacoes
    // Pedidos de cadastro aguardando o ADM, do mais antigo para o mais novo, com o e-mail da CONTA e se ele foi confirmado
    [Authorize(Policy = Politicas.Admin)]
    public async Task<IActionResult> Solicitacoes()
    {
        var lista = await _context.SolicitacoesCadastro
            .OrderBy(s => s.CriadaEm)
            .Select(s => new SolicitacaoPendente
            {
                SolicitacaoCadastroId = s.SolicitacaoCadastroId,
                Name = s.Name,
                Phone = s.Phone,
                CPF = s.CPF,
                CriadaEm = s.CriadaEm,
                EmailConta = s.Conta!.Email,
                EmailConfirmado = s.Conta.EmailConfirmed
            })
            .ToListAsync();

        var funcoes = await _context.Funcoes.OrderBy(f => f.FuncaoId).ToListAsync();
        ViewData["FuncaoId"] = new SelectList(funcoes, "FuncaoId", "Name");
        return View(lista);
    }

    // Novo — POST: USUARIO/AprovarSolicitacao
    // O ADM aprova e escolhe a função: só agora o Usuario é criado, com o e-mail da conta e ligado a ela
    [HttpPost]
    [ValidateAntiForgeryToken]
    [Authorize(Policy = Politicas.Admin)]
    public async Task<IActionResult> AprovarSolicitacao(int solicitacaoId, int? funcaoId)
    {
        var solicitacao = await _context.SolicitacoesCadastro
            .Include(s => s.Conta)
            .FirstOrDefaultAsync(s => s.SolicitacaoCadastroId == solicitacaoId);
        if (solicitacao?.Conta == null)
        {
            TempData["Erro"] = "Esta solicitação não existe mais: outro administrador já pode ter analisado.";
            return RedirectToAction(nameof(Solicitacoes));
        }

        var funcao = funcaoId == null ? null : await _context.Funcoes.FindAsync(funcaoId.Value);
        if (funcao == null)
        {
            TempData["Erro"] = $"Escolha a função de {solicitacao.Name} antes de aprovar.";
            return RedirectToAction(nameof(Solicitacoes));
        }

        // ADM e Vendedor só com o e-mail da conta confirmado (quem registrou o e-mail de outra pessoa não consegue confirmar)
        if (Politicas.ExigeEmailConfirmado(funcao.FuncaoId) && !solicitacao.Conta.EmailConfirmed)
        {
            TempData["Erro"] = $"O e-mail {solicitacao.Conta.Email} ainda não foi confirmado. Para ADM ou Vendedor, a pessoa precisa confirmar antes; como Padrão, você já pode aprovar.";
            return RedirectToAction(nameof(Solicitacoes));
        }

        var appUserId = Guid.Parse(solicitacao.Conta.Id);
        // A conta já ganhou cadastro por outro caminho (ex.: vínculo feito pelo ADM): a solicitação perde o sentido
        if (await _context.Usuarios.AnyAsync(u => u.AppUserId == appUserId))
        {
            _context.SolicitacoesCadastro.Remove(solicitacao);
            await _context.SaveChangesAsync();
            TempData["Erro"] = "Essa conta já tem cadastro de usuário. A solicitação foi removida.";
            return RedirectToAction(nameof(Solicitacoes));
        }

        if (await _context.Usuarios.AnyAsync(u => u.CPF == solicitacao.CPF))
        {
            TempData["Erro"] = $"Já existe um usuário com o CPF informado por {solicitacao.Name}. Recuse a solicitação ou confira o cadastro existente.";
            return RedirectToAction(nameof(Solicitacoes));
        }

        _context.Usuarios.Add(new Usuario
        {
            Name = solicitacao.Name,
            Phone = solicitacao.Phone,
            CPF = solicitacao.CPF,
            // E-mail da conta de acesso, nunca um digitado (A6)
            Email = solicitacao.Conta.Email ?? string.Empty,
            FuncaoId = funcao.FuncaoId,
            AppUserId = appUserId,
            Password = string.Empty
        });
        _context.SolicitacoesCadastro.Remove(solicitacao);
        try
        {
            // Cria o Usuario e apaga a solicitação no mesmo SaveChanges (uma transação)
            await _context.SaveChangesAsync();
        }
        catch (DbUpdateException)
        {
            // Dois ADMs aprovando ao mesmo tempo: o índice único de AppUserId barra o segundo
            TempData["Erro"] = "Esta solicitação já foi analisada por outro administrador.";
            return RedirectToAction(nameof(Solicitacoes));
        }

        TempData["Sucesso"] = $"Cadastro de {solicitacao.Name} aprovado. Função: {Visual.NomeFuncao(funcao.Name)}.";
        return RedirectToAction(nameof(Solicitacoes));
    }

    // Novo — POST: USUARIO/RecusarSolicitacao
    // Recusar apaga a solicitação; nenhum Usuario é criado. A pessoa pode enviar outra depois
    [HttpPost]
    [ValidateAntiForgeryToken]
    [Authorize(Policy = Politicas.Admin)]
    public async Task<IActionResult> RecusarSolicitacao(int solicitacaoId)
    {
        var solicitacao = await _context.SolicitacoesCadastro.FindAsync(solicitacaoId);
        if (solicitacao == null)
        {
            TempData["Erro"] = "Esta solicitação não existe mais: outro administrador já pode ter analisado.";
            return RedirectToAction(nameof(Solicitacoes));
        }

        _context.SolicitacoesCadastro.Remove(solicitacao);
        try
        {
            await _context.SaveChangesAsync();
        }
        catch (DbUpdateConcurrencyException)
        {
            // Outro ADM aprovou ou recusou no mesmo instante
            TempData["Erro"] = "Esta solicitação já foi analisada por outro administrador.";
            return RedirectToAction(nameof(Solicitacoes));
        }

        TempData["Sucesso"] = $"Solicitação de {solicitacao.Name} recusada. Nenhum cadastro foi criado.";
        return RedirectToAction(nameof(Solicitacoes));
    }

    // GET: USUARIO/Details/5
    [Authorize(Policy = Politicas.Admin)]
    public async Task<IActionResult> Details(int? usuarioid)
    {
        if (usuarioid == null)
        {
            return NotFound();
        }

        var usuario = await _context.Usuarios
            .Include(u => u.Funcao)
            .FirstOrDefaultAsync(m => m.UsuarioId == usuarioid);
        if (usuario == null)
        {
            return NotFound();
        }

        return View(usuario);
    }

    // GET: USUARIO/Create
    // Quem não é ADM pede o próprio cadastro (vira solicitação); o ADM vê o seletor de função
    public async Task<IActionResult> Create()
    {
        var userId = User.FindFirstValue(ClaimTypes.NameIdentifier);
        if (userId == null)
            return RedirectToAction("Index", "Home");

        if (!await EhAdminAsync())
        {
            // Quem não é ADM já tendo cadastro não cria outro; o ADM cadastra outras pessoas à vontade
            if (await _context.Usuarios.AnyAsync(u => u.AppUserId == Guid.Parse(userId)))
                return RedirectToAction("Index", "Perfil");

            // Novo (auditoria A2): o dono do e-mail do primeiro ADM precisa confirmar o e-mail antes de virar ADM
            var primeiroAdmin = await SituacaoPrimeiroAdminAsync();
            if (primeiroAdmin == PrimeiroAdmin.PrecisaConfirmarEmail)
            {
                TempData["Erro"] = "Confirme o seu e-mail para se tornar o administrador do sistema.";
                return RedirectToPage("/Account/VerificarEmail", new { area = "Identity" });
            }

            // Novo: quem já enviou a solicitação aguarda o ADM (a tela inicial mostra os próximos passos)
            if (primeiroAdmin != PrimeiroAdmin.Pode && await _context.SolicitacoesCadastro.AnyAsync(s => s.AppUserId == userId))
                return RedirectToAction("Index", "Home");
        }

        var identityUser = await _userManager.FindByIdAsync(userId);
        var usuario = new Usuario { Email = identityUser?.Email ?? "" };

        await PrepararFormulario(usuario);
        return View(usuario);
    }

    // POST: USUARIO/Create
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Create([Bind("Name,Email,Phone,CPF,FuncaoId")] Usuario usuario)
    {
        var userId = User.FindFirstValue(ClaimTypes.NameIdentifier);
        if (userId == null || !Guid.TryParse(userId, out var appUserId))
            return Forbid();

        // Quem pode escolher a função: o ADM. Se ainda não existe nenhum ADM, só a conta
        // cujo e-mail está em Sistema:EmailPrimeiroAdmin vira administrador (configuração inicial).
        // Alterado (auditoria A2): e esse e-mail precisa estar confirmado
        var ehAdmin = await EhAdminAsync();
        var situacaoPrimeiroAdmin = ehAdmin ? PrimeiroAdmin.NaoSeAplica : await SituacaoPrimeiroAdminAsync();
        var primeiroAdmin = situacaoPrimeiroAdmin == PrimeiroAdmin.Pode;

        // Quem não é ADM tem um cadastro só para a própria conta
        if (!ehAdmin && await _context.Usuarios.AnyAsync(u => u.AppUserId == appUserId))
        {
            ModelState.AddModelError(string.Empty, "Esta conta já tem cadastro de usuário.");
            await PrepararFormulario(usuario);
            return View(usuario);
        }

        // Novo (auditoria A2): sem ADM no sistema, a solicitação não teria quem aprovar; o dono confirma o e-mail primeiro
        if (situacaoPrimeiroAdmin == PrimeiroAdmin.PrecisaConfirmarEmail)
        {
            TempData["Erro"] = "Confirme o seu e-mail para se tornar o administrador do sistema.";
            return RedirectToPage("/Account/VerificarEmail", new { area = "Identity" });
        }

        // Novo (auditoria A1/A6): cadastro próprio não grava Usuario; vira solicitação para o ADM aprovar
        if (!ehAdmin && !primeiroAdmin)
            return await CriarSolicitacaoAsync(usuario, userId);

        if (primeiroAdmin)
        {
            usuario.FuncaoId = Politicas.FuncaoAdminId;
            // Novo (auditoria A6): o primeiro ADM fica com o e-mail da própria conta, não com um digitado
            usuario.Email = (await _userManager.FindByIdAsync(userId))?.Email ?? string.Empty;
            ModelState.Remove(nameof(Usuario.Email));
        }
        else if (usuario.FuncaoId == null)
        {
            ModelState.AddModelError("FuncaoId", "Escolha a função do usuário.");
        }

        if (await _context.Usuarios.AnyAsync(u => u.CPF == usuario.CPF))
        {
            ModelState.AddModelError("CPF", "Já existe um usuário cadastrado com este CPF.");
        }

        if (!ModelState.IsValid)
        {
            await PrepararFormulario(usuario);
            return View(usuario);
        }

        // Cadastro feito pelo ADM fica sem conta de acesso: a conta é vinculada depois, pelo e-mail, na edição.
        // Assim o ADM nunca amarra um cadastro de terceiro à própria conta.
        usuario.AppUserId = ehAdmin ? null : appUserId;
        // A senha de acesso fica só no Identity (com hash). O campo legado não recebe valor.
        usuario.Password = string.Empty;
        _context.Add(usuario);
        // Novo: o primeiro ADM pode ter enviado uma solicitação antes de confirmar o e-mail; ela deixa de valer
        if (primeiroAdmin)
            _context.SolicitacoesCadastro.RemoveRange(_context.SolicitacoesCadastro.Where(s => s.AppUserId == userId));
        await _context.SaveChangesAsync();

        if (ehAdmin)
        {
            // Alterado: o vínculo agora exige que a pessoa tenha confirmado o e-mail da conta
            TempData["Sucesso"] = "Usuário cadastrado. Para ele acessar, peça que crie a conta e confirme o e-mail; depois vincule pelo e-mail na edição.";
            return RedirectToAction(nameof(Index));
        }

        // Alterado: aqui só chega o primeiro ADM (o cadastro próprio virou solicitação)
        TempData["Sucesso"] = "Você é o administrador do sistema.";
        return RedirectToAction("Index", "Perfil");
    }

    // Novo (auditoria A1/A6): grava o pedido de cadastro da conta logada. O e-mail é o da conta (o digitado é
    // ignorado) e a função fica para o ADM escolher na aprovação
    private async Task<IActionResult> CriarSolicitacaoAsync(Usuario dados, string userId)
    {
        // Uma solicitação por conta: quem já enviou espera a resposta do ADM
        if (await _context.SolicitacoesCadastro.AnyAsync(s => s.AppUserId == userId))
        {
            TempData["Erro"] = "Sua solicitação de cadastro já foi enviada e aguarda um administrador.";
            return RedirectToAction("Index", "Home");
        }

        ModelState.Remove(nameof(Usuario.Email));
        ModelState.Remove(nameof(Usuario.FuncaoId));
        var conta = await _userManager.FindByIdAsync(userId);
        dados.Email = conta?.Email ?? string.Empty;
        dados.FuncaoId = null;

        var solicitacao = new SolicitacaoCadastro
        {
            AppUserId = userId,
            Name = dados.Name?.Trim() ?? string.Empty,
            Phone = dados.Phone?.Trim() ?? string.Empty,
            CPF = dados.CPF?.Trim() ?? string.Empty,
            CriadaEm = DateTime.Now
        };
        // Limites de tamanho da tabela de solicitação (os campos têm os mesmos nomes do formulário)
        if (ModelState.IsValid)
            TryValidateModel(solicitacao);

        // Mesma checagem de antes: CPF que já tem cadastro de usuário
        if (await _context.Usuarios.AnyAsync(u => u.CPF == dados.CPF))
            ModelState.AddModelError("CPF", "Já existe um usuário cadastrado com este CPF.");

        if (!ModelState.IsValid)
        {
            await PrepararFormulario(dados);
            return View(dados);
        }

        _context.SolicitacoesCadastro.Add(solicitacao);
        try
        {
            await _context.SaveChangesAsync();
        }
        catch (DbUpdateException)
        {
            // Dois envios ao mesmo tempo da mesma conta: o índice único de AppUserId barra o segundo
            TempData["Erro"] = "Sua solicitação de cadastro já foi enviada e aguarda um administrador.";
            return RedirectToAction("Index", "Home");
        }

        TempData["Sucesso"] = "Solicitação enviada. Um administrador vai analisar seu cadastro e liberar sua função.";
        return RedirectToAction("Index", "Home");
    }

    // POST: USUARIO/Vincular/5 — o ADM liga o cadastro à conta de acesso que tem aquele e-mail
    [HttpPost]
    [ValidateAntiForgeryToken]
    [Authorize(Policy = Politicas.Admin)]
    public async Task<IActionResult> Vincular(int usuarioid, string email)
    {
        var usuario = await _context.Usuarios.FindAsync(usuarioid);
        if (usuario == null)
        {
            return NotFound();
        }

        var conta = string.IsNullOrWhiteSpace(email) ? null : await _userManager.FindByEmailAsync(email.Trim());
        if (conta == null)
        {
            TempData["Erro"] = "Nenhuma conta de acesso tem esse e-mail. Peça para a pessoa criar a conta primeiro.";
            return RedirectToAction(nameof(Edit), new { usuarioid });
        }

        // Novo (auditoria A1): só vincula conta com o e-mail confirmado, qualquer que seja a função do cadastro.
        // Sem isso, quem registrasse antes o e-mail de outra pessoa herdava o cadastro dela (nome, CPF, histórico e função)
        if (!conta.EmailConfirmed)
        {
            TempData["Erro"] = "Essa conta ainda não confirmou o e-mail. Peça para a pessoa entrar no sistema e confirmar pelo link enviado ao e-mail dela; depois vincule de novo.";
            return RedirectToAction(nameof(Edit), new { usuarioid });
        }

        // Uma conta só pode estar ligada a um cadastro
        if (await _context.Usuarios.AnyAsync(u => u.AppUserId == Guid.Parse(conta.Id) && u.UsuarioId != usuarioid))
        {
            TempData["Erro"] = "Essa conta já está vinculada a outro cadastro.";
            return RedirectToAction(nameof(Edit), new { usuarioid });
        }

        usuario.AppUserId = Guid.Parse(conta.Id);
        // Novo: a solicitação de cadastro que essa conta tivesse enviado perde o sentido (ela já tem cadastro)
        _context.SolicitacoesCadastro.RemoveRange(_context.SolicitacoesCadastro.Where(s => s.AppUserId == conta.Id));
        await _context.SaveChangesAsync();
        TempData["Sucesso"] = "Conta vinculada. A pessoa já pode entrar com o e-mail " + conta.Email + ".";
        return RedirectToAction(nameof(Edit), new { usuarioid });
    }

    // GET: USUARIO/Edit/5
    [Authorize(Policy = Politicas.Admin)]
    public async Task<IActionResult> Edit(int? usuarioid)
    {
        if (usuarioid == null)
        {
            return NotFound();
        }

        var usuario = await _context.Usuarios.FindAsync(usuarioid);
        if (usuario == null)
        {
            return NotFound();
        }

        await PrepararFormulario(usuario);
        return View(usuario);
    }

    // POST: USUARIO/Edit/5
    [HttpPost]
    [ValidateAntiForgeryToken]
    [Authorize(Policy = Politicas.Admin)]
    public async Task<IActionResult> Edit(int? usuarioid, [Bind("UsuarioId,Name,Email,Phone,CPF,FuncaoId")] Usuario usuario)
    {
        if (usuarioid != usuario.UsuarioId)
        {
            return NotFound();
        }

        // Carrega o registro real: só os campos do formulário mudam (o vínculo com a conta fica intacto)
        var existente = await _context.Usuarios.FindAsync(usuario.UsuarioId);
        if (existente == null)
        {
            return NotFound();
        }

        if (usuario.FuncaoId == null)
        {
            ModelState.AddModelError("FuncaoId", "Escolha a função do usuário.");
        }

        if (await _context.Usuarios.AnyAsync(u => u.CPF == usuario.CPF && u.UsuarioId != usuario.UsuarioId))
        {
            ModelState.AddModelError("CPF", "Já existe um usuário cadastrado com este CPF.");
        }

        // Ninguém tira a própria função ADM: senão pode ficar sem acesso ao sistema
        var euMesmo = existente.AppUserId == Guid.Parse(User.FindFirstValue(ClaimTypes.NameIdentifier) ?? Guid.Empty.ToString());
        if (euMesmo && usuario.FuncaoId != existente.FuncaoId)
        {
            ModelState.AddModelError("FuncaoId", "Você não pode trocar a própria função.");
        }

        // Não tira a função ADM do último administrador
        if (existente.FuncaoId == Politicas.FuncaoAdminId && usuario.FuncaoId != Politicas.FuncaoAdminId
            && await ContarAdministradoresAsync() <= 1)
        {
            ModelState.AddModelError("FuncaoId", "Este é o último administrador: deixe outro ADM antes de trocar esta função.");
        }

        // Novo (auditoria A1): passar alguém para ADM ou Vendedor exige o e-mail da conta confirmado.
        // Só na troca de função: editar o telefone de um vendedor antigo continua possível (o acesso dele fica pausado
        // pelo filtro até confirmar). Cadastro sem conta pode receber a função: o Vincular é que exige a confirmação
        if (usuario.FuncaoId != existente.FuncaoId && Politicas.ExigeEmailConfirmado(usuario.FuncaoId) && existente.AppUserId != null)
        {
            var conta = await _userManager.FindByIdAsync(existente.AppUserId.Value.ToString());
            if (conta != null && !conta.EmailConfirmed)
            {
                ModelState.AddModelError("FuncaoId", "A conta desta pessoa ainda não confirmou o e-mail. Para ADM ou Vendedor, ela precisa confirmar antes.");
            }
        }

        if (!ModelState.IsValid)
        {
            // Novo: o formulário não traz o AppUserId; sem ele a tela de erro mostraria "Sem conta de acesso"
            usuario.AppUserId = existente.AppUserId;
            await PrepararFormulario(usuario);
            return View(usuario);
        }

        existente.Name = usuario.Name;
        existente.Email = usuario.Email;
        existente.Phone = usuario.Phone;
        existente.CPF = usuario.CPF;
        existente.FuncaoId = usuario.FuncaoId;

        await _context.SaveChangesAsync();
        TempData["Sucesso"] = "Dados do usuário atualizados.";
        return RedirectToAction(nameof(Index));
    }

    // GET: USUARIO/Delete/5
    [Authorize(Policy = Politicas.Admin)]
    public async Task<IActionResult> Delete(int? usuarioid)
    {
        if (usuarioid == null)
        {
            return NotFound();
        }

        var usuario = await _context.Usuarios
            .Include(u => u.Funcao)
            .FirstOrDefaultAsync(m => m.UsuarioId == usuarioid);
        if (usuario == null)
        {
            return NotFound();
        }

        return View(usuario);
    }

    // POST: USUARIO/Delete/5
    [HttpPost, ActionName("Delete")]
    [ValidateAntiForgeryToken]
    [Authorize(Policy = Politicas.Admin)]
    public async Task<IActionResult> DeleteConfirmed(int? usuarioid)
    {
        var usuario = await _context.Usuarios.Include(u => u.Funcao).FirstOrDefaultAsync(u => u.UsuarioId == usuarioid);
        if (usuario == null)
        {
            return RedirectToAction(nameof(Index));
        }

        // Ninguém apaga o próprio cadastro nem o último ADM (o sistema ficaria sem administrador)
        var euMesmo = usuario.AppUserId == Guid.Parse(User.FindFirstValue(ClaimTypes.NameIdentifier) ?? Guid.Empty.ToString());
        if (euMesmo)
        {
            ModelState.AddModelError(string.Empty, "Você não pode excluir o próprio cadastro.");
            return View("Delete", usuario);
        }
        if (usuario.FuncaoId == Politicas.FuncaoAdminId && await ContarAdministradoresAsync() <= 1)
        {
            ModelState.AddModelError(string.Empty, "Este é o último administrador. Crie ou libere outro ADM antes de excluir.");
            return View("Delete", usuario);
        }

        // Novo: quem tem pedido, compra ou venda no histórico não pode ser apagado (as chaves são Restrict).
        // Antes o banco recusava e a tela mostrava erro 500
        var temHistorico = await _context.Pedidos.AnyAsync(p => p.CompradorId == usuario.UsuarioId || p.DecididoPorId == usuario.UsuarioId)
            || await _context.Compras.AnyAsync(c => c.CompradorId == usuario.UsuarioId)
            || await _context.Vendas.AnyAsync(v => v.CompradorId == usuario.UsuarioId || v.VendedorId == usuario.UsuarioId);
        if (temHistorico)
        {
            ModelState.AddModelError(string.Empty, "Este usuário tem pedidos, compras ou vendas registrados e não pode ser excluído. Para tirar o acesso, troque a função dele.");
            return View("Delete", usuario);
        }

        _context.Usuarios.Remove(usuario);
        await _context.SaveChangesAsync();
        TempData["Sucesso"] = "Usuário excluído.";
        return RedirectToAction(nameof(Index));
    }

    // Monta o seletor de função conforme quem está logado; quem não é ADM não vê o seletor
    private async Task PrepararFormulario(Usuario usuario)
    {
        var ehAdmin = await EhAdminAsync();
        // Alterado (auditoria A2): o bootstrap do primeiro ADM agora exige o e-mail confirmado
        var primeiroAdmin = !ehAdmin && usuario.UsuarioId == 0 && await SituacaoPrimeiroAdminAsync() == PrimeiroAdmin.Pode;
        ViewBag.PodeDefinirFuncao = ehAdmin || primeiroAdmin;
        ViewBag.EhNovo = usuario.UsuarioId == 0;
        // Novo (auditoria A6): no cadastro próprio, o e-mail mostrado é o da conta e não pode ser trocado no formulário
        ViewBag.EmailDaConta = ehAdmin ? null : (await _userManager.GetUserAsync(User))?.Email;

        // E-mail da conta de acesso ligada a este cadastro, para o ADM conferir o vínculo
        // Alterado: também diz se esse e-mail foi confirmado (ADM e Vendedor precisam dele confirmado)
        var conta = usuario.AppUserId == null ? null : await _userManager.FindByIdAsync(usuario.AppUserId.ToString()!);
        ViewBag.ContaEmail = conta?.Email;
        ViewBag.ContaEmailConfirmado = conta?.EmailConfirmed == true;

        var funcoes = await _context.Funcoes.OrderBy(f => f.FuncaoId).ToListAsync();
        ViewData["FuncaoId"] = new SelectList(funcoes, "FuncaoId", "Name", usuario.FuncaoId);
    }

    private async Task<bool> EhAdminAsync()
    {
        return (await _authorizationService.AuthorizeAsync(User, Politicas.Admin)).Succeeded;
    }

    private async Task<int> ContarAdministradoresAsync()
    {
        return await _context.Usuarios.CountAsync(u => u.FuncaoId == Politicas.FuncaoAdminId);
    }

    // Bootstrap: só quando não existe nenhum ADM e o e-mail da conta é o configurado em appsettings
    // Alterado (auditoria A2): o e-mail precisa estar confirmado. Como o link de confirmação só vale com a própria conta
    // logada (ConfirmEmail), quem registra antes o e-mail do dono nunca consegue confirmar e não vira ADM
    private async Task<PrimeiroAdmin> SituacaoPrimeiroAdminAsync()
    {
        var emailConfigurado = _configuracao["Sistema:EmailPrimeiroAdmin"];
        if (string.IsNullOrWhiteSpace(emailConfigurado))
            return PrimeiroAdmin.NaoSeAplica;
        if (await ContarAdministradoresAsync() > 0)
            return PrimeiroAdmin.NaoSeAplica;

        var identityUser = await _userManager.GetUserAsync(User);
        if (!string.Equals(identityUser?.Email, emailConfigurado.Trim(), StringComparison.OrdinalIgnoreCase))
            return PrimeiroAdmin.NaoSeAplica;
        return identityUser!.EmailConfirmed ? PrimeiroAdmin.Pode : PrimeiroAdmin.PrecisaConfirmarEmail;
    }
}
