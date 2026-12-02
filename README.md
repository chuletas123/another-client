# Another Client

Distribución de Another Client para Windows x64.

Los paquetes completos y el instalador se distribuyen mediante **GitHub Releases**. El historial Git contiene el descargador, sus pruebas y los metadatos firmados del canal.

## Versión actual

El paquete actual es **alpha 1.5.19**, sin cuentas ni sesiones incluidas. Descarga [AnotherClientSetup.exe](https://github.com/chuletas123/another-client/releases/download/alpha-1.5.19/AnotherClientSetup.exe) y ejecútalo con tu usuario habitual de Windows.

Esta versión corrige el límite prematuro de inicialización que podía impedir abrir la interfaz en equipos lentos. Separa las etapas de arranque, conserva sus verificaciones y muestra errores más precisos en inglés. Consulta los detalles y límites de las pruebas en [arranque nativo](docs/arranque-nativo.md).

Incluye el cierre del juego al cerrar o terminar el cliente, el nombre de usuario nativo fijo en Ajustes y la confirmación del cambio de contraseña por el servidor. Conserva las correcciones de previews de avatar, R15, cabezas dinámicas, maquillaje y reparación completa de archivos faltantes o dañados desde un paquete firmado.

El setup **1.0.7** añade un [desinstalador](docs/desinstalacion.md) con confirmación **Yes/No** en inglés. Se puede abrir desde Aplicaciones instaladas de Windows o el menú Inicio. Conserva la política del dispositivo que impide crear cuentas adicionales.

El instalador descarga el cliente completo, lo verifica y crea **Ac player** en el escritorio. Tanto ese acceso directo como el propio **Another Client.exe** comprueban las actualizaciones antes de cargar el cliente. Si hay una nueva versión, muestran **Updating Another Client...** durante la descarga, verificación e instalación y después abren la versión nueva.

## Instalador y actualizaciones

La instalación utiliza `%LOCALAPPDATA%\Another Client`, con versiones completas en `Versions`. Los datos personales permanecen fuera de esas versiones. No se cambian las carpetas ni los protocolos del Roblox oficial.

El canal [alpha](channels/alpha.json) está firmado y el instalador incluye su clave pública de verificación. Consulta [distribución y publicación](docs/distribucion.md) para preparar versiones posteriores.

La ventana de preparación usa un fondo sólido en Windows 10, sesiones remotas o equipos sin desenfoque compatible. En Windows 11 conserva el desenfoque cuando está disponible. La falta de APIs o la desactivación de transparencia no impide el arranque.
