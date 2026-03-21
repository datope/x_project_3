# Доступ к GitHub (clone / push)

## Публичный репозиторий

Если репо **public**, достаточно:

```bash
git clone https://github.com/datope/f4menu-web.git
```

Логин **не нужен** для `git clone` и `git pull`.

## Push или приватный репозиторий

### Вариант A — HTTPS + Personal Access Token (PAT)

1. GitHub → **Settings** → **Developer settings** → **Personal access tokens**
2. Создать token с правом **`repo`** (для приватных репо)
3. При `git push` вместо пароля вставить **token**

```bash
git remote set-url origin https://<TOKEN>@github.com/datope/f4menu-web.git
```

(Не коммить в репо URL с токеном.)

### Вариант B — SSH

```bash
ssh-keygen -t ed25519 -C "your@email"
# Добавить содержимое .pub в GitHub → Settings → SSH keys
git remote set-url origin git@github.com:datope/f4menu-web.git
```

### Вариант C — GitHub CLI

```bash
winget install GitHub.cli
gh auth login
```

Дальше `gh` сам настроит `git` для HTTPS или SSH.
