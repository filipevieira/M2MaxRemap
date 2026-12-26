# Contribuindo com o M2MaxRemap

Sugestões de recursos, dicas, relatos de bugs e Pull Requests são muito bem-vindos!

## Como sugerir ideias ou reportar problemas
- Abra uma **Issue** no GitHub usando os templates de **Bug Report** ou **Feature Request**.
- Para bugs, informe sua versão do Windows (10/11), se o app alvo estava rodando como Administrador e quais perfis estavam ativos.

## Como fazer Fork e enviar um Pull Request
1. Faça um **Fork** deste repositório.
2. Clone o seu fork via SSH ou HTTPS:
   ```bash
   git clone git@github.com:<seu-usuario>/M2MaxRemap.git
   cd M2MaxRemap
   ```
3. Crie uma branch para sua melhoria:
   ```bash
   git checkout -b feat/minha-melhoria
   ```
4. Compile e teste localmente com o **.NET 8 SDK**:
   ```powershell
   dotnet build M2MaxRemap.csproj -c Release
   ```
5. Faça commit e abra um **Pull Request** descrevendo claramente a alteração.
