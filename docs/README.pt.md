<p align="center">
  <img src="banner-pt.png" alt="Tweakium" width="100%">
</p>

<p align="center">
  <a href="../README.md">English</a> · <a href="README.fr.md">Français</a> · <a href="README.es.md">Español</a> · <b>Português</b> · <a href="README.de.md">Deutsch</a>
</p>

<p align="center">
  <a href="https://github.com/ireptorr/Tweakium/releases/latest"><img src="https://img.shields.io/github/v/release/ireptorr/Tweakium?label=vers%C3%A3o&display_name=tag&color=3b6cf0" alt="Última versão"></a>
  <a href="https://github.com/ireptorr/Tweakium/releases"><img src="https://img.shields.io/github/downloads/ireptorr/Tweakium/total?label=downloads&color=2ea44f" alt="Downloads"></a>
  <img src="https://img.shields.io/badge/Windows-10%20%7C%2011-0078D4" alt="Windows 10 e 11">
  <img src="https://img.shields.io/badge/idiomas-PT%20%7C%20EN%20%7C%20FR%20%7C%20ES%20%7C%20DE-6a4fd8" alt="5 idiomas">
  <a href="../LICENSE"><img src="https://img.shields.io/badge/licen%C3%A7a-MIT-f0883e" alt="Licença MIT"></a>
</p>

<h3 align="center">Os melhores ajustes do Windows em um só aplicativo. Cada interruptor mostra seu PC como ele realmente está, e cada mudança se desfaz com um clique.</h3>

O **Tweakium** reúne os melhores ajustes dos otimizadores de Windows mais conhecidos: jogos, desempenho, privacidade, interface, serviços, menu de contexto, Nvidia, adaptador de rede, drivers, programas, diagnóstico e uma reinstalação limpa do Windows. Tudo é explicado com palavras simples, para iniciantes e especialistas.

## ⬇️ Baixar

1. Baixe o **[Tweakium.exe](https://github.com/ireptorr/Tweakium/releases/latest/download/Tweakium.exe)** (um só arquivo, nada para instalar).
2. Clique duas vezes nele e aceite o pedido de administrador.

Pronto. Na primeira abertura, o Tweakium se adiciona ao menu Iniciar e abre no idioma do seu Windows (português, inglês, francês, espanhol ou alemão), que você pode trocar a qualquer momento na parte de baixo do menu.

> [!TIP]
> **Quer ver tudo sem mudar nada?** Execute `Tweakium.exe -Simulation`. Você pode clicar em tudo: nada é gravado no seu PC.

> [!NOTE]
> **«O Windows protegeu o computador»?** O .exe ainda não é assinado, então o SmartScreen pode mostrar esse aviso no começo. Clique em *Mais informações* e depois em *Executar assim mesmo*. Todo o código-fonte está aqui, e você pode [compilar o .exe por conta própria](#-compilar-o-exe).

<p align="center">
  <img src="screenshots/pt/home-black.png" alt="Tela inicial do Tweakium" width="100%">
</p>

## ✨ Destaques

- 🔘 **Um interruptor por ajuste**, que mostra o estado real do seu PC. Ligou, está feito na hora; desligou, está desfeito. Uma mensagem embaixo confirma cada mudança, com um botão para desfazê-la.
- 🟢 **O risco por extenso**: *Sem risco*, *Cuidado*, *Arriscado*. Os ajustes laranja e vermelhos nunca são ativados sem perguntar a você.
- 🚀 **Otimizar meu PC**: diga ao Tweakium para que serve seu PC (jogos, stream, trabalho ou o mais leve possível) e ele aplica o perfil certo.
- 📖 **Feito para iniciantes**: cada ajuste diz o que faz, para quem é útil e o que você perde. Cada sigla é explicada.
- 🧩 **Todos os otimizadores reunidos, uma só linha por coisa**: um ajuste presente em várias ferramentas aparece só uma vez, com o mesmo estado em todo lugar.
- 🤖 **Copilot, Recall e a IA do Windows** em uma seção própria, e pacotes de aplicativos para remover de uma vez: aplicativos antigos da Microsoft, jogos pré-instalados, aplicativos patrocinados, utilitários do fabricante.
- 🩺 **Menu Diagnóstico**: por que seu PC congela ou trava (logs do Windows, telas azuis, erros de hardware), saúde dos discos, temperaturas da placa de vídeo, teste de memória, o que segura seu hardware, e os quadros por segundo nos seus jogos antes e depois dos ajustes.
- 🔁 **Ajustes monitorados**: quando uma atualização do Windows traz algo de volta, o Tweakium avisa na tela inicial e refaz com um clique.
- 💿 **Reinstalar o Windows sem dor de cabeça**: backup, ISO do Windows baixada no aplicativo, pendrive com todas as opções do Rufus, e até **seu perfil e o Tweakium dentro da ISO** para que seu novo Windows esteja ajustado desde a primeira inicialização.
- ⚡ **Interface nativa e rápida** (C# e WPF): as páginas abrem na hora, e nenhuma janela do PowerShell aparece.
- 🌓 **4 temas** (Sistema, Preto, Branco, Azul-noite) e **5 idiomas**, que trocam na hora.
- ♿ **Utilizável pelo teclado**: foco sempre visível, botões nomeados, contrastes WCAG no tema Branco.

## 🖼️ Capturas de tela

<table>
  <tr>
    <td width="50%"><img src="screenshots/pt/gaming.png" alt="Jogo e desempenho"><br><sub><b>Jogo e desempenho</b>: um interruptor por ajuste, e todos os ajustes sem risco da página com um clique.</sub></td>
    <td width="50%"><img src="screenshots/pt/optimize-my-pc.png" alt="Otimizar meu PC"><br><sub><b>Otimizar meu PC</b>: escolha para que serve seu PC, o Tweakium faz o resto.</sub></td>
  </tr>
  <tr>
    <td width="50%"><img src="screenshots/pt/interface-preview.png" alt="Ajustes de interface com prévia antes e depois"><br><sub><b>Interface</b>: uma prévia antes e depois para os ajustes visuais.</sub></td>
    <td width="50%"><img src="screenshots/pt/home-white.png" alt="Tema Branco"><br><sub><b>Tema Branco</b>: ou Preto, Azul-noite, ou igual ao Windows.</sub></td>
  </tr>
  <tr>
    <td width="50%"><img src="screenshots/pt/startup.png" alt="Programas na inicialização"><br><sub><b>Programas na inicialização</b>: uma dica de uma linha sob os programas que o Tweakium conhece.</sub></td>
    <td width="50%"><img src="screenshots/pt/uninstall.png" alt="Desinstalar programas"><br><sub><b>Desinstalar</b>: o desinstalador oficial, depois tudo o que ele deixa para trás.</sub></td>
  </tr>
  <tr>
    <td width="50%"><img src="screenshots/pt/network-adapter.png" alt="Adaptador de rede"><br><sub><b>Adaptador de rede</b>: os ajustes escondidos da sua placa, para um ping mais estável.</sub></td>
    <td width="50%"><img src="screenshots/pt/measurements.png" alt="Medições"><br><sub><b>Medições</b>: FPS nos seus jogos, inicialização, memória e latência, antes e depois.</sub></td>
  </tr>
  <tr>
    <td width="50%"><img src="screenshots/pt/tools.png" alt="Ferramentas"><br><sub><b>Ferramentas</b>: reparos pontuais e sites oficiais, sem nenhuma janela pulando.</sub></td>
    <td width="50%"><img src="screenshots/pt/services-collapsed-menu.png" alt="Serviços com o menu recolhido"><br><sub><b>Serviços</b>: agrupados por risco, com o menu recolhido em ícones (Ctrl+B).</sub></td>
  </tr>
</table>

<sub>Capturas em inglês: no seu PC, o aplicativo aparece em português.</sub>

## 🧰 O que tem dentro

| | |
|---|---|
| 🎮 **Desempenho** | Jogo e desempenho, gráficos, plano de energia, mouse, latência, Modo de Jogo, ajustes de GPU. |
| 🟩 **Nvidia** | Todo o Painel de Controle da Nvidia (ajustes 3D, G-SYNC, telas, cores, escala, RTX Video) e um Profile Inspector integrado, direto no driver, sem instalar mais nada. |
| 🔌 **Adaptador de rede** | Os ajustes escondidos da sua placa (economia de energia, controle de fluxo, buffers, moderação de interrupções, Nagle), só o que seu driver oferece, com uma dica para cada um. |
| 🔒 **Privacidade** | Telemetria, anúncios, rastreamento, Copilot, sugestões, histórico, DNS, listas de bloqueio do firewall. |
| 🌐 **Navegadores** | Chrome, Brave, Firefox e Edge mais leves pelas suas **políticas oficiais**: sem processos em segundo plano, telemetria, anúncios nem penduricalhos. |
| 🎨 **Aparência** | Barra de tarefas, menu Iniciar, Explorador, e a prévia do menu de contexto real para tirar o que você não quer. |
| ⚙️ **Sistema** | Aplicativos do Windows, serviços agrupados por risco (o Tweakium pergunta o que você usa antes de desligar), atualizações, segurança e ferramentas. |
| 🩺 **Diagnóstico** | Congelamentos e travamentos, saúde dos discos, temperaturas, teste de memória, dicas de hardware, e medições de FPS, inicialização e latência. |
| 📦 **Programas** | Instale centenas de aplicativos com o winget, desinstale-os de forma limpa com as sobras, controle a inicialização e tenha só os drivers úteis. |
| 💿 **Reinstalar o Windows** | Backup, ISO do Windows, pendrive, seu perfil dentro da ISO, e deixar tudo no lugar depois da reinstalação. |

## 🛡️ Feito para não quebrar nada

- ↩️ Antes de gravar qualquer coisa, o Tweakium guarda o valor antigo: desligar um interruptor volta exatamente ao que era, e **Desfazer tudo** na tela inicial desfaz todas as mudanças dele (exceto os aplicativos do Windows removidos).
- 🛟 Um ponto de restauração do Windows é criado antes da sua primeira mudança da sessão.
- 🔍 Seu hardware é detectado: o que não se aplica ao seu PC fica escondido, e ajustes que prejudicariam seu hardware não são oferecidos.
- ✅ Os programas só são baixados do **site oficial** do fabricante, e as assinaturas são verificadas (Rufus, PresentMon, drivers).
- 🚫 Nenhuma ativação pirata do Windows está incluída.

## 📂 Onde ficam meus dados?

O Tweakium roda inteiramente a partir do .exe e só grava em:

- `C:\ProgramData\Tweakium`: o estado antes dos seus ajustes (para poder desfazer), seus perfis, tema e idioma, o log `dernier-lancement.txt`, as ferramentas oficiais baixadas a seu pedido e os backups feitos antes de uma desinstalação;
- `%TEMP%`: arquivos temporários (uma ISO sendo criada, os scripts do Ultimate enquanto rodam), apagados depois.

## 🔨 Compilar o .exe

Tudo usa o compilador C# que já vem no Windows (.NET Framework 4), sem baixar nada:

1. Clone ou baixe este repositório.
2. Clique duas vezes em `build\Build-Exe.cmd`.

O `Tweakium.exe` aparece na raiz do repositório. A interface fica em `app\` (C# e WPF); o motor (`engine\Tweakium.ps1`), os catálogos (`engine\catalogue\`), as traduções (`languages\`) e os scripts do Ultimate (`engine\Ultimate\`) vão dentro do .exe e rodam na memória com o PowerShell do Windows.

## ⚠️ Aviso

O Tweakium altera ajustes profundos do Windows. Leia a descrição dos ajustes laranja e vermelhos antes de ligá-los. O software é fornecido como está, sem garantia (veja a [licença](../LICENSE)).

## 🙏 Créditos

O Tweakium não existiria sem estes projetos. Obrigado aos seus autores!

- **[WinUtil](https://github.com/ChrisTitusTech/winutil)** de Chris Titus Tech, licença MIT.
- **[Ultimate](https://github.com/FR33THYFR33THY/Ultimate)** de FR33THY, licença MIT. Seus ajustes viraram interruptores e botões de Ferramentas; três scripts continuam incluídos, para jogos específicos.
- **Pacote «OPTI W11»** de [CAPET](https://www.youtube.com/user/capetlevrai): ajustes retomados e reescritos.
- **[ThisIsWin11](https://github.com/builtbybel/ThisIsWin11)** de Builtbybel, licença MIT: todos os seus ajustes, plugins e scripts foram reescritos no Tweakium.
- **[WindowsSpyBlocker](https://github.com/crazy-max/WindowsSpyBlocker)** de CrazyMax, licença MIT: suas listas de bloqueio (firewall e arquivo hosts).
- **[Win11Debloat](https://github.com/Raphire/Win11Debloat)** de Raphire, licença MIT: seus ajustes, listas de aplicativos e tarefas de telemetria foram reescritos no Tweakium, e seu modelo de menu Iniciar vazio é usado como está.
- **[Winaero Tweaker](https://winaero.com/winaero-tweaker/)** de Sergey Tkachenko: só as ideias foram retomadas e reescritas. Nenhum arquivo do Winaero está incluído.
- **[Rufus](https://github.com/pbatard/rufus)** e **[Fido](https://github.com/pbatard/Fido)** de Pete Batard: usados a partir dos repositórios oficiais, não incluídos.
- **[NVAPI](https://github.com/NVIDIA/nvapi)** da Nvidia, licença MIT: a lista oficial de ajustes do driver.
- **[Nvidia Profile Inspector](https://github.com/Orbmu2k/nvidiaProfileInspector)** de Orbmu2k, licença MIT: nomes e valores dos ajustes escondidos e o formato `.nip`. O .exe dele não é incluído nem executado.
- A documentação da **Microsoft** e da **Intel** sobre adaptadores de rede, e as medições do **[GamingPCSetup](https://github.com/djdallmann/GamingPCSetup)** de djdallmann: dicas reescritas para a página Adaptador de rede, e o seu guia pós-instalação para o som em chamadas, o TRIM do SSD, NetBIOS, as exclusões de caches de shaders e as tarefas em segundo plano (nenhum arquivo copiado).
- **[RTX Video Tuner](https://github.com/marcmy/RTX-Video-Tuner)** de marcmy, licença MIT: onde o driver guarda os ajustes do RTX Video.
- **[PresentMon](https://github.com/GameTechDev/PresentMon)** da Intel, licença MIT: medição de quadros por segundo, baixado do repositório oficial, não incluído.
- **[Disable Passkeys](https://chromewebstore.google.com/detail/oapdndjfcfdeimbeemphceonhagcnlml)** de TheConfax, licença MIT: extensão instalada pelas lojas oficiais dos navegadores, só se você ligar o ajuste que bloqueia as chaves de acesso.

Os detalhes e os textos das licenças estão em [`THIRD-PARTY-LICENSES.txt`](../THIRD-PARTY-LICENSES.txt) e na página **Créditos** do aplicativo.

## 📄 Licença

[MIT](../LICENSE) © 2026 ireptorr
