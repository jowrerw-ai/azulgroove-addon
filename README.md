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

## O que este addon traz para o app (versão 1.1.0)
- Busca, ouvir e baixar (YouTube e SoundCloud)
- Página **YouTube** no menu lateral: sincronizar playlists por link, testar link, áudio (MP3) ou vídeo (MP4)
- Seções **Em alta agora** (Recomendados) e **Vídeos recomendados** (Início e Recomendados)

Para publicar a 1.1.0: suba o código e crie a tag `v1.1.0` (o workflow compila e publica o release). No app, Addons → Procurar atualização.

## Testar sem o app
```
echo {"acao":"buscar","q":"daft punk","limite":3} | publish\AzulGrooveAddon-YtDlp.exe --fonte youtube
```
Cada linha da saída é um evento JSON (`resultado`, `progresso`, `stream`, `arquivo`, `erro`, `fim`).

## Publicar sem compilar no seu PC (GitHub Actions)
O arquivo `.github/workflows/release.yml` compila o `.exe` no GitHub. Para publicar uma versão: crie uma tag nova (ex.: `v1.0.1`) no repositório.
Em poucos minutos o release aparece com o `manifest.json` e o `AzulGrooveAddon-YtDlp.exe` anexados (aba **Actions** mostra o andamento).
