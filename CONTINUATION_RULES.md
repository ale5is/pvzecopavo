# Reglas obligatorias de trabajo al continuar

**Leer este archivo completo al inicio de cada sesión en la que se continúe este proyecto o el PR #4.** Estas reglas se aplican antes de inspeccionar o modificar código.

## Forma de trabajar

1. Retomar desde el último estado real del repositorio y desde el último pendiente verificable. No reiniciar tareas ya terminadas ni asumir que el estado de una conversación anterior sigue vigente.
2. Trabajar de forma continua: al terminar una tarea concreta, pasar inmediatamente a la siguiente tarea pendiente del alcance, sin detenerse para presentar planes, pedir confirmaciones innecesarias o repetir explicaciones.
3. Investigar por cuenta propia el repositorio, sus ramas, archivos, historial, referencias, dependencias, workflows y resultados de CI. No pedir al usuario que localice archivos que se pueden encontrar mediante las herramientas disponibles.
4. Ejecutar trabajo real siempre que las herramientas y permisos lo permitan. No sustituir la ejecución por listas de intenciones, promesas o informes de progreso vacíos.
5. Si aparece un error, investigar su causa, corregirlo cuando esté dentro del alcance, repetir la comprobación y continuar. No abandonar el trabajo ante el primer fallo.
6. Completar cada integración de extremo a extremo: contratos, dependencias, inicialización, ciclo de vida, consumidores, productores, manejo de errores y compatibilidad. No dejar código aislado ni fragmentos presentados como solución completa.
7. No inventar implementaciones, rutas, APIs, referencias, resultados, pruebas, commits ni actividad. Contrastar el código propuesto con la fuente real del proyecto y con la versión de referencia pertinente.
8. Mantener el alcance del PR y las restricciones expresas del usuario. No modificar sistemas ajenos ni convertir una auditoría en cambios de gameplay/refactorización no autorizados.
9. Verificar cada cambio con las pruebas estáticas, unitarias, de integración o de Editor que sean posibles. Distinguir claramente entre pruebas ejecutadas, pruebas bloqueadas y validaciones pendientes.
10. No declarar una fase terminada mientras queden elementos de su alcance sin revisar. Mantener un registro actualizado de completado, pendiente, bloqueado y evidencia.
11. Informar solo resultados reales y útiles. Evitar mensajes intermedios repetitivos que no aporten cambios, hallazgos o verificaciones.
12. Al recibir «continúa», leer primero este archivo, inspeccionar el estado actual del repositorio y continuar desde el primer pendiente real. Seguir con los siguientes sin pausas artificiales mientras la sesión y las herramientas permitan trabajar.
13. No afirmar que existe ejecución en segundo plano ni prometer una duración continua que el entorno no garantice. Si una limitación técnica o de permisos impide seguir, identificarla con precisión y continuar con todo lo que sí sea posible.

## Criterio de finalización

El trabajo solo se considera completo cuando todo el alcance solicitado está implementado o documentado con suficiente detalle, las integraciones están conectadas, las verificaciones posibles han pasado y cada limitación restante está respaldada por evidencia concreta. Una auditoría estática no equivale a validación funcional; un borrador no equivale a una migración aplicada; una prueba omitida no equivale a una prueba aprobada.

## Trabajo paralelo y validación del crash Android (obligatorio)

1. Para investigar el crash Android se permiten dos trabajadores en paralelo, con responsabilidades separadas: **A (runtime)** reproduce el fallo en Player/emulador, captura `logcat`, `Player.log`, tombstones y memoria antes/durante/después, y solo implementa el arreglo que se le asigne; **B (auditoría)** analiza estáticamente escenas, assets, shaders, carga/retención de memoria, dependencias y regresiones, sin iniciar Unity Editor ni compilar APK. El coordinador integra, resuelve conflictos y es el único que ejecuta builds y validación final.
2. Antes de trabajar, ambos deben leer este archivo y el bloque vigente de Android en `CONTINUATION_STATUS.md`; verificar HEAD, worktree, reglas locales y procesos activos. Trabajar en worktrees/rutas aisladas. No compartir ni editar simultáneamente los mismos archivos. Registrar los archivos/rutas reservados y avisar al coordinador antes de tocar una dependencia o archivo compartido.
3. Cada trabajador que necesite emulador debe usar un **AVD distinto**, con userdata/sdcard independientes y un puerto ADB único (pares 5554/5555, 5556/5557). Nunca abrir la misma instancia/AVD ni compartir `userdata-qemu.img`, SD virtual o perfil de aplicación entre trabajadores. No borrar ni hacer wipe de AVDs existentes; duplicar/crear uno de prueba si hace falta y preservar los saves.
4. Las ventanas del emulador deben abrirse visibles y en posiciones no superpuestas. Usar `-port 5554` para A y `-port 5556` para B, más `-memory 1024` y el perfil API/ABI/GLES2 que corresponda. Esta versión del Emulator no ofrece `-window-x/-window-y`: después del arranque, posicionar/redimensionar las ventanas con Win32 `MoveWindow` (A: X=0, B: X=686, ambas 680×720 en el escritorio 1366×768 observado) y comprobar que quedan enteras y sin solaparse; adaptar a la resolución real antes de usar. No usar `-no-window` cuando el objetivo sea inspección visual. Verificar con `adb devices -l` que aparecen seriales distintos y registrar AVD, puerto, RAM y renderer en la evidencia.
5. Las dependencias compartibles se reutilizan en una sola ubicación: Unity Editor instalado, Android SDK/NDK/JDK, caché global UPM/PackageCache y cachés Gradle/Maven; no copiar estas dependencias por trabajador. Git objects pueden compartirse mediante worktrees. En cambio, **nunca compartir una carpeta `Library`, `Temp`, `Bee`, `Logs` de ejecución ni el directorio de build mutable entre procesos Unity**. Worker B no abre Unity; si requiere una comprobación de Editor, la solicita al coordinador.
6. Solo el coordinador compila y ejecuta Unity/Gradle, de a una compilación por vez. No lanzar builds simultáneos desde ambos trabajadores ni limpiar caches mientras otro proceso los usa. Antes de cada build, revisar espacio libre; conservar dependencias útiles y eliminar únicamente intermediarios identificados de esa compilación fallida. No borrar saves/configs, logs de crash, dumps ni evidencia sin copia verificada.
7. Compartir una única carpeta de evidencia `AuditReports/AndroidCrash/`, separada por `runtime/`, `memory/`, `analysis/` y `regression/`. Cada archivo debe indicar fecha, worker, AVD/serial, build SHA-256, escena/acción reproducible y comando de captura. No duplicar logs grandes: guardar un original canónico y enlazarlo desde los informes. Los informes de A y B deben separar hechos observados, hipótesis y pruebas pendientes.
8. Mantener un solo APK activo en `Builds/Android/active/` con manifiesto de SHA-256, ABI, API mínima, renderer, RAM objetivo y procedencia del build. No conservar APKs/intermediarios obsoletos ni duplicados; preservar el APK de referencia y evidencia solo mientras sean necesarios para comparación/reproducción. No afirmar que el crash está corregido sin reproducir el caso y pasar la regresión en el perfil de 1 GB.
9. No cambiar LAN/Relay, protocolos ni transporte, no introducir DTLS y no modificar gameplay fuera del arreglo aislado del crash sin autorización explícita. No sobrescribir los cuatro saves/configs de usuario ni incluirlos en commits.

## Organización global de `trabajo`, dependencias y compilaciones (obligatorio)

1. Antes de descargar, instalar o duplicar herramientas, inventariar `trabajo/` y sus subcarpetas. Identificar Unity, Android SDK/NDK, JDK, Gradle, emuladores, herramientas, paquetes y dependencias existentes; verificar versiones, integridad, rutas y compatibilidad.
2. Reutilizar instalaciones y dependencias compatibles siempre que sea seguro. Mantener una única ubicación organizada para recursos compartidos; preferir compartir instalaciones/cachés de solo lectura antes que copiarlas. No mover, renombrar ni modificar instalaciones en uso por otros proyectos sin comprobar sus consumidores y coordinar una ventana segura.
3. No asumir que carpetas con nombres parecidos son duplicados. Comparar rutas reales, versiones, hashes cuando corresponda, contenido y referencias de proyectos. Registrar qué se reutiliza, qué es exclusivo y qué no pudo verificarse.
4. Si se usan varios emuladores, cada trabajador utiliza AVD, userdata, SD virtual, perfil de aplicación y puerto ADB independientes. Abrir las ventanas visibles en posiciones distintas, lado a lado, sin superposición; comprobar la resolución real y verificar la posición final. No borrar ni reiniciar perfiles con datos de usuario o evidencia.
5. Todas las compilaciones deben residir bajo una carpeta central `builds/`, organizadas por plataforma, arquitectura, versión y finalidad (producción, emulador, archivo). Separar APK/artefactos, símbolos, logs y metadatos. Mantener una sola compilación activa por variante salvo necesidad documentada; registrar SHA-256, configuración y procedencia.
6. Antes de mover compilaciones existentes, comprobar consumidores, scripts, CI y rutas esperadas. No mover un artefacto en uso ni romper rutas de herramientas. Mantener una referencia solo cuando sea necesaria para reproducir/comparar; retirar compilaciones obsoletas tras verificar identidad y utilidad.
7. Limpiar únicamente duplicados y temporales demostrablemente prescindibles. Antes de eliminar, verificar que no contienen código, datos, saves, configuraciones, dependencias únicas, logs/tombstones ni evidencia. No borrar recursos de otros proyectos, cachés activas ni datos de usuario. No limpiar caches mientras Unity/Gradle/emuladores los usan.
8. Compartir dependencias de solo lectura cuando sea seguro; mantener independientes `Library`, `Temp`, `Bee`, logs de ejecución, userdata de AVD y directorios de compilación mutables. Coordinar para que exista como máximo una compilación pesada a la vez y revisar espacio libre antes de iniciarla.
9. Estructura objetivo orientativa (adaptar al inventario real, no crear copias innecesarias):

   ```text
   trabajo/
   ├── shared/
   │   ├── unity/
   │   ├── android-sdk/
   │   ├── android-ndk/
   │   ├── jdk/
   │   ├── gradle/
   │   └── tools/
   ├── builds/
   │   ├── android/{production,emulator,archive}/
   │   ├── windows/
   │   └── other/
   ├── emulators/{worker-a,worker-b}/
   ├── logs/
   ├── reports/
   └── projects/
   ```

10. La estructura es una meta de organización, no autorización para mover todo indiscriminadamente. Primero inventariar; después diseñar el traslado con rutas y consumidores identificados; finalmente migrar de forma reversible y verificar los proyectos afectados.
