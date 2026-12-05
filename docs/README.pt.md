<p align="center">
  <img src="banner-pt.png" alt="Tweakium" width="100%">
</p>

<p align="center">
  <a href="../README.md">English</a> · <a href="README.fr.md">Français</a> · <a href="README.es.md">Español</a> · <b>Português</b> · <a href="README.de.md">Deutsch</a>
</p>

<p align="center">
  <a href="https://github.com/ireptorr/Tweakium/releases/latest"><img src="https://img.shields.io/github/v/release/ireptorr/Tweakium?label=vers%C3%A3o&display_name=tag&color=3b6cf0&cacheSeconds=1800" alt="Última versão"></a>
  <a href="https://github.com/ireptorr/Tweakium/releases"><img src="https://img.shields.io/github/downloads/ireptorr/Tweakium/total?label=downloads&color=2ea44f" alt="Downloads"></a>
  <img src="https://img.shields.io/badge/Windows-10%20%7C%2011-0078D4?logo=windows&logoColor=white" alt="Windows 10 e 11">
  <img src="https://img.shields.io/badge/idiomas-PT%20%7C%20EN%20%7C%20FR%20%7C%20ES%20%7C%20DE-6a4fd8" alt="5 idiomas">
  <img src="https://img.shields.io/badge/instala%C3%A7%C3%A3o-nenhuma%2C%20um%20s%C3%B3%20.exe-8957e5" alt="Nada para instalar">
  <a href="../LICENSE"><img src="https://img.shields.io/badge/licen%C3%A7a-MIT-f0883e" alt="Licença MIT"></a>
</p>

<h3 align="center">Os melhores ajustes do Windows em um só aplicativo, explicados com palavras simples.<br>Cada interruptor mostra seu PC como ele realmente está, e cada mudança se desfaz com um clique.</h3>

<p align="center">
  <a href="https://github.com/ireptorr/Tweakium/releases/latest/download/Tweakium.exe"><img src="https://img.shields.io/badge/Baixar-Tweakium.exe-2ea44f?style=for-the-badge&logo=windows&logoColor=white" alt="Baixar Tweakium.exe"></a>
</p>

O **Tweakium** reúne os melhores ajustes dos otimizadores de Windows mais conhecidos em um só aplicativo rápido: jogos, desempenho, privacidade, interface, Explorador de Arquivos, serviços, menu de contexto, Nvidia, adaptador de rede, navegadores, drivers, programas, diagnóstico e uma reinstalação limpa do Windows. Cada ajuste diz o que faz e o que você perde, então iniciantes e especialistas sempre sabem o que estão ligando.

## ⬇️ Baixar

1. Baixe o **[Tweakium.exe](https://github.com/ireptorr/Tweakium/releases/latest/download/Tweakium.exe)**: um só arquivo, nada para instalar.
2. Clique duas vezes nele e aceite o pedido de administrador.

Pronto. Na primeira abertura, o Tweakium se adiciona ao menu Iniciar e abre no idioma do seu Windows (português, inglês, francês, espanhol ou alemão). O idioma e o tema podem ser trocados a qualquer momento na parte de baixo do menu.

🔄 **O Tweakium se atualiza sozinho.** Quando sai uma nova versão, um aviso (e uma notificação do Windows) oferece instalá-la. O Tweakium se substitui e reabre sozinho, e tudo o que você fez é mantido.

> [!TIP]
> **Quer ver tudo sem mudar nada?** Execute `Tweakium.exe -Simulation`. Você pode clicar em tudo: nada é gravado no seu PC.

> [!NOTE]
> **«O Windows protegeu o computador»?** O .exe ainda não é assinado, então o SmartScreen pode mostrar esse aviso no começo. Clique em *Mais informações* e depois em *Executar assim mesmo*. Todo o código-fonte está aqui, e você pode [compilar o .exe por conta própria](#-compilar-o-exe).

<p align="center">
  <img src="screenshots/pt/home-black.png" alt="Tela inicial do Tweakium" width="100%">
</p>

## 🎉 Novidades do Tweakium 1.0

A primeira versão estável, depois de duas betas.

- 🪟 **Qual versão do Windows escolher?** Uma tabela clara por uso e por ISO, com o Windows 11 IoT Enterprise LTSC 2024 recomendado para um PC leve e tranquilo, e uma nota honesta sobre o que muda em FPS.
- ⚡ **A ISO do Windows é baixada dentro do Tweakium**, sem abrir o navegador: Windows 11 e 10 direto da Microsoft, as edições LTSC a partir de cópias verificadas em vários servidores ao mesmo tempo, cada arquivo comparado com o SHA-256 da Microsoft.
- 🔔 **Notificações do Windows** quando uma tarefa longa termina, quando sai uma nova versão ou quando o Windows desfaz um dos seus ajustes. O Tweakium também pode continuar trabalhando em segundo plano, ao lado do relógio.
- 🔄 **Atualiza como um aplicativo normal**: um clique, o Tweakium se substitui e volta alguns segundos depois.
- 🎯 **Cada ajuste verificado com medições independentes**: tudo o que tem uma desvantagem real fica laranja e fora dos perfis para jogadores, e nada que quebre o Alt+Tab, o Discord ou os overlays é recomendado aos jogadores.
- 🪜 **As etapas de reinstalação se encadeiam**: quando uma etapa dá certo, a página desliza para a próxima.
- 🎨 **Um visual mais tranquilo**: uma cor por página, os logotipos reais dos programas, detalhes mais claros.

<!-- update-1.0 -->

### 📦 Atualizado em 5 de dezembro de 2026

O `Tweakium.exe` da versão 1.0 foi substituído por uma nova compilação que adiciona:

- 🧹 **Uma nova página Limpeza** (*Sistema*, a primeira): ela lê as regras do Winapp2 e do FluentCleaner e só mostra os aplicativos encontrados no seu PC, com o tamanho antes de apagar qualquer coisa. Cada linha diz o que sai, o que acontece depois e se é arriscado. Nada laranja ou vermelho vem marcado por padrão, e as senhas, cookies, histórico e abas dos navegadores nunca são tocados. O bloco *Limpar o PC* da tela inicial agora executa a seleção sem risco, mostra primeiro o tamanho e não trava mais.
- ✨ **Efeitos visuais, um interruptor por caixa**: a página *Interface* ganha uma categoria *Efeitos visuais* com as 17 caixas das Opções de desempenho do Windows, cada uma com seu interruptor, aplicadas na hora sem sair da sessão. *Desligar tudo* faz o mesmo que "Ajustar para obter um melhor desempenho" do Windows, mas mantém a suavização de fontes e as miniaturas.
- 🗑️ **Uma desinstalação que espera o fim de verdade**: o Tweakium acompanha o desinstalador mesmo quando ele se reinicia ou passa a vez para a Steam ou a Epic Games, e depois procura as sobras sozinho, agora também tipos de arquivo, links, entradas do clique direito e extensões do Explorador de Arquivos.
- 🚀 **Iniciar o Tweakium com o Windows**, oculto ao lado do relógio e pronto para avisar você. Desligado por padrão, em *Sobre › Notificações*.
- 🖼️ **Chega de quadrados pretos** nos ícones da área de trabalho ao remover as setas dos atalhos: o Tweakium usa um ícone realmente transparente e corrige os PCs em que o ajuste antigo os deixou.
- 💬 **Um menu mais claro**: a dica de cada linha diz o que o número conta, os navegadores mostram seus logotipos reais e as caixas de pesquisa ganham um botão para limpar.

O número da versão continua 1.0, então a atualização dentro do app não oferece esta compilação: se você baixou o Tweakium 1.0 antes, [baixe de novo](https://github.com/ireptorr/Tweakium/releases/latest/download/Tweakium.exe) e coloque no lugar do arquivo antigo. Seus ajustes são mantidos.

<!-- /update-1.0 -->

## ✨ Destaques

- 🔘 **Um interruptor por ajuste**, que mostra o estado real do seu PC, até o que o Windows ou outra ferramenta já fez. Ligou, está feito na hora; desligou, está desfeito. Uma mensagem embaixo confirma cada mudança, com um botão para desfazê-la.
- 🟢 **O risco por extenso**: *Sem risco*, *Cuidado*, *Arriscado*. Os ajustes laranja e vermelhos nunca são ativados sem perguntar a você.
- 🚀 **Otimizar meu PC**: diga ao Tweakium para que serve seu PC (jogos, stream, trabalho ou o mais leve possível). Você vê a lista primeiro, depois ele aplica o perfil certo.
- 📖 **Feito para iniciantes**: uma frase curta embaixo de cada ajuste, e toda a explicação (para quem, o que você perde) em *Detalhes*. Cada sigla é explicada.
- 🧩 **Todos os otimizadores reunidos, uma só linha por coisa**: um ajuste presente em várias ferramentas aparece só uma vez, com o mesmo estado em todo lugar.
- 🤖 **Copilot, Recall e a IA do Windows** em uma seção própria, e pacotes de aplicativos para remover de uma vez: aplicativos antigos da Microsoft, jogos pré-instalados, aplicativos patrocinados, utilitários do fabricante.
- 🩺 **Diagnóstico**: por que seu PC congela ou trava (logs do Windows, telas azuis, erros de hardware), saúde dos discos, temperaturas da placa de vídeo, teste de memória, o que segura seu hardware, e os quadros por segundo nos seus jogos antes e depois dos ajustes.
- 🔁 **Ajustes monitorados**: quando uma atualização do Windows traz algo de volta, o Tweakium avisa e refaz com um clique.
- 💿 **Reinstalar o Windows sem dor de cabeça**: backup, escolha e download da ISO, pendrive com todas as opções do Rufus, e até **seu perfil e o Tweakium dentro da ISO** para que seu novo Windows esteja ajustado desde a primeira inicialização.
- 📊 **Barras de progresso de verdade** em todo lugar: porcentagem, tamanho, velocidade e tempo restante.
- ⚡ **Interface nativa e rápida** (C# e WPF): as páginas abrem na hora, e nenhuma janela do PowerShell aparece.
- 🌓 **4 temas** (Sistema, Preto, Branco, Azul-noite) e **5 idiomas**, que trocam na hora.
- ♿ **Utilizável pelo teclado**: foco sempre visível, botões nomeados, contrastes WCAG em todos os temas.

## 🖼️ Capturas de tela

<table>
  <tr>
    <td width="50%"><img src="screenshots/pt/gaming.png" alt="Jogo e desempenho"><br><sub>🎮 <b>Jogo e desempenho</b>: um interruptor por ajuste, e todos os ajustes sem risco da página com um clique.</sub></td>
    <td width="50%"><img src="screenshots/pt/optimize-my-pc.png" alt="Otimizar meu PC"><br><sub>🚀 <b>Otimizar meu PC</b>: escolha para que serve seu PC, o Tweakium faz o resto.</sub></td>
  </tr>
  <tr>
    <td width="50%"><img src="screenshots/pt/cleanup.png" alt="Limpeza"><br><sub>🧹 <b>Limpeza</b>: caches, logs e arquivos temporários dos aplicativos do seu PC, com o tamanho e o risco de cada linha.</sub></td>
    <td width="50%"><img src="screenshots/pt/reinstall.png" alt="Reinstalar o Windows"><br><sub>💿 <b>Reinstalação</b>: baixar, fazer o backup, criar sua ISO e o pendrive, passo a passo.</sub></td>
  </tr>
</table>

<details>
<summary>📸 <b>Mais capturas de tela</b> (10)</summary>

<table>
  <tr>
    <td width="50%"><img src="screenshots/pt/visual-effects.png" alt="Efeitos visuais"><br><sub>✨ <b>Efeitos visuais</b>: as 17 caixas das Opções de desempenho do Windows, um interruptor cada, aplicadas na hora.</sub></td>
    <td width="50%"><img src="screenshots/pt/which-windows.png" alt="Qual versão do Windows escolher"><br><sub>🪟 <b>Qual versão escolher</b>: todas as edições lado a lado, por uso.</sub></td>
  </tr>
  <tr>
    <td width="50%"><img src="screenshots/pt/install.png" alt="Instalar programas"><br><sub>📦 <b>Instalar</b>: centenas de aplicativos com seus logotipos reais, instalados pelo winget.</sub></td>
    <td width="50%"><img src="screenshots/pt/file-explorer.png" alt="Ajustes do Explorador de Arquivos"><br><sub>📁 <b>Explorador de Arquivos</b>: tudo sobre ele em uma só página.</sub></td>
  </tr>
  <tr>
    <td width="50%"><img src="screenshots/pt/diagnostics.png" alt="Diagnóstico"><br><sub>🩺 <b>Diagnóstico</b>: congelamentos, travamentos, discos e temperaturas, explicados.</sub></td>
    <td width="50%"><img src="screenshots/pt/browsers.png" alt="Ajustes dos navegadores"><br><sub>🌐 <b>Navegadores</b>: Chrome, Brave, Firefox e Edge mais leves pelas suas políticas oficiais.</sub></td>
  </tr>
  <tr>
    <td width="50%"><img src="screenshots/pt/uninstall.png" alt="Desinstalar programas"><br><sub>🗑️ <b>Desinstalar</b>: o desinstalador oficial e depois tudo o que ele deixa para trás.</sub></td>
    <td width="50%"><img src="screenshots/pt/startup.png" alt="Programas na inicialização"><br><sub>▶️ <b>Inicialização</b>: uma dica de uma linha embaixo dos programas que o Tweakium conhece.</sub></td>
  </tr>
  <tr>
    <td width="50%"><img src="screenshots/pt/update.png" alt="Uma nova versão está disponível"><br><sub>🔄 <b>Atualizações</b>: uma nova versão se instala com um clique.</sub></td>
    <td width="50%"><img src="screenshots/pt/home-white.png" alt="Tema Branco"><br><sub>🌓 <b>Tema Branco</b>: ou Preto, Azul-noite, ou igual ao Windows.</sub></td>
  </tr>
</table>

</details>

## 🧰 O que tem dentro

| | |
|---|---|
| 🎮 **Desempenho** | Jogo e desempenho, gráficos, energia e inicialização, mouse, latência, Modo de Jogo, ajustes de GPU. |
| 🟩 **Nvidia** | Todo o Painel de Controle da Nvidia (ajustes 3D, G-SYNC, telas, cores, escala, RTX Video) e um Profile Inspector integrado, direto no driver, sem instalar mais nada. |
| 🔌 **Adaptador de rede** | Os ajustes escondidos da sua placa (economia de energia, controle de fluxo, buffers, moderação de interrupções, Nagle), só o que seu driver oferece, com uma dica para cada um. |
| 🔒 **Privacidade** | Telemetria, anúncios, rastreamento, Copilot e Recall, sugestões, histórico, DNS, listas de bloqueio do firewall. |
| 🌐 **Navegadores** | Chrome, Brave, Firefox e Edge mais leves pelas suas **políticas oficiais**: sem processos em segundo plano, telemetria, anúncios nem penduricalhos. |
| 🎨 **Aparência** | Barra de tarefas, menu Iniciar, os **efeitos visuais** do Windows com um interruptor por caixa, uma página **Explorador de Arquivos** que reúne tudo, e a prévia do menu de contexto real para tirar o que você não quer. |
| ⚙️ **Sistema** | Uma página de **Limpeza** (caches, logs e arquivos temporários dos aplicativos do seu PC; cada linha diz o que sai e se é arriscado), aplicativos do Windows, serviços agrupados por risco (o Tweakium pergunta o que você usa antes de desligar), atualizações, segurança, ferramentas e reparos pontuais. |
| 🩺 **Diagnóstico** | Congelamentos e travamentos, saúde dos discos, temperaturas, teste de memória, dicas de hardware, e medições de FPS, inicialização e latência. |
| 📦 **Programas** | Instale centenas de aplicativos com o winget, desinstale-os de forma limpa com as sobras, organize a inicialização e tenha só os drivers úteis. |
| 💿 **Reinstalar o Windows** | Qual versão escolher, a ISO baixada no aplicativo, o backup, sua própria ISO com seu idioma e seu perfil, o pendrive, e deixar tudo no lugar depois. |
| 🔔 **Tweakium** | Atualizações com um clique, notificações do Windows, modo em segundo plano ao lado do relógio, início com o Windows, e os créditos de cada fonte. |

## 🛡️ Feito para não quebrar nada

- ↩️ Antes de gravar qualquer coisa, o Tweakium guarda o valor antigo: desligar um interruptor volta exatamente ao que era, e **Desfazer tudo** na tela inicial desfaz todas as mudanças dele. Tudo o que está marcado como *Já feito* pode voltar ao padrão do Windows.
- 🛟 Um ponto de restauração do Windows é criado antes da sua primeira mudança da sessão.
- 🔍 Seu hardware é detectado: o que não se aplica ao seu PC fica escondido, e ajustes que o prejudicariam não são oferecidos (notebooks incluídos).
- ✅ Os programas só são baixados do **site oficial** do fabricante, e as assinaturas ou o SHA-256 são verificados (Rufus, PresentMon, drivers, ISOs do Windows, atualizações do Tweakium).
- 🚫 Nenhuma ativação pirata do Windows está incluída.

## 📂 Onde ficam meus dados?

O Tweakium roda inteiramente a partir do .exe e só grava em:

- `C:\ProgramData\Tweakium`: o estado antes dos seus ajustes (para poder desfazer), seus perfis, tema, idioma e escolhas de notificações, o log `dernier-lancement.txt`, as ferramentas oficiais baixadas a seu pedido e os backups feitos antes de uma desinstalação;
- `C:\Program Files\Tweakium\WebView2`: as bibliotecas da janela web integrada, copiadas para lá na primeira vez que a página de um serviço de hospedagem abre;
- `%TEMP%`: arquivos temporários (uma ISO sendo criada, por exemplo), apagados depois.

## 🔨 Compilar o .exe

Tudo usa o compilador C# que já vem no Windows (.NET Framework 4), sem baixar nada:

1. Clone ou baixe este repositório.
2. Clique duas vezes em `build\Build-Exe.cmd`.

O `Tweakium.exe` aparece na raiz do repositório. A interface fica em `app\` (C# e WPF); o motor (`engine\Tweakium.ps1`), os catálogos (`engine\catalogue\`), os scripts do Ultimate (`engine\Ultimate\`) e as traduções (`languages\`) vão dentro do .exe e rodam na memória com o PowerShell do Windows. O GitHub Actions compila e testa cada mudança.

## ⚠️ Aviso

O Tweakium altera ajustes profundos do Windows. Leia a descrição dos ajustes laranja e vermelhos antes de ligá-los. O software é fornecido como está, sem garantia (veja a [licença](../LICENSE)).

## 🙏 Créditos

O Tweakium não existiria sem estes projetos. Obrigado aos seus autores!

- **[WinUtil](https://github.com/ChrisTitusTech/winutil)** de Chris Titus Tech, licença MIT.
- **[Ultimate](https://github.com/FR33THYFR33THY/Ultimate)** de FR33THY, licença MIT. Seus ajustes viraram interruptores e botões de Ferramentas; três scripts continuam incluídos, para jogos específicos.
- **Pacote «OPTI W11»** de [CAPET](https://www.youtube.com/user/capetlevrai): ajustes retomados e reescritos.
- **[ThisIsWin11](https://github.com/builtbybel/ThisIsWin11)** de Builtbybel, licença MIT: todos os seus ajustes, plugins e scripts são reescritos no Tweakium.
- **[WindowsSpyBlocker](https://github.com/crazy-max/WindowsSpyBlocker)** de CrazyMax, licença MIT: suas listas de bloqueio (firewall e arquivo hosts).
- **[Win11Debloat](https://github.com/Raphire/Win11Debloat)** de Raphire, licença MIT: seus ajustes, listas de aplicativos e tarefas de telemetria são reescritos no Tweakium, e seu modelo de menu Iniciar vazio é usado como está.
- **[Winaero Tweaker](https://winaero.com/winaero-tweaker/)** de Sergey Tkachenko: só as ideias são retomadas e reescritas. Nenhum arquivo do Winaero está incluído.
- **[GamingPCSetup](https://github.com/djdallmann/GamingPCSetup)** de djdallmann: as medições independentes por trás das dicas da página Adaptador de rede e de vários ajustes (áudio em chamadas, TRIM do SSD, NetBIOS, caches de shaders, tarefas ociosas). Nenhum arquivo copiado.
- A documentação da **Microsoft** e da **Intel** sobre adaptadores de rede: dicas reescritas para a página Adaptador de rede.
- **[NVAPI](https://github.com/NVIDIA/nvapi)** da Nvidia, licença MIT: a lista oficial de ajustes do driver.
- **[Nvidia Profile Inspector](https://github.com/Orbmu2k/nvidiaProfileInspector)** de Orbmu2k, licença MIT: nomes e valores dos ajustes escondidos e o formato `.nip`. Seu .exe não é incluído nem executado.
- **[RTX Video Tuner](https://github.com/marcmy/RTX-Video-Tuner)** de marcmy, licença MIT: onde o driver guarda os ajustes do RTX Video.
- **[Rufus](https://github.com/pbatard/rufus)** e **[Fido](https://github.com/pbatard/Fido)** de Pete Batard, GPLv3: usados a partir dos repositórios oficiais, não incluídos.
- **[massgrave.dev](https://massgrave.dev/)**: a lista de ISOs oficiais da Microsoft (só downloads, nenhum script de ativação).
- **[Internet Archive](https://archive.org/)**: cópias públicas das ISOs do Windows, usadas só quando a soma de verificação é a da Microsoft.
- **[WebView2](https://www.nuget.org/packages/Microsoft.Web.WebView2)** da Microsoft, licença BSD: a janela integrada onde abre a página de um serviço de hospedagem.
- **[Winapp2](https://github.com/MoscaDotTo/Winapp2)**, licença CC BY-SA 4.0: `Winapp2.ini`, a lista de caches, logs e arquivos temporários de milhares de aplicativos, incluída sem alterações para a página de Limpeza (só as regras seguras aparecem).
- **[FluentCleaner](https://github.com/builtbybel/FluentCleaner)** da Builtbybel, licença MIT: a ideia da página de Limpeza e suas regras da Limpeza de Disco do Windows (`Winsys.ini`, `Winsys2.ini`), incluídas sem alterações. O motor de limpeza foi reescrito no Tweakium; o .exe do FluentCleaner não é incluído nem executado.
- **[PresentMon](https://github.com/GameTechDev/PresentMon)** da Intel, licença MIT: medição de quadros por segundo, baixado do repositório oficial, não incluído.
- **[Disable Passkeys](https://chromewebstore.google.com/detail/oapdndjfcfdeimbeemphceonhagcnlml)** de TheConfax, licença MIT: extensão instalada pelas lojas oficiais dos navegadores, só se você ligar o ajuste que bloqueia as chaves de acesso.

Os detalhes e os textos das licenças estão em [`THIRD-PARTY-LICENSES.txt`](../THIRD-PARTY-LICENSES.txt) e na página **Créditos** do aplicativo.

## 📄 Licença

[MIT](../LICENSE) © 2026 ireptorr
