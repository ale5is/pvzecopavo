# Auditoría de contratos de persistencia

Fecha: 2026-12-12  
Rama: `refactor/architecture-audit`  
Fuente principal: `Assets/Scripts/00_Core/GameManager.cs` y modelos `Assets/Scripts/04_Save/Models/`.

## 1. Responsabilidades actuales

GameManager implementa más de un repositorio lógico:
- Configuración global: `SettingSave`, en `SavePath/FixedInfo.SettingInfoName`, JSON sin `Encrypt`.
- Perfil de usuario: `UserSave`, en `lastSavePath/Player.config`, JSON cifrado con `Encrypt`.
- Estadísticas/logros: `StatsAndAcvSave`, en `lastSavePath/SAAInfo.config`, cifrado; también se contemplan nombres legacy.
- Progreso de series/niveles: `LvSeries`, `Wsave{SeriesId}.config`, cifrado; lectura contempla `.bak` y extensión legacy.
- Contenido personalizado: `CustomMapSave` y `CustomLevelSave`, directorios `custom/maps` y `custom/levels`, cifrado.
- Inicio/perfil activo: selección de último perfil, fallback al primer perfil válido y preparación de estado vacío.
- Sincronización con managers activos: recursos, opciones, quick chat, volumen, selector de cartas, clima y settings gráficos.

## 2. Contrato de escritura compartido

`TryWriteSaveFile(path, contents, context)` es la primitiva común:
1. Crea el directorio padre si hace falta.
2. Escribe primero `path.tmp`.
3. Si ya existe destino, intenta `File.Replace(temp, path, backup)`.
4. Si Replace falla y el temporal sigue existiendo, copia el original a `.bak`, elimina destino y mueve temporal.
5. Si no existía destino, mueve temporal.
6. Ante error intenta recuperar backup si el destino ya no existe y elimina temporal restante.
7. Devuelve bool y registra el contexto del error.

**Precaución de migración:** no reemplazar por una escritura directa ni cambiar el orden temp/replace/recovery. Antes de modificar, añadir pruebas para destino inexistente, destino existente, Replace no soportado, fallo de escritura, fallo entre delete/move y recuperación desde backup.

## 3. Formato y compatibilidad

- `Encrypt` aplica XOR carácter a carácter con `keyChars`; `Decrypt` llama a la misma función. Es una transformación reversible del formato existente, no cifrado criptográfico fuerte.
- Los saves de perfil/estadísticas/progreso/mapas/niveles personalizados pasan por Encrypt/Decrypt.
- Settings se guardan como JSON directo; no cifrar al extraer sin migración compatible.
- Perfil acepta archivo canónico `Player.config`, su `.bak`, y nombre legacy `FixedInfo.PlayerInfoName` con backup.
- Progreso de nivel acepta `Wsave{series}.config`, backup y variante legacy `FixedInfo.FileExtension`.
- Settings acepta archivo principal y backup. Detecta JSON vacío que parsea pero no contiene ninguna clave conocida; continúa buscando fallback.
- Settings normaliza volúmenes ausentes/NaN/Infinity a 1, limita volumen a [0,1], FrameType a [0,5] y calidad a rango disponible. Los archivos viejos sin preset de rendimiento conservan defaults compatibles.
- Perfil rechaza datos sin `playerName`; progreso rechaza series vacías; estas validaciones evitan tratar objetos JSON vacíos como datos válidos.
- Contenido personalizado valida ruta completa, categoría esperada, directorio padre exacto y extensión `.config`; mantener protección contra path traversal.

No se debe alterar nombres de campos JSON, nombres de archivos, extensiones, keyChars, ni la estrategia de fallback en el primer lote de extracción.

## 4. Dependencias vivas que impiden una extracción mecánica

`SaveUserInfo` no es solo serialización: actualiza el modelo desde PlayerManager (dinero), GobalLight, SeedBank (IsCdDown y LastSelectCard), PlayerManager (opciones de sol), SkyManager (recolección lenta) y UIManager (quick chat). Cuando esos managers no están cargados, conserva valores previos en vez de escribir defaults y borrar datos.

`SaveSetting` también consulta AudioManager, UIManager.SetPanel, SkyManager y SeedBank. Conserva `currentSetting` cuando los managers de escena no están activos, actualiza pantalla completa, volumen, resolución/calidad, VSync, lluvia/niebla y selector de cartas.

`SaveLvInfo` consulta LV y LVManager.PassTime y modifica contadores/tiempos de niveles fáciles y difíciles antes de serializar `CurrLvSeries`. No mover esta lógica al repositorio: el repositorio solo debe persistir un modelo; el servicio de progreso debe construir/actualizar el estado.

Los hooks `OnApplicationPause` y `OnApplicationQuit` guardan perfil, estadísticas y settings en secuencia. El arranque carga settings antes del perfil, luego estadísticas/progreso; preservar orden y estados de progreso mientras se extrae.

## 5. Extracción destino con límites claros

| Componente destino | Responsabilidad permitida | No debe hacer |
|---|---|---|
| `SaveFileStore` | Escritura temporal, replace, backup y recuperación | Leer managers Unity o decidir progreso |
| `ProfileRepository` | Cargar/guardar UserSave, legacy/fallback y validación de perfil | Leer UI, audio o mundo |
| `SettingsRepository` | Parsear/normalizar SettingSave y archivo JSON | Aplicar UI/QualitySettings directamente |
| `StatsRepository` | Cargar/guardar StatsAndAcvSave y compatibilidad legacy | Actualizar managers visuales |
| `LevelProgressRepository` | Cargar/guardar LvSeries y migración de formato | Calcular victoria, tiempos ni desbloqueos |
| `CustomContentRepository` | Validar paths, enumerar, cargar/guardar/borrar DTOs | Instanciar mapas o cambiar escenas |
| `ProfileService` | Perfil activo, selección y coordinación de carga | Implementar I/O directamente |
| `SettingsService` | Capturar/aplicar settings desde adaptadores Unity | Ser el dueño del archivo |
| `ProgressionService` | Selección de serie, resultados, desbloqueos y progreso | Escribir archivos directamente |

`GameManager` debe permanecer temporalmente como fachada compatible para campos, propiedades y métodos consumidos desde escenas, prefabs y otros scripts.

## 6. Casos de prueba mínimos antes de extraer

1. Perfil canónico válido; perfil legacy válido; canónico corrupto con backup válido; perfil vacío; ruta fuera de directorio administrado.
2. Cambio entre dos perfiles: estadísticas del perfil anterior no pueden filtrarse al siguiente.
3. Settings con volumen 0 intencional; volumen ausente; NaN/Infinity; JSON vacío; backup válido; calidad guardada fuera del rango actual.
4. Save/Load de las tres listas de progreso (normal, minijuego, puzzle), archivo legacy y recuperación desde backup.
5. Guardar desde menú sin SeedBank/SkyManager/PlayerManager: las opciones previas deben conservarse.
6. Guardar al pausar y al cerrar: sin doble corrupción ni pérdida de datos.
7. Custom maps/levels: ruta correcta, ruta con traversal, categoría incorrecta, extensión incorrecta, archivo legacy y referencias entre nivel/mapa.
8. Fallos de I/O simulados en cada etapa de escritura temporal/reemplazo/recuperación.

## 7. Riesgos que siguen abiertos

- La transformación XOR debe conservarse para compatibilidad aunque no sea criptografía segura; diseñar una futura migración de formato separada y explícita si se requiere protección real.
- La política exacta de backups debe caracterizarse con pruebas de filesystem antes de simplificarla.
- El cambio de perfil tiene que restablecer estadísticas/achievements; el propio código incluye una protección explícita contra herencia de stats.
- Las rutas de custom content se basan en el root de aplicación/proyecto; confirmar comportamiento en Windows/Android antes de cambiar la raíz.
- El inventario de los 25 DTO sin `[Serializable]` ya está completado en `NETWORK_DTO_SERIALIZATION_FINDING.md`, con los campos públicos de cada tipo y el cruce de los 48 archivos de mensajes (25 faltantes, 23 controles positivos). Se identificaron 23 usos en `FromJson`, un uso cliente en `ToJson` (`SlotMchBag`) y `WaitReconnectBag` sin consumidor en los routers. Sigue pendiente recorrer todos los consumidores indirectos/dinámicos de cada modelo, verificar los esquemas completos de los modelos de guardado y ejecutar round-trip/compatibilidad en Unity.

**Estado:** contrato de persistencia documentado desde el código fuente. No se modificaron datos ni formatos, no se ejecutaron pruebas de I/O y no se compiló el juego.
