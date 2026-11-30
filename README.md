# Addon yt-dlp para o Azul Groove Music (YouTube e SoundCloud)

Addon do tipo **programa**: o app chama o `AzulGrooveAddon-YtDlp.exe` quando você busca, ouve ou baixa, e ele
conversa com o app por JSON (veja o protocolo em `ADDONS.md`, dentro do projeto do app).
O próprio addon baixa o **yt-dlp** e o **ffmpeg** para a pasta dele na primeira vez e atualiza o yt-dlp no máximo 1 vez por dia.

## Compilar
```
build.bat
```
Gera `publish\AzulGrooveAddon-YtDlp.exe` (precisa do .NET 8 SDK).

## Publicar (um repositório por addon)
O mesmo programa serve para as duas fontes; o que muda é o `manifest.json`:

| Repositório (sugestão) | manifest.json |
|---|---|
| `Azul-Groove-Addon-YouTube` | `manifests/youtube.manifest.json` |
| `Azul-Groove-Addon-SoundCloud` | `manifests/soundcloud.manifest.json` |

Em cada repositório, crie um **Release** com dois arquivos anexados: o `manifest.json` (renomeado) e o `AzulGrooveAddon-YtDlp.exe`.
O app só instala se o GitHub informar o hash (sha256) do .exe, o que acontece automaticamente em releases novos.

## Instalar no app
Configurações → **Addons** → cole `github.com/SEU_USUARIO/Azul-Groove-Addon-YouTube` → Instalar.

## Atualizar
Suba um novo release com a `versao` maior no `manifest.json`. No app: Addons → Procurar atualização.

## Fontes de busca e sugestões (versão 1.3.0)
Dá para escolher em três lugares (todos mexem na mesma configuração): o cartão do addon em **Configurações → Addons**, o botão **Fontes** na busca da biblioteca e **Configurações → Fontes e sugestões de busca**.

**Fontes de busca** (chaves liga/desliga; pode ligar uma, duas ou todas, sempre sobra pelo menos uma):

| Fonte | O que faz |
|---|---|
| YouTube | Busca normal no YouTube (padrão) |
| YouTube Music (só músicas) | Busca só na seção de músicas do YouTube Music. Se não vier nada, o addon usa a busca normal do YouTube |
| SoundCloud | Busca no SoundCloud |

Com mais de uma ligada, os resultados vêm de todas ao mesmo tempo, intercalados e sem repetir a mesma faixa. Cada resultado aparece com o nome da plataforma certa e os downloads vão para a pasta dela. O botão Vídeo só aparece nas faixas que têm vídeo (não no SoundCloud).

**Sugestões de pesquisa** (lista que aparece enquanto você digita, junto das buscas recentes e da sua biblioteca): do YouTube (padrão), do Google ou desligadas. Para isso o texto digitado é enviado ao Google/YouTube; para não enviar nada, escolha Desligadas.

Se você já instalou o addon SoundCloud separado, não ligue SoundCloud aqui (os resultados apareceriam duas vezes).

> Precisa do Azul Groove com suporte a opções de addon (`Addons.cs`, `MainWindow.Addons.cs`, `MainWindow.Suggest.cs`, `MainWindow.YtSearch.cs` e `MainWindow.xaml`). Em versões antigas do app as opções não aparecem e o addon busca só no YouTube.

## O que este addon traz para o app (versão 1.3.0)
- Busca, ouvir e baixar (YouTube, YouTube Music e SoundCloud, conforme a **Fonte de busca**)
- Página **YouTube** no menu lateral: sincronizar playlists por link, testar link, áudio (MP3) ou vídeo (MP4)
- Seções **Em alta agora** (Recomendados) e **Vídeos recomendados** (Início e Recomendados)

Para publicar a 1.3.0: suba o código e crie a tag `v1.3.0` (o workflow compila e publica o release). No app, Addons → Procurar atualização.

## Testar sem o app
```
echo {"acao":"buscar","q":"daft punk","limite":3} | publish\AzulGrooveAddon-YtDlp.exe --fonte youtube
echo {"acao":"sugerir","q":"daft pu"} | publish\AzulGrooveAddon-YtDlp.exe --fonte youtube
echo {"acao":"buscar","q":"daft punk","limite":6,"config":{"fontes":"youtube,soundcloud"}} | publish\AzulGrooveAddon-YtDlp.exe --fonte youtube
```
Cada linha da saída é um evento JSON (`resultado`, `progresso`, `stream`, `arquivo`, `erro`, `fim`).

## Publicar sem compilar no seu PC (GitHub Actions)
O arquivo `.github/workflows/release.yml` compila o `.exe` no GitHub. Para publicar uma versão: crie uma tag nova (ex.: `v1.0.1`) no repositório.
Em poucos minutos o release aparece com o `manifest.json` e o `AzulGrooveAddon-YtDlp.exe` anexados (aba **Actions** mostra o andamento).
