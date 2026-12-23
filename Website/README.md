# Aurora Game Hub — Site oficial

Site estático responsivo em HTML, CSS e JavaScript puro. Não precisa de Node.js nem de banco de dados.

## Pré-visualizar no Windows
Abra index.html no navegador. Para simular hospedagem local:
`py -m http.server 8080` dentro desta pasta e acesse http://localhost:8080.

## Publicar grátis com GitHub Pages
1. Crie um repositório público no GitHub e envie o conteúdo do projeto.
2. Mantenha a pasta Website na raiz do repositório.
3. Em Settings > Pages, selecione GitHub Actions como fonte.
4. Envie a branch main. O workflow .github/workflows/pages.yml publica automaticamente a pasta Website.
5. O endereço ficará no formato https://SEU-USUARIO.github.io/NOME-DO-REPOSITORIO/.

Também pode hospedar a pasta Website em Netlify ou Cloudflare Pages como site estático.

## Atualizar o download
Substitua Website/downloads/AuroraGameHub-Alpha-0.4-Windows-x64.zip pela nova publicação e atualize Website/release.json, o texto da versão e as notas da página.

## Observações
- O site já contém o ZIP Alpha 0.4 na pasta downloads.
- Não existe domínio próprio configurado nem publicação pública realizada automaticamente.
- Para um domínio personalizado, registre o domínio e configure DNS no provedor escolhido.
- Não adicione tokens, senhas ou credenciais ao repositório.
- Atualize os avisos de versão e requisitos junto com cada release.
