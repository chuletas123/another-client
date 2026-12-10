# Another Client

Distribución de Another Client para Windows x64.

Los paquetes completos y el instalador se distribuyen mediante **GitHub Releases**. El historial Git contiene el descargador, sus pruebas y los metadatos firmados del canal.

## Versión actual

El paquete actual es **Prebeta 1.5.20 — Corrección 1**, sin cuentas ni sesiones incluidas. Descarga [AnotherClientSetup.exe](https://github.com/chuletas123/another-client/releases/download/prebeta-1.5.20-correction-1/AnotherClientSetup.exe) y ejecútalo con tu usuario habitual de Windows.

Esta corrección restaura Home detrás de los perfiles, los previews del avatar y los accesorios, añade el botón de regreso del editor y recupera el sonido al volver. También actualiza la foto junto al nombre al confirmar el avatar completo.

Esta versión incluye el nuevo Home, el icono de la aplicación, mejoras en Messages, perfiles, avatares, anuncios, transiciones y sonidos. Al actualizar aplica una sola vez Lava Glow, nieve y luces navideñas, conservando el modo claro u oscuro. El idioma inicial se toma del idioma de interfaz de Windows; los cambios posteriores se guardan. Reduce Motion está desactivado inicialmente y conserva una activación manual previa.

La actualización instala una carpeta de versión completa y verificada, sin mezclar recursos antiguos. Conserva los datos separados y migra el perfil cifrado de la dirección pública anterior cuando aún no existe un perfil para la dirección actual. Una sesión vigente sigue su validación normal con el servidor. Consulta [Prebeta 1.5.20 — Corrección 1](docs/prebeta-1.5.20-correction-1.md).

Incluye el cierre del juego al cerrar o terminar el cliente, el nombre de usuario nativo fijo en Ajustes y la confirmación del cambio de contraseña por el servidor. Conserva las correcciones de previews de avatar, R15, cabezas dinámicas, maquillaje y reparación completa de archivos faltantes o dañados desde un paquete firmado.

El setup **1.0.8** actualiza también el icono del launcher y sus accesos directos. Conserva el [desinstalador](docs/desinstalacion.md) con confirmación **Yes/No** en inglés, disponible desde Aplicaciones instaladas o el menú Inicio.

El instalador descarga el cliente completo, lo verifica y crea **Ac player** en el escritorio. Tanto ese acceso directo como el propio **Another Client.exe** comprueban las actualizaciones antes de cargar el cliente. Si hay una nueva versión, muestran **Updating Another Client...** durante la descarga, verificación e instalación y después abren la versión nueva.

## Instalador y actualizaciones

La instalación utiliza `%LOCALAPPDATA%\Another Client`, con versiones completas en `Versions`. Los datos personales permanecen fuera de esas versiones. No se cambian las carpetas ni los protocolos del Roblox oficial.

El canal [alpha](channels/alpha.json) está firmado y el instalador incluye su clave pública de verificación. Consulta [distribución y publicación](docs/distribucion.md) para preparar versiones posteriores.

La ventana de preparación usa un fondo sólido en Windows 10, sesiones remotas o equipos sin desenfoque compatible. En Windows 11 conserva el desenfoque cuando está disponible. La falta de APIs o la desactivación de transparencia no impide el arranque.
