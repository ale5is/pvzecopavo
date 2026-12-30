# Matriz de riesgos de regresión — comparación estática con main

## Alcance y referencias

- Repositorio: ale5is/pvzecopavo.
- PR documental: #4, rama refactor/architecture-audit.
- Rama de código auditada: repair/sun-coin-shader-animation-audit (base del PR #4).
- Comparación confirmada: main → repair/sun-coin-shader-animation-audit = 1.033 commits ahead, 0 behind, 197 archivos cambiados.
- El head actual del PR #4 está 1.043 commits por delante de main porque suma sus tres commits documentales sobre esa base. Esto no significa que los tres commits hayan modificado los 197 archivos de código.
- main permanece intacta. Este documento no modifica scripts ni recursos.
- Revisión estática de fuentes/configuración; no equivale a compilación, Play Mode ni pruebas de dispositivo.

## Reconciliación del inventario completo del árbol Git

El árbol recursivo de la rama de código fue consultado directamente en GitHub y no aparece truncado. El recuento por extensión confirma: 471 archivos `.cs`, 416 `.anim`, 155 `.controller`, 250 `.prefab`, 58 shaders, 155 `.mat` y 2 escenas. Hay 6.596 archivos `.meta` dentro de 13.180 blobs totales. Los 155 materiales corresponden al proyecto completo; 15 era un recuento incorrecto del subconjunto `Assets/Material`.

La auditoría anterior de consumidores de `CreateOneZombie` y `GetGridByWorldPos` cubrió 169 archivos C# que figuraban en el diff de código, no los 471 scripts del árbol. No se extrapolan esos resultados al resto de los scripts. Para cubrir assets y referencias serializadas se añadió el runner de Editor descrito en `ARCHITECTURE_AUDIT_AND_REFACTOR_PLAN.md`. El runner ahora incluye un índice detallado de llamadas por cada script, curvas y eventos por clip, nodos/condiciones/blend trees/overrides de Animator, componentes y referencias de prefabs/escenas, UnityEvents, materiales y patrones de shaders. La ejecución `49026620118` falló antes de lanzar Unity porque falta el secreto `UNITY_LICENSE`; no produjo informes ni artefactos. Por tanto, los cruces de los 416 clips, 155 controladores, 250 prefabs y jerarquías completas siguen pendientes de ejecución y revisión.

## Hallazgos priorizados

### R-01 — Riesgo de doble despacho de eventos de ratón
**Prioridad: alta — necesita reproducción en Unity.**

Evidencia:
- ProjectSettings/ProjectSettings.asset cambia activeInputHandler de 1 (Input System) a 2 (Both).
- Assets/Scripts/00_Core/SceneInputCompat.cs realiza raycast y envía manualmente OnMouseDown, OnMouseUp, OnMouseEnter, OnMouseExit y OnMouseOver mediante SendMessage.
- El shim se crea con RuntimeInitializeOnLoadMethod y procesa mouse y touch.

Riesgo:
Con Both, Unity conserva también la ruta de entrada legacy. Si el motor entrega los eventos OnMouse nativos además del envío manual del shim, una pulsación física podría ejecutar dos veces callbacks como botones, selección de casillas o acciones de escena. La lectura estática no demuestra que el doble evento ocurra en todos los dispositivos/configuraciones; debe reproducirse con mouse y touch antes de decidir el arreglo.

Verificación requerida:
1. En una escena de prueba, registrar una sola pulsación en OnMouseDown/Up y comparar cantidad de invocaciones con Input System only y Both.
2. Repetir en collider 2D, collider 3D, UI encima de collider y objetos con Rigidbody/collider hijo.
3. Mantener una única fuente de eventos por plataforma: no desactivar el shim táctil sin reemplazo funcional.

### R-02 — El modo de máximo rendimiento no cubre de igual forma los objetos nuevos
**Prioridad: alta — defecto de cobertura estática confirmado.**

Evidencia:
- Assets/Scripts/01_Gameplay/World/PoolManager.cs llama PerformanceMode.ApplyTo(instanceObject) cada vez que entrega un objeto del pool.
- PerformanceMode.ApplyTo trata Cloud, JalapenoFire, FirePea, MeltPea y Cage, además de suprimir ParticleSystems anidados.
- PerformanceMode.ApplyToScene también invoca el tratamiento especial para ArmDropEF, EquipDropEF, HeadDropEF y ZombieHeadParticle.
- Esas cuatro clases tienen SetMaximumPerformance(true) para terminar/devolver al pool efectos cosméticos activos.

Riesgo:
Un ArmDropEF, EquipDropEF o HeadDropEF que se active/instancie después de habilitar el modo máximo pasa por ApplyTo, pero no recibe su SetMaximumPerformance(true). Si no tiene ParticleSystem, su Update visual continúa. ZombieHeadParticle tiene además una protección propia en InitCreate, pero la cobertura del punto de entrada del pool sigue siendo inconsistente.

Corrección propuesta para una fase de código posterior:
- Unificar el registro de efectos cosméticos y aplicar la misma lista desde ApplyToScene y ApplyTo.
- Asegurar que los efectos retornados al pool no vuelvan a activarse por un callback tardío.
- Mantener las animaciones de plantas, zombis, proyectiles y temporizadores de combate intactas.
- Añadir prueba de activar el modo máximo antes y durante una partida, luego generar cada tipo de efecto.

### R-03 — Cambio de shader descrito como reparación sin cambio matemático visible
**Prioridad: media — afirmación de reparación no demostrada.**

Evidencia:
- Assets/Shader/LitBaseShader.shader elimina:
  color.rgb *= lerp(1.0h, saturate(mask.rgb), 0.0h);
  color.rgb *= lerp(1.0h, saturate(normalTS.z), 0.0h);

Con factor de interpolación 0, lerp(a,b,0) devuelve a; ambas expresiones multiplicaban RGB por 1. La eliminación, por sí sola, es una limpieza y no cambia el resultado matemático esperado. No demuestra que se haya reparado la iluminación, los soles ni los efectos.

Acción:
- No marcar este shader como visualmente reparado por ese cambio aislado.
- Comparar render esperado, materiales reales, canales mask/normal y perfiles URP.
- Conservar los cambios de FlashTools por separado; no confundirlos con esta modificación.

### R-04 — PlantBase.PlaceOn continúa aunque no encuentre el mapa
**Prioridad: alta — ruta de estado inconsistente bajo dependencias inválidas.**

Evidencia:
- Assets/Scripts/01_Gameplay/Plants/PlantBase.cs, método PlaceOn.
- CurrMap se obtiene con MapManager.Instance?.GetCurrMap(grid.Position).
- Si CurrMap es null, se registra un error, pero el método continúa asignando posición, sorting, sombras y estado visual.
- PlantConfirm continúa con SetGridInfo, consumo de recursos y PlaceOverEvent después de InitForPlace.

Riesgo:
Si se recibe una Grid obsoleta o fuera de los mapas registrados, el flujo puede dejar una planta activa sin asociación válida a MapBase. La ruta normal puede garantizar que la Grid pertenece a un mapa, por lo que esto es un fallo condicionado, no prueba de que todas las colocaciones normales estén rotas.

Corrección propuesta:
- Validar antes de confirmar que la Grid pertenece a un MapBase activo y que las dependencias de placement están completas.
- Rechazar antes de publicar SpawnPlant, agregar a PlantManager o descontar recursos.
- No intentar resolver el problema moviendo la planta a otro mapa ni cambiando las coordenadas.

### R-05 — PlantConfirm presupone PvPSelector durante una partida PvP
**Prioridad: media — guard defensivo faltante.**

Evidencia:
- Assets/Scripts/05_UI/SeedBank.cs, método PlantConfirm.
- La rama de publicación online consulta PvPSelector.Instance.IsSameTeam(PlacePlayer) sin comprobar Instance.
- El método valida otros managers, pero no PvPSelector antes de esa llamada.

Riesgo:
Si el estado LVType.PvP está activo con selector ausente o destruido, la confirmación online puede lanzar NullReferenceException. El flujo normal de PvP probablemente crea el selector; falta verificar la garantía de ciclo de vida.

Corrección propuesta:
- Validar PvPSelector antes de la publicación online en PvP.
- Fallar antes de cambiar identidad, enviar SpawnPlant o consumir recursos.
- Comprobar los caminos host, cliente, reconexión y cambio de mapa.

## Áreas revisadas sin declarar regresión confirmada

### Grid y colocación
- Grid.cs ahora valida creación de lápidas, cráteres y escaleras antes de marcar sus flags.
- GridSelector.cs protege referencias opcionales y cancela arrastre cuando se termina sobre UI.
- SeedBank.CheckPlant y CheckZombie ahora comprueban referencias esenciales y PvPSelector en los flujos de validación.
- Estas defensas son positivas, pero la colocación debe probarse en suelo, agua, hielo, charcos, terreno duro, macetas, plantas portadoras/protectoras, tumbas, cráteres, escaleras, PvP y mapas custom.

### Pooling
- PoolManager separa objetos pendientes de devolución y objetos ya almacenados, evita duplicados y desactiva antes de registrar.
- Falta prueba de reentrada OnDisable, reutilización después de cambio de escena, reset completo de estado y efectos que finalizan mediante coroutine.

### PlantBase y ZombieBase
- Hay limpieza adicional de relaciones CarryPlant/ProtectPlant y estados de pooled plants.
- No se debe interpretar el número de líneas añadidas como prueba de corrección.
- Auditar el orden Init/Awake/OnEnable/InitForPlace/Dead/WaitDead, estado de Animator, velocidad, sorting, efectos, referencias Grid/Map y callbacks derivados.

### Shaders y URP
- Los seis perfiles URP activan Opaque Texture para los shaders que sustituyen GrabPass.
- Esto puede incrementar uso de memoria/ancho de banda; es un coste deliberado que debe medirse, no una optimización gratuita.
- FlashTools usa un include compartido SwfBaseCG.cginc. Auditarlo junto a los seis shaders consumidores, alpha, máscaras, grab/refraction, stencil y orden de render.
- La revisión estática no valida el aspecto de soles, monedas, partículas, sombras ni transparencias.

## Orden recomendado de corrección y pruebas

1. Resolver y probar R-01 (despacho de entrada), porque puede duplicar acciones de UI y selección.
2. Completar R-02 (cobertura de efectos del modo máximo) sin detener animaciones que controlan gameplay.
3. Hacer placement transaccional para R-04 y guard de R-05.
4. Auditar todos los métodos de entrada/salida de pooling y reset por tipo.
5. Comparar shaders y materiales por perfil URP, incluyendo coste de Opaque Texture.
6. Solo después, empezar extracción de componentes y carpetas con .meta/GUID estables.

## Criterio para cerrar un hallazgo

- Fuente: guard/contrato y todas las llamadas revisadas.
- Assets: referencias de escena/prefab/Animator/AnimationEvent/UnityEvent comprobadas.
- Funcional: prueba EditMode/PlayMode y reproducción manual en modos relevantes.
- Plataformas: Windows y Android cuando el cambio afecte entrada, renderizado o pooling.
- Sin build no se declara validación funcional ni cierre definitivo.

No se modificó código de juego, escenas, prefabs, shaders, settings ni workflow en esta fase.

## Revisión adicional de FlashTools y materiales generados

Se verificaron los GUID de los shaders y los materiales de muestra:
- SwfMaskedGrabShader_Darken_0 apunta al GUID de swfmaskedgrabshader.shader y conserva la keyword SWF_DARKEN_BLEND.
- SwfSimpleGrabShader_Darken apunta al GUID de swfsimplegrabshader.shader y conserva la keyword SWF_DARKEN_BLEND.
- SwfMaskedShader_Normal_0 y SwfSimpleShader_Normal apuntan a los shaders normales en lugar de los shaders grab.
- Los nuevos shaders grab URP usan DeclareOpaqueTexture.hlsl y SampleSceneColor; no son un GrabPass transparente completo.

Esto confirma que las variantes grab de muestra están enlazadas a los shaders URP nuevos, pero no demuestra que todas las 150+ variantes generadas ni todos los prefabs/materiales consumidores estén correctos. Falta recorrer todas las referencias GUID, keywords y usos.

Limitación visual concreta: SampleSceneColor lee la opaque texture de URP. Esa textura no contiene los transparentes que se hayan dibujado antes del efecto, a diferencia de un GrabPass clásico que puede capturar el resultado previo de la cámara. Por ello, capas SWF con mezcla sobre otros sprites transparentes pueden diferir aunque el shader compile. También hay que comprobar orden de render, camera stacking, stencil y alpha premultiplicado.

En LitBaseShader.shader, _MaskTex y _NormalMap se siguen muestreando, pero los valores resultantes no se usan en el fragment shader. La eliminación de las dos multiplicaciones por lerp(..., 0) no cambia el resultado matemático esperado y no constituye una reparación de esos mapas.


## Revisión adicional del ciclo de vida de plantas y zombis

### PlantBase
- InitForAll ahora limpia CarryPlant/ProtectPlant y restablece estados de mantequilla y mareo, además de tolerar algunos elementos visuales opcionales.
- ClearGrid separa relaciones de plantas portadoras/protectoras y retira o mata los objetos relacionados según el tipo de planta y el modo de muerte.
- WaitDead detiene coroutines/invokes, descuenta temperatura del mapa y devuelve la planta al PlantManager si sigue disponible.
- En la muestra revisada no aparece una regresión confirmada por la limpieza de CarryPlant/ProtectPlant; debe verificarse con plantas portadoras/protectoras, muerte normal, muerte plana, agua, reinicio y pooling.
- Quedan dependencias estructurales obligatorias en InitForAll/PlaceOn, como Animation, icetrap y SortingGroup. Los null checks añadidos no hacen que todos los componentes del prefab sean opcionales.

### ZombieBase
- Init ahora fuerza la reconstrucción de CurrGrid al limpiar el campo interno antes de reasignarlo, y limpia AttackGrid, hypnoAttackTarget e InMoreLines para evitar arrastrar estado de una vida anterior.
- Restablece permisos por vida (congelación, hielo, mantequilla, mareo, agua y cambio de línea) antes de que la variante aplique sus restricciones en InitZombieHpState.
- DeadWait ahora detecta una lista de sprites vacía o un primer sprite destruido y usa ReturnToPool; ReturnToPool destruye la instancia de forma segura si el prefab configurado ya no está disponible.
- Estas modificaciones parecen responder a problemas reales de reutilización; no se encontró en el fragmento revisado una regresión inequívoca. Sigue pendiente comprobar todos los campos mutables de cada subclase y los AnimationEvents de muerte/ataque.

No convertir estos resultados de lectura estática en una afirmación de que el pooling está completamente validado.


## Auditoría de red y autoridad multijugador

### Límites de confianza y validaciones positivas verificadas
- OnlineNetworkClient.ReceiveMessage acepta named messages solo del ServerClientId, limita bytes UTF-8 a MaxPacket y captura errores de lectura/procesamiento.
- OnlineNetworkServer.HandleClientMessage exige que los mensajes de juego/chat provengan de un clientId asociado a clientPlayers, aplica rate limits separados para juego, chat, herramientas e ítems y limita payload de chat.
- ValidatePlayer comprueba versión, nombre, duplicados, reconexión, contraseña, capacidad del lobby, fase de partida y configuración de comandos.
- Los mensajes de planta/zombi son validados por el servidor: tarjeta seleccionada y disponible, coordenadas finitas, grid existente y reglas de SeedBank antes de confirmar la colocación.
- El servidor sustituye nombres enviados en previews/acciones por la identidad ligada a la conexión. La recolección de soles rechaza instrucciones FlyPos y requiere OnlineSunId válido.
- Las peticiones de pala/guante validan tipo, coordenadas, variante, ID y rate limit.
- Los códigos de reconexión se generan por jugador, se guardan por nombre y se comparan al reconectar; no se comparte el mismo token entre todos.

### R-06 — Actualización de cooldown enviada por cliente se rechaza siempre
**Prioridad: alta — cambio de comportamiento online explícito.**

Evidencia:
- OnlineNetworkClient.UpdateCD envía mensaje de juego tipo 8 con UpdateCardCD.
- OnlineNetworkServer.ProcessGameMessage, tipo 8, rechaza todos esos mensajes con log de que la limpieza de cooldown queda deshabilitada hasta disponer de evento autoritativo.
- OnlineNetworkServer conserva un método UpdateCD que actualiza la lista y reenvía el cooldown, pero el tipo 8 ya no llega a ese método desde clientes.

Impacto:
Los clientes ya no pueden notificar al servidor el fin de cooldown por la ruta anterior. Esto reduce la posibilidad de falsificar cooldowns, pero puede dejar cartas legítimas bloqueadas o con temporizador distinto si el juego dependía de este mensaje. No se debe borrar la API ni declarar corregido el sistema hasta implementar un evento autoritativo derivado del estado del servidor y probar plantas, zombis, imitadores y cartas especiales.

### R-07 — Resultado de máquina tragamonedas enviado por cliente se rechaza siempre
**Prioridad: alta — funcionalidad multiplayer deshabilitada explícitamente.**

Evidencia:
- OnlineNetworkClient.SendSlotMBag envía tipo 14.
- OnlineNetworkServer.ProcessGameMessage, tipo 14, rechaza el resultado seleccionado por cliente porque el diseño anterior no tenía transacción por jugador autoritativa.

Impacto:
La máquina tragamonedas online no conserva su comportamiento anterior. La protección contra premios falsificados es correcta como intención, pero el reemplazo debe calcular y confirmar el resultado en servidor, con saldo/moneda del jugador correcto, ID de transacción y prevención de replay. Hasta entonces debe figurar como función online pendiente/deshabilitada, no como refactor invisible.

### R-08 — Reconexión ligada a nombre y código aleatorio de seis dígitos
**Prioridad: media — robustez y seguridad por reforzar.**

Evidencia:
- El servidor crea un token aleatorio de seis dígitos por jugador en LoadLv, lo guarda en reconnectCodes por nombre y lo incluye en LoadLVBag.
- ValidatePlayer exige token coincidente si CanReConnect identifica ese nombre en reConnectPlayer.
- El cliente conserva el token recibido y lo reenvía en PlayerInfo.

Riesgo residual:
El token tiene un espacio limitado de 900.000 valores y se crea con UnityEngine.Random.Range; no es un secreto criptográfico. La comprobación por nombre evita reutilización casual pero el token no tiene caducidad explícita en la estructura examinada. Debe evaluarse la vida de reconnectCodes al cerrar servidor, dar por vencida la reconexión, quitar jugadores y reiniciar partida. No reemplazarlo sin mantener compatibilidad con clientes actuales y estados de reconexión.

### R-09 — Identidad de host y cliente local usa rutas de autoridad diferentes
**Prioridad: media — requiere pruebas host/client.**

Evidencia:
- OnlineNetworkClient.SendMsg detecta manager.IsServer y llama directamente a OnlineNetworkServer.ReceiveClientMessage con ServerClientId; clientes remotos usan CustomMessagingManager.SendNamedMessage.
- OnlineNetworkServer.ReceiveClientMessage debe tratar ServerClientId como host y validar el jugador host por ruta propia; no se debe suponer que host y cliente remoto atraviesan las mismas comprobaciones sin revisar ese método.

Acción:
- Auditar host, cliente remoto, LAN, Relay, desconexión y cambio de host por separado.
- Probar que rate limits, autenticación, cooldown, selección de cartas, herramientas, ítems y chat aplican las mismas reglas al host y a clientes.

## Auditoría de persistencia y perfiles

### Hallazgos positivos
- UserSave, SettingSave y LvSeries son modelos serializables y sus nombres/campos forman parte del contrato de JsonUtility; no renombrar campos ni mover tipos/namespace sin migración.
- SaveUserProfile valida el nombre y que la ruta de perfil sea un hijo directo de la carpeta saves administrada.
- TryReadUserProfile prueba Player.config, su backup y los nombres legacy; ignora JSON parseable pero vacío y migra candidatos alternativos al nombre canónico después de una escritura exitosa.
- TryWriteSaveFile escribe temporal y usa reemplazo/backup con recuperación en caso de error.
- LoadSaveInternal normaliza listas nulas y mínimos de opciones/casillas antes de que la UI las use.
- SettingSave distingue campos ausentes de valores intencionales (por ejemplo volumen cero), clampa volúmenes, FrameType y nivel de calidad y conserva valores cargados cuando no existe UI activa al guardar.

### R-10 — Parámetro file sin uso en TryLoadSaveFile
**Prioridad: baja — candidato de limpieza segura, pendiente de referencias.**

Evidencia:
- TryLoadSaveFile(string file, string directory) nunca usa file; lee por TryReadUserProfile(directory, out save).
- TryLoadLastSave y TryLoadFirstAvailableSave construyen y pasan rutas de archivo que no influyen en la lectura.

Acción:
- Simplificar la firma y llamadas solo en una fase de refactor aislada, después de comprobar que no existe una intención de fallback al archivo concreto. No altera comportamiento si se confirma que directory es la única fuente de verdad.

### R-11 — Modelo de guardado sin migrador de esquema central
**Prioridad: media — riesgo de evolución futura.**

Evidencia:
- Los modelos JSON exponen campos públicos serializados; GameManager normaliza varias listas y valores, pero no se encontró un número de versión de esquema separado ni un pipeline central de migraciones en los modelos examinados.
- UserSave.VersionCode existe, pero su semántica y uso deben rastrearse antes de considerarlo versión de esquema.

Acción:
- No renombrar campos ni cambiar tipos mientras no exista migración probada con saves reales/legacy.
- Añadir pruebas con perfiles de versiones anteriores, campos ausentes, listas nulas, JSON truncado, backup válido, cambio de perfil y cierre inesperado.

## Decisión de arquitectura multijugador

No fusionar los dos scripts OnlineNetworkClient/OnlineNetworkServer en una única clase grande ni extraer mensajes sin contrato versionado. Primero separar por responsabilidad con límites estables: transporte NGO/Relay/LAN, protocolo y validación de payload, identidad/sesión, autoridad de gameplay, reconexión, chat y sincronización de entidades. Mantener los números de tipo de mensaje actuales y sus DTOs hasta disponer de compatibilidad y pruebas de host/cliente. El estado autoritativo de plantas, zombis, soles, cartas y cooldowns debe seguir residiendo en el servidor.


## Auditoría de contratos serializados de Unity (12-12-2026)

### Escena principal: UnityEvents y callbacks persistentes

Inspección estática de `Assets/Scenes/level0.unity` en la rama base `repair/sun-coin-shader-animation-audit`:
- 1.276 bloques `m_PersistentCalls` en el YAML de la escena; 167 entradas con `m_MethodName`, 146 nombres distintos y 157 pares tipo/método distintos. El recuento de bloques incluye UnityEvents vacíos, por lo que no equivale a 1.276 callbacks activos.
- Las 167 llamadas nombradas apuntan a 17 tipos de componentes de Assembly-CSharp. Se localizaron sus 17 scripts y se compararon los nombres de métodos serializados con las declaraciones de esos scripts.
- 166 de 167 entradas coinciden con un método declarado en el script de destino. Una excepción requiere revisión: el botón GameObject `Confirm` serializa `UIManager.ConfirmPassword`, pero `Assets/Scripts/00_Core/UIManager.cs` no declara ese método. El componente destino tiene GUID `8fee9c72e836bc0b2aee6c80f9b602fb`, correspondiente al componente UIManager inspeccionado en el mismo objeto Canvas. No se encontró una declaración `ConfirmPassword` en el script UIManager ni en la búsqueda de código disponible. Es una referencia persistente potencialmente rota; confirmar en Unity Inspector/Play Mode si se trata de un callback obsoleto, un método movido o una resolución especial antes de tocarlo.
- Los métodos serializados abarcan UI de partida, selector de nivel, panel de ajustes, modo PvP, edición de mapas y conexión multijugador. No deben renombrarse ni moverse sin conservar las llamadas serializadas o actualizar los targets de escena/prefab.

### Clips y prefabs: alcance parcial, no auditoría cerrada

- Se inspeccionaron 12 clips representativos en `Assets/AnimationClip` (Shovel, Lawnmower, Boom, Fire, GraveHand, LVStartEF, PoolCleaner, CarStart, CarFirst, anim_attack, anim_bite y anim_explode). Los 12 tienen campo `m_Events` vacío; esto no demuestra que los 416 clips carezcan de AnimationEvents. El barrido completo de clips queda pendiente.
- Se inspeccionaron 10 prefabs representativos (Peashooter, Sunflower, Wallnut, Zombie, PeaShooterZombie, Booty, GridSelector, BackYard, FrontYard y CustomYard). No contienen bloques `m_PersistentCalls` en el texto inspeccionado. Los componentes sí dependen de GUIDs de scripts serializados; mantener los archivos `.meta` y no inferir código muerto por falta de referencias directas.
- `Boot.unity` contiene 7 bloques `m_PersistentCalls`, pero no se encontraron nombres de método serializados. `level0.unity` concentra la mayoría de los eventos inspeccionados.

### Acción segura

- Registrar `UIManager.ConfirmPassword` como referencia persistente sin método resoluble en la clase destino según la revisión estática: el fileID 5764 apunta al componente cuyo GUID coincide con `UIManager.cs.meta`, pero `UIManager.cs` no declara `ConfirmPassword` y su clase base es `MonoBehaviour`. No borrar el botón ni reasignar el evento por conjetura; confirmar en Unity Editor si el evento aparece como Missing y comprobar si hay código parcial/herencia adicional antes de corregirlo.
- Antes de factorizar UI, generar inventario completo de UnityEvents por escena/prefab con target fileID, GUID, tipo, método, modo y estado; validar cada llamada contra la clase real y sus clases base.
- Completar el barrido de los 416 clips para `m_Events`, enlazar cada clip a sus Animator Controllers y comprobar métodos callback, incluyendo métodos privados y eventos con parámetros.
- No se modificaron scripts, escenas, prefabs, clips, controllers ni GUIDs. Esta evidencia es estática y no sustituye validación en Unity Editor/Play Mode.


## Precisión añadida tras cotejar el YAML y el código destino

### UnityEvent ConfirmPassword
- El evento persistente está en `level0.unity` y apunta a `fileID: 5764`.
- El componente `5764` usa el GUID `8fee9c72e836bc0b2aee6c80f9b602fb`, que coincide exactamente con `Assets/Scripts/00_Core/UIManager.cs.meta`.
- El script `UIManager.cs` declara `public class UIManager : MonoBehaviour`; no declara `ConfirmPassword`. Tampoco se encontró un miembro con ese nombre en el fragmento de clase revisado.
- Por tanto, no es un falso positivo por GUID o por componente equivocado: es una referencia persistente aparentemente no resoluble. Falta la comprobación en Unity Editor para registrar el estado que muestra el Inspector y determinar la intención funcional del botón. No reasignar a otro método por similitud de nombre.

### Orden real de PlantConfirm y prevalidación de mapa
- En `SeedBank.PlantConfirm`, la publicación de `SpawnPlant` ocurre antes de `plant.InitForPlace`; esta última llama a `PlantBase.PlaceOn`.
- `PlantBase.PlaceOn` asigna primero `currGrid`, intenta resolver `CurrMap` con `MapManager.GetCurrMap(grid.Position)` y, si no encuentra mapa, solo registra un error; continúa con posición, sorting y otros cambios visuales.
- `MapManager.GetCurrMap` devuelve null cuando `mapList` es null o ninguna región de mapa contiene estrictamente la posición (los límites son comparaciones `>` y `<`, no inclusivas).
- Consecuencia: si una Grid inválida llega a `PlantConfirm`, el host puede publicar la planta antes de descubrir que no hay MapBase. La prevalidación debe ejecutarse antes de reemplazar la instancia por Imitater, asignar identidad online, publicar spawn, registrar planta o consumir recursos. Debe comprobarse también que las coordenadas de las grids legítimas nunca caigan exactamente en el borde estricto de un mapa.
- No basta con agregar un `return` dentro de `PlaceOn`: el método es void y para entonces `InitForPlace` ya habrá ejecutado `InitForAll` y modificado estado. La validación debe estar en el límite transaccional de confirmación, o cambiarse la API de inicialización con una estrategia explícita de rollback; no improvisar un cambio local.

Esta precisión es documental. No se modificó código, escena ni prefab y no se ejecutó Unity ni compilación.


### R-12 — ReplacePlant destruye la planta anterior antes de confirmar la nueva
**Prioridad: alta — pérdida de estado si falla la confirmación.**

Evidencia:
- `SeedBank.ReplacePlant` obtiene la nueva instancia, copia `PlacePlayer`, conserva `currGrid` y ejecuta `plant.Dead()` antes de llamar a `PlantConfirm(newPlant, currGrid, -2, 3, ...)`.
- Si `PlantConfirm` devuelve false, `ReplacePlant` destruye `newPlant`; no hay restauración de la planta anterior.
- `ReplacePlant` comprueba que `MapManager.Instance` exista, pero no que `MapManager.GetCurrMap(currGrid.Position)` encuentre un mapa para esa posición.
- `CheckPlant` valida recursos, terreno y restricciones PvP, pero no comprueba que la Grid pertenezca a un MapBase activo. Además, su validación previa no sustituye las comprobaciones de `PlantConfirm`, porque `ReplacePlant` no llama a `CheckPlant`.

Riesgo y precisión de la clasificación:
El orden destructivo (`plant.Dead()` antes de `PlantConfirm`) está confirmado tanto en `main` como en la rama auditada. Sin embargo, la primera formulación exageraba el caso de retorno `false`: en la rama auditada, `ReplacePlant` comprueba previamente las mismas dependencias que el guard inicial de `PlantConfirm`, obtiene una planta no nula y llama con `SPcode = 3` (por lo que no entra en la rama de fallo de Imitater). En el flujo síncrono normal, ese retorno `false` no queda demostrado como alcanzable después de las comprobaciones duplicadas. No debe describirse como pérdida reproducida ni como fallo habitual.

El riesgo transaccional que sí permanece es que la planta anterior ya fue retirada si la confirmación posterior lanza una excepción o si una dependencia cambia durante el flujo. Un ejemplo concreto de dependencia no protegida es el acceso a `PvPSelector.Instance.IsSameTeam` dentro de la publicación online PvP de `PlantConfirm`: si el selector no existe, la llamada puede lanzar antes de terminar la confirmación. En `ReplacePlant`, eso sucede después de `plant.Dead()` y no existe rollback. La falta de selector es una condición de ciclo de vida por verificar, no un fallo reproducido.

Corrección propuesta:
- Mantener el preflight antes de retirar la planta anterior y validar explícitamente las dependencias PvP/online que se usarán.
- Hacer que la operación sea transaccional: confirmar la nueva instancia y su publicación antes de retirar la anterior, o implementar rollback completo de Grid, relaciones `CarryPlant`/`ProtectPlant`, sorting, ownership y temperatura.
- No cambiar el orden de `Dead`/registro/consumo sin seguir las relaciones de Grid y los callbacks de muerte.
- Probar reemplazos normales, imitadores, plantas portadoras/protectoras, First Aid Nut, PvP host/cliente, mapas custom, agua/hielo y pooling.

Esta observación deriva de comparar `SeedBank.cs` en `main` y en la rama auditada. No se modificó gameplay ni se ejecutó Unity/compilación.


## Auditoría dirigida de AnimationEvents y Animator (muestra verificada)

### Cadena de ejecución confirmada
- Los clips Unity no llaman directamente a métodos C# de la planta: el evento llama a un método del GameObject que contiene el `Animator`.
- `Assets/Scripts/01_Gameplay/Plants/PlantAnimEvent.cs` es el adaptador: `WaitAnim`, `SpecialEvent1`, `SpecialEvent2` y `SpecialEvent3` reenvían a `PlantBase` (`WaitAnim` / `SpecialAnimEvent1..3`).
- El adaptador obtiene la planta en `Start` con `transform.parent.GetComponent<PlantBase>()`; no valida que exista padre ni componente y los callbacks tampoco validan `plant`. Esto impone una estructura de jerarquía obligatoria y es un riesgo de null si se mueve el componente o se reutiliza fuera de esa estructura.
- El prefab `Assets/GameObject/Peashooter.prefab` contiene `PlantAnimEvent` con GUID `2863bd2dfa6791edeebbeb7317290a92` en el GameObject del Animator; el componente espera que su padre inmediato tenga `PlantBase`. El mismo GUID aparece en `CherryBomb.prefab` y `Chomper.prefab`.
- `PlantBase` define los callbacks virtuales públicos `SpecialAnimEvent1..3`; `PeaShooter` sobrescribe `SpecialAnimEvent1` para crear el proyectil, restaurar velocidad y cambiar estado de animación. Por tanto, quitar el adaptador, renombrar callbacks o cambiar la jerarquía puede detener ataques aunque no haya llamadas C# directas al método sobrescrito.

### Eventos observados en clips concretos
| Clip | AnimationEvents | Uso que se puede confirmar |
|---|---|---|
| `anim_shoot.anim` | `SpecialEvent1` en 0.8333333 | Callback del adaptador; no se atribuye a una planta concreta sin rastrear todos sus controladores. |
| `anim_shooting.anim` | `SpecialEvent1` en 1; `SpecialEvent2` en 2 | El controlador `PeaShooter_Controller` referencia este clip por GUID `c91cd269d3f6c9a44a9e6f9da04d4c4b`; el evento 1 alcanza `PeaShooter.SpecialAnimEvent1` en el prefab revisado. |
| `anim_bite.anim` | `SpecialEvent1` en 0.6666667; `SpecialEvent2` en 0.7916667; `WaitAnim` en 1 | Los tres callbacks están definidos en el adaptador. Falta vincular este clip a cada controlador/prefab consumidor antes de asignar su comportamiento a Chomper u otra planta. |
| `anim_explode.anim` | `SpecialEvent1` en 0.041666668; `SpecialEvent2` en 0.8333333 | Los eventos dependen del adaptador y de la implementación virtual concreta de la planta. No asumir que todos los prefabs que usan el clip tienen el mismo comportamiento. |

### Zombie y límites de la muestra
- `PlantZombieAnimEvent.cs` reenvía `SpecialEvent1..6` a un campo público `ZombieBase zombie`; no contiene guardas de null ni resuelve la referencia por sí mismo.
- `ZombieBase` declara los seis métodos como virtuales públicos. El campo serializado y las referencias de prefab deben rastrearse antes de mover o reemplazar el adaptador.
- Esta inspección cubre cuatro clips y una muestra de controladores/prefabs; no es un barrido completo de los 416 clips ni de los 155 controladores. No declarar eventos inexistentes o métodos muertos basándose en esta muestra.

### Regla de refactor para esta cadena
- Mantener nombres de callbacks, componentes, GUIDs de scripts y ubicación del adaptador hasta que se inventaríen todos los eventos y prefabs consumidores.
- Si se extrae la lógica, conservar estos métodos públicos como wrappers de compatibilidad, sin cambiar firmas ni timing.
- Validar en Unity: Peashooter dispara exactamente una vez por ciclo; CherryBomb conserva el timing de explosión; Chomper conserva mordida/espera; zombis conservan sus eventos 1..6; ningún callback se dispara después de desactivar o reciclar un objeto.
- Antes de añadir null guards, decidir si una referencia ausente debe ignorar el evento con error explícito o invalidar el prefab. No ocultar silenciosamente una referencia rota.

Fuente: lectura estática de los cuatro clips, los controladores/prefabs de muestra y los scripts adaptadores/base en la rama base del PR. Sin ejecución de Unity ni compilación.


### Confirmación adicional: callbacks con efectos de gameplay irreversibles
La revisión de overrides muestra que estos eventos no son simples señales visuales:
- `PeaShooter.SpecialAnimEvent1` crea el proyectil y cambia estado/velocidad de animación.
- `Cabbagepult.SpecialAnimEvent1` crea el proyectil y cambia el estado de animación.
- `Chomper.SpecialAnimEvent1` ejecuta `Attack()`, que puede eliminar directamente un zombi y modificar el estado de masticación; `SpecialAnimEvent2` cambia el estado de animación.
- `Cherry.SpecialAnimEvent1` reproduce audio de explosión y `SpecialAnimEvent2` ejecuta `Dead(...)`.
- `DoomShroom.SpecialAnimEvent1/2` reproduce audio y ejecuta `Dead(...)`.
- `Squash.SpecialAnimEvent1` inicia `DoFly()`.

Esto confirma que el orden y el momento de los AnimationEvents son parte de la lógica de combate, no solo sincronización cosmética. Al extraer lógica de plantas, conservar los métodos virtuales como adaptadores y probar el frame/evento de disparo, mordida, muerte y salto. No normalizar ni renombrar estos métodos como parte de una limpieza automática.


## R-14 — ZombieAnimEvent depende del reparentado previo a Start (riesgo condicional, no fallo confirmado)

### Evidencia cotejada y corrección de la hipótesis inicial
- En Zombie.prefab, el Animator y ZombieAnimEvent están en el hijo Animation; el campo serializado zombie apunta al ZombieBase del GameObject raíz.
- ZombieAnimEvent.Start vuelve a asignar el campo con transform.parent.parent.GetComponent<ZombieBase>().
- ZombieBase.Init crea un GameObject Base, lo parenta bajo la raíz del zombi y mueve los hijos originales —incluido Animation— dentro de BaseTransform. Después de ese reparentado, transform.parent.parent sí vuelve a la raíz que contiene ZombieBase.
- Las rutas ordinarias de ZombieManager que llaman Init inmediatamente después de obtener el prefab cumplen ese orden antes del primer Start de Unity.
- PeaShooterZombie.prefab deja el campo serializado de ZombieAnimEvent en fileID 0; esto no basta para afirmar que falla, porque ZombieBase.Init establece la jerarquía esperada antes de Start.
- PlantZombieInit asigna explícitamente PlantZombieAnimEvent.zombie = this en InitZombieHpState; por eso el fileID 0 del prefab para ese adaptador es intencionalmente completado en runtime.

### Rastreo de consumidores de CreateOneZombie

Se buscaron las llamadas a CreateOneZombie( en los 169 archivos C# devueltos por la comparación de archivos de código entre main y repair/sun-coin-shader-animation-audit. Se encontraron tres callsites:

- BobsledZombie.cs:181 usa la sobrecarga CreateOneZombie(prefab), que no llama a Init. El consumidor obtiene el componente y llama inmediatamente a component.Init(base.CurrLine, num, pos) antes de configurar el pasajero y continuar. ZombieBase.Init crea el nodo Base y reparenta los hijos (incluido Animation) antes de que Unity ejecute el primer Start.
- Gargantuar.cs:465 usa CreateOneZombie(prefab, lineNum, vector); esa sobrecarga llama a component.Init(...) internamente antes de devolver el GameObject.
- SwampGargantuar.cs:460 usa la misma sobrecarga con inicialización interna.

No se encontró un consumidor sin inicialización en esos 169 archivos C# inspeccionados. La búsqueda no cubre los scripts que no aparecen en la comparación de archivos con main; por eso no se afirma que sea una búsqueda exhaustiva de los 471 scripts.

### Decisión
La hipótesis de fallo por transform.parent.parent no se reproduce en los tres callsites encontrados: todos completan ZombieBase.Init antes del primer Start esperado. No modificar ZombieAnimEvent, su jerarquía ni los prefabs por esta hipótesis. El único pendiente es confirmar si algún script C# no incluido en los 169 archivos comparados invoca la sobrecarga simple sin llamar a Init; el riesgo baja de posible defecto a cobertura de referencias aún incompleta.

No se ejecutó Unity ni se modificó gameplay.


## Segunda muestra de AnimationEvents con vínculo por GUID

Se amplió la muestra y se cotejaron los GUID de los clips contra los estados de controladores. Esta revisión sigue siendo parcial; no sustituye el barrido completo de los 416 clips.

| Clip | Evento y tiempo | Vínculo verificado | Consecuencia confirmada |
|---|---|---|---|
| anim_jumpup.anim | SpecialEvent1 a 0.29166666 | GUID del clip f0ef29da05e910c47b8cb5e99dd7b89f aparece en Squash_Controller; Squash.prefab referencia ese controlador y contiene PlantAnimEvent. | Llega a Squash.SpecialAnimEvent1, que inicia DoFly. Es un evento de gameplay del salto/ataque, no decorativo. |
| eat1.anim | Attack a 0.53333336 y 1.3333334 | GUID 5f9f3413e51998044afc9f89792a85af aparece como estado eat1 de PlantZombie.controller. PeaShooterZombie.prefab referencia PlantZombie.controller y tiene ZombieAnimEvent en el Animator principal. | ZombieAnimEvent.Attack llama a ZombieBase.AnimAttack. El evento puede ejecutar la mordida/ataque del zombi. |
| dead1.anim | DirectDead en 0 | El nombre coincide con ZombieAnimEvent.DirectDead; no se ha confirmado todavía qué controlador/prefab usa este GUID de clip. | Si se reproduce con el adaptador ZombieAnimEvent, ejecuta muerte directa y sincronización; el consumidor concreto sigue pendiente. |
| anim_attack.anim | SpecialEvent1 a 0.41666666 | Consumidor aún no vinculado por GUID. | Mantener callback público; no asignar comportamiento concreto sin controlador/prefab. |
| anim_attack_0.anim | SpecialEvent1 a 0.41666666 y 0.9166667 | Consumidor aún no vinculado por GUID. | Tiene dos invocaciones en el mismo clip; no colapsarlas ni alterar tiempos. |
| anim_shooting1.anim | SpecialEvent1 a 0.5 | Consumidor aún no vinculado por GUID. | Mantener callback y timing hasta identificar todos los controladores. |
| anim_jumpdown.anim | Sin eventos (m_Events: []) | Clip revisado directamente. | No se observó callback en este clip; esto no implica que otros clips de aterrizaje estén vacíos. |

### Precisión de inicialización de adaptadores de zombis
- PlantZombie.InitZombieHpState busca PlantZombieAnimEvent en PlantHeadAnimator y asigna su campo zombie a this. Por tanto, que el prefab tenga zombie: fileID 0 en ese adaptador es una referencia que el runtime completa; no es prueba de fallo.
- ZombieBase.Init crea el nodo Base y reubica los hijos del zombi debajo de él. Esta operación es necesaria para interpretar correctamente ZombieAnimEvent.Start, que resuelve transform.parent.parent. No eliminar ni simplificar el nodo Base sin conservar la jerarquía y el orden de Init.
- La sobrecarga ZombieManager.CreateOneZombie(GameObject prefab) no llama a Init por sí misma. En los 169 archivos C# comparados se encontraron tres callsites: BobsledZombie.cs:181 llama inmediatamente a component.Init; Gargantuar.cs:465 y SwampGargantuar.cs:460 usan la sobrecarga que inicializa internamente. No se encontró una ruta sin Init en esa muestra; faltan los scripts fuera de la comparación.


## Reconciliación de hallazgos contra main y verificación profunda (12-12-2026)

Esta sección separa los cambios introducidos en la rama auditada de los riesgos heredados. Se cotejaron los archivos fuente de `main` y `repair/sun-coin-shader-animation-audit`; el PR #4 sigue siendo documental y no cambia estos archivos.

### Clasificación por origen y evidencia

| Hallazgo | Comparación con main | Estado correcto |
|---|---|---|
| R-01 — Entrada Both + shim | `activeInputHandler` cambia de `1` a `2` (Both). `SceneInputCompat.Update` ya envía manualmente `OnMouseDown/Up/Over/Enter/Exit` con `SendMessage`. La combinación abre una posible segunda ruta por el sistema legacy nativo. | Riesgo introducido por la configuración de la rama; doble despacho no reproducido. Requiere prueba en Unity con mouse, touch, collider 2D/3D y UI superpuesta. |
| R-02 — Efectos en máximo rendimiento | `PerformanceMode.cs` es nuevo y `PoolManager.GetObj` llama `PerformanceMode.ApplyTo(instanceObject)` después de activar el objeto. `ApplyToScene` trata `ArmDropEF`, `EquipDropEF`, `HeadDropEF` y `ZombieHeadParticle`; `ApplyTo` no los trata. Los tres primeros devuelven su objeto al pool en `SetMaximumPerformance(true)`; `ZombieHeadParticle` detiene sus coroutines y vuelve al pool. | Omisión estática confirmada para objetos de esos tipos que se activen/obtengan del pool después de activar el modo. No se afirma impacto medido en FPS. |
| R-03 — LitBaseShader | En `main`, las dos multiplicaciones usan `lerp(1, textura, 0)`; su resultado es 1. La rama elimina esas multiplicaciones, pero mantiene las muestras de mask/normal sin consumir sus valores. | El cambio no modifica el resultado matemático de píxel de esas expresiones y no demuestra reparación visual de soles/efectos. Hace falta comparar materiales, render y variantes reales. |
| R-04 — PlantBase.PlaceOn | En `main`, un mapa nulo podía provocar una desreferencia de `CurrMap`. La rama añade comprobación y log, pero sigue con posición, sorting, `SetGridInfo`, consumo y `PlaceOverEvent`. | La rama evita el null dereference inmediato, pero convierte la condición inválida en una colocación parcial. La prevalidación debe ocurrir antes de publicar/registrar/consumir. |
| R-05 — PvPSelector en PlantConfirm | La desreferencia en la ruta de publicación PvP ya existía en `main`. La rama añade una guarda en el bloque posterior de `RatThis`, pero la consulta anterior dentro de `sendOnlineSpawn` sigue sin comprobar `PvPSelector.Instance`. | Riesgo heredado y todavía presente en la ruta online PvP. La garantía de inicialización debe probarse; no se afirma que ocurra en sesiones válidas. |
| R-06 — Cooldown online | `main` procesaba el tipo de mensaje 8 mediante `UpdateCD`; la rama lo rechaza explícitamente. `OnlineNetworkClient.UpdateCD` todavía envía ese tipo. | Cambio funcional introducido: el cliente ya no puede sincronizar el fin del cooldown por la ruta anterior. Requiere reemplazo autoritativo del servidor y pruebas de cartas normales/especiales. |
| R-07 — Slot machine online | `main` aceptaba el tipo 14 y llamaba `SlotMachine.ClientSyn`; la rama lo rechaza explícitamente. `OnlineNetworkClient.SendSlotMBag` todavía envía ese tipo. | Cambio funcional introducido: la máquina tragamonedas online queda deshabilitada por diseño defensivo, pendiente de transacción autoritativa. No presentarlo como funcionalidad conservada. |
| R-12 — ReplacePlant | El orden de retirar la planta anterior antes de confirmar la nueva ya existía. La rama añade precondiciones y maneja el retorno bool; las precondiciones duplican el guard inicial de `PlantConfirm` y el código 3 no activa la rama Imitater. | Riesgo de atomicidad condicionado a excepción/cambio de dependencia; no hay evidencia de que el retorno false sea alcanzable en el flujo síncrono normal. Ver precisión corregida arriba. |
| R-13 — Coordenada fuera del tablero | `GetGridByWorldPos(Vector2)` ya seleccionaba el mapa más cercano en `main`; el método elige después la Grid más cercana sin límite de distancia. La rama añade validación de coordenadas finitas en los handlers, pero no valida pertenencia al área del mapa. | Riesgo heredado que sigue presente en la ruta autoritativa. La validación debe ser server-side antes de resolver la Grid; no cambiar globalmente el helper usado por UI/juego local. |
| R-14 — Inicialización ZombieAnimEvent | `CreateOneZombie(GameObject prefab)` parenta y registra el componente pero no llama `Init`; falta encontrar todos sus consumidores y comprobar si llaman Init antes de Start. | Riesgo condicional abierto; no es bug reproducido ni se debe cambiar el adaptador sin completar el rastreo. |

### Orden real de la confirmación de plantas

En la rama auditada, `SeedBank.PlantConfirm`:
1. Comprueba referencias básicas.
2. Si corresponde, prepara el Imitater y retira la instancia temporal.
3. Publica `SpawnPlant` en el servidor.
4. Registra la planta en `PlantManager`.
5. Ejecuta `InitForPlace`, que llama a `PlantBase.PlaceOn`.
6. Ejecuta `SetGridInfo`, incrementa el orden, descuenta recursos y dispara `PlaceOverEvent`.

Por tanto, el chequeo de mapa que actualmente vive dentro de `PlaceOn` ocurre demasiado tarde para ser una validación transaccional. No se debe solucionar añadiendo un `return` dentro de `PlaceOn`: es privado/void y la instancia ya ha sido registrada y, en modo servidor, publicada. La validación debe estar antes de los efectos irreversibles en `PlantConfirm`/el handler autoritativo, con una política explícita de rollback.

### R-13: detalle de la ruta de red

Los handlers `OnlineNetworkServer.PlacePlant` y `PlaceZombie` rechazan coordenadas no finitas y validan tarjeta/cooldown y reglas de colocación. Después llaman a `MapManager.GetGridByWorldPos(spawn.GridPos)`. Ese helper usa `GetNearestMap` y elige la Grid más cercana, sin comprobar `IsPositionInsideMap` ni una distancia máxima. Así, una coordenada finita fuera del tablero puede resolverse a una Grid válida y pasar a las comprobaciones de reglas. El arreglo seguro es específico del servidor: validar que la posición original pertenece a un mapa y que está dentro de un umbral espacial definido antes de resolver la Grid; conservar intactas las APIs generales de selección local.

### R-02: precisión de orden de activación

`PoolManager.GetObj` activa el objeto antes de llamar a `PerformanceMode.ApplyTo`. En los tipos ya cubiertos, `SetMaximumPerformance` se ejecuta después de `OnEnable`; en los cuatro tipos omitidos, la mitigación ni siquiera se aplica por esta ruta. Probar activación, callbacks, coroutines y devolución al pool sin detener animaciones que controlan ataques, daño o movimiento.

### Hallazgos de Unity que continúan abiertos

- `level0.unity` serializa `UIManager.ConfirmPassword` en el botón `Confirm`, dirigido al componente UIManager cuyo GUID coincide con `UIManager.cs.meta`; el script no declara ese método. La referencia es aparentemente no resoluble, pero requiere inspección del Inspector/Play Mode para decidir la corrección funcional.
- El vínculo de AnimationEvents solo cubre una muestra; no existe todavía una matriz completa de los 416 clips contra los 155 controllers y sus prefabs consumidores.
- Los 250 prefabs no tienen aún un grafo completo GUID/fileID que incluya todos los scripts, componentes, referencias cruzadas, overrides y variantes.
- La escena `level0` tiene conteo de 1.621 GameObjects y 29 raíces, pero no existe todavía una matriz completa de los componentes, jerarquía, referencias serializadas y responsabilidad de cada instancia.
- R-14: se rastrearon las llamadas en los 169 archivos C# incluidos en la comparación; se encontraron BobsledZombie, Gargantuar y SwampGargantuar, todos con inicialización antes de Start. Falta cubrir los scripts C# que no aparecen en esa comparación.
- La auditoría de shaders/materiales todavía no cubre todas las variantes generadas, materiales, keywords, perfiles URP y consumidores visuales. No se ha ejecutado comparación de imagen.
- No hay validación Unity Editor, EditMode, PlayMode, compilación Windows/Android ni pruebas en dispositivo para este PR.

### Criterio de cierre actualizado

La comparación de origen de R-01 a R-13 y la revisión de las rutas concretas anteriores amplían la auditoría estática, pero **no cierran la auditoría integral**. El PR debe seguir en Draft. No declarar código muerto, no eliminar/mover scripts, no fusionar y no certificar funcionamiento hasta completar los inventarios de assets/callbacks, el rastreo de consumidores, y las validaciones que requieren Unity.

### Consumidores espaciales que requieren prueba de límites y null

El rastreo de `GetGridByWorldPos(` en los 169 archivos C# de la comparación encontró usos tanto de selección local como de movimiento, efectos y sincronización. No se debe cambiar globalmente el helper nearest-map para corregir la ruta de servidor: varios sistemas dependen de la selección por mapa más cercano. Además, algunos consumidores de las sobrecargas que sí exigen pertenencia al mapa asumen que siempre habrá una Grid.

| Archivo y método | Consulta | Protección observada | Riesgo condicional |
|---|---|---|---|
| `DolphinriderZombie.SpecialAnimEvent4` | `GetFarestGrid(..., CurrLine)` y, según distancia, `GetGridByWorldPos(..., CurrLine)` | No comprueba null antes de leer `grid.Position`. `GetFarestGrid` devuelve null si `GetCurrMap` no encuentra mapa o no hay Grid de esa línea. | Un salto/animación cerca del límite o una configuración de mapa incompleta puede producir NullReferenceException. |
| `Polevaulter.SpecialAnimEvent6` | `GetGridByWorldPos(pos - 2.4, CurrLine)` | Lee `.Position.y` sin comprobar null. La sobrecarga por línea usa `GetCurrMap`, no nearest-map. | El desplazamiento del salto puede salir de los límites estrictos del mapa; reproducir en las columnas extremas. |
| `SquashZombie.DoDown` | `GetGridByWorldPos(transform.position, CurrLine)` | Lee `grid.Position.y` sin comprobar null. | La posición vertical durante el vuelo/descenso puede quedar fuera del rectángulo de mapa; probar saltos en filas y columnas de borde. |
| `BungiZombie.InitZombieHpState` y sincronización | `GetGridByWorldPos(SpawnPos)` / `GetGridByWorldPos(syn.Twofloat)` | Después de resolver, usa `SpawnGrid.Position` y asigna `CurrGrid` sin comprobar null en esas rutas. | Un mensaje/estado de spawn con mapa no disponible o lista de grids vacía puede romper la inicialización; validar el origen autoritativo y el ciclo de vida. |
| `BackYard.Update` y `FrontYard.Update` | `GetGridByWorldPos(vector)` para efectos de granizo | Acceden a `grid.Position` sin comprobar null. | Dependen de que el mapa y su lista de grids estén inicializados antes del efecto. Verificar inicio de escena y cambio de mapa. |
| `Gargantuar` / `SwampGargantuar` | `GetGridByWorldPos(..., CurrLine)` tras crear pasajero/caimán | Comprueban null y retiran el componente creado cuando no hay Grid. | Ejemplo positivo de manejo que debe conservarse. |

Estas rutas se clasifican como riesgos condicionados de límites/ciclo de vida, no como fallos reproducidos. El test de regresión debe incluir mapa normal, mapa custom, extremos de tablero, animaciones de salto/descenso, cambio de escena, spawn online y ausencia temporal de MapBase/GridList.

## Auditoría del pipeline de validación (12-12-2026)

Se inspeccionaron `.github/workflows/pvz-validation-builds.yml` y `Assets/Editor/BuildCI.cs` de la rama auditada:

- El workflow se activa por `push` únicamente en `repair/full-project-audit` y con filtros de rutas `Assets/**`, `Packages/**`, `ProjectSettings/**` y el propio workflow; también admite `workflow_dispatch`.
- No tiene evento `pull_request`. Los commits de `refactor/architecture-audit` no generan una validación automática por abrir/actualizar PR #4.
- El job usa Unity `2022.3.62f3`, requiere el secreto `UNITY_LICENSE` y compila Windows x64 y Android en una matriz.
- `BuildCI.cs` expone `BuildWindows` y `BuildAndroid`, ejecuta `BuildPipeline.BuildPlayer` con las escenas habilitadas y falla si el resultado no es Succeeded o hay errores.
- El workflow comprueba los artefactos de salida, empaqueta el build Windows y calcula SHA256. No contiene un paso de EditMode, PlayMode, Unity Test Runner, pruebas funcionales, comparación visual ni validación de dispositivo.
- `Packages/manifest.json` incluye Unity Test Framework 1.1.33, pero la existencia del paquete no demuestra que haya tests implementados ni ejecutados.
- No se ejecutó este workflow durante la auditoría; no se atribuye ningún resultado de build a PR #4.

Conclusión: el pipeline actual es de compilación/paquetizado, no una suite de regresión. Para cerrar validación funcional habrá que añadir o ejecutar explícitamente pruebas de Editor/PlayMode y pruebas manuales por plataforma; no basta con que el build compile.

## R-13 — Rastreo adicional de consumidores de GetGridByWorldPos

Se amplió el rastreo de callsites en los archivos C# de la comparación (169 archivos en total). Se encontraron consumidores que dereferencian el resultado sin comprobar null:

- `Polevaulter.SpecialAnimEvent6`: accede directamente a `.Position.y` del resultado de `GetGridByWorldPos(..., CurrLine)`.
- `SquashZombie.DoDown`: asigna el resultado a `grid` y accede a `grid.Position.y` sin guard. El mismo `grid` se usa después para consultar agua/hielo.
- `BungiZombie`: en la recepción de datos online asigna `SpawnGrid` y accede a `SpawnGrid.Position` sin guard; la coroutine de descenso también depende de `SpawnGrid`.
- `BungiZombie` también resuelve otra Grid desde `SpawnGrid.Position` para obtener las celdas adyacentes.

Esto convierte el riesgo de coordenada no resoluble en rutas de excepción potenciales si la posición o el mapa no son válidos. No se afirma que el input normal genere esas condiciones. En BungiZombie, comprobar el payload remoto y el resultado antes de actualizar transform/estado es especialmente importante; una guarda tardía no debe dejar el zombie parcialmente registrado. En Polevaulter/SquashZombie, el fallback debe respetar la línea y la secuencia de animación, no moverlos a una celda arbitraria.

Prueba requerida: posiciones finitas dentro del mapa, justo en cada borde, fuera del tablero, entre mapas, coordenadas remotas inválidas, líneas inexistentes, cambios de mapa y pooling durante las animaciones. No modificar el helper global: varios consumidores de gameplay y UI dependen de su semántica de "Grid más cercana".

## Estado de cobertura del rastreo
El rastreo de consumidores se ha ejecutado por bloques sobre los 169 archivos C# de la comparación para `CreateOneZombie` y `GetGridByWorldPos`. La auditoría no incluye una búsqueda global de todo el repositorio que cubra archivos no cambiados respecto de main, assets serializados, UnityEvents ni AnimationEvents; por eso no se declara exhaustiva a nivel de proyecto.


### Resultado completo del barrido de GetGridByWorldPos (169/169 archivos C#)

El barrido por bloques terminó sin errores de lectura en los 169 archivos C# incluidos en la comparación. Además de los consumidores ya anotados:

- `ZombieBase.Init` asigna `CurrMap` y luego `CurrGrid` sin comprobar el resultado. Los métodos de movimiento y varias rutinas posteriores sí contienen guardas, pero el primer establecimiento de Grid durante la inicialización depende de que el mapa/línea/posición sean válidos.
- `ZombieBase.Update`, en estado Attack, asigna `CurrGrid` con el resultado sin guard local antes de llamar a `EatOutCheck`; hay que verificar si todos los consumidores internos de `CurrGrid` toleran null.
- `Glove.GetTarget` valida el argumento de Grid, pero tras invertir la coordenada en PvP vuelve a resolver una Grid y no comprueba explícitamente el resultado antes de acceder a sus plantas. El mapeo invertido debe ser garantizado por la simetría de los tableros o recibir una guarda con una salida coherente.
- Los consumidores de `BattlePlayerList`, `OnlineNetworkClient`, `OnlineNetworkServer` y `PlantCard` inspeccionados comprueban null o usan acceso condicional en los callsites revisados.

No se deben añadir guardas mecánicas a cada llamada: una Grid null durante la inicialización puede requerir abortar y devolver el zombie al pool, mientras que durante movimiento puede significar simplemente esperar el siguiente frame. La política debe ser específica por estado y consumidor.

El barrido completo solo cubre los archivos C# que la API de comparación devolvió como modificados entre las dos ramas (169); no equivale a indexar cada script del repositorio. No incluye UnityEvents, AnimationEvents, referencias de prefabs/escenas ni reflection/string-based calls.


## Resultados de la auditoría estática integral (2026-12-12)

La ejecución de [pvz-static-full-project-audit run 49027843276](https://github.com/ale5is/pvzecopavo/actions/runs/49027843276) recorrió todo el árbol Assets en GitHub Actions. Generó CSV para los 472 scripts del head del PR (471 del proyecto base + el auditor), todos los clips, controllers, prefabs, escenas, materiales, shaders y referencias. El análisis es de solo lectura.

### Inventario y estructura

- 472 C# en el head del PR; 416 clips; 155 Animator Controllers; 250 prefabs; 58 shaders; 155 materiales; 6.597 .meta.
- 4.060 GameObjects mapeados en los 250 prefabs y 14.367 registros de componentes.
- 1.633 GameObjects en escenas: Boot.unity = 12 objetos / 3 raíces; level0.unity = 1.621 objetos / 29 raíces. El total de 32 raíces corrige la descripción previa que solo contaba level0.
- 17.304 referencias GUID serializadas; 0 GUID duplicados.
- 1.962 referencias no integradas en Assets (84 GUID únicos, sin contar GUIDs built-in). No se declaran referencias rotas: pueden pertenecer a paquetes o assets de Unity y requieren resolver contra el PackageCache/Editor.

### Animaciones y Animator

- 427 AnimationEvents, 28 nombres distintos; todos tienen al menos un método C# con el mismo nombre. Esto no confirma receptor, overload, herencia ni componente del GameObject que ejecuta el clip.
- El cruce de métodos candidatos está en 14-animation-event-method-candidates.csv; no se debe renombrar/eliminar eventos por falta de una búsqueda textual simple.
- Se mapearon 442 referencias de motion en controllers. Seis estados llamados New State tienen m_Motion: fileID 0 y son estados por defecto en Squash_Controller, FrontYardLeaf, BackYardLeaf, Cage_Controller, SlotMachine_Controller y ScaredyShroom_Controller. No se clasifican como defectos confirmados: varios tienen transiciones y pueden representar estados idle/placeholder. Verificar visualmente antes de asignar clips.
- No se encontraron nombres de AnimationEvent sin candidato C# en el escaneo estático; sigue pendiente validar cada receiver en Unity.

### UnityEvents: defecto confirmado

Se encontraron 187 llamadas persistentes. 167 resolvieron a un método en el script destino; 19 apuntan a scripts de los widgets DebugUI de URP que no están dentro de Assets (referencias de paquete, no errores demostrados).

**R-15 — UnityEvent sin método en su componente destino.**
- Assets/Scenes/level0.unity, línea YAML 155509: el botón GameObject Confirm (fileID 191; Button component fileID 1542381416) llama ConfirmPassword.
- El destino es UIManager component fileID 5764, en el GameObject Canvas (fileID 914), script Assets/Scripts/00_Core/UIManager.cs (GUID 8fee9c72e836bc0b2aee6c80f9b602fb).
- UIManager.cs no declara ConfirmPassword; el análisis de método contra el script destino lo marca como method-not-found-in-target-script.
- No se modificó ni reasignó el evento. Confirmar en Inspector qué acción debería realizar el botón y añadir/reasignar el método solo con el comportamiento correcto definido. Hasta entonces, el click no tiene un destino válido en ese componente.

### Referencias a scripts y shaders

- 1.709 referencias MonoBehaviour usan 41 GUID que no se resuelven dentro de Assets. Las más frecuentes aparecen en widgets DebugUI y componentes UI/TMP/URP; no se deben tratar como Missing Script sin resolver las versiones de paquetes.
- 155 materiales: 70 usan swfmaskedshader, 50 swfmaskedgrabshader, 7 swfsimpleshader y 5 swfsimplegrabshader. Dos referencias de shader que no se resuelven dentro de Assets corresponden a shaders built-in/paquete de URP, no se declaran rotas.
- 58 shaders; swfmaskedgrabshader.shader y swfsimplegrabshader.shader son los dos que usan SampleSceneColor / Opaque Texture. El escaneo no encuentra GrabPass literal. Esto confirma el uso de la ruta de textura opaca, no equivalencia visual con GrabPass ni corrección de blending/stencil/alpha.

### Matriz C# global

El CSV 01-script-index.csv y 02-script-call-sites.csv registran clases/métodos aproximados, callbacks Unity, reflexión, dispatch, coroutines, pooling, red, grid/placement, Animator, persistencia y strings de contratos. Se detectaron 3.054 registros de callsites estáticos; 138 llamadas de pooling, 217 llamadas espaciales, 195 operaciones Animator, 524 búsquedas de componentes en 173 scripts y 54 símbolos de red. Son recuentos por regex, no un grafo semántico completo. Las búsquedas genéricas de componentes y métodos de guardado requieren interpretación manual y no se usan para declarar código muerto.

### Límite de cierre

La auditoría estática de archivos y YAML está completa y sus informes están adjuntos al run. La auditoría funcional integral no está cerrada: el run Unity 49026620118 no inició el Editor porque falta el secreto UNITY_LICENSE. No se ejecutaron Unity Editor, Test Runner, Play Mode, perfiles visuales ni pruebas Windows/Android. No se puede validar la ejecución de animaciones, shaders, físicas, colocación, red, pooling o guardado solo con YAML.


## Addendum de reconciliación de cobertura (12-12-2026)

Este addendum sustituye cualquier párrafo anterior que indique que el barrido de clips, controllers, prefabs, GUID o jerarquías está pendiente de ejecución estática. El artefacto del run `49027949881` contiene el cruce estático completo del commit que ejecutó: 427 AnimationEvents, 155 controllers, 250 prefabs, 4.060 GameObjects de prefab, 1.633 GameObjects de escena, 14.367 componentes, 17.304 referencias GUID, 187 UnityEvents, 155 materiales y 58 shaders. El workflow validó la existencia de todos los informes CSV/Markdown y subió el artefacto.

### Resultados de cruce
- AnimationEvents: 427/427 nombres tienen al menos un candidato de método C#. Esto no confirma receiver, overload, herencia ni ejecución runtime.
- UnityEvents: 167/187 métodos existen en el script destino; 19 son componentes DebugUI externos de URP; 1 no resuelve: `ConfirmPassword` en `Assets/Scenes/level0.unity`, botón `Confirm`, target `UIManager` del Canvas. R-15 permanece abierto hasta recuperar la acción funcional prevista.
- GUID: 0 duplicados. 1.962 referencias (84 GUID únicos) no resuelven dentro de Assets y 1.709 script GUID (41 GUID únicos) no resuelven dentro de Assets. Son referencias externas/no clasificadas hasta consultar PackageCache; no deben tratarse como Missing Script automáticamente.
- Animator: seis estados por defecto `New State` sin Motion en seis controllers. No se eliminan ni se les asigna clip sin verificar el prefab/estado receptor.
- Escenas: 1.633 GameObjects y 32 raíces entre Boot y level0. Prefabs: 4.060 GameObjects y 14.367 componentes indexados.

### Estado de validación
La cobertura estática de archivos y referencias queda completada para el commit cubierto por el artefacto. La validación funcional continúa pendiente: el run `49028159822` comprobó que falta el secreto `UNITY_LICENSE` y saltó el job Unity Editor. No hay evidencia de EditMode/PlayMode, render, input, física, pooling real, save/load, host/cliente, reconexión ni builds en esta etapa. El PR sigue Draft y no se fusiona.

### Correcciones de interpretación
- El texto anterior que decía que faltaba ejecutar el barrido de los 416 clips/155 controllers/250 prefabs queda superado por el run estático exitoso.
- El resultado estático no resuelve por sí mismo dependencias de PackageCache, reflection, Addressables, nested prefab inheritance ni ejecución dinámica.
- Los riesgos R-01 a R-15 conservan su estado individual; el inventario completo no significa que esos defectos ya estén corregidos.


## Addendum de hallazgos confirmados por Unity Editor (12-12-2026)

Fuente actual: run [49029333543, attempt 3](https://github.com/ale5is/clickINTELINTE/actions/runs/49029333543), job Unity Editor `success`, Unity 2022.3.62f3. Artefacto `pvz-unity-editor-audit`, ID 16646082732, SHA-256 `f7c7dcfb2246f30c01a395b00fb9ddb5b881ea27d32f149831c23f14e8b6b8e4`. El runner fue read-only, instaló el guard SWF y recorrió 250/250 prefabs y 2/2 escenas. La pasada es anterior al gate estricto añadido después; ese gate requiere nueva ejecución.

### R-16 — 201 Missing Script en prefabs
**Prioridad: crítica para integridad de assets; causa por determinar.**

Unity encontró **201 componentes sin script** en 24 prefabs: 195 en 19 prefabs DebugUI y seis Light2D en gameplay: `Star` (1), `Zombie_jackson` (2), `RhombusPortal` (1), `SquarePortal` (1) y `Zombie_digger` (1). El informe `04-prefab-components.csv` registra cada GameObject afectado. No borrar ni reemplazar componentes: restaurar GUID/clase/paquete y conservar campos serializados, fileIDs y referencias.

### R-17 — Carga de tres prefabs multi-root (resuelto por guard de auditoría)
**Prioridad: cerrada para la inspección; no requiere modificar los prefabs.**

La primera ejecución falló al cargar `EFObj.prefab`, `Heronsbill.prefab` y `Zombie_digger.prefab`. El YAML de cada uno tiene una sola raíz; la segunda raíz era creada por `FTRuntime.SwfClip`/`SwfClipController` (`ExecuteInEditMode` → `OnEnable` → `SwfManager.GetInstance(true)`) al no existir singleton durante `LoadPrefabContents`. El guard SWF temporal permitió recorrerlos y el attempt 3 confirmó 250/250. No introducir root común ni reparentar. El runner actual añade gate estricto de cobertura y debe repetirse con licencia para validar ese cambio.

### R-18 — Seis referencias serializadas perdidas
**Prioridad alta en gameplay; confirmar intención de cada campo.**

- `Assets/GameObject/Star.prefab`: `Star.light2`.
- `Assets/GameObject/Zombie_jackson.prefab`: `JacksonZombie.SpotLight` y `JacksonZombie.CircleLight`.
- `Assets/GameObject/Zombie_digger.prefab`: `DiggerZombie.HatLight` y `Digger_rising_dirt.FTRuntime.SwfClip._clip`.
- `Assets/Scenes/level0.unity`: objeto `New/Zombie_boss.fla._Stage_`, componente `FTRuntime.SwfClip`, campo `_clip`.

No asignar automáticamente el primer componente Light2D ni un clip de nombre parecido. Comprobar GUID/fileID históricos, otros prefabs equivalentes y consumidores de los campos. La referencia `_clip` puede afectar la animación SWF del jefe y necesita prioridad.

### R-15 — UnityEvent ConfirmPassword (confirmación por Editor)

El informe de Editor vuelve a encontrar una llamada persistente sin método público coincidente: `Assets/Scenes/level0.unity`, objeto `Canvas/HostPassword/HostPassword/Confirm`, Button `m_OnClick`, método `ConfirmPassword`, destino `UIManager`. La acción correcta no está definida por el nombre. Mantener sin cambios hasta recuperar el comportamiento esperado.

### Cobertura y limitaciones del run

- 472 MonoScripts, 416 clips, 155 controllers, 250 prefabs catalogados y recorridos, 2 escenas, 165 objetos Material (155 `.mat` + 10 assets de fuente/TMP) y 58 shaders.
- 427 AnimationEvents; cero nombres sin candidato C# (solo coincidencia nominal, no validación de receptor).
- 170 UnityEvents persistentes; uno sin método público coincidente.
- No hubo modificación de assets ni build de juego. El éxito del job certifica que el Editor ejecutó el auditor y generó informes; no certifica Play Mode ni comportamiento visual/funcional.

### Orden actualizado
1. R-16: restaurar los seis Light2D de gameplay con el GUID URP correcto y aplicar el mapa de los 195 DebugUI sin perder fileID/valores.
2. R-18: recuperar las cuatro referencias de luz y los dos SwfClipAsset originales (Zombie_boss y Zombie_digger).
3. R-17: la causa de carga está resuelta; repetir el workflow con el gate estricto del runner actual.
4. R-15: confirmar que Canvas/HostPassword nunca se activa; retirar/reparar el UnityEvent solo con evidencia del flujo esperado.
5. Ejecutar pruebas Play Mode de luces, clips SWF, animaciones, UI, red y guardado.
6. Solo después iniciar la refactorización por fases.

Los archivos fuente de juego, escenas, prefabs, shaders y configuración no fueron cambiados por esta ejecución.

### Reevaluación de R-02 (13-12-2026)

La lectura de los productores cerró la aparente brecha para los callsites encontrados: `ZombieBase.DropEquip/DropArm/DropHead` y `ZombieHeadParticle.InitCreate` omiten o devuelven al pool esos efectos cuando `PerformanceMode.IsMaximumPerformance` está activo. `Cage.SetMaximumPerformance` solo completa la transición de una jaula ya rota, no elimina una jaula sana. Por tanto, R-02 queda **sin regresión funcional confirmada**; la diferencia de cobertura entre `ApplyToScene` y `ApplyTo` es una deuda de consistencia, no una corrección demostrada. Falta búsqueda global de productores en Editor y Play Mode al cambiar el ajuste durante la partida.


### Reevaluación de R-06/R-07 (13-12-2026)

El barrido del artefacto de callsites de los 472 scripts no encontró productores activos de `OnlineNetworkClient.UpdateCD`, `SendSlotMBag` ni del handler privado `OnlineNetworkServer.UpdateCD`. El cooldown que sí se usa es el broadcast servidor→clientes tipo 4 después de colocaciones válidas; el cliente no debe poder declararse listo por tipo 8. La máquina tragamonedas retorna desde `OnMouseDown` cuando `GameManager.isOnline`, por lo que el envío tipo 14 no se alcanza en el flujo actual; la máquina online está deshabilitada explícitamente. R-06/R-07 se clasifican como protocolos legacy deshabilitados sin productor activo encontrado, no como regresiones activas demostradas. La funcionalidad online de tragamonedas sigue pendiente de rediseño autoritativo por jugador.


### Confirmación de R-09 (13-12-2026)

La ruta host estáticamente se descarta: `OnlineNetworkClient.SendMsg` llama `ReceiveClientMessage(ServerClientId)`, pero `HandleClientMessage` solo busca `clientPlayers[clientId]`; `InitializeHostPlayer` asigna `hostPlayer` sin registrar ServerClientId. El unicast de respuesta tampoco tiene loopback y usa Named Message. Existe `OnlineNetworkClient.ReceiveMessage(byte,byte,string)` y el componente está en la escena. Se clasifica como defecto confirmado de ruta loopback del host, con dos puntos de corrección: resolver ServerClientId a `hostPlayer` en el handler y entregar unicast local al receptor de cliente, manteniendo rate limits y autenticación separados. Aún requiere prueba LAN/Relay host/cliente antes de aplicar.


#### Addendum de preflight y semántica irreversible de `Dead/ClearGrid` (13-12-2026)

La lectura completa de `PlantBase.Dead` y `ClearGrid` precisa el alcance de una transacción:
- `Dead()` llama inmediatamente a `ClearGrid`, pone `hp=0`, ejecuta `PlantDeadEvent`, desactiva la sombra, llama `DeadEvent` y `DeadrattleEvent`, puede enviar `SynItem` de muerte al servidor y programa `WaitDead`.
- `ClearGrid` no es reversible con solo volver a asignar `grid.CurrPlantBase`: si la planta tiene `CarryPlant`, llama `Dead` sobre la planta cargada; si tiene `ProtectPlant`, según `CanCarryOtherPlant` puede matarla o reparentarla y cambiar la planta principal del grid. También limpia `CurrFloatPlant`, comprueba escalera y ejecuta `OnClearGrid`.
- `PlantBase.PlaceOn` resuelve `CurrMap = MapManager.Instance.GetCurrMap(grid.Position)`; si devuelve null, registra error pero continúa inicializando la planta. Por tanto, comprobar solo que exista `MapManager.Instance` no garantiza que la nueva planta quede asociada a un mapa.

Preflight exacto recomendado antes de `plant.Dead()` en `ReplacePlant`:
1. Resolver `MapBase targetMap = MapManager.Instance.GetCurrMap(currGrid.Position)`.
2. Exigir `targetMap != null`, `targetMap.GridList != null` y que `targetMap.GridList.Contains(currGrid)`; si no, destruir únicamente la instancia nueva y abortar sin tocar la anterior.
3. Si `GameManager.Instance.isServer`, `OnlineNetworkServer.Instance != null` y `LV.Instance.CurrLVType == LVType.PvP`, exigir `PvPSelector.Instance != null` antes de destruir la planta anterior, porque `PlantConfirm` consulta ese singleton sin guard en el camino de publicación.
4. Registrar/confirmar todas las otras dependencias y validar que la nueva instancia tiene los componentes requeridos antes del commit.

Ese preflight reduce fallos conocidos, pero **no hace atómica la operación**: siguen existiendo callbacks, muerte de plantas asociadas y envío de red. Para una garantía real hay que separar preparación de commit y definir cómo migrar relaciones `CarryPlant/ProtectPlant`, Grid, mapa/temperatura, ownership, sorting, callbacks y estado online sin disparar la muerte irreversible antes de aceptar el reemplazo. No introducir rollback parcial que reactive el GameObject sin reconstruir estos efectos.

No se modificó `SeedBank.cs`, `PlantBase.cs`, prefabs ni escenas.


## R-19 — El cliente descarta el spawn de evolución por congelación (SPcode 3)
**Prioridad: crítica — la evolución del host no se replica a clientes.**

Evidencia cotejada en la misma rama:
1. `PlantBase.Frozen` (línea aproximada 1180) llama `SeedBank.ReplacePlant(this, FrozenEvolution)` cuando `FrozenLevel > 6`, y después continúa enviando el estado de congelación de la instancia anterior.
2. `SeedBank.ReplacePlant` llama `PlantConfirm(newPlant, currGrid, -2, 3, ...)`.
3. `SeedBank.PlantConfirm` crea y publica `PlantSpawn` con `SPcode = 3`; además inicializa el host con `PlaceEff = (SPcode != 3)`, es decir, sin efecto normal de colocación y con coste `NeedSun = -2` convertido a cero.
4. `OnlineNetworkClient.ProcessSpawn` acepta únicamente `SPcode == 0` o `SPcode == 2`:
   ```csharp
   (plant.SPcode != 0 && plant.SPcode != 2)
   ```
   Para `SPcode == 3` ejecuta `return` antes de crear la nueva planta.

**Resultado lógico confirmado:** en una partida online, el host reemplaza la planta por la evolución congelada y envía un spawn que el cliente descarta. El cliente sí recibe la muerte de la planta antigua, pero no crea la nueva; por tanto, host y cliente divergen. No requiere profiling para confirmar el rechazo del mensaje; falta una prueba Play Mode host/cliente para observar el síntoma completo.

### Reemplazo exacto propuesto en el receptor

En `OnlineNetworkClient.ProcessSpawn`, ampliar la validación para aceptar el tercer código:
```csharp
bool validSpawnCode =
    plant != null &&
    (plant.SPcode == 0 ||
     plant.SPcode == 2 ||
     plant.SPcode == 3);

if (!validSpawnCode ||
    plant.OnlineId <= 0 ||
    float.IsNaN(plant.GridPos.x) ||
    float.IsInfinity(plant.GridPos.x) ||
    float.IsNaN(plant.GridPos.y) ||
    float.IsInfinity(plant.GridPos.y) ||
    PlantManager.Instance == null ||
    SeedBank.Instance == null ||
    MapManager.Instance == null)
{
    return;
}
```

Y al invocar `PlantConfirm`, reflejar el coste nulo que usa el host para evolución:
```csharp
int needSun = plant.SPcode == 3 ? -2 : -1;

if (!SeedBank.Instance.PlantConfirm(
        obj,
        grid,
        needSun,
        plant.SPcode,
        plant.PlacePlayer) &&
    obj != null)
{
    Destroy(obj.gameObject);
}
```

No aceptar otros valores de `SPcode`; mantener el filtro cerrado a `0, 2, 3`. No cambiar el comportamiento de Imitater (`2`) ni la colocación normal (`0`).

### Pruebas obligatorias
- Host y cliente conectados: congelar una planta con `FrozenEvolution` hasta disparar el reemplazo; verificar misma especie evolucionada, misma Grid y un solo objeto por `OnlineId`.
- Verificar que ambos reciben muerte de la instancia anterior y spawn de la nueva, sin planta desaparecida en el cliente.
- Confirmar que la evolución no consume soles en host ni cliente (el host usa `NeedSun=-2`).
- Verificar `PlaceEff=false` en ambos lados, sin sonido/partícula de colocación duplicada.
- Probar PvP en ambos equipos y mapas custom.
- Probar los códigos inválidos (por ejemplo 1, 4, negativos) y confirmar que siguen rechazados.

**Estado:** defecto de protocolo confirmado por incompatibilidad productor/receptor; reemplazo y pruebas documentados. No se modificó código runtime ni se ejecutó Unity.


### R-19 — Actualización de preparación de parche (13-12-2026)

La herramienta `Tools/prepare_frozen_evolution_spawn_fix.py` valida el productor, el contrato de coste de `PlantConfirm`, el receptor cliente y la validación autoritativa de `OnlineNetworkServer.PlacePlant`. La prueba `Tools/test_prepare_frozen_evolution_spawn_fix.py` y el workflow estático cubren la transformación receiver-only. El parche acepta `SPcode=3` solo en el consumidor de mensajes del host y pasa `NeedSun=-2`; el servidor sigue rechazando `SPcode=3` como solicitud entrante de cliente. No se aplicó ningún cambio runtime. La ejecución CI y Play Mode host/cliente siguen siendo gates separados.

### R-15 — Revisión de jerarquía y flujo actual (13-12-2026)

La escena `level0.unity` muestra que `HostPassword` (GameObject 1430) tiene `m_IsActive: 1`, pero su padre inmediato `HostPassword` (GameObject 429) tiene `m_IsActive: 0`; el botón Confirm no está activo en la jerarquía efectiva al cargar. El `MultiplayerUI` actual está en Canvas (component 196579827), referencia `HostGameC` (GameObject 160702175) y su flujo es `HostButton.OnMouseDown → MultiplayerUI.OpenHostCanvas → MultiplayerUI.CreateGame`. El método `StartHost` citado en una nota anterior no existe en la fuente actual; el nombre correcto es `CreateGame`. No reasignar el listener legacy a ese método: la escena y los campos pertenecen a UIs diferentes. La limpieza mínima propuesta es retirar solo el listener persistente huérfano, tras comprobar que ningún código externo/reactivo activa el panel legacy. No se modificó escena ni runtime.
### R-15/R-19 — CI de contratos estáticos

El run [49121097464](https://github.com/ale5is/pvzecopavo/actions/runs/49121097464) terminó `success`: pasó `test_legacy_host_password_event.py`, el test del contrato FrozenEvolution y el escaneo de 30 informes. Artefacto [16678579945](https://github.com/ale5is/pvzecopavo/actions/runs/49121097464/artifacts/16678579945), SHA-256 `f8146e119ceb7162409b7eaf5e1740577028cb31a6a712ece67df8d19a0dca2e`. La ejecución no aplicó el parche ni ejecutó Unity/Play Mode.
### R-09 — Preparación del parche de loopback y test estático (13-12-2026)

Se añadieron `Tools/prepare_host_loopback_fix.py` y `Tools/test_prepare_host_loopback_fix.py`. El preparador valida el productor `SendMsg → ReceiveClientMessage(ServerClientId)`, la inicialización de `hostPlayer`, el receptor local `ReceiveMessage(byte,byte,string)` y la ruta remota existente. Genera dos cambios en `OnlineNetworkServer.cs`: resolver el host desde `hostPlayer` sin insertarlo en `clientPlayers`, y entregar respuestas dirigidas a `ServerClientId` directamente al `OnlineNetworkClient` local antes de consultar `ConnectedClientsIds`. Rate limits y validaciones permanecen después de resolver identidad. No se aplicó runtime; CI y pruebas host/cliente siguen pendientes.
### R-13 — Preparación del parche map-bounded (13-12-2026)

Se añadió `Tools/prepare_server_placement_grid_fix.py` y `Tools/test_prepare_server_placement_grid_fix.py`. El preparador sustituye en `PlacePlant` y `PlaceZombie` la llamada `GetGridByWorldPos(Vector2)` por una resolución que primero exige `GetCurrMap(requestedPosition)`, obtiene la Grid desde ese mapa y comprueba `map.GridList.Contains(resolved)`. La resolución se mueve antes de instanciar la planta/zombi para evitar objetos temporales ante coordenadas fuera de mapa. Conserva `ReversePvP` antes del resolver y no altera la API global de MapManager. La CI se actualizó; Play Mode y la geometría de mapas custom siguen pendientes. No se aplicó runtime.
**Precisión R-09:** `OnNetworkSpawn` crea `hostPlayer` antes de arrancar las rutinas de servidor. Los broadcasts (`SendMessage`/`SendMessageExcept`) omiten intencionalmente `ServerClientId`; el parche conserva esa regla y solo añade loopback para respuestas unicast a host, evitando duplicar el estado autoritativo.
### FrozenEvolution — resultado de reemplazo y sync obsoleto

Se preparó `Tools/prepare_frozen_replace_result_fix.py` con tests. Añade resultado `NotStarted/Replaced/OldPlantRemoved`, mantiene el wrapper `ReplacePlant` por compatibilidad, comprueba dependencias PvP antes de consumir la planta antigua y evita enviar `SynCode[1]=3` con el OnlineId retirado. El camino `NotStarted` conserva el sync del objeto antiguo. El nuevo prefab continúa iniciándose con `FrozenLevel=0`, comportamiento actual pendiente de confirmar en Play Mode. Esto no cierra R-63/R-64/R-65 ni aplica runtime.
**Límite R-62:** el preparador cubre el flujo FrozenEvolution y el guard `RatThis` offline. No añade aún un `return false` general en `PlantConfirm`, porque R-63 demuestra nueve callers que ignoran ese retorno; esa preflight debe introducirse al migrar coordinadamente los 14 callers a un resultado tipado.