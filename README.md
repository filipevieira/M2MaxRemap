# M2MaxRemap

[![Release](https://img.shields.io/github/v/release/filipevieira/M2MaxRemap?color=D9531E&label=Release)](https://github.com/filipevieira/M2MaxRemap/releases/tag/v1.0.2)
[![License: MIT](https://img.shields.io/badge/License-MIT-blue.svg)](LICENSE)
[![Platform](https://img.shields.io/badge/Platform-Windows%2010%2F11%20x64-0078D6)](https://github.com/filipevieira/M2MaxRemap)
[![.NET 8](https://img.shields.io/badge/.NET-8.0%20WPF-512BD4)](https://dotnet.microsoft.com/)

Utilitário **portátil** para Windows criado para personalizar e remapear os botões do **Mouse Vertical Monster Airmars M2 MAX**, com troca automática de perfis por aplicativo, detecção inteligente de vídeo/streaming na aba ativa do navegador e alternância rápida pela bandeja do sistema.

<p align="center">
  <img src="docs/screenshot-main.jpg" alt="M2MaxRemap — Interface Principal" width="820"/>
</p>

---

## Principais Recursos

- **100% Portátil (`.exe` único):** não precisa de instalador nem privilégios de administrador. Todas as configurações ficam em `profiles.json` ao lado do executável — ideal para usar também no computador da empresa.
- **Modo `Automático (Padrão)`:**
  - **Apps comuns:** mantém `Clique normal` no botão do meio, Voltar e Avançar.
  - **Windows Explorer (`explorer.exe`):** Voltar e Avançar navegam níveis de pasta (`Alt+←` / `Alt+→`, ou `Alt+↑` para subir um nível).
  - **Navegadores com vídeo (`Streaming (Navegadores)`):** ativa automaticamente em Chrome, Edge, Brave, Firefox, Opera, Vivaldi ou Arc **somente quando a aba em foco está reproduzindo mídia** (`Espaço` para Play/Pause, `←` e `→` para retroceder/avançar). Ao mudar para uma aba de documento (Word, Google Docs etc.), volta na hora para a navegação normal.
- **Gravador de atalhos personalizado:** capture qualquer combinação (`Ctrl+Alt+I`, `Enter`, setas, controles de mídia etc.).
- **Bandeja do sistema (perto do relógio):**
  - **Scroll do mouse** diretamente em cima do ícone `M2` alterna entre os perfis manuais (igual ao controle de volume do Windows).
  - **Clique esquerdo** abre o seletor flutuante; **duplo clique** abre a janela principal.
- **Multi-idioma:** interface preparada em **Português (Brasil)** e **English** (em Configurações `⚙`).

---

## Tecnologias Utilizadas

| Camada | Tecnologia |
| :--- | :--- |
| Linguagem & Runtime | **C# 12** / **.NET 8** (`net8.0-windows10.0.19041.0`) |
| Interface Desktop | **WPF (Windows Presentation Foundation)** com `WindowChrome` personalizado |
| Hooks & Injeção Win32 | `user32.dll` (`SetWindowsHookEx` `WH_MOUSE_LL` / `WH_KEYBOARD_LL`, `SendInput`, `MapVirtualKey`, `GetForegroundWindow`, `GetWindowText`) |
| Bandeja & Hit-Test | `System.Windows.Forms.NotifyIcon` + `shell32.dll` (`Shell_NotifyIconGetRect`) |
| Detecção de Mídia (Streaming) | **Windows Runtime (WinRT)** `GlobalSystemMediaTransportControlsSessionManager` |
| Persistência | `System.Text.Json` (`profiles.json` portátil) + Registro `HKCU` (autostart opcional) |

---

## Download (Release v1.0.2)

Baixe o executável portátil pronto na aba **[Releases](https://github.com/filipevieira/M2MaxRemap/releases/tag/v1.0.2)**:

- Arquivo: `M2MaxRemap.exe` (`win-x64` self-contained)
- **SHA-256 (`v1.0.2`):** `86713DC66B5E94756F713AC89228B0754BC14DCA55A5E446E411C73660BB079E`

Para validar a integridade no PowerShell após baixar:
```powershell
Get-FileHash .\M2MaxRemap.exe -Algorithm SHA256
```

---

## Como Compilar do Zero

### Pré-requisitos
- Windows 10 (19041+) ou Windows 11
- **.NET 8 SDK** ([download](https://dotnet.microsoft.com/download/dotnet/8.0) ou `winget install Microsoft.DotNet.SDK.8`)

### Clonar o repositório

Via **SSH**:
```bash
git clone git@github.com:filipevieira/M2MaxRemap.git
cd M2MaxRemap
```

Via **HTTPS**:
```bash
git clone https://github.com/filipevieira/M2MaxRemap.git
cd M2MaxRemap
```

### Build de desenvolvimento
```powershell
dotnet build M2MaxRemap.csproj -c Release
```

### Gerar `.exe` único portátil (`win-x64`)
```powershell
dotnet publish M2MaxRemap.csproj -c Release -r win-x64 --self-contained true -p:PublishSingleFile=true -p:IncludeNativeLibrariesForSelfExtract=true -o publish
```
O executável será gerado em `publish\M2MaxRemap.exe`.

---

## Limitações Conhecidas

- **Apps como Administrador (UIPI):** por segurança do Windows, janelas executadas com elevação não recebem eventos injetados por um processo de usuário comum.
- **Botões de firmware do M2 MAX:** os botões físicos `DPI`, `M` (2.4G/BT) e a roda lateral `Select function` são gerenciados internamente pelo firmware do mouse.
- **Botões `Copy` e `Paste`:** enviam `Ctrl+C` e `Ctrl+V` fixos em hardware e acendem como indicadores visuais na ilustração durante o teste ao vivo.

---

## Contribuições, Issues e Forks

Encontrou um bug, tem alguma dica ou quer sugerir um novo recurso?
- Abra uma **[Issue](https://github.com/filipevieira/M2MaxRemap/issues)**!
- Fique à vontade para fazer um **Fork** e enviar um **Pull Request** seguindo o [CONTRIBUTING.md](CONTRIBUTING.md).

## Licença

Distribuído sob a licença **MIT** — veja o arquivo [LICENSE](LICENSE) para mais detalhes.
