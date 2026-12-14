# Another Client Prebeta 1.5.24

Actualización completa de Windows x64, secuencia firmada 22. Sustituye a Prebeta
1.5.23, secuencia 21. El instalador mantiene la versión 1.0.8 y su misma firma
de canal; no es necesario desinstalar ni borrar los datos personales.

## Cambios

- Capturas de imagen y video integradas, con audio de la aplicación y sin un programa de captura separado. F12 inicia/detiene el video; Capturas conserva el botón para detenerlo y abrir las carpetas de archivos.
- Delineado arcoíris durante la grabación, sin botón flotante ni temporizador. La animación se pausa al perder el foco. Se desactiva la opción que solicitaba el borde amarillo de Windows; su disponibilidad sigue las reglas de la API del sistema.
- Corrección del panel vacío de Party dentro de las partidas y del botón Chat que se ocultaba cuando no respondía la API de solicitudes. Los chats nativos siguen visibles si falta esa API y se muestran avisos de error traducidos.
- Solicitudes de mensajes, aceptación/rechazo y avisos de la app, mediante el backend compatible. Se mantienen las reglas de privacidad, bloqueo y pertenencia a conversaciones.
- Burbujas de mensajes de estado actualizadas, con los ajustes visuales de Home acumulados.
- Moderación en la misma ventana del cliente: advertencias, suspensiones y sanciones permanentes, textos localizados, cuenta regresiva basada en la hora del servidor y reactivación validada por el servidor.
- Corrección de la música del menú al entrar en experiencias fuera del catálogo inicial, y del título/icono de esas experiencias en Esc.
- Se conservan Home, detalles de juegos, avatar, sonidos, temas e idioma. Lava Glow, nieve y luces conservan su migración y las preferencias posteriores. Reduce Motion mantiene su valor inicial desactivado y guarda una activación manual.

## Instalación y comprobaciones

El ZIP contiene 2798 archivos de distribución, sin cuentas, sesiones ni claves
privadas. El instalador verifica la firma, el archivo completo y cada recurso,
extrae en una carpeta de versión nueva y activa la actualización al terminar.
No mezcla archivos de la versión anterior y conserva los datos separados.

La prueba de actualización utiliza el ZIP público exacto de Prebeta 1.5.23,
con datos sintéticos separados, un archivo obsoleto de prueba y el flujo real
de activación y respuesta firmada. No inicia una cuenta ni una partida real.

Las pruebas de codificación usan imágenes sintéticas; la apariencia del borde
de grabación se comprueba manualmente. Windows puede conservar su indicador
si no permite captura sin borde o si otra sesión lo exige. Consulta la
[API de captura de Windows](https://learn.microsoft.com/en-us/uwp/api/windows.graphics.capture.graphicscapturesession.isborderrequired).

Las solicitudes y las sanciones requieren las integraciones correspondientes
del VPS. Esta publicación no despliega ni reinicia servidores y no cambia la APK.
