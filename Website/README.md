# Aurora Game Hub — site oficial

Site estático responsivo em HTML, CSS e JavaScript puro. Não precisa de Node.js nem de banco de dados.

## Pré-visualizar no Windows

Abra `index.html` no navegador. Para simular a hospedagem:

```powershell
py -m http.server 8080
```

Acesse http://localhost:8080.

## Publicação

O site é publicado pelo GitHub Actions a partir da pasta `Website`, na branch `main`.

Endereço: https://ruanrafinha31-tech.github.io/aurora-game-hub/

## Arquivos principais

- `index.html`: página inicial e link para o download atual.
- `novidades.html`: histórico da versão Alpha 0.4.2.
- `privacidade.html`: política de privacidade.
- `404.html`: página amigável para endereços inexistentes.
- `release.json`: metadados da versão publicada.
- `sitemap.xml` e `robots.txt`: arquivos básicos para indexação.
- `downloads/`: pacote Windows x64 e checksum SHA-256.

## Atualizar uma versão

1. Coloque o novo pacote em `Website/downloads/`.
2. Atualize o link e a versão em `index.html` e `novidades.html`.
3. Atualize `release.json` e `downloads/SHA256SUMS.txt`.
4. Verifique todos os links locais antes de enviar para a branch `main`.

Não adicione tokens, senhas ou credenciais ao repositório.
