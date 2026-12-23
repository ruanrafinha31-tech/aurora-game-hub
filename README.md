# AURORA GAME HUB — Alpha 0.4

Launcher independente para Windows 10/11 x64, feito em C# / WPF / .NET 11.

## Aplicativo
- Coverflow Aurora e modo Moderno em grade.
- Biblioteca local, cadastro/edição, capas, favoritos, coleções, filtros, pesquisa e ordenação.
- Inicialização de EXEs e URIs de lojas.
- Importação/exportação JSON e backup manual.
- Busca manual de executáveis e arrastar/soltar.
- Steam: importação de manifestos locais, bibliotecas adicionais, URI de inicialização e tentativa de baixar capas.
- Epic Games: importador experimental baseado em manifestos locais.
- Preferências de interface e tela cheia.

## Site oficial (arquivos prontos)
A pasta Website contém o site estático responsivo:
- index.html, estilos e scripts.
- páginas de novidades e privacidade.
- release.json, favicon e pasta downloads com o ZIP Windows.
- workflow GitHub Pages em .github/workflows/pages.yml.

Para publicar gratuitamente, crie um repositório GitHub, envie o projeto e configure Settings > Pages para GitHub Actions. O workflow publica automaticamente a pasta Website. Consulte Website/README.md.

## Downloads gerados
- AuroraGameHub-Alpha-0.4-Windows-x64.zip — aplicativo portátil.
- AuroraGameHub-Website-Alpha-0.4.zip — site pronto para hospedagem estática.
- AuroraGameHub-Source-Alpha-0.4.zip — código-fonte e arquivos do site.

## Pastas e dados
- Dados: %LOCALAPPDATA%\AuroraGameHub
- Publicação: bin\Release\net11.0-windows\win-x64\publish
- Projeto: esta pasta.

## Desenvolvimento
- MainWindow.xaml / MainWindow.xaml.cs: interface, biblioteca e fluxo principal.
- SteamIntegration.cs / EpicIntegration.cs: integrações locais.
- Build: dotnet build -c Release
- Publicação: dotnet publish -c Release -r win-x64 --self-contained true -p:PublishSingleFile=true -p:IncludeNativeLibrariesForSelfExtract=true

## Limitações
Alpha 0.4 não é substituto completo do Playnite. A integração Steam foi compilada e a detecção de manifestos locais foi verificada nesta máquina; a importação real e download de imagens dependem do ambiente/rede. O importador Epic compila, mas não foi validado com manifestos Epic reais neste PC. GOG, EA, Ubisoft, Xbox, emuladores, sistema de plugins, estatísticas automáticas, sincronização, editor de temas e instalador formal ainda não estão implementados. O site está pronto para publicação, mas ainda não foi publicado em um domínio público porque isso exige uma conta/serviço de hospedagem e configuração do proprietário.
