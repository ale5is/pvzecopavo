# Hallazgo R-16 — DTO de red sin Serializable

Fecha: 2026-12-12  
Rama: `refactor/architecture-audit`  
Severidad: **alta; contrato de serialización probablemente roto**  
Estado: hallazgo estático confirmado; ejecución Unity de prueba pendiente.

## 1. Regla del serializador

La documentación oficial de Unity indica que `JsonUtility.FromJson<T>` y `JsonUtility.ToJson` usan el serializador de Unity y que las clases/structs simples deben llevar `[Serializable]`. Referencias:
- https://docs.unity3d.com/2022.3/Documentation/ScriptReference/JsonUtility.FromJson.html
- https://docs.unity3d.com/2022.3/Documentation/ScriptReference/JsonUtility.ToJson.html

## 2. Resultado

El informe 26 detectó 25 clases simples de `Assets/Scripts/03_Multiplayer/Messages/` sin atributo `[Serializable]`. La lectura directa confirmó que varias se usan en llamadas `JsonUtility.FromJson<T>` dentro de OnlineNetworkClient/Server.

**23 clases aparecen como tipos de FromJson en al menos uno de los dos routers de red:**

- ReConnectInfo
- PvPTeamList
- PrivateChatMsg
- PlayerMap
- FallHailSpawn
- CardSpawn
- ClickedSun
- JoinTeamApply
- ConnectInfo
- SynGrid
- AddCardBag
- SelectCard
- VaseSpawn
- PortalSpawn
- TimetableSyn
- SpectList
- PvPModeSyn
- FlagMeterSyn
- MeltSpawn
- GetAcvment
- JoinSpecApply
- SelectPrepare
- SynBooty

**Caso crítico SynGrid (callsites exactos):** `Grid.HaveLeftLadder/HaveRightLadder` envía `SynCode[0]=2` y `[1]=1|2` con `isHave`; `Snow.DirctClear` envía `SynCode[0]=1` y `[1]=lvl`. El servidor usa `SendGridState` (mensaje `3/7`, `JsonUtility.ToJson`); el cliente `ProcessWorld` deserializa `JsonUtility.FromJson<SynGrid>` y `Grid.ClientSynState` aplica clear de nieve o creación/eliminación de ladder, con inversión izquierda/derecha en PvP para el equipo opuesto. Mantener los cuatro elementos de `SynCode` aunque solo se utilicen los dos primeros hoy.

**Otros dos casos:**
- `SlotMchBag`: el cliente conserva `SendSlotMBag` y serializa el objeto para enviar type1/type2 1/14; el servidor actualmente rechaza esa operación sin deserializar el contenido. El tipo sigue necesitando `[Serializable]` para la ruta ToJson, aunque el servidor no lo acepte.
- `WaitReconnectBag`: no apareció en los dos routers de red inspeccionados. Tratar como legacy/posible consumidor externo; no eliminar sin buscar en todo el proyecto y assets.

## 3. Cambio mínimo recomendado

Para las 25 clases, añadir el atributo inmediatamente antes de la declaración:
```csharp
[System.Serializable]
public class NombreDelDto
{
    // Campos actuales sin cambios.
}
```

Usar `[System.Serializable]` evita agregar `using System;` a cada archivo. No renombrar campos, cambiar tipos, valores por defecto, orden de códigos type1/type2 ni alterar el protocolo. Preservar exactamente los campos que figuran en `26-save-and-network-contract-schema.csv`.

## 4. Pruebas obligatorias antes de aceptar el cambio

1. Para cada uno de los 25 tipos: `JsonUtility.ToJson(instance)` debe incluir todos los campos públicos esperados.
2. `JsonUtility.FromJson<T>(json)` debe reconstruir valores de string, bool, int, float, enum, Vector2, arrays y listas.
3. Probar round-trip ToJson → FromJson con valores no default y comparar campo a campo.
4. Probar payload antiguo y campos opcionales ausentes para verificar defaults/compatibilidad.
5. Probar el transporte host local y cliente remoto; confirmar que el dispatcher recibe payload no vacío.
6. En particular comprobar que PlantSpawn, ZombieSpawn y demás DTO ya marcados Serializable mantienen exactamente su comportamiento como controles positivos.
7. No reactivar `SlotMchBag` en servidor: agregar Serializable no cambia su bloqueo de autoridad.

## 5. Clasificación

- Falta del atributo en los 25 archivos: comprobación estática directa.
- Uso de 23 tipos en FromJson: búsqueda directa en OnlineNetworkClient.cs / OnlineNetworkServer.cs.
- Consecuencia exacta de cada llamada sin atributo en Unity 2022.3.62f3: respaldada por el contrato oficial del serializador, pero se debe reproducir en Editor con la licencia antes de declarar la corrección funcional.
- No se aplicó el atributo en esta fase: este PR sigue siendo auditoría y plano de cambios; los DTO y el protocolo permanecen intactos.

**No fusionar ni empezar una migración mayor del protocolo hasta que R-16 tenga prueba de serialización y de red en Unity.**

## 6. Inventario exacto de los 25 tipos y sus campos

Se cotejaron los 47 archivos `.cs` de `Assets/Scripts/03_Multiplayer/Messages/` directamente en la rama de código base. Los siguientes 25 tipos carecen de `[Serializable]`; los campos que deben conservarse literalmente son:

| Archivo / tipo | Campos públicos actuales |
|---|---|
| `AddCardBag.cs` / `AddCardBag` | `List<CardType> CardTypes` |
| `CardSpawn.cs` / `CardSpawn` | `int OnlineId`; `SpawnCardType spawnType`; `CardType cardType`; `Vector2 SpaPos`; `Vector2 TwoFloat` |
| `ClickedSun.cs` / `ClickedSun` | `int OnlineSunId`; `bool FlyPos`; `Vector2 pos` |
| `ConnectInfo.cs` / `ConnectInfo` | `string msg` |
| `FallHailSpawn.cs` / `FallHailSpawn` | `int type`; `Vector2 pos`; `float scale` |
| `FlagMeterSyn.cs` / `FlagMeterSyn` | `int Type`; `string SpTxt`; `float FillA`; `List<float> FlagPos` |
| `GetAcvment.cs` / `GetAcvment` | `Acvname acv` |
| `JoinSpecApply.cs` / `JoinSpecApply` | `bool isJoin` |
| `JoinTeamApply.cs` / `JoinTeamApply` | `bool isRed` |
| `MeltSpawn.cs` / `MeltSpawn` | `int Type`; `int line`; `Vector2 Pos` |
| `PlayerMap.cs` / `PlayerMap` | `string PlayerName`; `Vector2 Pos` |
| `PortalSpawn.cs` / `PortalSpawn` | `int OnlineId`; `int type`; `List<Vector2> Pos = new List<Vector2>()` |
| `PrivateChatMsg.cs` / `PrivateChatMsg` | `string PlayerName`; `string content` |
| `PvPModeSyn.cs` / `PvPModeSyn` | `PvPMode Mode` |
| `PvPTeamList.cs` / `PvPTeamList` | `List<string> red = new List<string>()`; `List<string> blue = new List<string>()` |
| `ReConnectInfo.cs` / `ReConnectInfo` | `bool isWait`; `List<string> names = new List<string>()` |
| `SelectCard.cs` / `SelectCard` | `bool isBack`; `bool noAnim`; `string PlayerName`; `PlantType plantType`; `ZombieType zombieType`; `int cardId` |
| `SelectPrepare.cs` / `SelectPrepare` | `string PlayerName`; `bool isPrepare` |
| `SpectList.cs` / `SpectList` | `List<string> names = new List<string>()` |
| `SynBooty.cs` / `SynBooty` | `bool isSpawn`; `Vector2 pos`; `string info1`; `string info2`; `string info3`; `PlantType BootyPlant`; `BootySprite sprite` |
| `SynGrid.cs` / `SynGrid` | `Vector2 GridPos`; `bool isHave`; `int[] SynCode = new int[4]` |
| `TimetableSyn.cs` / `TimetableSyn` | `WeatherType type`; `int WeSc`; `WeatherType type2`; `int WeSc2` |
| `VaseSpawn.cs` / `VaseSpawn` | `int OnlineId`; `VaseType vaseType`; `Vector2 GridPos` |
| `SlotMchBag.cs` / `SlotMchBag` | `int num`; `Vector2 mapPos`; `SlotMachineCard card = new SlotMachineCard()` |
| `WaitReconnectBag.cs` / `WaitReconnectBag` | `List<string> names = new List<string>()` |

**Control de cobertura:** los otros 23 archivos de mensajes tienen atributo Serializable o no son parte de este hallazgo. Entre ellos, `CommandBag`, `PlantSpawn`, `ZombieSpawn`, `GameOver`, `GraveStoneSpawn`, `LightingSpawn`, `LoadLVBag`, `OnlinePlayerInfo`, `PlantPreview`, `PlayerInfo`, `PuddleSpawn`, `ShovelPreview`, `SunNumBag`, `SunSpawn`, `SynItem`, `SynMap`, `TimeCmd`, `ToolApply`, `UpdateCardCD`, `WaveComing`, `WeatherChange`, `ZombiePreview` y `ZombieSpawnApply` ya llevan el atributo. El directorio contiene 48 archivos; esta cuenta incluye los 25 faltantes y 23 controles positivos.

**Clasificación de uso:** 23 de los 25 faltantes están referenciados por `JsonUtility.FromJson<T>` en los routers; `SlotMchBag` tiene uso cliente en `JsonUtility.ToJson`; `WaitReconnectBag` no aparece en esos routers y queda como legacy/no consumidor identificado. No eliminarlo sin una búsqueda completa de referencias dinámicas/serializadas.

## 7. Matriz de consumo directa (routers actuales)

Los callsites se verificaron leyendo los dos routers de la rama base `repair/sun-coin-shader-animation-audit`. Las líneas son referencias para localizar el código; no son identificadores estables tras una edición.

| DTO sin atributo | Deserialización `FromJson<T>` | Serialización `ToJson` / envío |
|---|---|---|
| `ConnectInfo` | Client: 643 | Server: `SendFailConnectMsg`, `(0,1)` unicast al cliente |
| `ReConnectInfo` | Client: 705 | Server: `SendWaitReConnect`, `(0,3)` broadcast de estado de espera/lista |
| `SelectCard` | Client: 851; Server: 1189 | Client: método `SelectCard`, type1/type2 `(1,4)` |
| `SelectPrepare` | Client: 884; Server: 1198 | Client: método `SelectPrepare`, `(1,5)` |
| `PlayerMap` | Client: 909; Server: 1180 | Client: `ChangeMap`, `(1,3)` |
| `PvPTeamList` | Client: 951 | Server: `SynTeamList`, `(1,9)` |
| `PvPModeSyn` | Client: 960 | Server: `SynPvPMode`, `(1,10)` (broadcast o cliente concreto) |
| `SpectList` | Client: 969 | Server: `SynSpectList`, `(1,11)` |
| `AddCardBag` | Client: 985 | Server: `SendAddCard`, `(1,12)` a un cliente |
| `FlagMeterSyn` | Client: 1001 | Server: `SynFlagMeter`, `(1,13)` |
| `TimetableSyn` | Client: 1010 | Server: `SynTimeTable`, `(1,14)` |
| `ClickedSun` | Client: 1095; Server: 1152 | Client: `ClickedSun(ClickedSun)`, `(1,2)` |
| `PortalSpawn` | Client: 1271 | Server: `SpawnPortal`, `(3,6)` |
| `SynGrid` | Client: 1280 | Server: `SendGridState`, `(3,7)` |
| `SynBooty` | Client: 1289 | Server: `SendSynBooty`, `(3,8)` |
| `VaseSpawn` | Client: 1314 | Server: `SpawnVase`, `(3,9)` |
| `CardSpawn` | Client: 1323 | Server: `SpawnDropCard`, `(3,10)` |
| `MeltSpawn` | Client: 1332 | Server: `SpawnMelt`, `(3,11)` |
| `FallHailSpawn` | Client: 1341 | Server: `SpawnFallHail`, `(3,12)` |
| `PrivateChatMsg` | Client: 1465; Server: 1897 | Client: `SendPrivateChatMsg`, `(2,1)`; Server: `SendPrivateChatMsg`, `(4,2)` al destinatario |
| `GetAcvment` | Client: 1563 | Server: `SendAcvmentGet`, `(4,6)` a un cliente |
| `JoinTeamApply` | Server: 1334 | Client: `ApplyJoinTeam`, `(1,12)` |
| `JoinSpecApply` | Server: 1351 | Client: `ApplyJoinSpect`, `(1,13)` |
| `SlotMchBag` | No se deserializa en los routers actuales | Client: `SendSlotMBag`, `(1,14)`; Server: handler `(1,14)` rechaza intencionalmente el payload sin parsearlo por la frontera de autoridad |
| `WaitReconnectBag` | No se deserializa en los routers actuales | No sender directo localizado |

Los emisores server→client de los 14 DTO de estado listados arriba se localizaron en `OnlineNetworkServer.cs`; se preservan método, destino, dirección y par type1/type2. Los handshakes `ConnectInfo`/`ReConnectInfo` y el ciclo completo de chat privado requieren conservarse según los flujos ya descritos en `NETWORK_PROTOCOL_AUTHORITY_AUDIT.md`. Para la migración, el cambio seguro es solo añadir el atributo en las 25 declaraciones y conservar cada callsite/payload exactamente. No se debe activar el mensaje `SlotMchBag` en el servidor ni añadir un handler para `WaitReconnectBag`.

## 8. Smoke tests JsonUtility incluidos en el auditor Unity

`Assets/Editor/ProjectAuditRunner.cs` incorpora `AuditDtoJsonRoundTrips()` y registra seis pruebas diagnósticas (no bloquean el recorrido):

| Tipo | Valores que compara tras ToJson/FromJson |
|---|---|
| SynGrid | GridPos, isHave, SynCode[4] |
| PlayerMap | PlayerName, Pos |
| FallHailSpawn | type, pos, scale |
| MeltSpawn | Type, line, Pos |
| VaseSpawn | OnlineId, vaseType, GridPos |
| TimetableSyn | type, WeSc, type2, WeSc2 |

Estas seis pruebas cubren primitivas, Vector2, enums y array/lista simple. El intento Unity Editor 49029333543 attempt 3 fue anterior a su incorporación y no las ejecutó. La siguiente pasada con licencia debe revisar los seis resultados en el resumen; para cerrar compatibilidad completa faltan round-trip de los otros 19 DTO sin atributo, fixtures JSON legacy con campos ausentes y validación host/cliente.

## 9. Reemplazo exacto preparado para los 25 DTO (13-12-2026)

La corrección de código es exclusivamente un atributo por declaración; se debe escribir `[System.Serializable]` inmediatamente encima de la clase, sin cambiar campos, inicializadores, nombres, enums, namespaces, constructores ni routers. Ejemplo:

```csharp
namespace SocketSave
{
    [System.Serializable]
    public class AddCardBag
    {
        public List<CardType> CardTypes;
    }
}
```

El mismo atributo se agrega a las 25 declaraciones enumeradas en la sección 6. Se usa el nombre completamente calificado para no introducir un `using System;` ni alterar los imports de los 25 archivos.

**Contrato anidado:** `SlotMachineCard` está declarado en `Assets/Scripts/05_UI/SlotMachineCard.cs` y ya contiene `[Serializable]`; sus campos son `otherType:int`, `plantType:PlantType`, `zombieType:ZombieType`. No agregar otro tipo wrapper ni cambiar la propiedad `SlotMchBag.card`.

Se añadió `Tools/add_network_dto_serializable.py` como parche opt-in: el modo por defecto es dry-run; `--apply` inserta solo el atributo en los 25 archivos enumerados, exige una única declaración por archivo y aborta si encuentra una clase faltante, duplicada o ya marcada. La prueba `Tools/test_add_network_dto_serializable.py` verifica los 25 tipos, que el cuerpo/campos no cambien y que los casos ambiguos se rechacen. El workflow estático compila, prueba y ejecuta el dry-run. No se ejecutó `--apply`; los 25 archivos runtime siguen sin modificaciones.

### Criterio de aceptación después de aplicar el atributo

1. El escáner debe pasar de 25 clases sin atributo a 0, conservando las 57 clases de contrato (48 mensajes + 9 modelos).
2. Ampliar los round-trip Editor de 6 a los 25 DTO. Cada fixture debe usar valores no-default para todos los campos públicos, incluyendo dos elementos en listas/arrays y los campos anidados de `SlotMachineCard`.
3. Verificar que el JSON contiene cada clave esperada y que cada campo vuelve con el mismo valor/tipo. No aceptar `{}`, ni una prueba que solo compare que `FromJson` no lanzó excepción.
4. Probar payloads históricos con campos omitidos contra el comportamiento real de Unity 2022.3.62f3; no asumir que los inicializadores de listas se ejecutan durante `FromJson`.
5. Confirmar el intercambio host→cliente y cliente→host para los mensajes de cada familia, conservando type1/type2, direcciones, IDs y límites de autoridad ya fijados en `NETWORK_PROTOCOL_AUTHORITY_AUDIT.md`.

**Estado:** reemplazo de fuente y herramienta de parche listos; falta aplicar y ejecutar en Unity. R-16 no se cierra por la prueba Python: esta solo verifica el parche textual, no el serializador Unity.


## 10. Gate funcional de JsonUtility agregado al runner de Unity Editor (13-12-2026)

Se actualizó `Assets/Editor/ProjectAuditRunner.cs` sin tocar DTO ni código runtime:
- Sigue probando los 25 tipos con fixtures no-default y round-trip `JsonUtility.ToJson/FromJson`.
- Los DTO que todavía no tienen `[Serializable]` siguen siendo diagnóstico esperado durante la fase de auditoría, y no bloquean antes de aplicar el parche.
- Cada DTO que ya tenga `Type.IsSerializable == true` queda bajo gate estricto: si pierde campos durante el round-trip, el runner escribe los reportes y luego falla con excepción, para que CI no marque como exitoso un DTO serializable que no conserva su payload.
- El resumen registra los fallos totales y los fallos estrictos entre tipos serializables.

Esto permite migrar por lotes sin convertir los fallos esperados de los 25 DTO actuales en un falso rojo, pero impide aceptar silenciosamente un tipo ya marcado que no serialice. Falta ejecutar el runner en Unity 2022.3.62f3 después de aplicar los atributos; la prueba Python no reemplaza ese paso.
