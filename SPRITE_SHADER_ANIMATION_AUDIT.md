# Auditoría de shaders y animaciones de sprites (soles y monedas)

## Alcance y seguridad

- Rama de partida: `repair/full-project-audit`.
- Rama secundaria: `repair/sun-coin-shader-animation-audit`.
- No se modifica `main`.
- No se ejecutaron compilaciones ni pruebas en Unity.
- Este documento separa hallazgos confirmados de puntos pendientes; no se considera reparado un efecto que solo fue inspeccionado.

## Hallazgos confirmados

### Sol

- `Assets/GameObject/Sun.prefab` asigna a sus tres `SpriteRenderer` el material GUID `a3a1adcbb063b784a830353124750255` (BaseUnitLitShaderMat).
- Ese material usa `LitBaseShader` (shader GUID `88f3...`, según la inspección anterior).
- El prefab mantiene un Animator en el hijo `Animation`, con el controlador `Sun_Controller`.
- `Sun_Controller` tiene un estado por defecto `anim_idel`, cuyo clip GUID es `ee249398b00954e4ead51e329ec6b59a`.
- La rama de auditoría ya contiene un cambio en `Assets/Shader/LitBaseShader.shader`: el pase declara explícitamente que es un sprite unlit y deja de multiplicar el RGB por las texturas de máscara/normal. Conserva propiedades serializadas como `_MainTex`, `_Color`, `_RendererColor`, `_Brightness`, `_AngleX/Y`, `_ScaleX/Y`, `_Alpha` y `_IsVisible`.
- Ese cambio puede evitar el oscurecimiento causado por mapas que no se consumen como iluminación, pero no demuestra por sí solo que todas las animaciones del sol estén reparadas. Tampoco implementa iluminación 2D real.

### Monedas

- `Assets/GameObject/Goldcoin.prefab` asigna el mismo material GUID `7ccab87021924bb4aba3434f21dcd058` a las capas visuales `COINGLOW`, `COIN_BLACK_GOLD`, `COIN_GOLD_DOLLAR` y `COIN_SHADING`.
- El material se llama `AMaterial_P2Lit` y apunta al shader GUID `0f8dde6799496db42ab8e8cd10c34d2e`, que no es el shader del sol.
- El material serializa propiedades que merecen conservarse al reparar compatibilidad: `_MainTex`, `_MaskTex`, `_NormalMap`, `_AlphaTex`, `_Color`, `_RendererColor`, `_Alpha`, `_Brightness`, `_AngleX/Y`, `_ScaleX/Y`, `_IsVisible`, `_EnableExternalAlpha`, `_OpenGray`, `_OpenBrightness`, `_OpenSolid`, además de propiedades estándar de superficie/emisión.
- El hijo `Animation` usa `GoldCoin_Controller`, cuyo estado por defecto `normal` apunta al clip GUID `5829ac4f5e641144484b8e166d320d1f`.
- El prefab contiene además un componente que recibe los cuatro SpriteRenderer, por lo que cualquier reparación debe conservar las cuatro capas y su orden/relación. No debe sustituirse únicamente el material de una capa.

## Comparación con main

- La comparación de referencias informó que `repair/full-project-audit` está 1030 commits por delante y 0 detrás de `main` en el momento de la consulta.
- Los prefabs/controladores de sol y monedas inspeccionados son iguales entre `main` y la rama de auditoría; no se encontró una corrección de clips/controladores en esos assets.
- El cambio visible relevante del shader del sol ya existe en la rama de auditoría; no se debe atribuir como un cambio nuevo de esta rama secundaria.

## Pendientes que bloquean una reparación segura

1. Resolver el shader GUID `0f8dde6799496db42ab8e8cd10c34d2e` a su archivo fuente real. Las búsquedas de código disponibles no devolvieron coincidencia; esto no prueba que el asset falte, ya que puede provenir de un paquete o de un archivo fuera del índice de búsqueda.
2. Obtener los archivos `.anim` correspondientes a los GUID de los clips de sol y monedas, junto con sus `.meta`, para inspeccionar todas las curvas: rutas jerárquicas, propiedades de Transform/SpriteRenderer/material, curvas de color/alpha, sprites y activación de GameObjects.
3. Inspeccionar `Silvercoin.prefab`, `SilverCoin_Controller` y todos sus materiales/capas con el mismo nivel de detalle.
4. Recorrer el inventario de materiales y animaciones de plantas, partículas, fuego, explosiones, efectos de sol, monedas y luces; cruzar cada material con el shader GUID y las propiedades realmente animadas.
5. Verificar shader variants y compatibilidad con la versión URP del proyecto, tanto para Windows como Android, antes de cambiar asignaciones.

## Plan de reparación propuesto

- No modificar los clips ni los controladores hasta disponer de sus curvas completas.
- No sustituir `AMaterial_P2Lit` por `LitBaseShader` a ciegas: son shaders distintos y el material de moneda serializa propiedades adicionales.
- Una vez identificado el shader de moneda, implementar o recuperar un shader URP compatible que mantenga las propiedades animadas reales y las cuatro capas visuales.
- Mantener la corrección del pase unlit del sol si la comparación de curvas confirma que sus propiedades requeridas siguen presentes.
- Añadir validación estática de referencias de shader/material y de bindings de clips; después, realizar pruebas visuales en Unity antes de compilar paquetes.

## Estado

**Auditoría parcial documentada; reparación visual todavía no verificada.** No se han cambiado prefabs, materiales, shaders, clips ni controladores en esta rama secundaria. No se ha compilado.
