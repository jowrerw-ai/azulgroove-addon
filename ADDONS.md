# Addons do Azul Groove Music

Addons dão ao app novas fontes de música (buscar, ouvir na hora e baixar), no estilo dos addons do Stremio.
O app em si não tem nenhum código de YouTube nos addons: cada fonte vive em um repositório do GitHub.

## Instalar
Configurações → **Addons** → cole `usuario/repositorio` (ou `https://github.com/usuario/repositorio`) → Instalar.
Também dá para colar o **JSON** de um addon do tipo `json`, ou o endereço de um `.json`.

O app lê o último **Release** do repositório. O release precisa ter:
- `manifest.json`
- (tipo `programa`) o `.exe` citado em `executavel`. O app só instala se o GitHub informar o sha256 do arquivo e ele conferir.

Antes de instalar, o app mostra nome, autor, o que o addon faz e a origem. Dados ficam em `%AppData%\AzulGroove\addons\<id>\`.

## manifest.json
| Campo | Descrição |
|---|---|
| `id` | letras minúsculas, números e hífen (2 a 40) |
| `nome`, `versao`, `autor`, `descricao` | textos mostrados ao usuário (`versao` no formato 1.2.3) |
| `tipo` | `"programa"` ou `"json"` |
| `executavel` | (programa) nome do `.exe` anexado ao release |
| `argumentos` | (programa) argumentos fixos da linha de comando |
| `acoes` | (programa) `buscar`, `resolver`, `baixar`, `preparar` |
| `sigla` | 2 a 3 letras mostradas quando o resultado não tem capa |
| `video` | `true` se o addon baixa vídeo (mostra o botão Vídeo) |
| `permissoes` | frases curtas mostradas na confirmação |
| `buscar` | (json) `url` com `{q}`, `itens` (caminho da lista), `campos` (id, titulo, artista, duracao, capa, url) |

## Tipo "programa" (protocolo)
O app abre o `.exe` **uma vez por pedido**, envia **uma linha JSON** pela entrada padrão e lê a saída padrão (**uma linha JSON por evento**, em UTF-8). Variável de ambiente: `AZUL_GROOVE_ADDON_DIR` (pasta do addon).

Pedidos:
```
{"acao":"buscar","q":"texto","limite":10}
{"acao":"resolver","url":"https://...","id":"..."}
{"acao":"baixar","url":"https://...","id":"...","titulo":"...","modo":"audio|video","pasta":"C:\\...\\Audio\\Nome"}
{"acao":"preparar"}
```
Eventos de saída:
```
{"tipo":"resultado","id":"...","titulo":"...","artista":"...","duracao":215,"capa":"https://...","url":"https://..."}   // buscar (url precisa ser http/https)
{"tipo":"stream","url":"https://..."}        // resolver: endereço direto do áudio
{"tipo":"progresso","pct":42,"texto":""}     // baixar/preparar
{"tipo":"arquivo","caminho":"C:\\...\\musica.mp3"}   // baixar: o arquivo precisa estar dentro de "pasta"
{"tipo":"erro","mensagem":"..."}
{"tipo":"fim"}                               // sempre por último, com código de saída 0
```
`duracao` pode ser número (segundos) ou texto (`3:35`).

## Tipo "json"
Não roda programa nenhum. O app faz um GET em `buscar.url` (trocando `{q}`), acha a lista em `buscar.itens` e monta cada resultado pelos `campos`
(caminhos com ponto, ex.: `artista.nome`). O campo `url` precisa ser um link direto de áudio: é o que toca e o que baixa. Veja `exemplos/addon-json-exemplo.json` no projeto do addon.

## Segurança
- Addons do tipo `programa` rodam com as mesmas permissões do seu usuário do Windows: instale só de quem você confia.
- O app confere o sha256 do `.exe` informado pelo GitHub e só baixa arquivos do mesmo repositório.
- O programa roda em processo separado (nunca dentro do app) e só quando você busca, ouve ou baixa.
