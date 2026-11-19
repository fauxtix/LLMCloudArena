# Política de Segurança

Este repositório é um **laboratório pessoal auto-hospedado**. Não existe um serviço público
alojado pelos autores: cada utilizador corre a sua própria instância. Ainda assim, o projeto
lida com credenciais de terceiros, pelo que estas regras se aplicam.

## Credenciais

- **Nunca** commite `cloud_arena.db` nem `appsettings.Local.json` — a base local contém as
  chaves de API e o ficheiro de overrides pode conter configuração sensível. Ambos estão no
  `.gitignore`.
- **Nunca** cole chaves de API em issues, discussions ou pull requests (incluindo capturas
  de ecrã e logs).
- As chaves vivem na tabela `Configuracoes` (na máquina do utilizador) ou em
  `dotnet user-secrets`, nunca em ficheiros versionados.
- Se uma chave for exposta, **revogue-a imediatamente** no provider e crie outra. Apagar o
  commit não é suficiente: o histórico e as caches podem manter o conteúdo acessível.

## Reportar uma vulnerabilidade

**Não abra um issue público.** Use **GitHub → Security → Report a vulnerability**
(*private advisory*) ou contacte o maintainer por mensagem privada.

Inclua, se possível:

- versão ou commit afectado (`git rev-parse --short HEAD`);
- passos para reproduzir;
- impacto esperado;
- sugestão de correção.

Não inclua chaves, dados pessoais nem a base de dados no relatório.

## Versões suportadas

Apenas a `master` actual. Não há backports nem garantia de suporte.

## Recomendações para quem corre a app

- Correr em `localhost` ou numa rede privada; não expor publicamente sem autenticação
  (a app não tem login nem multi-utilizador).
- Manter o .NET actualizado.
- Rever a página **Logs** (`/logs`) e apagar dados sensíveis quando necessário.

---

## English summary

- Never commit `cloud_arena.db` or `appsettings.Local.json` (API keys live there).
- Never paste API keys into issues, discussions or pull requests.
- If a key is exposed, **revoke it at the provider immediately** — deleting a commit is not
  enough, because history and caches may keep the content reachable.
- Report vulnerabilities privately via **GitHub → Security → Report a vulnerability**.
- Only the current `master` is supported.
- Run the app on localhost or a private network (no authentication is built in).
