# Inicialización nativa en alpha 1.5.16

El error `NATIVE_INITIALIZATION_TIMEOUT` indicaba que el jugador existía, pero su tabla de verificación en memoria todavía no estaba disponible. No indica por sí mismo un problema con el Registro de Windows.

El launcher crea inicialmente el proceso suspendido y prepara sus direcciones antes de reanudarlo. La versión anterior contaba esa preparación y la detección del proceso dentro del mismo límite de 15 segundos. En un equipo lento ese plazo podía vencer antes de que el jugador tuviera oportunidad de inicializar su interfaz.

Alpha 1.5.16 conserva 15 segundos para detectar el proceso propio. Después comienza un plazo independiente de 60 segundos para verificar su tabla. La conexión posterior de la interfaz también recibe su propio plazo. Las etapas solo renuevan el plazo al completar correctamente la tarea anterior; una cancelación no se recupera.

Las comprobaciones comienzan inmediatamente. Si todavía faltan datos, el intervalo de sondeo aumenta de 5 a un máximo de 100 milisegundos. No se añade una espera después de una verificación correcta. Permanecen los hashes del motor, identidad del proceso, cálculo de direcciones con ASLR, estructura estricta de cuatro claves y comprobación de lectura después de escribir. No se omite la verificación.

Los diagnósticos en inglés distinguen una tabla aún no publicada, lecturas incompletas, estructura incompatible, claves distintas y cierre anormal del launcher. Esto permite informar de la etapa que falló.

La prueba controlada reprodujo el mensaje original con una tabla publicada después de 16,2 segundos: la versión anterior agotó el plazo y la nueva completó la inicialización. Pasaron 48 comprobaciones de inicialización, 90 de plazos y cancelación, 179 de control de procesos y la integridad de los 2.752 archivos del paquete. Solo se iniciaron procesos sintéticos.

No se dispone de una captura técnica de los equipos que presentaron el error. Su duración y causa concreta requieren una prueba allí; las comprobaciones aisladas no sustituyen esa validación.
