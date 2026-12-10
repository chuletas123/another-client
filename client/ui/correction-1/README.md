# Corrección 1 de Prebeta 1.5.20

Adaptadores de la interfaz incluida en UniversalApp de la base Windows 0.712.

`SurfacePolicy` conserva la transparencia de los perfiles y las escenas del editor. `Container` y `AvatarBack` reciben ese fragmento al compilar. El botón se inserta como hijo del proveedor nativo de estilos.

`ItemThumbnail` recibe `ThumbnailResolver`, que consulta las revisiones actuales de las imágenes en lotes de hasta 50, comparte resultados y limita la caché a 256 entradas durante 120 segundos. Conserva las esquinas, referencias y estados de carga nativos.

`PhotoRefresh` espera que cabeza y cuerpo correspondan a las revisiones completas y precarga sus imágenes antes de emitir el cambio. `Portrait` actualiza la foto junto al nombre. `SceneTheme` sólo pinta la geometría del fondo nativo; restaura sus valores al salir. `Sky` utiliza 31 texturas locales pequeñas, incluidas en el paquete completo.

`BackNavigation` conecta el sonido al despacho real de NavigateBack después de la comprobación del bloqueo. `Policy` impide que un evento anidado de entrada a Home sustituya el sonido de regreso.

Los fragmentos se incorporan al bytecode compilado y firmado del paquete; no se cargan como scripts externos editables en la instalación. Se verificaron 67 casos de lógica, saltos y capturas del bytecode, firmas y recuperación de recursos. La comprobación manual confirmó avatar, accesorios, botón de regreso y Home detrás del perfil.
