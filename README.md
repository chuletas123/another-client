# Another Client

Distribución de Another Client para Windows x64.

Los paquetes completos y el instalador se distribuyen mediante **GitHub Releases**. El historial Git contiene el descargador, sus pruebas y los metadatos firmados del canal.

## Versión actual

El paquete actual es **Prebeta 1.5.24**, sin cuentas ni sesiones incluidas. Descarga [AnotherClientSetup.exe](https://github.com/chuletas123/another-client/releases/download/prebeta-1.5.24/AnotherClientSetup.exe) y ejecútalo con tu usuario habitual de Windows. También está disponible el [paquete ZIP completo](https://github.com/chuletas123/another-client/releases/download/prebeta-1.5.24/another.client.prebeta.1.5.24.zip).

Esta versión integra las capturas de imagen y video en el cliente, con audio de la aplicación y un delineado arcoíris durante la grabación, sin botón flotante ni temporizador. Corrige Party vacío dentro de las partidas, el botón Chat de otros jugadores y la visualización de solicitudes y avisos. También incorpora la moderación dentro del cliente y corrige la música y los metadatos de experiencias fuera del catálogo inicial. Las solicitudes y la aplicación de sanciones requieren el backend compatible del VPS.

Conserva las correcciones de perfiles, previews del avatar y accesorios, el botón de regreso del editor y el sonido al volver. Al actualizar aplica una sola vez Lava Glow, nieve y luces navideñas, conservando el modo claro u oscuro. El idioma inicial se toma del idioma de interfaz de Windows; los cambios posteriores se guardan. Reduce Motion está desactivado inicialmente y conserva una activación manual previa.

La actualización instala una carpeta de versión completa y verificada, sin mezclar recursos antiguos. Conserva los datos separados y la migración del perfil cifrado de la dirección pública anterior cuando aún no existe un perfil para la dirección actual. Una sesión vigente sigue su validación normal con el servidor. Consulta [las notas de Prebeta 1.5.24](docs/prebeta-1.5.24.md).

El setup **1.0.8** mantiene el icono del launcher y los accesos directos. Incluye el [desinstalador](docs/desinstalacion.md), disponible desde Aplicaciones instaladas o el menú Inicio.

El instalador descarga el cliente completo, verifica su firma e integridad y crea **Ac player** en el escritorio. Tanto ese acceso directo como **Another Client.exe** comprueban las actualizaciones antes de cargar el cliente. Si hay una nueva versión, muestran **Updating Another Client...** durante la descarga, verificación e instalación y después abren la versión nueva.

## Instalador y actualizaciones

La instalación utiliza `%LOCALAPPDATA%\Another Client`, con versiones completas en `Versions`. Los datos personales permanecen fuera de esas versiones. No se cambian las carpetas ni los protocolos del Roblox oficial.

El canal [alpha](channels/alpha.json) está firmado y el instalador incluye su clave pública de verificación. Consulta [distribución y publicación](docs/distribucion.md) para preparar versiones posteriores.

La ventana de preparación usa un fondo sólido en Windows 10, sesiones remotas o equipos sin desenfoque compatible. En Windows 11 conserva el desenfoque cuando está disponible. La falta de APIs o la desactivación de transparencia no impide el arranque.
