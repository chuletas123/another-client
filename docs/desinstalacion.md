# Desinstalación en Windows

El instalador registra **Another Client** para el usuario actual en Aplicaciones
instaladas de Windows. También crea **Uninstall Another Client** en el menú Inicio
y `Uninstall.exe` en `%LOCALAPPDATA%\Another Client`.

Las tres entradas muestran la misma confirmación en inglés, con botones **Yes**
y **No**. No es la opción predeterminada; Enter, Escape y cerrar el diálogo no
aceptan la eliminación. No existe una opción silenciosa que omita la confirmación.

Al confirmar, el desinstalador elimina las versiones, archivos del cliente,
descargas del actualizador, sesiones, configuraciones y respaldos privados dentro
de la carpeta de instalación. Retira sus accesos directos y su entrada de Windows.
Si el cliente sigue abierto o un componente está bloqueado, pide cerrarlo y falla
antes de comenzar a borrar los archivos. Un error durante la eliminación se
informa; no se presenta como una desinstalación completa.

Se conserva la carpeta `Ac Player\registration-policy`, su espejo cifrado en
`HKCU\Software\AnotherClient\RegistrationPolicy` y el registro que mantiene el VPS.
El desinstalador no lee ni modifica sus valores. Una reinstalación conserva la
restricción de crear otra cuenta, mientras permite iniciar sesión con cuentas
existentes. Una instalación nueva no recibe un registro de cuenta artificial.

No se eliminan archivos exportados del usuario fuera de la instalación, Roblox
oficial ni componentes compartidos de Windows como .NET, Visual C++ y WebView2.
La eliminación manual de archivos desde el Explorador no ejecuta un desinstalador
y, por tanto, no puede mostrar esta confirmación.

Las operaciones de borrado validan el directorio absoluto de instalación y
rechazan enlaces de directorio. La copia temporal del desinstalador se limpia al
terminar mediante un proceso oculto que solo conoce sus dos archivos temporales.
Las pruebas usan directorios, claves de registro y procesos sintéticos; no
desinstalan la aplicación del usuario ni abren sus cuentas.

## Corrección de progreso en setup 1.0.7

La ventana de progreso aparece antes de comprobar procesos. Esa comprobación usa consultas ligeras de la ruta del ejecutable y trabaja fuera del hilo de la interfaz. La ventana indica la búsqueda de componentes, la comprobación de permisos y el borrado. El progreso conserva solo el último estado para evitar acumular miles de callbacks en la interfaz.

La exclusión del actualizador comprueba si el mutex está realmente ocupado; acepta uno existente que esté libre y recupera uno abandonado. No elimina componentes mientras otro instalador mantiene el bloqueo. La confirmación Yes/No, la validación de rutas y la conservación del registro del dispositivo permanecen obligatorias.

La entrega verificada de la actualización sustituye también el setup1.0.6 y su desinstalador conocido. Así, una actualización automática recibe la corrección sin tener que descargar el nuevo setup manualmente. No sobrescribe ejecutables con huellas ajenas a las versiones reconocidas.
