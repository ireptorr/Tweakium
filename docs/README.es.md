<p align="center">
  <img src="banner-es.png" alt="Tweakium" width="100%">
</p>

<p align="center">
  <a href="../README.md">English</a> · <a href="README.fr.md">Français</a> · <b>Español</b> · <a href="README.pt.md">Português</a> · <a href="README.de.md">Deutsch</a>
</p>

<p align="center">
  <a href="https://github.com/ireptorr/Tweakium/releases/latest"><img src="https://img.shields.io/github/v/release/ireptorr/Tweakium?label=versi%C3%B3n&display_name=tag&color=3b6cf0&cacheSeconds=1800" alt="Última versión"></a>
  <a href="https://github.com/ireptorr/Tweakium/releases"><img src="https://img.shields.io/github/downloads/ireptorr/Tweakium/total?label=descargas&color=2ea44f" alt="Descargas"></a>
  <img src="https://img.shields.io/badge/Windows-10%20%7C%2011-0078D4?logo=windows&logoColor=white" alt="Windows 10 y 11">
  <img src="https://img.shields.io/badge/idiomas-ES%20%7C%20EN%20%7C%20FR%20%7C%20PT%20%7C%20DE-6a4fd8" alt="5 idiomas">
  <img src="https://img.shields.io/badge/instalaci%C3%B3n-ninguna%2C%20un%20solo%20.exe-8957e5" alt="Nada que instalar">
  <a href="../LICENSE"><img src="https://img.shields.io/badge/licencia-MIT-f0883e" alt="Licencia MIT"></a>
</p>

<h3 align="center">Los mejores ajustes de Windows en una sola aplicación, explicados con palabras sencillas.<br>Cada interruptor muestra tu PC tal como está, y cada cambio se deshace con un clic.</h3>

<p align="center">
  <a href="https://github.com/ireptorr/Tweakium/releases/latest/download/Tweakium.exe"><img src="https://img.shields.io/badge/Descargar-Tweakium.exe-2ea44f?style=for-the-badge&logo=windows&logoColor=white" alt="Descargar Tweakium.exe"></a>
</p>

**Tweakium** reúne los mejores ajustes de los optimizadores de Windows más conocidos en una sola aplicación rápida: juego, rendimiento, privacidad, interfaz, Explorador de archivos, servicios, menú contextual, Nvidia, adaptador de red, navegadores, controladores, programas, diagnóstico y una reinstalación limpia de Windows. Cada ajuste dice qué hace y qué pierdes, así que principiantes y expertos saben siempre lo que activan.

## ⬇️ Descargar

1. Descarga **[Tweakium.exe](https://github.com/ireptorr/Tweakium/releases/latest/download/Tweakium.exe)**: un solo archivo, nada que instalar.
2. Haz doble clic y acepta la solicitud de administrador.

Eso es todo. En el primer inicio, Tweakium se añade al menú Inicio y se abre en el idioma de tu Windows (español, inglés, francés, portugués o alemán). El idioma y el tema se cambian en cualquier momento abajo del menú.

🔄 **Tweakium se actualiza solo.** Cuando sale una nueva versión, un aviso (y una notificación de Windows) te propone instalarla. Tweakium se reemplaza y se vuelve a abrir solo, y todo lo que hiciste se conserva.

> [!TIP]
> **¿Quieres verlo todo sin cambiar nada?** Ejecuta `Tweakium.exe -Simulation`. Puedes hacer clic en todo: no se escribe nada en tu PC.

> [!NOTE]
> **¿«Windows protegió su PC»?** El .exe aún no está firmado, así que SmartScreen puede mostrar este aviso al principio. Haz clic en *Más información* y luego en *Ejecutar de todas formas*. Todo el código fuente está aquí, y puedes [compilar el .exe tú mismo](#-compilar-el-exe).

<p align="center">
  <img src="screenshots/es/home-black.png" alt="Pantalla de inicio de Tweakium" width="100%">
</p>

## 🎉 Novedades de Tweakium 1.0

La primera versión estable, después de dos betas.

- 🪟 **¿Qué versión de Windows elegir?** Una tabla clara por uso y por ISO, con Windows 11 IoT Enterprise LTSC 2024 recomendado para un PC ligero y tranquilo, y una nota honesta sobre lo que cambia en FPS.
- ⚡ **La ISO de Windows se descarga dentro de Tweakium**, sin abrir el navegador: Windows 11 y 10 directamente de Microsoft, las ediciones LTSC desde copias verificadas en varios servidores a la vez, cada archivo comparado con el SHA-256 de Microsoft.
- 🔔 **Notificaciones de Windows** cuando termina una tarea larga, cuando sale una nueva versión o cuando Windows deshace uno de tus ajustes. Tweakium también puede seguir trabajando en segundo plano, junto al reloj.
- 🔄 **Se actualiza como una aplicación normal**: un clic, Tweakium se reemplaza y vuelve unos segundos después.
- 🎯 **Cada ajuste comprobado con mediciones independientes**: todo lo que tiene un inconveniente real es naranja y queda fuera de los perfiles para jugadores, y nunca se aconseja a los jugadores nada que rompa Alt+Tab, Discord o los overlays.
- 🪜 **Los pasos de reinstalación se encadenan**: cuando un paso sale bien, la página se desliza al siguiente.
- 🎨 **Un aspecto más tranquilo**: un color por página, los logotipos reales de los programas, detalles más claros.

<!-- update-1.0 -->

### 📦 Actualizado el 5 de diciembre de 2026

El `Tweakium.exe` de la versión 1.0 se ha sustituido por una nueva compilación que añade:

- 🧹 **Una nueva página Limpieza** (*Sistema*, la primera): lee las reglas de Winapp2 y FluentCleaner y solo muestra las aplicaciones encontradas en tu PC, con el tamaño antes de borrar nada. Cada línea dice qué se va, qué pasa después y si es arriesgado. Nada naranja ni rojo viene marcado por defecto, y las contraseñas, cookies, historial y pestañas de los navegadores nunca se tocan. El mosaico *Limpiar el PC* de la pantalla de inicio ahora lanza la selección sin riesgo, muestra primero el tamaño y ya no se queda bloqueado.
- ✨ **Efectos visuales, un interruptor por casilla**: la página *Interface* tiene una categoría *Efectos visuales* con las 17 casillas de las Opciones de rendimiento de Windows, cada una con su interruptor, aplicadas al momento sin cerrar sesión. *Desactivar todo* hace lo mismo que «Ajustar para obtener el mejor rendimiento» de Windows, pero conserva el suavizado de fuentes y las miniaturas.
- 🗑️ **Una desinstalación que espera al final real**: Tweakium sigue al desinstalador aunque se relance o pase el relevo a Steam o Epic Games, y luego busca los restos por sí solo, ahora también tipos de archivo, enlaces, entradas del clic derecho y extensiones del Explorador de archivos.
- 🚀 **Iniciar Tweakium con Windows**, oculto junto al reloj y listo para avisarte. Desactivado por defecto, en *Acerca de › Notificaciones*.
- 🖼️ **Se acabaron los cuadrados negros** en los iconos del escritorio al quitar las flechas de los accesos directos: Tweakium usa un icono realmente transparente y repara los PC en los que el ajuste antiguo los dejó.
- 💬 **Un menú más claro**: la información de cada línea dice qué cuenta su número, los navegadores muestran sus logotipos reales y los cuadros de búsqueda tienen un botón para borrar.

El número de versión sigue siendo 1.0, así que la actualización integrada no ofrece esta compilación: si descargaste Tweakium 1.0 antes, [vuelve a descargarlo](https://github.com/ireptorr/Tweakium/releases/latest/download/Tweakium.exe) y ponlo en lugar del archivo antiguo. Tus ajustes se conservan.

<!-- /update-1.0 -->

## ✨ Lo mejor

- 🔘 **Un interruptor por ajuste**, que muestra el estado real de tu PC, incluso lo que Windows u otra herramienta ya hizo. Lo enciendes y queda hecho al momento; lo apagas y se deshace. Un mensaje abajo confirma cada cambio, con un botón para deshacerlo.
- 🟢 **El riesgo con todas sus letras**: *Sin riesgo*, *Precaución*, *Arriesgado*. Los ajustes naranjas y rojos nunca se activan sin preguntarte.
- 🚀 **Optimizar mi PC**: dile a Tweakium para qué usas tu PC (juego, streaming, oficina o lo más ligero posible). Primero ves la lista, luego aplica el perfil adecuado.
- 📖 **Pensado para principiantes**: una frase corta bajo cada ajuste, y toda la explicación (para quién, qué pierdes) en *Detalles*. Cada sigla está explicada.
- 🧩 **Todos los optimizadores reunidos, una sola línea por cosa**: un ajuste presente en varias herramientas solo aparece una vez, con el mismo estado en todas partes.
- 🤖 **Copilot, Recall y la IA de Windows** en su propia sección, y lotes de aplicaciones para eliminar de una vez: aplicaciones antiguas de Microsoft, juegos preinstalados, aplicaciones patrocinadas, utilidades del fabricante.
- 🩺 **Diagnóstico**: por qué tu PC se congela o se bloquea (registros de Windows, pantallas azules, errores de hardware), salud de los discos, temperaturas de la tarjeta gráfica, prueba de memoria, qué frena tu hardware, y las imágenes por segundo en tus juegos antes y después de tus ajustes.
- 🔁 **Ajustes vigilados**: cuando una actualización de Windows devuelve algo, Tweakium te avisa y lo rehace con un clic.
- 💿 **Reinstalar Windows sin complicaciones**: copia de seguridad, elección y descarga de la ISO, memoria USB con todas las opciones de Rufus, e incluso **tu perfil y Tweakium dentro de la ISO** para que tu nuevo Windows esté ajustado desde el primer arranque.
- 📊 **Barras de progreso de verdad** en todas partes: porcentaje, tamaño, velocidad y tiempo restante.
- ⚡ **Interfaz nativa y rápida** (C# y WPF): las páginas se abren al instante y nunca aparece ninguna ventana de PowerShell.
- 🌓 **4 temas** (Sistema, Negro, Blanco, Azul noche) y **5 idiomas**, que cambian al instante.
- ♿ **Usable con el teclado**: foco siempre visible, botones con nombre, contrastes WCAG en todos los temas.

## 🖼️ Capturas

<table>
  <tr>
    <td width="50%"><img src="screenshots/es/gaming.png" alt="Juego y rendimiento"><br><sub>🎮 <b>Juego y rendimiento</b>: un interruptor por ajuste, y todos los ajustes sin riesgo de la página con un clic.</sub></td>
    <td width="50%"><img src="screenshots/es/optimize-my-pc.png" alt="Optimizar mi PC"><br><sub>🚀 <b>Optimizar mi PC</b>: elige para qué usas tu PC, Tweakium hace el resto.</sub></td>
  </tr>
  <tr>
    <td width="50%"><img src="screenshots/es/cleanup.png" alt="Limpieza"><br><sub>🧹 <b>Limpieza</b>: cachés, registros y archivos temporales de las aplicaciones de tu PC, con el tamaño y el riesgo de cada línea.</sub></td>
    <td width="50%"><img src="screenshots/es/reinstall.png" alt="Reinstalar Windows"><br><sub>💿 <b>Reinstalación</b>: descargar, hacer la copia, crear tu ISO y la memoria USB, paso a paso.</sub></td>
  </tr>
</table>

<details>
<summary>📸 <b>Más capturas</b> (10)</summary>

<table>
  <tr>
    <td width="50%"><img src="screenshots/es/visual-effects.png" alt="Efectos visuales"><br><sub>✨ <b>Efectos visuales</b>: las 17 casillas de las Opciones de rendimiento de Windows, un interruptor cada una, aplicadas al momento.</sub></td>
    <td width="50%"><img src="screenshots/es/which-windows.png" alt="Qué versión de Windows elegir"><br><sub>🪟 <b>Qué versión elegir</b>: todas las ediciones lado a lado, por uso.</sub></td>
  </tr>
  <tr>
    <td width="50%"><img src="screenshots/es/install.png" alt="Instalar programas"><br><sub>📦 <b>Instalar</b>: cientos de aplicaciones con sus logotipos reales, instaladas con winget.</sub></td>
    <td width="50%"><img src="screenshots/es/file-explorer.png" alt="Ajustes del Explorador de archivos"><br><sub>📁 <b>Explorador de archivos</b>: todo lo que le concierne en una sola página.</sub></td>
  </tr>
  <tr>
    <td width="50%"><img src="screenshots/es/diagnostics.png" alt="Diagnóstico"><br><sub>🩺 <b>Diagnóstico</b>: congelaciones, bloqueos, discos y temperaturas, explicados.</sub></td>
    <td width="50%"><img src="screenshots/es/browsers.png" alt="Ajustes de los navegadores"><br><sub>🌐 <b>Navegadores</b>: Chrome, Brave, Firefox y Edge más ligeros mediante sus directivas oficiales.</sub></td>
  </tr>
  <tr>
    <td width="50%"><img src="screenshots/es/uninstall.png" alt="Desinstalar programas"><br><sub>🗑️ <b>Desinstalar</b>: el desinstalador oficial y luego todo lo que deja atrás.</sub></td>
    <td width="50%"><img src="screenshots/es/startup.png" alt="Programas al inicio"><br><sub>▶️ <b>Inicio</b>: un consejo de una línea bajo los programas que Tweakium conoce.</sub></td>
  </tr>
  <tr>
    <td width="50%"><img src="screenshots/es/update.png" alt="Hay una nueva versión disponible"><br><sub>🔄 <b>Actualizaciones</b>: una nueva versión se instala con un clic.</sub></td>
    <td width="50%"><img src="screenshots/es/home-white.png" alt="Tema Blanco"><br><sub>🌓 <b>Tema Blanco</b>: o Negro, Azul noche, o como Windows.</sub></td>
  </tr>
</table>

</details>

## 🧰 Qué incluye

| | |
|---|---|
| 🎮 **Rendimiento** | Juego y rendimiento, gráficos, energía y arranque, ratón, latencia, Modo de juego, ajustes de GPU. |
| 🟩 **Nvidia** | Todo el Panel de control de Nvidia (ajustes 3D, G-SYNC, pantallas, colores, escalado, RTX Video) y un Profile Inspector integrado, directo al controlador, sin instalar nada más. |
| 🔌 **Adaptador de red** | Los ajustes ocultos de tu tarjeta (ahorro de energía, control de flujo, búferes, moderación de interrupciones, Nagle), solo lo que ofrece tu controlador, con un consejo para cada uno. |
| 🔒 **Privacidad** | Telemetría, anuncios, rastreo, Copilot y Recall, sugerencias, historial, DNS, listas de bloqueo del cortafuegos. |
| 🌐 **Navegadores** | Chrome, Brave, Firefox y Edge más ligeros mediante sus **directivas oficiales**: sin procesos en segundo plano, telemetría, anuncios ni artilugios. |
| 🎨 **Apariencia** | Barra de tareas, menú Inicio, los **efectos visuales** de Windows con un interruptor por casilla, una página **Explorador de archivos** que lo reúne todo, y la vista previa del menú contextual real para quitar lo que no quieras. |
| ⚙️ **Sistema** | Una página de **Limpieza** (cachés, registros y archivos temporales de las aplicaciones de tu PC; cada línea dice qué se borra y si es arriesgado), aplicaciones de Windows, servicios agrupados por riesgo (Tweakium te pregunta qué usas antes de desactivar nada), actualizaciones, seguridad, herramientas y reparaciones puntuales. |
| 🩺 **Diagnóstico** | Congelaciones y bloqueos, salud de los discos, temperaturas, prueba de memoria, consejos de hardware, y mediciones de FPS, arranque y latencia. |
| 📦 **Programas** | Instala cientos de aplicaciones con winget, desinstálalas limpiamente con sus restos, ordena el inicio y obtén solo los controladores útiles. |
| 💿 **Reinstalar Windows** | Qué versión elegir, la ISO descargada en la aplicación, la copia de seguridad, tu propia ISO con tu idioma y tu perfil, la memoria USB, y volver a dejarlo todo como estaba después. |
| 🔔 **Tweakium** | Actualizaciones con un clic, notificaciones de Windows, modo en segundo plano junto al reloj, inicio con Windows, y los créditos de cada fuente. |

## 🛡️ Pensado para no romper nada

- ↩️ Antes de escribir nada, Tweakium guarda el valor anterior: apagar un interruptor devuelve exactamente lo que había, y **Deshacer todo** en la pantalla de inicio revierte todos sus cambios. Todo lo marcado como *Ya hecho* puede volver al valor de Windows.
- 🛟 Se crea un punto de restauración de Windows antes de tu primer cambio de la sesión.
- 🔍 Se detecta tu hardware: lo que no afecta a tu PC se oculta, y no se proponen los ajustes que lo perjudicarían (portátiles incluidos).
- ✅ Los programas solo se descargan del **sitio oficial** de su editor, y se comprueban sus firmas o su SHA-256 (Rufus, PresentMon, controladores, ISO de Windows, actualizaciones de Tweakium).
- 🚫 No se incluye ninguna activación pirata de Windows.

## 📂 ¿Dónde están mis datos?

Tweakium funciona por completo desde su .exe y solo escribe en:

- `C:\ProgramData\Tweakium`: el estado anterior a tus ajustes (para poder deshacerlos), tus perfiles, tu tema, tu idioma y tus preferencias de notificaciones, el registro `dernier-lancement.txt`, las herramientas oficiales descargadas a petición tuya y las copias de seguridad hechas antes de una desinstalación;
- `C:\Program Files\Tweakium\WebView2`: las bibliotecas de la ventana web integrada, copiadas ahí la primera vez que se abre la página de un servicio de alojamiento;
- `%TEMP%`: archivos temporales (una ISO en preparación, por ejemplo), borrados después.

## 🔨 Compilar el .exe

Todo usa el compilador de C# ya incluido en Windows (.NET Framework 4), sin descargar nada:

1. Clona o descarga este repositorio.
2. Haz doble clic en `build\Build-Exe.cmd`.

`Tweakium.exe` aparece en la raíz del repositorio. La interfaz está en `app\` (C# y WPF); el motor (`engine\Tweakium.ps1`), los catálogos (`engine\catalogue\`), los scripts de Ultimate (`engine\Ultimate\`) y las traducciones (`languages\`) van dentro del .exe y se ejecutan en memoria con el PowerShell de Windows. GitHub Actions compila y prueba cada cambio.

## ⚠️ Advertencia

Tweakium modifica ajustes profundos de Windows. Lee la descripción de los ajustes naranjas y rojos antes de activarlos. El software se ofrece tal cual, sin garantía (consulta la [licencia](../LICENSE)).

## 🙏 Créditos

Tweakium no existiría sin estos proyectos. ¡Gracias a sus autores!

- **[WinUtil](https://github.com/ChrisTitusTech/winutil)** de Chris Titus Tech, licencia MIT.
- **[Ultimate](https://github.com/FR33THYFR33THY/Ultimate)** de FR33THY, licencia MIT. Sus ajustes se convirtieron en interruptores y botones de Herramientas; tres scripts siguen incluidos, para juegos concretos.
- **Pack «OPTI W11»** de [CAPET](https://www.youtube.com/user/capetlevrai): ajustes retomados y reescritos.
- **[ThisIsWin11](https://github.com/builtbybel/ThisIsWin11)** de Builtbybel, licencia MIT: todos sus ajustes, plugins y scripts están reescritos en Tweakium.
- **[WindowsSpyBlocker](https://github.com/crazy-max/WindowsSpyBlocker)** de CrazyMax, licencia MIT: sus listas de bloqueo (cortafuegos y archivo hosts).
- **[Win11Debloat](https://github.com/Raphire/Win11Debloat)** de Raphire, licencia MIT: sus ajustes, listas de aplicaciones y tareas de telemetría están reescritos en Tweakium, y su plantilla de menú Inicio vacío se usa tal cual.
- **[Winaero Tweaker](https://winaero.com/winaero-tweaker/)** de Sergey Tkachenko: solo se retoman y reescriben las ideas. No se incluye ningún archivo de Winaero.
- **[GamingPCSetup](https://github.com/djdallmann/GamingPCSetup)** de djdallmann: las mediciones independientes detrás de los consejos de la página Adaptador de red y de varios ajustes (sonido en llamadas, TRIM del SSD, NetBIOS, cachés de shaders, tareas en segundo plano). Ningún archivo copiado.
- La documentación de **Microsoft** e **Intel** sobre adaptadores de red: consejos reescritos para la página Adaptador de red.
- **[NVAPI](https://github.com/NVIDIA/nvapi)** de Nvidia, licencia MIT: la lista oficial de ajustes del controlador.
- **[Nvidia Profile Inspector](https://github.com/Orbmu2k/nvidiaProfileInspector)** de Orbmu2k, licencia MIT: nombres y valores de los ajustes ocultos y el formato `.nip`. Su .exe no se incluye ni se ejecuta.
- **[RTX Video Tuner](https://github.com/marcmy/RTX-Video-Tuner)** de marcmy, licencia MIT: dónde guarda el controlador los ajustes de RTX Video.
- **[Rufus](https://github.com/pbatard/rufus)** y **[Fido](https://github.com/pbatard/Fido)** de Pete Batard, GPLv3: usados desde sus repositorios oficiales, no incluidos.
- **[massgrave.dev](https://massgrave.dev/)**: la lista de ISO oficiales de Microsoft (solo descargas, ningún script de activación).
- **[Internet Archive](https://archive.org/)**: copias públicas de las ISO de Windows, usadas solo si su suma de comprobación es la de Microsoft.
- **[WebView2](https://www.nuget.org/packages/Microsoft.Web.WebView2)** de Microsoft, licencia BSD: la ventana integrada donde se abre la página de un servicio de alojamiento.
- **[Winapp2](https://github.com/MoscaDotTo/Winapp2)**, licencia CC BY-SA 4.0: `Winapp2.ini`, la lista de cachés, registros y archivos temporales de miles de aplicaciones, incluida sin cambios para la página de Limpieza (solo se muestran sus reglas seguras).
- **[FluentCleaner](https://github.com/builtbybel/FluentCleaner)** de Builtbybel, licencia MIT: la idea de la página de Limpieza y sus reglas del Liberador de espacio de Windows (`Winsys.ini`, `Winsys2.ini`), incluidas sin cambios. El motor de limpieza está reescrito en Tweakium; el .exe de FluentCleaner no se incluye ni se ejecuta.
- **[PresentMon](https://github.com/GameTechDev/PresentMon)** de Intel, licencia MIT: medición de imágenes por segundo, descargado de su repositorio oficial, no incluido.
- **[Disable Passkeys](https://chromewebstore.google.com/detail/oapdndjfcfdeimbeemphceonhagcnlml)** de TheConfax, licencia MIT: extensión instalada desde las tiendas oficiales de los navegadores, solo si activas el ajuste que bloquea las claves de acceso.

Los detalles y los textos de las licencias están en [`THIRD-PARTY-LICENSES.txt`](../THIRD-PARTY-LICENSES.txt) y en la página **Créditos** de la aplicación.

## 📄 Licencia

[MIT](../LICENSE) © 2026 ireptorr
