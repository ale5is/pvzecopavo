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
