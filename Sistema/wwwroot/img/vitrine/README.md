# Imagens da home pública (`wwwroot/img/vitrine`)

Procedência das imagens usadas em `Views/Home/_Vitrine.cshtml`. Mesma regra do traçado do IBGE
documentado no `Views/Desempenho/_MapaBrasil.cshtml`: **arquivo local, origem, licença e data**.

Regras desta pasta (alteradas em 2026-12-27, RF9 do `docs/redesign/parecer-home-fotos.md`): são aceitas
**duas origens**, e nenhuma outra.

1. **Acervo livre.**
   - Só fonte de uso livre comercial. As que estão aqui são **domínio público**, via Wikimedia Commons.
     Sem licença *share-alike* (CC BY-SA): a página é pública e não deve herdar obrigação de
     relicenciamento.
   - Sem procedência conferida, a imagem não entra. Se não der para abrir a página de origem e ler a
     licença, não use o arquivo.
2. **Gerada por IA.**
   - Registrar: ferramenta, data, quem gerou (só "o dono"), descrição do pedido, tamanho original,
     recorte e a data em que os termos de uso foram conferidos.
   - Sem pessoa identificável, marca ou lugar real.
   - **Nunca** usar como foto de produto à venda, de cliente ou da loja verdadeira.
   - O crédito na página é obrigatório ("Imagens ilustrativas geradas com IA.").
   - A marca ✦ do gerador não é apagada, retocada nem coberta.

Para as duas:

- **Teto de 300 KB por arquivo** e largura útil máxima de 1600 px. Toda foto entra com `width` e
  `height` no HTML (sem salto de layout) e, fora da primeira dobra, com `loading="lazy"` e
  `decoding="async"`.
- Imagem trocada ganha **nome novo**, por causa do cache do navegador e da prévia de link.
- O crédito aparece na própria página, no rodapé (`.v-rodape-miudo`).

## Em uso

| Arquivo | Dimensões | Peso | Origem | Onde aparece |
| --- | --- | --- | --- | --- |
| `mercearia-balcao-manha.jpg` | 896 × 1060 | 196 KB | IA | Capa, em todas as telas |
| `mercearia-prateleiras.jpg` | 476 × 1080 | 126 KB | IA | Catálogo, a partir de 700 px |
| `mercearia-prateleiras-faixa.jpg` | 600 × 400 | 62 KB | IA | Catálogo, abaixo de 700 px |
| `mercearia-etiqueta-caderno.jpg` | 896 × 780 | 152 KB | IA | "O balcão continua" |
| `mercearia-fachada-noite.jpg` | 1376 × 768 | 240 KB | IA | Rodapé, a partir de 700 px |
| `mercearia-fachada-noite-cel.jpg` | 770 × 768 | 154 KB | IA | Rodapé, abaixo de 700 px |
| `og-loja-balcao.jpg` | 1200 × 630 | 109 KB | IA + marca | Prévia de link (`og:image`) |
| `mapa-brasil.svg` | vetor | 50 KB | IBGE | "O que o Sistema faz" |

## Fora de uso desde 2026-12-27

Ficam na pasta por decisão do dono. A página não mostra mais nenhuma delas, e por isso o crédito delas
saiu do rodapé. Se alguma voltar, o crédito volta junto.

| Arquivo | Dimensões | Peso | Onde aparecia |
| --- | --- | --- | --- |
| `loja-rua-da-carioca.jpg` | 960 × 1267 | 246 KB | Capa |
| `tendinha-mangueira.jpg` | 900 × 1200 | 124 KB | Catálogo |
| `armazem-mury.jpg` | 1600 × 900 | 186 KB | "O balcão continua" |
| `rua-da-quitanda.jpg` | 1500 × 844 | 252 KB | Rodapé |
| `og-home.jpg` | 1200 × 630 | 99 KB | Prévia de link |

---

# Geradas por IA

Vale para todas as `mercearia-*.jpg`:

- **Ferramenta:** Google Gemini, no Google AI Studio, modelo Nano Banana 2 Lite.
- **Geradas em:** 2026-12-12. **Por:** o dono.
- **Termos de uso conferidos em:** 2026-12-27, nos termos adicionais da API do Gemini
  (https://aistudio.google.com/docs/terms, em vigor desde 2026-03-23). O que interessa aqui: o Google
  declara que não reivindica a propriedade do conteúdo gerado, avisa que pode gerar conteúdo parecido
  para outras pessoas e deixa com quem gera a responsabilidade pelo uso. O texto não fala da marca ✦.
  É leitura de desenvolvedor, não parecer jurídico.
- **Marca ✦:** cada original traz a marca no canto inferior direito. Ela aparece na
  `mercearia-fachada-noite.jpg` e fica como está. Nos outros recortes ela ficou fora pelo enquadramento;
  nada foi apagado nem retocado. Recorte novo pode trazê-la de volta.
- **Edição (reproduzível):** só recorte, sem redimensionar, e JPEG qualidade 92.

| Arquivo | Pedido (resumo da cena) | Original | Recorte |
| --- | --- | --- | --- |
| `mercearia-balcao-manha.jpg` | Balcão de madeira de uma mercearia de bairro, de manhã, com a porta de enrolar meio aberta, sineta, pão, pote de balas e uma etiqueta amarela em branco | PNG 896 × 1200 | `x=0 y=40 w=896 h=1060` |
| `mercearia-prateleiras.jpg` | Parede de prateleiras com potes, latas e garrafas, e etiquetas amarelas na borda | PNG 896 × 1200 | `x=420 y=20 w=476 h=1080` |
| `mercearia-prateleiras-faixa.jpg` | A mesma foto acima | PNG 896 × 1200 | `x=296 y=190 w=600 h=400` |
| `mercearia-etiqueta-caderno.jpg` | Mãos amarrando a etiqueta amarela num pote de café, com um caderno velho fechado ao lado | PNG 896 × 1200 | `x=0 y=190 w=896 h=780` |
| `mercearia-fachada-noite.jpg` | Fachada da mercearia ao anoitecer, luz acesa dentro, calçada de pedra portuguesa | PNG 1376 × 768 | inteira |
| `mercearia-fachada-noite-cel.jpg` | A mesma foto acima | PNG 1376 × 768 | `x=395 y=0 w=770 h=768` |

**Cuidado com a `mercearia-balcao-manha.jpg`:** a página escreve o número de produtos em cima da etiqueta
em branco. A posição está no `.v-etiqueta-viva` (`vitrine.css`), em porcentagem desta imagem. Trocar a foto
ou o recorte obriga a refazer essa posição e a proporção do `.v-capa-quadro`.

## `og-loja-balcao.jpg`

Montagem de 1200 × 630: o logo (`wwwroot/img/logo.svg`), o texto "Vendas e estoque para loja de balcão" em
Geist e a `mercearia-balcao-manha.jpg` à direita. JPEG qualidade 90. Sem preço, produto do catálogo nem
número, de propósito: a prévia aparece em grupo de mensagens.

# Mapa

## `mapa-brasil.svg`

- **O que é:** mapa do Brasil por estado, com as cores de um exemplo fixo. Nenhum dado da loja.
- **Origem:** os traçados do `Views/Desempenho/_MapaBrasil.cshtml`, sem alteração: malha estadual do IBGE,
  API de malhas v3, baixada em 2026-11-11. Dados abertos, uso livre com citação da fonte. A página cita
  "Traçado do mapa: IBGE." no rodapé.
- **Como usar:** por `<use href="…/mapa-brasil.svg#mapa">`, com o `viewBox` do `_MapaBrasil`. As cores são
  atributos que apontam para os tokens `--mapa-*`; por isso ele segue o tema. Dentro de um `<img>` ele
  sairia preto.

---

# Acervo livre (fora de uso)

## `loja-rua-da-carioca.jpg`

- **O que é:** fachada da Loja de calçados Casa Atlas, Rua da Carioca, Rio de Janeiro, com a vitrine
  cheia e pedestres na calçada.
- **Autor:** campo "Author" do Commons: **Núcleo de digitalização / IMS**; acervo do **Instituto
  Moreira Salles**. (A página tem a categoria oculta "Photographs by Augusto Malta", mas Augusto Malta
  **não** está no campo de autor — por isso o crédito da página cita o acervo, e não o fotógrafo, ao
  contrário do que dizia o comentário da versão antiga da vitrine.)
- **Fonte:** Wikimedia Commons.
- **URL:** https://commons.wikimedia.org/wiki/File:Rua_da_Carioca,_com_destaque_para_a_Loja_de_cal%C3%A7ados_Casa_Atlas,_Acervo_do_Instituto_Moreira_Salles.jpg
- **Licença:** **domínio público** — etiqueta `PD-1923` ("public domain in the United States",
  publicada antes de 1931). Atribuição sugerida pela própria página: "Public domain / Instituto
  Moreira Salles Collection". Não é Creative Commons.
- **Data da foto:** entre c. 1910 e c. 1920.
- **Licença conferida em:** 2026-11-13, lendo a página do Commons (a versão antiga do `_Vitrine.cshtml`
  dizia "Public Domain Mark 1.0", que é a etiqueta da outra foto, não desta).
- **Baixada em:** 2026-10-31 (já estava versionada no git desde o commit `d04544d`).
- **Edição:** nenhuma nesta rodada; o arquivo continua byte a byte igual ao que estava no repositório.

## `armazem-mury.jpg`

- **O que é:** interior do armazém de secos e molhados da família Mury, Nova Friburgo (RJ), começo do
  século XX: prateleiras de garrafas e caixas, balcão de madeira com balança e o dono sentado à mesa
  com os papéis, ao lado de um menino. **É a foto do caderno em cima do balcão** — a imagem que
  sustenta a frase "o balcão continua, o caderno não".
- **Autor:** fotógrafo desconhecido; acervo particular da família Mury (divulgação por Janaína Botelho,
  blog "História e Memória de Nova Friburgo").
- **Fonte:** Wikimedia Commons.
- **URL:** https://commons.wikimedia.org/wiki/File:Armaz%C3%A9m_da_Fam%C3%ADlia_Mury_em_1916_-_Nova_Friburgo.jpg
- **Licença:** domínio público — **Public Domain Mark 1.0** (https://creativecommons.org/publicdomain/mark/1.0/),
  mais as etiquetas `PD-Brazil` e `PD-1923`.
- **Data da foto:** **em conflito na própria fonte** — o nome do arquivo e os metadados dizem 1916; o
  campo "Date" do resumo diz "por volta de 1930?". Por isso a legenda na página escreve só
  "começo do século XX", e não um ano.
- **Licença conferida em:** 2026-11-13, lendo a página do Commons.
- **Baixada em:** 2026-10-31 (já estava versionada no git desde o commit `d04544d`).
- **Edição:** nenhuma nesta rodada; arquivo igual ao do repositório. O recorte em retrato do palco é
  feito no CSS (`object-fit: cover` + `object-position`), não no arquivo.

## `tendinha-mangueira.jpg`

- **O que é:** interior da Tendinha, armazém de secos e molhados na Mangueira, Rio de Janeiro, 1926:
  prateleiras lotadas de mercadoria, caixa registradora e fregueses no balcão.
- **Autor:** Raymundo de Castro.
- **Fonte:** Wikimedia Commons.
- **URL:** https://commons.wikimedia.org/wiki/File:Tendinha_Armaz%C3%A9m_Secos_e_Molhados_na_Mangueira.jpg
- **Licença:** domínio público (Public Domain Mark 1.0) — https://creativecommons.org/publicdomain/mark/1.0/
- **Baixada em:** 2026-11-13.
- **Edição (reproduzível):** do original de 1920 × 1280, recorte `x=540 y=0 w=960 h=1280` (retrato 3:4,
  centrado no balcão), redimensionado para 900 × 1200 e salvo em JPEG qualidade 74 → 124 KB.

## `rua-da-quitanda.jpg`

- **O que é:** rua da Quitanda, Rio de Janeiro: fileira de lojas com o letreiro pintado
  "AO ESPELHO DE VENEZA — SOLIANI FERMO & C." e as portas de enrolar. Chapa de vidro digitalizada.
- **Autor:** Núcleo de digitalização / Instituto Moreira Salles (IMS).
- **Fonte:** Wikimedia Commons.
- **URL:** https://commons.wikimedia.org/wiki/File:Rua_da_Quitanda_-_3.jpg
- **Licença:** domínio público (Public Domain Mark 1.0) — https://creativecommons.org/publicdomain/mark/1.0/
- **Baixada em:** 2026-11-13.
- **Edição (reproduzível):** do original de 1920 × 2571, recorte `x=0 y=1020 w=1920 h=1080` (faixa
  central, onde está o letreiro — o rodapé escreve por cima das bordas de cima e de baixo),
  redimensionado para 1500 × 844 e salvo em JPEG qualidade 66 → 252 KB (q=72 dava 318 KB, acima do teto).
