# Prebeta 1.5.20

Distribución preliminar para Windows x64. El nombre de la entrega es Prebeta 1.5.20; el canal firmado existente continúa en `channels/alpha.json` para que los clientes anteriores reciban la actualización. La secuencia de actualización es 19, posterior a la secuencia pública 18 de alpha 1.5.19.

El paquete contiene el Home rediseñado, mejoras de navegación y Messages, temas en las transiciones, la nueva identidad visual, decoraciones navideñas, sonidos de interfaz y los ajustes de perfiles, avatares, anuncios y páginas de experiencias realizados para esta entrega. Las funciones sociales nuevas que dependen de la integración del VPS requieren ese servicio; el paquete no despliega servidores.

## Instalación y sesión

El instalador descarga y verifica los 2769 archivos de la entrega antes de activar una carpeta de versión nueva. No copia los recursos sobrantes de la versión anterior. Los perfiles personales permanecen fuera de `Versions`; la versión anterior queda disponible para recuperación.

La dirección pública del servicio cambió respecto de alpha 1.5.19. El launcher migra únicamente su perfil cifrado conocido, bajo el mismo usuario de Windows, y sólo si no existe un perfil para la dirección actual. No modifica el perfil anterior ni importa sesiones del navegador o de Roblox. La sesión migrada mantiene las comprobaciones normales del servidor; una sesión vencida o revocada requiere autenticarse.

## Valores iniciales

En el primer arranque de esta entrega se aplica Lava Glow y se activan nieve y luces. Se conserva el modo claro, oscuro o del sistema. Después, las elecciones del usuario persisten y no se restablecen al reiniciar o cambiar de cuenta.

Reduce Motion queda desactivado cuando no existe una elección explícita anterior. Una activación manual se conserva. El idioma de interfaz de Windows determina el idioma inicial compatible; inglés de Estados Unidos mantiene el valor predeterminado. Un cambio posterior desde el cliente se guarda. El idioma de las experiencias se mantiene separado.

## Validación

Se verificaron el manifiesto, los recursos de recuperación y las firmas internas de interfaz, además de la actualización completa desde el inventario público de alpha 1.5.19 en una instalación aislada. Las pruebas comprueban la carpeta limpia, la activación atómica, la conservación de datos separados y la ausencia de un ciclo de actualizaciones. Otras pruebas usan perfiles cifrados sintéticos para comprobar sesión, preferencias y migración; no se leen ni empaquetan cuentas personales.

El setup conserva las comprobaciones de integridad y los mecanismos de reparación y desinstalación existentes. Esta entrega no implica una validación en todos los dispositivos Windows ni una nueva firma Authenticode de editor.
