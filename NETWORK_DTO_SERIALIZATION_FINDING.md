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
