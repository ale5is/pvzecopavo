#!/usr/bin/env python3
"""Read-only static audit for Unity projects; standard library only."""
import csv, json, re
from collections import Counter, defaultdict
from pathlib import Path

ROOT = Path(".")
ASSETS = ROOT / "Assets"
OUT = ROOT / "AuditReports"
OUT.mkdir(exist_ok=True)


def read_csv_rows(path):
    if not path.is_file():
        return []
    with path.open("r", encoding="utf-8-sig", newline="") as stream:
        return list(csv.DictReader(stream))


# Preserve semantic classifications from the curated migration catalog while
# refreshing its generated metrics and scene/prefab attachment counts.
_previous_migration_catalog = {
    row.get("script", ""): row
    for row in read_csv_rows(OUT / "28-script-migration-catalog.csv")
    if row.get("script")
}

def read(p):
    try: return p.read_text(encoding="utf-8", errors="replace")
    except Exception: return ""

def write_csv(name, header, rows):
    with (OUT / name).open("w", encoding="utf-8-sig", newline="") as f:
        w = csv.writer(f); w.writerow(header); w.writerows(rows)

def rel(p): return p.as_posix()

files = [p for p in ASSETS.rglob("*") if p.is_file()]
by_ext = Counter(p.suffix.lower() for p in files)
meta_files = [p for p in files if p.name.endswith(".meta")]
guid_to_path = {}
duplicate_guids = []
for meta in meta_files:
    m = re.search(r"(?m)^guid:\s*([0-9a-fA-F]{32})\s*$", read(meta))
    if m:
        guid = m.group(1).lower()
        asset_path = rel(Path(str(meta)[:-5]))
        if guid in guid_to_path: duplicate_guids.append([guid, guid_to_path[guid], asset_path])
        else: guid_to_path[guid] = asset_path

# C# source inventory and static call-site map.
cs_files = [p for p in files if p.suffix.lower() == ".cs"]
script_rows, call_rows = [], []
method_names = set()
methods_by_script = {}
patterns = {
    "dynamic-dispatch": re.compile(r"\b(SendMessage|BroadcastMessage|Invoke|InvokeRepeating)\s*\("),
    "coroutine": re.compile(r"\b(StartCoroutine|StopCoroutine|StopAllCoroutines)\s*\("),
    "pooling": re.compile(r"\b(GetObj|ReturnObj|Recycle|Release|GetFromPool|ReturnToPool)\s*\("),
    "reflection": re.compile(r"\b(GetMethod|GetField|GetProperty|GetType|Type\.GetType|Activator\.CreateInstance|Assembly\.Load|GetCustomAttributes)\s*\("),
    "resources": re.compile(r"\b(Resources\.Load|Addressables\.LoadAssetAsync|AssetBundle\.LoadAsset)\s*\("),
    "network": re.compile(r"\b(ServerRpc|ClientRpc|ProcessGameMessage|SendMessageToServer|SendMessageToClient|NetworkVariable|NetworkManager)\b"),
    "spatial": re.compile(r"\b(GetGridByWorldPos|GetFarestGrid|GetCurrMap|PlaceOn|PlantConfirm|ReplacePlant|PlacePlant|PlaceZombie)\s*\("),
    "animator": re.compile(r"\b(SetTrigger|SetBool|SetFloat|SetInteger|CrossFade|Play)\s*\("),
    "save-load": re.compile(r"\b(PlayerPrefs|JsonUtility|BinaryFormatter|File\.(?:Read|Write|Open)|Save\w*|Load\w*)\b"),
    "component-lookup": re.compile(r"\b(GetComponent|GetComponentInChildren|GetComponentInParent|FindObjectOfType|FindObjectsOfType)(?:<[^;\n]*?>)?\s*\("),
}
type_re = re.compile(r"\b(class|struct|interface|enum)\s+(\w+)")
method_re = re.compile(r"\b(?:public|private|protected|internal)\s+(?:(?:static|virtual|override|async|new|sealed|abstract|extern)\s+)*[\w<>,\[\].?]+\s+(\w+)\s*\([^;{}]*\)\s*(?:\{|=>)", re.S)
callback_re = re.compile(r"\b(Awake|OnEnable|Start|Update|FixedUpdate|LateUpdate|OnDisable|OnDestroy|OnValidate|Reset|OnAnimatorMove|OnMouseDown|OnMouseUp|OnMouseEnter|OnMouseExit|OnMouseOver)\s*\(")
attribute_re = re.compile(r"\[(SerializeField|SerializeReference|FormerlySerializedAs|RequireComponent|DisallowMultipleComponent|ExecuteAlways|ExecuteInEditMode)\b")
string_re = re.compile(r'"(?:\\.|[^"\\])*"')
for p in cs_files:
    text = read(p)
    types = type_re.findall(text)
    methods = list(method_re.finditer(text))
    method_names.update(m.group(1) for m in methods)
    methods_by_script[rel(p)] = {m.group(1) for m in methods}
    counts = {k: len(rx.findall(text)) for k, rx in patterns.items()}
    callbacks = list(callback_re.finditer(text))
    script_rows.append([rel(p), len(text), len(types), len(methods), len(callbacks),
                        counts["reflection"], counts["dynamic-dispatch"] + counts["coroutine"],
                        counts["pooling"], counts["network"], counts["spatial"], counts["animator"],
                        counts["save-load"], counts["component-lookup"], len(attribute_re.findall(text))])
    for category, rx in patterns.items():
        for m in rx.finditer(text):
            line = text.count("\n", 0, m.start()) + 1
            start = max(0, m.start() - 90)
            excerpt = re.sub(r"\s+", " ", text[start:min(len(text), m.end() + 120)])
            call_rows.append([rel(p), category, m.group(0).strip(), line, excerpt[:240].rstrip()])
    for m in callbacks:
        call_rows.append([rel(p), "unity-callback", m.group(1), text.count("\n", 0, m.start()) + 1, ""])
    for m in string_re.finditer(text):
        value = m.group(0)
        if re.search(r"anim|prefab|resource|scene|event|rpc|network|shader|material|pool|grid|plant|zombie", value, re.I):
            call_rows.append([rel(p), "contract-string", value, text.count("\n", 0, m.start()) + 1, ""])

# Unity serializes the MonoBehaviour script GUID of the primary source file,
# while methods may live in sibling partial-class files. Attribute those
# methods back to the component script so AnimationEvent/UnityEvent resolution
# reflects the compiled type instead of an individual source-file boundary.
for partial_path in cs_files:
    partial_text = read(partial_path)
    partial_types = re.findall(r"\bpartial\s+class\s+(\w+)", partial_text)
    for type_name in partial_types:
        type_pattern = re.compile(
            r"(?m)^\s*(?:(?:public|internal|protected|private)\s+)?"
            r"(?:(?:abstract|sealed|static|partial|new)\s+)*class\s+" +
            re.escape(type_name) + r"\s*:"
        )
        owners = [
            candidate for candidate in cs_files
            if candidate != partial_path and type_pattern.search(read(candidate))
        ]
        if len(owners) == 1:
            methods_by_script.setdefault(rel(owners[0]), set()).update(
                methods_by_script.get(rel(partial_path), set())
            )

# Animation event names and curve inventory.
anim_rows, anim_unresolved, anim_candidates = [], [], []
anim_event_total = 0
for p in [x for x in files if x.suffix.lower() == ".anim"]:
    text = read(p)
    events = re.findall(r"""(?m)^\s*functionName:\s*['"]?([^\r\n'"]*)""", text)
    for name in events:
        name = name.strip()
        if not name: continue
        anim_event_total += 1
        owners = sorted(path for path, names in methods_by_script.items() if name in names)
        anim_rows.append([rel(p), "event", name, name in method_names])
        anim_candidates.append([rel(p), name, ";".join(owners)])
        if not owners:
            anim_unresolved.append([rel(p), name, "No same-name C# method candidate; verify receiver, inheritance and reflection"])
    float_section = text.split("m_FloatCurves:", 1)[1].split("m_PPtrCurves:", 1)[0] if "m_FloatCurves:" in text else ""
    pptr_section = text.split("m_PPtrCurves:", 1)[1] if "m_PPtrCurves:" in text else ""
    float_curves = len(re.findall(r"(?m)^\s*- curve:", float_section))
    object_curves = len(re.findall(r"(?m)^\s*- curve:", pptr_section))
    anim_rows.append([rel(p), "curve-count", "float-curve-blocks=%s; object-curve-blocks=%s" % (float_curves, object_curves), ""])

# Animator controller YAML summary and motion GUID references.
controller_rows = []
controller_files = [p for p in files if p.suffix.lower() == ".controller"]
for p in controller_files:
    text = read(p)
    for m in re.finditer(r"(?m)^\s*m_Name:\s*(.+)$", text):
        name = m.group(1).strip().strip('"')
        if name: controller_rows.append([rel(p), "named-node-or-parameter", name, text.count("\n", 0, m.start()) + 1])
    for m in re.finditer(r"(?m)^\s*m_Motion:\s*\{fileID:\s*(-?\d+)(?:,\s*guid:\s*([0-9a-fA-F]{32}))?", text):
        guid = (m.group(2) or "").lower()
        status = "empty-motion-fileID-0" if m.group(1) == "0" else guid_to_path.get(guid, "local-or-unresolved")
        controller_rows.append([rel(p), "motion-reference", m.group(1), status])
    default_ids = set(re.findall(r"m_DefaultState:\s*\{fileID:\s*(-?\d+)\}", text))
    state_blocks = list(re.finditer(r"(?m)^--- !u!1102 &(-?\d+)\s*$", text))
    for i, state_match in enumerate(state_blocks):
        end = state_blocks[i + 1].start() if i + 1 < len(state_blocks) else len(text)
        state_text = text[state_match.end():end]
        motion = re.search(r"m_Motion:\s*\{fileID:\s*(-?\d+)", state_text)
        if motion and motion.group(1) == "0":
            state_name = (re.search(r"m_Name:\s*(.*)", state_text) or [None, ""])[1].strip()
            controller_rows.append([rel(p), "empty-motion-state", state_name,
                "fileID=%s; default-state=%s" % (state_match.group(1), state_match.group(1) in default_ids)])
    controller_rows.append([rel(p), "summary",
        "state-machine-refs=%s; transition-lists=%s; conditions=%s; blend-tree-parameters=%s" %
        (text.count("m_StateMachine:"), text.count("m_Transitions:"), text.count("m_Conditions:"), text.count("m_BlendParameter:")), ""])

# Unity YAML references, prefab/scene GameObjects, MonoBehaviour scripts and hierarchy links.
prefab_rows, scene_rows, component_rows, asset_ref_rows, pending_unity_events, unity_event_rows, unresolved_script_guid_rows = [], [], [], [], [], [], []
yaml_exts = {".prefab", ".unity", ".controller", ".anim", ".mat", ".asset"}
yaml_files = [p for p in files if p.suffix.lower() in yaml_exts]
guid_ref_re = re.compile(r"guid:\s*([0-9a-fA-F]{32})")
block_re = re.compile(r"(?m)^--- !u!(\d+) &(-?\d+)(?: stripped)?\s*$")
component_lookup_by_asset, object_names_by_asset = {}, {}
for p in yaml_files:
    text = read(p); path = rel(p)
    for m in guid_ref_re.finditer(text):
        guid = m.group(1).lower()
        if guid == "0" * 32: continue
        target = guid_to_path.get(guid, "")
        status = "resolved" if target else ("builtin" if guid.startswith("0000000000000000") else "not-in-Assets-package-or-missing")
        asset_ref_rows.append([path, text.count("\n", 0, m.start()) + 1, guid, target, status])
    for m in re.finditer(r"""(?m)^\s*m_MethodName:\s*['"]?([^\r\n'"]+)""", text):
        method = m.group(1).strip()
        window = text[max(0, m.start() - 600):min(len(text), m.end() + 300)]
        target = re.search(r"m_Target:\s*\{fileID:\s*(-?\d+)(?:,\s*guid:\s*([0-9a-fA-F]{32}))?", window)
        guid = target.group(2).lower() if target and target.group(2) else ""
        pending_unity_events.append([path, text.count("\n", 0, m.start()) + 1, method,
            target.group(1) if target else "", guid])
    if p.suffix.lower() not in {".prefab", ".unity"}: continue
    blocks = list(block_re.finditer(text))
    objects, components, transforms, component_lookup = {}, defaultdict(list), {}, {}
    class_names = {"4":"Transform","224":"RectTransform","114":"MonoBehaviour","212":"SpriteRenderer",
        "23":"MeshRenderer","33":"MeshFilter","65":"BoxCollider","61":"BoxCollider2D","58":"CircleCollider2D",
        "50":"Rigidbody2D","54":"Rigidbody","95":"Animator","111":"Animation","20":"Camera",
        "81":"AudioListener","82":"AudioSource","223":"Canvas","222":"CanvasRenderer","108":"Light",
        "120":"LineRenderer","96":"ParticleSystem","198":"ParticleSystemRenderer","1001":"PrefabInstance"}
    for i, bm in enumerate(blocks):
        end = blocks[i + 1].start() if i + 1 < len(blocks) else len(text)
        b = text[bm.end():end]; class_id, file_id = bm.group(1), bm.group(2)
        name_m = re.search(r"(?m)^\s*m_Name:\s*(.*)$", b)
        name = name_m.group(1).strip().strip('"') if name_m else ""
        if class_id == "1":
            layer = re.search(r"(?m)^\s*m_Layer:\s*(\d+)", b)
            active = re.search(r"(?m)^\s*m_IsActive:\s*(\d+)", b)
            comps = re.findall(r"(?m)^\s*- component:\s*\{fileID:\s*(-?\d+)\}", b)
            objects[file_id] = {"name": name, "layer": layer.group(1) if layer else "",
                                "active": active.group(1) if active else "", "components": comps}
        if class_id in {"4", "224"}:
            go = re.search(r"m_GameObject:\s*\{fileID:\s*(-?\d+)\}", b)
            father = re.search(r"m_Father:\s*\{fileID:\s*(-?\d+)\}", b)
            child_text = b.split("m_Children:", 1)[1] if "m_Children:" in b else ""
            children = re.findall(r"(?m)^\s*- \{fileID:\s*(-?\d+)\}", child_text)
            if go:
                transforms[go.group(1)] = {"transform": file_id, "father": father.group(1) if father else "0",
                                           "children": ";".join(children)}
        if class_id != "1":
            go = re.search(r"m_GameObject:\s*\{fileID:\s*(-?\d+)\}", b)
            if go:
                go_id = go.group(1)
                script_match = re.search(r"m_Script:\s*\{fileID:\s*-?\d+,\s*guid:\s*([0-9a-fA-F]{32})", b) if class_id == "114" else None
                script_guid = script_match.group(1).lower() if script_match else ""
                script_path = guid_to_path.get(script_guid, "") if script_guid else ""
                component_type = class_names.get(class_id, "UnityClassID:" + class_id)
                if class_id == "114":
                    component_type = "MonoBehaviour"
                    if script_guid and not script_path:
                        unresolved_script_guid_rows.append([path, file_id, go_id, script_guid,
                            "not resolved in Assets; may be package, built-in or missing"])
                info = {"type": component_type, "script": script_path, "script_guid": script_guid, "game_object": go_id}
                component_lookup[file_id] = info
                components[go_id].append(component_type + (":" + script_path if script_path else ""))
                component_rows.append([path, go_id, objects.get(go_id, {}).get("name", ""),
                    file_id, class_id, component_type, script_path, script_guid])
    for go_id, obj in objects.items():
        transform = transforms.get(go_id, {})
        missing_component_ids = [x for x in obj["components"] if x not in component_lookup]
        row = [path, go_id, obj["name"], obj["layer"], obj["active"],
               ";".join(components.get(go_id, [])), transform.get("father", ""),
               transform.get("transform", ""), transform.get("children", "")]
        (scene_rows if p.suffix.lower() == ".unity" else prefab_rows).append(row)
        for missing_id in missing_component_ids:
            component_rows.append([path, go_id, obj["name"], missing_id, "", "missing-component-fileID", "", ""])
    component_lookup_by_asset[path] = component_lookup
    object_names_by_asset[path] = {go_id: obj["name"] for go_id, obj in objects.items()}

for event in pending_unity_events:
    event_path, line, method, target_file_id, target_guid = event
    component_lookup = component_lookup_by_asset.get(event_path, {})
    objects_for_asset = object_names_by_asset.get(event_path, {})
    target_info = component_lookup.get(target_file_id, {})
    target_script = target_info.get("script", "")
    target_go = target_info.get("game_object", "")
    target_name = objects_for_asset.get(target_go, "")
    if target_info:
        method_found = method in methods_by_script.get(target_script, set()) if target_script else False
        status = "method-found-in-target-script" if method_found else (
            "method-not-found-in-target-script" if target_script else "external-or-unresolved-target-script")
    elif target_guid:
        status = "external-target-guid"
    else:
        status = "target-component-not-found-in-this-file"
    unity_event_rows.append([event_path, line, method, target_file_id, target_guid,
        target_script, target_name, target_info.get("type", ""), status])

# Materials and shader source properties.
material_rows, shader_rows = [], []
for p in [x for x in files if x.suffix.lower() == ".mat"]:
    text = read(p)
    shader = re.search(r"m_Shader:\s*\{fileID:\s*(-?\d+)(?:,\s*guid:\s*([0-9a-fA-F]{32}))?", text)
    guid = shader.group(2).lower() if shader and shader.group(2) else ""
    keywords = re.search(r"m_ShaderKeywords:\s*(.*)", text)
    textures = re.findall(r"(?m)^\s*\w+:\s*\{fileID:\s*-?\d+,\s*guid:\s*([0-9a-fA-F]{32})", text)
    material_rows.append([rel(p), guid, guid_to_path.get(guid, ""),
        keywords.group(1).strip() if keywords else "",
        ";".join(guid_to_path.get(x.lower(), "unresolved:" + x) for x in textures)])
for p in [x for x in files if x.suffix.lower() in {".shader", ".compute", ".shadergraph"}]:
    text = read(p)
    def count(rx): return len(re.findall(rx, text, re.I | re.M))
    shader_name = re.search(r'Shader\s*"([^"]+)"', text)
    shader_rows.append([rel(p), shader_name.group(1) if shader_name else "",
        count(r"\bGrabPass\b"), count(r"\bSampleSceneColor\b"),
        count(r"DeclareOpaqueTexture|_CameraOpaqueTexture"), count(r"\bStencil\b"),
        count(r"^\s*Blend\b"), count(r"^\s*ZWrite\b"), count(r"^\s*Pass\b"),
        count(r"^\s*#pragma\s+multi_compile")])

# GLES2 compatibility scan. This is deliberately conservative: it reports
# source-level blockers and review flags, not a substitute for Unity shader compilation.
_shader_gles2_rows = []
_shader_gles2_blockers = 0
_shader_gles2_review = 0
_path_to_guid = {asset_path: asset_guid for asset_guid, asset_path in guid_to_path.items()}
_material_usage_assets = {}
for _material_row in material_rows:
    _material_path = _material_row[0]
    _material_guid = _path_to_guid.get(_material_path, "")
    _material_usage_assets[_material_path] = sorted(set(
        ref_row[0] for ref_row in asset_ref_rows
        if _material_guid and ref_row[2] == _material_guid and ref_row[0] != _material_path
    ))
for _p in [x for x in files if x.suffix.lower() in {".shader", ".compute", ".shadergraph"}]:
    _src = read(_p)
    _count = lambda rx: len(re.findall(rx, _src, re.I | re.M))
    _path = rel(_p)
    _name_match = re.search(r'Shader\s*"([^"]+)"', _src)
    _target_values = re.findall(r"(?im)^\s*#pragma\s+target\s+([^\s]+)", _src)
    _target_numbers = []
    for _value in _target_values:
        _number = re.search(r"(\d+(?:\.\d+)?)", _value)
        if _number:
            try: _target_numbers.append(float(_number.group(1)))
            except ValueError: pass
    _max_target = max(_target_numbers) if _target_numbers else None
    _requires = re.findall(r"(?im)^\s*#pragma\s+require\s+([^\r\n]+)", _src)
    _only_renderers = re.findall(r"(?im)^\s*#pragma\s+only_renderers\s+([^\r\n]+)", _src)
    _exclude_renderers = re.findall(r"(?im)^\s*#pragma\s+exclude_renderers\s+([^\r\n]+)", _src)
    _arrays = _count(r"Texture2DArray|TextureCubeArray|\b2DArray\b|UNITY_DECLARE_TEX2DARRAY|SAMPLE_TEXTURE2D_ARRAY")
    _texture_objects = _count(r"\bTexture(?:1D|2D|3D|Cube)(?:\s*<[^>]+>)?\s+\w+")
    _sampler_states = _count(r"\bSamplerState\s+\w+")
    _sample_methods = _count(r"\.\s*Sample(?:Level|Grad|Bias)?\s*\(")
    _instancing_variants = _count(r"#pragma\s+multi_compile_instancing|#pragma\s+instancing_options")
    _instancing_macros = _count(r"UNITY_VERTEX_INPUT_INSTANCE_ID|UNITY_SETUP_INSTANCE_ID|UNITY_INSTANCING_BUFFER_START|UNITY_ACCESS_INSTANCED_PROP")
    _instancing = _instancing_variants + _instancing_macros
    _derivatives = _count(r"\bddx\b|\bddy\b|\bfwidth\b|tex2Dgrad|tex2Dlod|SampleGrad|SampleLevel")
    _scene_color = _count(r"SampleSceneColor|_CameraOpaqueTexture|DeclareOpaqueTexture")
    _stencil = _count(r"\bStencil\b")
    _grabpass = _count(r"\bGrabPass\b")
    _materials = [row[0] for row in material_rows if row[2] == _path]
    _material_usage = [
        "%s -> %s" % (_mat, ";".join(_material_usage_assets.get(_mat, [])) or "no serialized scene/prefab reference")
        for _mat in _materials
    ]
    _flags = []
    _hard_blocker = False
    if _max_target is not None and _max_target >= 3.0:
        _flags.append("explicit-target-3.0-or-higher")
        _hard_blocker = True
    if _arrays:
        _flags.append("texture-array-feature")
        _hard_blocker = True
    if _texture_objects or _sampler_states or _sample_methods:
        _flags.append("hlsl-texture-sampler-object-syntax")
    _require_text = " ".join(_requires).lower()
    _unsupported_requirements = [x for x in ("2darray", "cubearray", "geometry", "tessellation", "compute", "randomwrite", "instancing", "mrt4", "mrt8", "integers", "atomics", "sparse") if x in _require_text]
    if _unsupported_requirements:
        _flags.append("requires-" + ";".join(_unsupported_requirements))
        _hard_blocker = True
    _only_text = " ".join(_only_renderers).lower().split()
    _exclude_text = " ".join(_exclude_renderers).lower().split()
    if "gles" in _exclude_text or "gles2" in _exclude_text:
        _flags.append("explicitly-excludes-gles2")
        _hard_blocker = True
    if _only_text and not any(x in _only_text for x in ("gles", "gles2")):
        _flags.append("only-renderers-do-not-list-gles2")
        _hard_blocker = True
    if _instancing_variants:
        _flags.append("instancing-variant")
    if _instancing_macros:
        _flags.append("instancing-macros")
    if _derivatives:
        _flags.append("derivative-or-explicit-lod-operations")
    if _scene_color:
        _flags.append("opaque-scene-color-sampling")
    if _stencil:
        _flags.append("stencil-state")
    if _grabpass:
        _flags.append("grabpass")
    if _p.suffix.lower() == ".shadergraph":
        _flags.append("shadergraph-source-requires-generated-shader-check")
    if _max_target is None:
        _flags.append("no-explicit-target-compiler-default-unverified")
    if _hard_blocker:
        _status = "BLOCKER"
        _shader_gles2_blockers += 1
    elif (_instancing or _derivatives or _scene_color or _stencil or _texture_objects or
          _sampler_states or _sample_methods or _max_target is None or
          _p.suffix.lower() == ".shadergraph"):
        _status = "REVIEW"
        _shader_gles2_review += 1
    else:
        _status = "NO-STATIC-BLOCKER-FOUND"
    _notes = []
    if _max_target is not None and _max_target >= 3.0:
        _notes.append("Explicit shader target exceeds GLES2; provide a GLES2 variant or simplify features.")
    if _arrays:
        _notes.append("Texture arrays are not available on GLES2.")
    if _instancing_variants:
        _notes.append("Exclude GPU-instancing variants on GLES2 and verify a non-instanced path.")
    elif _instancing_macros:
        _notes.append("Instancing macros are present without an instancing pragma; verify Unity compiles the non-instanced path.")
    if _scene_color:
        _notes.append("Requires URP Opaque Texture; check the active quality pipeline profile.")
    if _stencil:
        _notes.append("Validate stencil buffer format/operations on target GLES2 devices.")
    if _texture_objects or _sampler_states or _sample_methods:
        _notes.append("Uses HLSL Texture/SamplerState object syntax; validate GLES2 cross-compilation or convert to sampler2D/tex2D.")
    if _max_target is None:
        _notes.append("No explicit target found; compiler default is not proof of GLES2 compatibility.")
    if not _materials:
        _notes.append("No direct material reference found; check Shader.Find/runtime assignment before classifying as unused.")
    _shader_gles2_rows.append([
        _path, _name_match.group(1) if _name_match else "", ";".join(_target_values),
        "" if _max_target is None else _max_target, ";".join(_requires),
        ";".join(_only_renderers), ";".join(_exclude_renderers),
        _instancing_variants, _instancing_macros, _arrays, _texture_objects, _sampler_states, _sample_methods,
        _derivatives, _scene_color, _stencil, _grabpass, len(_materials), ";".join(_materials[:40]), ";".join(_material_usage[:40]),
        ";".join(_flags), _status, " ".join(_notes)
    ])

write_csv("01-script-index.csv", ["script","bytes","types","methods_approx","unity_callbacks","reflection_calls","dispatch_coroutines","pool_calls","network_symbols","spatial_calls","animator_calls","save_load_symbols","component_lookups","serialization_attributes"], script_rows)
write_csv("02-script-call-sites.csv", ["script","category","symbol","line","context"], call_rows)
write_csv("03-animation-events.csv", ["clip","record_type","function_or_curve_summary","same_name_method_candidate"], anim_rows)
write_csv("04-controller-graph.csv", ["controller","record_type","node_or_reference","details"], controller_rows)
write_csv("05-prefab-components.csv", ["prefab","game_object_file_id","name","layer","active","mono_behaviours","parent_transform_file_id","transform_file_id","child_transform_file_ids"], prefab_rows)
write_csv("06-scene-hierarchy.csv", ["scene","game_object_file_id","name","layer","active","mono_behaviours","parent_transform_file_id","transform_file_id","child_transform_file_ids"], scene_rows)
write_csv("07-asset-guid-references.csv", ["source_asset","line","guid","resolved_asset","status"], asset_ref_rows)
write_csv("08-materials.csv", ["material","shader_guid","shader_asset","keywords","texture_asset_paths"], material_rows)
write_csv("09-shaders.csv", ["shader","shader_name","grabpass","sample_scene_color","opaque_texture","stencil","blend","zwrite","passes","multi_compile"], shader_rows)
write_csv("10-gles2-shader-compatibility.csv", [
    "shader","shader_name","target_pragmas","max_target","require_pragmas",
    "only_renderers","exclude_renderers","instancing_variant_count","instancing_macro_count",
    "texture_array_feature_count","texture_object_count","sampler_state_count","sample_method_count",
    "derivative_or_lod_count","opaque_scene_color_count","stencil_count","grabpass_count",
    "material_count","material_paths","material_usage_assets",
    "flags","static_status","notes"
], _shader_gles2_rows)

write_csv("11-unresolved-script-guid-references.csv", ["asset","component_file_id","game_object_file_id","script_guid","status"], unresolved_script_guid_rows)

# Verify exact DebugUI component IDs before and after migration. Replacement GUIDs
# are shared by ordinary uGUI components, so GUID-only matching overcounts targets.
debugui_map = json.loads(read(ROOT / "Tools" / "debugui-script-guid-map.json"))
debugui_inventory = json.loads(read(ROOT / "Tools" / "debugui-script-remap-inventory.json"))
if debugui_inventory.get("schema_version") != 1:
    raise SystemExit("Unsupported DebugUI component inventory schema")
debugui_expected_targets = {
    (item["asset"], str(item["component_file_id"])): item
    for item in debugui_inventory["components"]
}
if len(debugui_expected_targets) != len(debugui_inventory["components"]):
    raise SystemExit("DebugUI component inventory contains duplicate asset/component IDs")
debugui_remap_rows = []
debugui_observed_counts = Counter()
for p in files:
    if p.suffix.lower() not in {".prefab", ".unity"}:
        continue
    source = read(p)
    for block in re.split(r"(?m)(?=^--- !u!)", source):
        if not block.startswith("--- !u!114"):
            continue
        component_file_id = re.search(r"^--- !u!114 &(-?\d+)", block).group(1)
        expected = debugui_expected_targets.get((rel(p), component_file_id))
        if not expected:
            continue
        game_object_file_id = re.search(r"m_GameObject:\s*\{fileID:\s*(-?\d+)\}", block)
        game_object_file_id = game_object_file_id.group(1) if game_object_file_id else ""
        script_match = re.search(r"m_Script:\s*\{fileID:\s*(-?\d+),\s*guid:\s*([0-9a-fA-F]{32})", block)
        script_file_id = script_match.group(1) if script_match else ""
        script_guid = script_match.group(2).lower() if script_match else ""
        synthetic_file_id = expected["synthetic_script_file_id"]
        synthetic_guid = expected["synthetic_guid"]
        if script_file_id == synthetic_file_id and script_guid == synthetic_guid:
            status = "ready-to-remap"
            debugui_observed_counts[(synthetic_guid, synthetic_file_id)] += 1
        elif script_file_id == str(debugui_map["replacement_file_id"]) and script_guid == expected["replacement_guid"]:
            status = "already-mapped"
            debugui_observed_counts[(synthetic_guid, synthetic_file_id)] += 1
        else:
            status = "missing-or-unexpected-script-reference"
        debugui_remap_rows.append([
            rel(p), component_file_id, game_object_file_id, synthetic_guid,
            synthetic_file_id, expected["replacement_class"],
            debugui_map["replacement_file_id"], expected["replacement_guid"], status
        ])
debugui_expected_count = sum(
    item["count"]
    for guid_map in debugui_map["synthetic_guids"].values()
    for item in guid_map["components"].values()
)
debugui_count_mismatches = []
for synthetic_guid, guid_map in debugui_map["synthetic_guids"].items():
    for synthetic_file_id, item in guid_map["components"].items():
        observed = debugui_observed_counts[(synthetic_guid, synthetic_file_id)]
        if observed != item["count"]:
            debugui_count_mismatches.append("%s/%s expected=%s observed=%s" % (
                synthetic_guid, synthetic_file_id, item["count"], observed
            ))
debugui_unmapped_count = sum(
    1 for row in debugui_remap_rows if row[-1] not in {"ready-to-remap", "already-mapped"}
)
write_csv("27-debugui-script-remap.csv", [
    "asset","component_file_id","game_object_file_id","synthetic_guid",
    "synthetic_script_file_id","replacement_class","replacement_script_file_id",
    "replacement_guid","status"
], debugui_remap_rows)
if debugui_unmapped_count or len(debugui_remap_rows) != debugui_expected_count or debugui_count_mismatches:
    raise SystemExit("DebugUI remap map incomplete: rows=%s expected=%s unmapped=%s mismatches=%s" % (
        len(debugui_remap_rows), debugui_expected_count, debugui_unmapped_count, debugui_count_mismatches
    ))

write_csv("13-component-inventory.csv", ["asset","game_object_file_id","game_object_name","component_file_id","class_id","component_type","script_path","script_guid"], component_rows)
write_csv("14-animation-event-method-candidates.csv", ["clip","event_method","candidate_script_paths"], anim_candidates)
write_csv("15-unityevent-target-resolution.csv", ["asset","line","method","target_file_id","target_guid","target_script","target_game_object","target_component_type","status"], unity_event_rows)
write_csv("12-duplicate-guids.csv", ["guid","first_asset","duplicate_asset"], duplicate_guids)
unresolved_refs = [r for r in asset_ref_rows if r[4] == "not-in-Assets-package-or-missing"]
summary = [
    "# PvZ static full-project audit", "",
    "Read-only Python audit; no Unity Editor or project assets modified.", "",
    "## Inventory",
]
for ext, label in [(".cs","C# scripts"),(".anim","Animation clips"),(".controller","Animator controllers"),
                   (".prefab","Prefabs"),(".unity","Scenes"),(".mat","Materials"),(".shader","Shader files"),(".meta","Meta files")]:
    summary.append("- %s: %s" % (label, by_ext[ext]))
summary += [
    "- C# source files indexed: %s" % len(cs_files),
    "- Script call-site records: %s" % len(call_rows),
    "- AnimationEvent count: %s" % anim_event_total,
    "- AnimationEvent names without same-name method candidate: %s" % len(anim_unresolved),
    "- Prefab GameObjects mapped: %s" % len(prefab_rows),
    "- Scene GameObjects mapped: %s" % len(scene_rows),
    "- Scene root GameObjects: %s" % sum(1 for r in scene_rows if r[6] in {"", "0"}),
    "- Serialized GUID references: %s" % len(asset_ref_rows),
    "- Non-built-in GUID references not resolved within Assets: %s" % len(unresolved_refs),
    "- Unique non-built-in unresolved GUIDs: %s" % len(set(r[2] for r in unresolved_refs)),
    "- UnityEvent persistent-call candidates: %s" % len(unity_event_rows),
    "- UnityEvent methods not found on resolved target scripts: %s" % sum(1 for r in unity_event_rows if r[-1] == "method-not-found-in-target-script"),
    "- MonoBehaviour script GUIDs not resolved within Assets (may be package scripts): %s" % len(unresolved_script_guid_rows),
    "- Component records mapped: %s" % len(component_rows),
    "- Animator states with empty motion references: %s" % sum(1 for r in controller_rows if r[1] == "empty-motion-state"),
    "- Duplicate GUIDs: %s" % len(duplicate_guids), "",
    "## Interpretation limits",
    "- Regex counts are static candidates, not a C# compiler or semantic call graph.",
    "- AnimationEvent same-name matches do not prove receiver type, overload, inheritance, or runtime reachability.",
    "- Empty Animator state motions may be intentional placeholders/default idle states; inspect transitions and runtime use before changing them.",
    "- UnityEvent target/method pairs are heuristic; inspect target component, argument mode and overload.",
    "- Unresolved GUIDs can refer to packages or Unity built-ins; do not delete/replace based on this list alone.",
    "- Prefab/scene YAML parsing does not resolve nested prefab inheritance or runtime-instantiated objects.",
    "- This report does not validate rendering, physics, networking, save compatibility, or platform builds.",
    "", "## AnimationEvents without a same-name method candidate"
]
for row in anim_unresolved[:150]:
    summary.append("- %s -> %s: %s" % (row[0], row[1], row[2]))
(OUT / "00-summary.md").write_text("\n".join(summary) + "\n", encoding="utf-8")
print("\n".join(summary[:30]))
print("Reports written to AuditReports; C#=%s; prefab GameObjects=%s; scene GameObjects=%s" % (len(cs_files), len(prefab_rows), len(scene_rows)))


# Per-script responsibility matrix. This is a routing aid for human review, not
# an inferred semantic dependency graph or proof that a symbol is unused.
from collections import Counter as _Counter
_call_counts_by_script = defaultdict(_Counter)
for _row in call_rows:
    _call_counts_by_script[_row[0]][_row[1]] += 1

def _responsibility_area(_path):
    _p = _path.replace("Assets/Scripts/", "")
    if _path.startswith("Assets/Editor/"):
        return ("Editor tooling", "Keep editor-only; do not include in runtime assemblies.")
    if _p == "00_Core/IGlobalLightContext.cs":
        return ("Core contracts", "Expose global-light presentation operations through a narrow runtime capability contract.")
    if _p == "00_Core/GlobalLightContextRegistry.cs":
        return ("Core scene registries", "Resolve the scene-owned global-light provider through identity-safe registration and teardown.")
    if _p == "03_Multiplayer/PlayerManager.Resources.cs":
        return ("Multiplayer / PlayerManager resource facade partial", "Keep legacy public resource/wallet APIs, team resource routing and SeedBank context bindings on the original PlayerManager; delegate storage/clamping to PlayerResourceLedger and preserve HUD/statistics/network side effects.")
    if _p == "03_Multiplayer/OnlineSeedBank.AuthoritativeCards.cs":
        return ("Multiplayer / OnlineSeedBank authoritative card partial", "Keep host-side remote card identity/type/selection/cooldown validation and cooldown updates on the original OnlineSeedBank component; preserve local-to-online slot mapping and card state.")
    if _p == "03_Multiplayer/OnlineSeedBank.CardSelection.cs":
        return ("Multiplayer / OnlineSeedBank card selection partial", "Keep card slot construction/destruction and local/remote selection mutations on the original OnlineSeedBank component; preserve local-to-online slot IDs, source-card selected state, owner animation target and view adapter parenting.")
    if _p == "03_Multiplayer/BattlePlayerList.CardAuthority.cs":
        return ("Multiplayer / BattlePlayerList card authority partial", "Keep card selection, preview permission, remote SeedBank card validation/cancellation and cooldown updates on the original BattlePlayerList component; preserve host-only message origination and team/owner checks.")
    if _p in {"00_Core/AchievementCatalog.cs", "00_Core/AchievementProgressService.cs"}:
        return ("Core services", "Keep achievement ordering, localized copy and persisted progression rules independent from Unity presentation.")
    if _p == "00_Core/PlantCatalog.cs":
        return ("Core/plant catalog", "Own plant type eligibility, random-pool exclusions, GameConf prefab mappings and display names while PlantManager retains pooling and level lifecycle.")
    if _p == "00_Core/ZombieCatalog.cs":
        return ("Core/zombie catalog", "Own zombie weights, names, prefab/component mappings and eligibility pools while ZombieManager retains spawning, pooling and runtime lifecycle.")
    if _p == "00_Core/ZombieManager.SpatialQueries.cs":
        return ("Core/zombie spatial-query facade", "Keep the legacy public ZombieManager query overloads together while delegating all predicates and distance calculations to ZombieSpatialQueryService.")
    if _p == "00_Core/ZombieManager.Spawning.cs":
        return ("Core/zombie spawning orchestration", "Keep legacy spawn entry points, animation callbacks, pooled creation and network handoff on the same ZombieManager while leaving variant construction in ZombieFactory.")
    if _p == "00_Core/ZombieManager.Lifecycle.cs":
        return ("Core/zombie lifecycle and death events", "Keep level reset, game-over pause, death settlement and event callbacks on the same ZombieManager while preserving registry ownership and public lifecycle signatures.")
    if _p == "05_UI/SetPanel.DisplaySettings.cs":
        return ("UI/display settings partial", "Keep fullscreen, monitor resolution, mobile render-scale, frame-rate, VSync and maximum-performance callbacks on the original SetPanel controller while delegating policy to existing catalogs/services.")
    if _p == "05_UI/SetPanel.MoreOptions.cs":
        return ("UI/more-options partial", "Keep the more-options navigation and gameplay-option callbacks on the original SetPanel controller while preserving GlobalLight, SeedBank, PlayerManager and SkyManager ownership.")
    if _p == "05_UI/SeedBank.Selection.cs":
        return ("UI/SeedBank selection and inventory partial", "Keep card selection, remote selection, persistence and slot-allocation facades on the original SeedBank component while delegating policy to existing pure services.")
    if _p == "05_UI/SeedBank.Placement.cs":
        return ("UI/SeedBank placement facade partial", "Keep plant/zombie placement, column placement and replacement compatibility methods on the original SeedBank component while delegating transactions to placement services.")
    if _p == "05_UI/SeedBank.DropCards.cs":
        return ("UI/SeedBank drop-card lifecycle and spawn partial", "Keep drop/sky/conveyor card creation, replication receiver and lifecycle callbacks on the original SeedBank component while delegating wire payloads and registry fan-out to existing services.")
    if _p == "05_UI/SeedBank.Presentation.cs":
        return ("UI/SeedBank presentation and movement partial", "Keep animation registry, resource-counter and bank/movement presentation callbacks on the original SeedBank component while delegating display state to existing presentation adapters.")
    if _p == "05_UI/PlantCard.Selection.cs":
        return ("UI/PlantCard selection partial", "Keep selected-card assignment, imitater resolution, selection clearing and place-selection toggles on the original PlantCard component; preserve SeedBank context and host/client selection messages.")
    if _p == "05_UI/PlantCard.Cooldown.cs":
        return ("UI/PlantCard cooldown partial", "Keep per-card cooldown coroutine, rest-time acceleration, resource-state transitions and cooldown reset on the original PlantCard component; preserve the cooldown-card interface.")
    if _p == "05_UI/PlantCard.Placement.cs":
        return ("UI/PlantCard placement partial", "Keep plant/zombie preview placement, cancellation, grid cleanup and host/client placement callbacks on the original PlantCard component; preserve existing placement service and SeedBank context contracts.")
    if _p == "05_UI/PlantCard.Initialization.cs":
        return ("UI/PlantCard initialization partial", "Keep card-slot setup, plant/zombie preview instantiation, sky/belt/drop initialization and level-start registration on the original PlantCard component.")
    if _p == "05_UI/PlantCard.Presentation.cs":
        return ("UI/PlantCard spawn presentation partial", "Keep sky descent, drop-card expiry/fade and jump coroutines on the original PlantCard component; preserve initialization handoffs and timing.")
    if _p == "05_UI/PlantCard.Network.cs":
        return ("UI/PlantCard network and drop lifecycle partial", "Keep drop-card synchronization, network preview messages and destruction callbacks on the original PlantCard component; preserve SynItem codes, authority checks and LAN/Relay callsites.")
    if _p == "00_Core/CameraScrollPolicy.cs":
        return ("Core / camera scroll input policy", "Own pure mouse-wheel/mobile single-touch delta interpretation and target clamping; keep Unity InputCompat acquisition and camera motion in CameraControl.")
    if _p == "00_Core/AudioService.cs":
        return ("Core audio playback service", "Own BGM source playback, fade coroutine and pause/resume transitions behind AudioManager's existing public facade; do not change serialized AudioManager fields or audio clip lookup.")
    if _p == "00_Core/AudioManager.Weather.cs":
        return ("Core/global services / AudioManager weather partial", "Keep weather/wind playback and both cross-fade coroutines on the original AudioManager MonoBehaviour partial; preserve ISkyWeatherAudioCommands signatures, AudioSource alternation, optional single-source fallback and coroutine cancellation.")
    if _p == "00_Core/AudioManager.Effects.cs":
        return ("Core/global services / AudioManager effects partial", "Keep pooled effect-audio playback, per-clip concurrency limits, effect teardown and map-reset callbacks on the original AudioManager MonoBehaviour partial; preserve pool ownership and camera/map visibility checks.")
    if _p == "00_Core/AudioManager.Music.cs":
        return ("Core/global services / AudioManager music partial", "Keep the public BGM facade, AudioClipCatalog lookup and volume routing on the original AudioManager MonoBehaviour partial; preserve AudioService delegation, pause/resume and persisted volume normalization.")
    if _p == "01_Gameplay/World/MapManager.SpatialQueries.cs":
        return ("Gameplay world / MapManager spatial-query facade partial", "Keep the existing MapManager public query facade signatures on the original MonoBehaviour partial; preserve map order, strict map bounds, overload selection, null sentinels and delegation to the specialized map/grid/plant/selection services.")
    if _p == "01_Gameplay/World/MapManager.ZombieSpawning.cs":
        return ("Gameplay world / MapManager zombie-spawning partial", "Keep grave/water zombie spawn orchestration on the original MapManager MonoBehaviour partial; preserve dependency guards, lazy spawn-request order, RNG interleaving and ZombieManager.OutGround ownership.")
    if _p == "03_Multiplayer/OnlineNetcode/OnlineNetworkServer.Discovery.cs":
        return ("Multiplayer / OnlineNetworkServer UDP discovery partial", "Keep the existing UDP LAN discovery socket/thread lifecycle, request/response envelope, JSON escaping and shutdown behavior on the original OnlineNetworkServer NetworkBehaviour partial.")
    if _p == "03_Multiplayer/OnlineNetcode/OnlineNetworkServer.OutboundMessages.cs":
        return ("Multiplayer / OnlineNetworkServer outbound message partial", "Keep the existing 43 public server-to-client message facades on the original OnlineNetworkServer NetworkBehaviour; preserve message IDs, DTO payloads, client targeting, host loopback and reconnect-token delivery.")
    if _p == "03_Multiplayer/OnlineNetcode/OnlineNetworkServer.GameplayMessages.cs":
        return ("Multiplayer / OnlineNetworkServer gameplay message partial", "Keep the 8 remaining gameplay/chat handlers on the original OnlineNetworkServer NetworkBehaviour; preserve message dispatch, tool validation, PvP transforms, card selection and chat routing.")
    if _p == "03_Multiplayer/OnlineNetcode/OnlineNetworkServer.AuthoritativePlacement.cs":
        return ("Multiplayer / OnlineNetworkServer authoritative placement partial", "Keep the authoritative plant/zombie placement handlers and map-grid resolver on the original OnlineNetworkServer component; delegate transactions to the existing PlantPlacementService/ZombiePlacementService through the narrow IOnlinePlacementContext.")
    if _p == "03_Multiplayer/OnlineNetcode/OnlineNetworkClient.GameplayMessages.cs":
        return ("Multiplayer / OnlineNetworkClient gameplay message partial", "Keep the eight server-message gameplay receivers on the original OnlineNetworkClient MonoBehaviour; preserve message categories, DTO decoding, validation order, SeedBank context operations, PvP transforms and public SynItem API.")
    if _p == "03_Multiplayer/OnlineNetcode/OnlineNetworkClient.OutboundMessages.cs":
        return ("Multiplayer / OnlineNetworkClient outbound message partial", "Keep the fifteen public client-to-server message facades on the original OnlineNetworkClient MonoBehaviour; preserve every numeric category/subtype, DTO payload, public signature and SendMsg host loopback path.")
    if _p == "03_Multiplayer/OnlineNetcode/OnlineNetworkClient.ConnectionLifecycle.cs":
        return ("Multiplayer / OnlineNetworkClient connection lifecycle partial", "Keep join, Relay allocation, handshake, timeout, disconnect and reconnect lifecycle methods on the original OnlineNetworkClient MonoBehaviour; preserve public API, protocol/token behavior, callback order, UDP transport and cancellation generations.")
    if _p == "03_Multiplayer/OnlineNetcode/OnlineNetworkClient.ConnectionMessages.cs":
        return ("Multiplayer / OnlineNetworkClient connection response partial", "Keep type-0 connection response handling and deferred online player-list delivery on the original OnlineNetworkClient MonoBehaviour; preserve reconnect token handling, both player-list updates and pending-state cleanup.")
    if _p == "03_Multiplayer/OnlineNetcode/OnlineNetworkClient.MessageDispatch.cs":
        return ("Multiplayer / OnlineNetworkClient message dispatch partial", "Keep the central server-message type dispatcher and malformed-message exception boundary on the original OnlineNetworkClient MonoBehaviour; preserve category order and routing to connection, gameplay, spawn, world and command handlers.")
    if _p == "03_Multiplayer/OnlineNetcode/OnlineNetworkClient.Transport.cs":
        return ("Multiplayer / OnlineNetworkClient transport partial", "Keep named-message registration, NGO connection callbacks, direct UDP configuration and client SendMsg host loopback on the original OnlineNetworkClient MonoBehaviour; preserve server-origin and packet-size receive guards.")
    if _p == "00_Core/IOnlinePlacementContext.cs":
        return ("Core / online placement context", "Expose only plant/zombie cost/order and card-column operations needed by authoritative placement; keep the broad SeedBank network/UI context out of the server placement boundary.")
    if _p == "03_Multiplayer/OnlineNetcode/OnlineNetworkServer.Ingress.cs":
        return ("Multiplayer / OnlineNetworkServer ingress partial", "Keep client message dispatch, per-client rate limiting, connection-message handling and player authentication on the original OnlineNetworkServer NetworkBehaviour; preserve all guards, ordering and wire compatibility.")
    if _p == "03_Multiplayer/OnlineNetcode/NetworkMessageRateService.cs":
        return ("Multiplayer / network message rate-limit service", "Own independent per-client fixed-window state for connection, gameplay, chat, tool and item message channels; preserve exact thresholds, unscaled-time boundary/rollback semantics and disconnect/reset cleanup.")
    if _p == "03_Multiplayer/OnlineNetcode/PlayerAuthenticator.cs":
        return ("Multiplayer / player authentication service", "Own pure fresh-join/reconnect validation for protocol version, identity uniqueness, token validity, password, capacity, game state, save availability and command policy; keep network failure delivery in OnlineNetworkServer.")
    if _p == "03_Multiplayer/OnlineNetcode/ClientMessageRouter.cs":
        return ("Multiplayer / client message router", "Resolve the stable five-category server wire byte to a typed client route; keep Unity handlers and malformed-message exception handling in OnlineNetworkClient.")
    if _p == "03_Multiplayer/OnlineNetcode/ServerMessageRouter.cs":
        return ("Multiplayer / server message router", "Route connection, gameplay and chat envelopes to the original OnlineNetworkServer handlers; preserve numeric message categories, authenticated-player binding, guard order and malformed-payload boundaries.")
    if _p == "03_Multiplayer/OnlineNetcode/ReconnectService.cs":
        return ("Multiplayer / reconnect service", "Own player-facing reconnect credential orchestration over ReconnectCredentialStore; preserve protocol binding, realtime expiry, single-use rotation and server disconnect/reset cleanup.")
    if _p == "Editor/OnlineNetworkServerGameplayMessagesPartialMigration.cs":
        return ("Editor tooling", "Keep editor-only; validate the 8 remaining gameplay/chat handlers remain on the original compiled OnlineNetworkServer component with the same static/instance signatures.")
    if _p == "Editor/OnlineNetworkServerAuthoritativePlacementPartialMigration.cs":
        return ("Editor tooling", "Keep editor-only; validate the compiled authoritative plant/zombie handlers, existing placement-service delegation and narrow context binding without scene mutation.")
    if _p == "Editor/OnlineNetworkClientGameplayMessagesPartialMigration.cs":
        return ("Editor tooling", "Keep editor-only; validate all eight extracted client gameplay/message handler signatures, the original receive dispatcher, DTO validation and SeedBank context operations without scene mutation.")
    if _p == "Editor/OnlineNetworkClientOutboundMessagesPartialMigration.cs":
        return ("Editor tooling", "Keep editor-only; validate all fifteen compiled public client outbound APIs and the unchanged SendMsg/host-loopback facade without scene mutation.")
    if _p == "Editor/OnlineNetworkClientConnectionLifecyclePartialMigration.cs":
        return ("Editor tooling", "Keep editor-only; validate the nineteen compiled client join/reconnect/timeout methods, public return types, handshake and callback lifecycle without scene mutation.")
    if _p == "Editor/OnlineNetworkClientConnectionMessagesPartialMigration.cs":
        return ("Editor tooling", "Keep editor-only; validate the three compiled connection response/player-list handlers, type-0 dispatch and deferred dual-list delivery without scene mutation.")
    if _p == "Editor/OnlineNetworkClientTransportPartialMigration.cs":
        return ("Editor tooling", "Keep editor-only; validate the six compiled client transport methods, direct UDP, callback symmetry, packet guards and local-host loopback without scene mutation.")
    if _p == "Editor/OnlineNetworkClientGameplayMessagesPartialMigration.cs":
        return ("Editor tooling", "Keep editor-only; validate the eight compiled gameplay receivers and the separate central message-dispatch partial, DTO validation and SeedBank context operations without scene mutation.")
    if _p == "Editor/OnlineNetworkServerIngressPartialMigration.cs":
        return ("Editor tooling", "Keep editor-only; validate the four ingress, rate-limit and authentication methods remain private compiled instance methods on the original OnlineNetworkServer component.")
    if _p == "Editor/NetworkMessageRateServiceMigration.cs":
        return ("Editor tooling", "Keep editor-only; validate the rate-limit service composition, five channel thresholds, fixed-window boundaries and cleanup behavior without mutating scenes.")
    if _p == "Editor/PlayerAuthenticatorMigration.cs":
        return ("Editor tooling", "Keep editor-only; validate the compiled PlayerAuthenticator service and execute fresh-join/reconnect policy cases without scene mutation.")
    if _p == "Editor/EmptyAnimatorDefaultStateMigration.cs":
        return ("Editor tooling", "Keep editor-only; verify six authored empty default New State nodes have outgoing transitions and retain their other animation motions.")
    if _p == "Editor/CameraScrollPolicyMigration.cs":
        return ("Editor tooling", "Keep editor-only; validate desktop/mobile scroll policy, drag lifecycle, touch scale and target clamps without scene mutation.")
    if _p == "Editor/ClientMessageRouterMigration.cs":
        return ("Editor tooling", "Keep editor-only; exhaustively validate all 256 category bytes and the five compiled client handler routes without scene mutation.")
    if _p == "Editor/ServerMessageRouterMigration.cs":
        return ("Editor tooling", "Keep editor-only; validate message-category routing, authenticated-player binding, fail-closed unknown routes and ingress guard ordering without scene mutation.")
    if _p == "Editor/ReconnectServiceMigration.cs":
        return ("Editor tooling", "Keep editor-only; validate ReconnectService composition, player protocol binding, expiry, token rotation and cleanup without scene mutation.")
    if _p == "Editor/OnlineNetworkServerOutboundMessagesPartialMigration.cs":
        return ("Editor tooling", "Keep editor-only; validate the 43 outbound message methods remain on the original compiled OnlineNetworkServer component and preserve their public API contract.")
    if _p == "03_Multiplayer/BattlePlayerList.Presentation.cs":
        return ("Multiplayer / BattlePlayerList presentation partial", "Keep map-sprite updates, plant/zombie previews, grid selection and shovel/hammer presentation on the original BattlePlayerList MonoBehaviour while preserving its serialized view references and input ownership.")
    if _p == "Editor/MapManagerZombieSpawningPartialMigration.cs":
        return ("Editor MapManager zombie-spawn partial validator", "Verify grave/water spawn facade signatures remain on the compiled original MapManager component and retain their query-service handoffs.")
    if _p == "00_Core/AudioSettingsAdapter.cs":
        return ("Core audio settings adapter", "Normalize persisted sound/BGM values and apply them to the currently active BGM, wind and weather sources while leaving serialized volume ownership on AudioManager.")
    if _p == "01_Gameplay/World/SkyManager.Weather.cs":
        return ("World/SkyManager weather partial", "Keep weather temperature, rain/snow/hail transitions, weather payload synchronization and presentation/audio port calls on the original SkyManager component; preserve weather policy and provider interfaces.")
    if _p == "01_Gameplay/World/SkyManager.Time.cs":
        return ("World/SkyManager time partial", "Keep level clock coroutines, host time synchronization and day/night policy delegation on the original SkyManager component; preserve Time/TimeCoroutine ownership and TimeCmd payloads.")
    if _p == "01_Gameplay/World/SkyManager.Wind.cs":
        return ("World/SkyManager wind and lightning partial", "Keep wind direction/scale, host WeatherChange synchronization, wind audio and lightning presentation on the original SkyManager component; preserve host/client authority and timing.")
    if _p == "05_UI/CreatePanel.Navigation.cs":
        return ("UI/CreatePanel navigation partial", "Keep page navigation and battle/custom-mode panel transitions on the original CreatePanel MonoBehaviour; preserve all public UnityEvent callback names and page-state ordering.")
    if _p == "05_UI/CreatePanel.WorldSettings.cs":
        return ("UI/CreatePanel world settings partial", "Keep custom-mode cheats, level time, weather and wind controls on the original CreatePanel component; preserve SeedBank command-context usage and WeatherChange/TimeCmd semantics.")
    if _p == "05_UI/CreatePanel.GridEditing.cs":
        return ("UI/CreatePanel grid editing partial", "Keep selector drag lifecycle, card selection, plant/zombie placement and grid editing on the original CreatePanel component; preserve placement validation and callback signatures.")
    if _p == "05_UI/CreatePanel.EntityEditing.cs":
        return ("UI/CreatePanel entity editing partial", "Keep entity health, status effects, speed and attack editing on the original CreatePanel component; preserve plant/zombie event callbacks and slider semantics.")
    if _p == "05_UI/CreatePanel.Persistence.cs":
        return ("UI/CreatePanel persistence partial", "Keep custom-map save/close, tile, house and fence editing callbacks on the original CreatePanel component; preserve serialized view adapter and save behavior.")
    if _p == "00_Core/UIManager.PresentationResolution.cs":
        return ("Core/UIManager presentation provider resolution partial", "Keep all 13 hierarchy-provider discovery methods on the original UIManager MonoBehaviour; preserve inactive-child lookup, exact-one diagnostics, cached interface owners and Awake ordering.")
    if _p == "00_Core/PvPTeamRules.cs":
        return ("Core / PvP team rules", "Keep seed-bank mode mapping, two-player team membership and team-capacity/move rules as a pure service; keep Unity/network/spectator side effects in PvPSelector.")
    if _p == "00_Core/CardDistributionService.cs":
        return ("Core/card distribution", "Own deterministic normal/PvP per-player card-count allocation while LVManager retains profile lookup, multiplayer authority and seed-bank updates.")
    if _p == "01_Gameplay/World/MapCatalog.cs":
        return ("World/map catalog", "Own map series/type labels and GameConf prefab associations while MapManager retains map creation, spatial queries and lifecycle.")
    if _p == "01_Gameplay/World/MapSpatialQueryService.cs":
        return ("World/map spatial queries", "Own map containment, strict bounds, index and nearest-map calculations while MapManager retains public facades and scene lifecycle.")
    if _p == "01_Gameplay/World/GridSpatialQueryService.cs":
        return ("World/grid spatial queries", "Own nearest-grid, line, coordinate, column and line-height queries while MapManager retains map lookup and scene orchestration.")
    if _p == "01_Gameplay/World/PlantSpatialQueryService.cs":
        return ("World/plant spatial queries", "Own eligible-plant, directional target and radius/line queries while MapManager resolves the active map and retains public facades.")
    if _p == "01_Gameplay/World/GridSelectionService.cs":
        return ("World/grid selection", "Own directional farthest-grid and random grid candidate selection while MapManager retains map resolution and public facades.")
    if _p == "01_Gameplay/World/ObstacleQueryService.cs":
        return ("World/obstacle queries", "Own ordered obstacle filtering by map and strict radius while MapManager retains obstacle registry lifecycle.")
    if _p == "00_Core/IAcvmentManagerView.cs":
        return ("Core contracts", "Keep the gameplay achievement manager independent from Unity presentation details.")
    if _p == "00_Core/AcvmentManagerPresentationAdapter.cs":
        return ("UI presentation", "Own achievement row instantiation, icon binding and completion-count display outside the gameplay controller.")
    if _p == "02_StartScene/StoreCatalog.cs":
        return ("Store/catalog domain", "Own the 18 store offer prices, descriptions, card-slot tiers and inventory ownership checks without Unity presentation or save mutation.")
    if _p == "02_StartScene/StorePurchaseService.cs":
        return ("Store/purchase domain", "Apply the selected special-item or plant grant after payment while keeping profile saves and transaction feedback in StoreGoods.")
    if _p == "01_Gameplay/World/LV.LevelMethodCatalog.cs":
        return ("World/level content", "Keep all built-in LV definitions statically reachable through the explicit 125-ID catalog; preserve custom fallback semantics.")
    if _p == "01_Gameplay/World/TimetableWeatherCatalog.cs":
        return ("World/weather presentation", "Own current-weather and forecast label/icon mapping separately from Timetable view dispatch and multiplayer synchronization.")
    if _p == "00_Core/DisplayResolutionOptionsCatalog.cs":
        return ("Core/display settings", "Own desktop/mobile resolution option construction, filtering, ordering, nearest-choice lookup and cycling without applying settings or touching UI.")
    if _p == "00_Core/FrameRateCatalog.cs":
        return ("Core/display settings", "Own the stable persisted FrameType-to-FPS presets and default normalization independently from SetPanel UI labels and application.")
    if _p == "03_Multiplayer/ChatCommandParser.cs":
        return ("Multiplayer/command parsing", "Own slash-command tokenization and stable command-kind resolution while ChatInput retains authorization, gameplay effects, networking and error presentation.")
    if _p == "00_Core/AudioClipCatalog.cs":
        return ("Core/audio catalog", "Own BGM and weather AudioClip selection from AudioConf while AudioManager retains AudioSource state, fades, cross-fades and playback.")
    if _p == "00_Core/PlantUnlockService.cs":
        return ("Core/profile inventory", "Own plant unlock eligibility, duplicate suppression and count updates while GameManager retains UI, profile persistence and achievement side effects.")
    if _p == "00_Core/PlantCatalog.cs":
        return ("Core/plant catalog", "Own plant type eligibility, random-pool exclusions, GameConf prefab mappings and display names while PlantManager retains pooling and level lifecycle.")
    if _p == "00_Core/ZombieCatalog.cs":
        return ("Core/zombie catalog", "Own zombie weights, names, prefab/component mappings and eligibility pools while ZombieManager retains spawning, pooling and runtime lifecycle.")
    if _p == "01_Gameplay/World/WaveTimingPolicy.cs":
        return ("World/wave timing", "Own the pure automatic next-wave timing formula while LVManager retains wave scheduling, coroutines, UI and network coordination.")
    if _p == "01_Gameplay/World/WaveWeightCalculator.cs":
        return ("World/wave weights", "Own non-big-wave weight validation and summation while LVManager retains level lifecycle, spawn scheduling and error presentation.")
    if _p == "01_Gameplay/World/WaveDurationCalculator.cs":
        return ("World/wave timing", "Own total planned level-duration arithmetic while LVManager retains state, map lookup, error logging and the public LvTotalTime property.")
    if _p.startswith("00_Core/"):
        return ("Core/global services", "Extract startup, persistence, settings, audio and registries behind compatibility facades.")
    if _p.startswith("01_Gameplay/Plants/"):
        return ("Plant gameplay", "Separate domain state, placement, status effects, presentation and network adapters.")
    if _p.startswith("01_Gameplay/Zombies/"):
        return ("Zombie gameplay", "Separate movement, combat, status effects, presentation and network adapters.")
    if _p.startswith("01_Gameplay/World/"):
        return ("World/level content", "Separate map/grid services, level data, weather and wave orchestration; preserve IDs.")
    if _p.startswith("01_Gameplay/CombatEffects/"):
        return ("Combat/effects", "Separate projectile rules, visual effects and pooled-object lifecycle.")
    if _p.startswith("02_StartScene/"):
        return ("Frontend/start scene", "Separate navigation, view binding, content loading and persistence calls.")
    if _p.startswith("03_Multiplayer/"):
        return ("Multiplayer", "Separate transport, DTO/protocol, authority validation, session and UI; preserve wire compatibility.")
    if _p.startswith("04_Save/"):
        return ("Persistence models", "Freeze serialized names/namespaces; introduce versioned migration before edits.")
    if _p.startswith("05_UI/"):
        return ("UI/presentation", "Separate views, presenters and navigation from gameplay rules and persistence.")
    if _p.startswith("06_Types/"):
        return ("Domain types/contracts", "Preserve enum numeric values and serialized names.")
    if _p.startswith("07_Framework/"):
        return ("Runtime framework", "Preserve asset formats, callbacks and dynamic loading contracts.")
    if _p.startswith(("08_Framework/", "09_Framework/", "99_Meta/")):
        return ("Build/framework metadata", "Keep build/editor dependencies isolated and preserve build pipeline contracts.")
    return ("Other/manual review", "Inspect runtime entry points and serialized references before moving or deleting.")

_responsibility_rows = []
for _r in script_rows:
    _path = _r[0]
    _area, _direction = _responsibility_area(_path)
    _counts = _call_counts_by_script[_path]
    _tags = []
    if int(_r[1]) > 40000: _tags.append("large-file")
    if _counts["network"]: _tags.append("network-contract")
    if _counts["pooling"]: _tags.append("pool-lifecycle")
    if _counts["spatial"]: _tags.append("grid-spatial")
    if _counts["save-load"]: _tags.append("persistence")
    if _counts["reflection"]: _tags.append("reflection-dynamic")
    if _counts["contract-string"]: _tags.append("string-contract")
    if _counts["unity-callback"]: _tags.append("Unity-callback")
    if _path == "Assets/Scripts/00_Core/IGlobalLightContext.cs": _tags.append("interface-contract")
    if _path == "Assets/Scripts/00_Core/GlobalLightContextRegistry.cs": _tags.append("scene-lifetime-registry")
    if _path == "Assets/Scripts/03_Multiplayer/PlayerManager.Resources.cs":
        _tags.extend(["player-resource-facade", "sun-moon-wallet", "pvp-team-pools", "seedbank-presentation", "partial-class"])
    if _path == "Assets/Scripts/03_Multiplayer/OnlineSeedBank.AuthoritativeCards.cs":
        _tags.extend(["online-card-authority", "remote-card-id-mapping", "plant-zombie-type-validation", "cooldown-guard", "partial-class"])
    if _path == "Assets/Scripts/03_Multiplayer/OnlineSeedBank.CardSelection.cs":
        _tags.extend(["online-card-selection", "slot-lifecycle", "remote-slot-mapping", "owner-show-animation", "partial-class"])
    if _path == "Assets/Scripts/03_Multiplayer/BattlePlayerList.CardAuthority.cs":
        _tags.extend(["battle-card-authority", "host-origin-selection", "remote-seedbank-guard", "team-preview-policy", "partial-class"])
    if _path == "Assets/Editor/PlayerManagerResourcesPartialMigration.cs":
        _tags.extend(["editor-only", "player-resource-facade", "compiled-signature-validation", "partial-class-validator"])
    if _path == "Assets/Editor/OnlineSeedBankCardAuthorityPartialMigration.cs":
        _tags.extend(["editor-only", "online-card-authority", "compiled-signature-validation", "partial-class-validator"])
    if _path == "Assets/Editor/OnlineSeedBankCardSelectionPartialMigration.cs":
        _tags.extend(["editor-only", "online-card-selection", "compiled-signature-validation", "partial-class-validator"])
    if _path == "Assets/Editor/PvPTeamRulesMigration.cs":
        _tags.extend(["editor-only", "pvp-team-rules", "pure-service-validation", "behavioral-characterization"])
    if _path == "Assets/Editor/BattlePlayerListCardAuthorityPartialMigration.cs":
        _tags.extend(["editor-only", "battle-card-authority", "compiled-signature-validation", "partial-class-validator"])
    if _path == "Assets/Scripts/01_Gameplay/World/LV.LevelMethodCatalog.cs":
        _tags.extend(["il2cpp-preservation", "level-id-compatibility", "legacy-fallback"])
    if _path == "Assets/Scripts/02_StartScene/StoreCatalog.cs":
        _tags.extend(["store-pricing", "inventory-ownership", "catalog-data"])
    if _path == "Assets/Scripts/02_StartScene/StorePurchaseService.cs":
        _tags.extend(["purchase-grant", "inventory-mutation", "store-transaction"])
    if _path == "Assets/Scripts/01_Gameplay/World/TimetableWeatherCatalog.cs":
        _tags.extend(["weather-presentation", "sprite-catalog", "forecast-mapping"])
    if _path == "Assets/Scripts/00_Core/DisplayResolutionOptionsCatalog.cs":
        _tags.extend(["display-resolution", "mobile-render-scale", "desktop-mode"])
    if _path == "Assets/Scripts/00_Core/FrameRateCatalog.cs":
        _tags.extend(["frame-rate-policy", "persisted-enum", "fps-default"])
    if _path == "Assets/Scripts/03_Multiplayer/ChatCommandParser.cs":
        _tags.extend(["command-parser", "multiplayer-compatibility", "argument-preservation"])
    if _path == "Assets/Scripts/00_Core/AudioClipCatalog.cs":
        _tags.extend(["audio-catalog", "weather-audio", "bgm-mapping"])
    if _path == "Assets/Scripts/00_Core/PlantUnlockService.cs":
        _tags.extend(["plant-unlock", "profile-inventory", "duplicate-suppression"])
    if _path == "Assets/Scripts/00_Core/PlantCatalog.cs":
        _tags.extend(["plant-catalog", "plant-prefab-map", "plant-type-eligibility"])
    if _path == "Assets/Scripts/00_Core/ZombieCatalog.cs":
        _tags.extend(["zombie-catalog", "zombie-prefab-map", "zombie-weight-map"])
    if _path == "Assets/Scripts/00_Core/ZombieManager.SpatialQueries.cs":
        _tags.extend(["zombie-spatial-query", "partial-class", "public-api-compatibility"])
    if _path == "Assets/Scripts/00_Core/ZombieManager.Spawning.cs":
        _tags.extend(["zombie-spawn", "partial-class", "factory-facade", "network-handoff"])
    if _path == "Assets/Scripts/00_Core/ZombieManager.Lifecycle.cs":
        _tags.extend(["zombie-lifecycle", "death-settlement", "partial-class", "public-api-compatibility"])
    if _path == "Assets/Scripts/05_UI/SetPanel.DisplaySettings.cs":
        _tags.extend(["display-settings", "frame-rate", "mobile-render-scale", "performance-mode", "partial-class"])
    if _path == "Assets/Scripts/05_UI/SetPanel.MoreOptions.cs":
        _tags.extend(["more-options", "gameplay-settings", "global-light-context", "seedbank-context", "partial-class"])
    if _path == "Assets/Scripts/05_UI/SeedBank.Selection.cs":
        _tags.extend(["seedbank-selection", "card-inventory", "card-persistence", "partial-class", "public-api-compatibility"])
    if _path == "Assets/Scripts/05_UI/SeedBank.Placement.cs":
        _tags.extend(["seedbank-placement", "plant-zombie-placement", "placement-transaction", "partial-class", "public-api-compatibility"])
    if _path == "Assets/Scripts/05_UI/SeedBank.DropCards.cs":
        _tags.extend(["seedbank-drop-cards", "card-spawning", "card-replication", "card-lifecycle", "partial-class", "public-api-compatibility"])
    if _path == "Assets/Scripts/05_UI/SeedBank.Presentation.cs":
        _tags.extend(["seedbank-presentation", "animation-registry", "resource-presentation", "bank-movement", "partial-class", "public-api-compatibility"])
    if _path == "Assets/Scripts/05_UI/PlantCard.Selection.cs":
        _tags.extend(["plant-card-selection", "imitater-selection", "seedbank-context", "selection-network-messages", "partial-class", "public-api-compatibility"])
    if _path == "Assets/Scripts/05_UI/PlantCard.Cooldown.cs":
        _tags.extend(["plant-card-cooldown", "cooldown-coroutine", "rest-time-acceleration", "resource-state", "partial-class", "public-api-compatibility"])
    if _path == "Assets/Scripts/05_UI/PlantCard.Placement.cs":
        _tags.extend(["plant-card-placement", "plant-zombie-preview", "placement-cancellation", "host-client-placement", "partial-class", "public-api-compatibility"])
    if _path == "Assets/Scripts/05_UI/PlantCard.Initialization.cs":
        _tags.extend(["plant-card-initialization", "card-slot-setup", "plant-zombie-preview", "level-start-registration", "partial-class", "public-api-compatibility"])
    if _path == "Assets/Scripts/05_UI/PlantCard.Presentation.cs":
        _tags.extend(["plant-card-presentation", "spawn-coroutines", "drop-card-expiry", "jump-animation", "partial-class", "public-api-compatibility"])
    if _path == "Assets/Scripts/05_UI/PlantCard.Network.cs":
        _tags.extend(["plant-card-network", "synitem-protocol", "drop-card-lifecycle", "preview-messages", "partial-class", "public-api-compatibility"])
    if _path == "Assets/Scripts/00_Core/CameraScrollPolicy.cs":
        _tags.extend(["camera-scroll-policy", "mouse-wheel", "mobile-touch-drag", "target-clamping", "pure-service"])
    if _path == "Assets/Scripts/00_Core/AudioService.cs":
        _tags.extend(["audio-playback", "bgm-fade", "audio-source", "service", "public-api-compatibility"])
    if _path == "Assets/Scripts/00_Core/AudioSettingsAdapter.cs":
        _tags.extend(["audio-settings", "volume-normalization", "active-source-routing", "adapter", "serialized-field-compatibility"])
    if _path == "Assets/Scripts/01_Gameplay/World/SkyManager.Weather.cs":
        _tags.extend(["sky-manager-weather", "weather-policy", "rain-snow-hail", "weather-network-payload", "partial-class", "interface-compatibility"])
    if _path == "Assets/Scripts/01_Gameplay/World/SkyManager.Time.cs":
        _tags.extend(["sky-manager-time", "time-callback", "timecmd-network-payload", "day-night-policy", "partial-class"])
    if _path == "Assets/Scripts/01_Gameplay/World/SkyManager.Wind.cs":
        _tags.extend(["sky-manager-wind", "wind-direction", "weatherchange-network-payload", "lightning-presentation", "partial-class"])
    if _path.startswith("Assets/Scripts/05_UI/CreatePanel."):
        _tags.extend(["create-panel", "ui-callbacks", "custom-map-editor", "partial-class", "public-api-compatibility"])
    if _path == "Assets/Scripts/00_Core/UIManager.PresentationResolution.cs":
        _tags.extend(["ui-manager", "presentation-provider-resolution", "interface-discovery", "partial-class", "awake-order"])
    if _path == "Assets/Scripts/00_Core/AudioManager.Weather.cs":
        _tags.extend(["weather-audio", "coroutine-lifecycle", "serialized-audio-sources", "partial-class"])
    if _path == "Assets/Scripts/00_Core/AudioManager.Effects.cs":
        _tags.extend(["effect-audio", "pool-lifecycle", "map-reset", "partial-class"])
    if _path == "Assets/Scripts/00_Core/AudioManager.Music.cs":
        _tags.extend(["bgm-facade", "audio-service-delegation", "volume-routing", "partial-class"])
    if _path == "Assets/Scripts/01_Gameplay/World/MapManager.SpatialQueries.cs":
        _tags.extend(["map-spatial-query", "grid-spatial-query", "plant-spatial-query", "partial-class", "compatibility-facade"])
    if _path == "Assets/Scripts/01_Gameplay/World/MapManager.ZombieSpawning.cs":
        _tags.extend(["zombie-spawn-orchestration", "map-spawn-query-service", "rng-order", "partial-class"])
    if _path == "Assets/Scripts/03_Multiplayer/OnlineNetcode/OnlineNetworkServer.Discovery.cs":
        _tags.extend(["lan-udp-discovery", "network-thread-lifecycle", "wire-compatibility", "partial-class"])
    if _path == "Assets/Scripts/03_Multiplayer/OnlineNetcode/OnlineNetworkServer.OutboundMessages.cs":
        _tags.extend(["server-outbound-messages", "wire-message-ids", "dto-payloads", "host-loopback", "partial-class", "public-api-compatibility"])
    if _path == "Assets/Scripts/03_Multiplayer/OnlineNetcode/OnlineNetworkServer.GameplayMessages.cs":
        _tags.extend(["server-gameplay-message-handlers", "finite-position-guards", "tool-validation", "chat-routing", "partial-class", "wire-compatibility"])
    if _path == "Assets/Scripts/03_Multiplayer/OnlineNetcode/OnlineNetworkServer.AuthoritativePlacement.cs":
        _tags.extend(["authoritative-placement-handlers", "plant-placement", "zombie-placement", "server-authority", "partial-class"])
    if _path == "Assets/Scripts/03_Multiplayer/OnlineNetcode/OnlineNetworkClient.GameplayMessages.cs":
        _tags.extend(["client-gameplay-message-handlers", "server-message-receivers", "dto-dispatch", "seedbank-context", "synitem-protocol", "partial-class"])
    if _path == "Assets/Scripts/03_Multiplayer/OnlineNetcode/OnlineNetworkClient.OutboundMessages.cs":
        _tags.extend(["client-outbound-messages", "client-to-server-api", "wire-compatibility", "dto-serialization", "partial-class"])
    if _path == "Assets/Scripts/03_Multiplayer/OnlineNetcode/OnlineNetworkClient.ConnectionLifecycle.cs":
        _tags.extend(["client-connection-lifecycle", "join-relay", "reconnect", "timeouts", "callback-lifecycle", "partial-class"])
    if _path == "Assets/Scripts/03_Multiplayer/OnlineNetcode/OnlineNetworkClient.ConnectionMessages.cs":
        _tags.extend(["client-connection-responses", "reconnect-handshake", "player-list-sync", "pending-state", "partial-class"])
    if _path == "Assets/Scripts/03_Multiplayer/OnlineNetcode/OnlineNetworkClient.MessageDispatch.cs":
        _tags.extend(["client-message-dispatch", "server-message-categories", "malformed-message-guard", "protocol-routing", "partial-class"])
    if _path == "Assets/Scripts/03_Multiplayer/OnlineNetcode/OnlineNetworkClient.Transport.cs":
        _tags.extend(["client-transport", "udp", "ngo-messaging", "callback-registration", "host-loopback", "partial-class"])
    if _path == "Assets/Scripts/00_Core/IOnlinePlacementContext.cs":
        _tags.extend(["online-placement-context", "plant-placement", "zombie-placement", "narrow-capability", "interface-contract"])
    if _path == "Assets/Scripts/03_Multiplayer/OnlineNetcode/OnlineNetworkServer.Ingress.cs":
        _tags.extend(["server-ingress", "message-dispatch", "per-client-rate-limit", "player-authentication", "partial-class", "network-compatibility"])
    if _path == "Assets/Scripts/03_Multiplayer/OnlineNetcode/NetworkMessageRateService.cs":
        _tags.extend(["network-rate-limit-service", "per-client-state", "fixed-window", "independent-channels", "disconnect-cleanup", "pure-service"])
    if _path == "Assets/Scripts/03_Multiplayer/OnlineNetcode/PlayerAuthenticator.cs":
        _tags.extend(["player-authentication", "auth-protocol-version", "identity-validation", "reconnect-token-gate", "fresh-join-policy", "pure-service"])
    if _path == "Assets/Scripts/03_Multiplayer/OnlineNetcode/ClientMessageRouter.cs":
        _tags.extend(["client-message-router", "wire-category-compatibility", "typed-route-resolution", "fail-closed-unknown-category", "pure-service"])
    if _path == "Assets/Scripts/03_Multiplayer/OnlineNetcode/ServerMessageRouter.cs":
        _tags.extend(["server-message-router", "connection-game-chat", "wire-category-compatibility", "authenticated-player-binding", "pure-service"])
    if _path == "Assets/Scripts/03_Multiplayer/OnlineNetcode/ReconnectService.cs":
        _tags.extend(["reconnect-service", "credential-store-orchestration", "player-protocol-binding", "token-rotation", "expiry-window", "pure-service"])
    if _path == "Assets/Editor/OnlineNetworkServerGameplayMessagesPartialMigration.cs":
        _tags.extend(["editor-only", "server-gameplay-message-handlers", "compiled-signature-validation", "partial-class-validator"])
    if _path == "Assets/Editor/OnlineNetworkServerAuthoritativePlacementPartialMigration.cs":
        _tags.extend(["editor-only", "authoritative-placement-handlers", "placement-service-delegation", "compiled-composition-validator"])
    if _path == "Assets/Editor/OnlineNetworkClientGameplayMessagesPartialMigration.cs":
        _tags.extend(["editor-only", "client-gameplay-message-handlers", "compiled-signature-validation", "partial-class-validator"])
    if _path == "Assets/Editor/OnlineNetworkClientOutboundMessagesPartialMigration.cs":
        _tags.extend(["editor-only", "client-outbound-messages", "public-api-signature-validation", "partial-class-validator"])
    if _path == "Assets/Editor/OnlineNetworkClientConnectionLifecyclePartialMigration.cs":
        _tags.extend(["editor-only", "client-connection-lifecycle", "compiled-signature-validation", "partial-class-validator"])
    if _path == "Assets/Editor/OnlineNetworkClientConnectionMessagesPartialMigration.cs":
        _tags.extend(["editor-only", "client-connection-responses", "compiled-signature-validation", "partial-class-validator"])
    if _path == "Assets/Editor/OnlineNetworkClientTransportPartialMigration.cs":
        _tags.extend(["editor-only", "client-transport", "udp-and-ngo-validation", "compiled-signature-validation", "partial-class-validator"])
    if _path == "Assets/Editor/OnlineNetworkClientGameplayMessagesPartialMigration.cs":
        _tags.extend(["editor-only", "client-gameplay-message-handlers", "message-dispatch-partial", "compiled-signature-validation", "partial-class-validator"])
    if _path == "Assets/Editor/OnlineNetworkServerIngressPartialMigration.cs":
        _tags.extend(["editor-only", "server-ingress", "compiled-api-compatibility", "partial-class-validator"])
    if _path == "Assets/Editor/NetworkMessageRateServiceMigration.cs":
        _tags.extend(["editor-only", "network-rate-limit-service", "runtime-behavior-validation", "compiled-composition-validator"])
    if _path == "Assets/Editor/PlayerAuthenticatorMigration.cs":
        _tags.extend(["editor-only", "player-authentication", "runtime-policy-validation", "compiled-composition-validator"])
    if _path == "Assets/Editor/EmptyAnimatorDefaultStateMigration.cs":
        _tags.extend(["editor-only", "animator-default-state-review", "intentional-empty-motion", "controller-transition-validation"])
    if _path == "Assets/Editor/CameraScrollPolicyMigration.cs":
        _tags.extend(["editor-only", "camera-scroll-policy", "input-behavior-validation", "runtime-policy-validation"])
    if _path == "Assets/Editor/ClientMessageRouterMigration.cs":
        _tags.extend(["editor-only", "client-message-router", "all-byte-values-tested", "compiled-route-validation"])
    if _path == "Assets/Editor/ServerMessageRouterMigration.cs":
        _tags.extend(["editor-only", "server-message-router", "runtime-routing-validation", "compiled-composition-validator"])
    if _path == "Assets/Editor/ReconnectServiceMigration.cs":
        _tags.extend(["editor-only", "reconnect-service", "runtime-credential-validation", "compiled-composition-validator"])
    if _path == "Assets/Editor/OnlineNetworkServerOutboundMessagesPartialMigration.cs":
        _tags.extend(["editor-only", "server-outbound-messages", "compiled-api-compatibility", "partial-class-validator"])
    if _path == "Assets/Scripts/03_Multiplayer/BattlePlayerList.Presentation.cs":
        _tags.extend(["battle-player-presentation", "plant-zombie-preview", "grid-selector", "shovel-animation", "partial-class"])
    if _path == "Assets/Editor/MapManagerZombieSpawningPartialMigration.cs":
        _tags.extend(["map-manager", "zombie-spawn-orchestration", "compiled-api-compatibility", "editor-validator"])
    if _path == "Assets/Scripts/00_Core/PvPTeamRules.cs":
        _tags.extend(["pvp-team-rules", "pure-service", "team-membership", "team-capacity", "seedbank-mode-mapping", "no-unity-dependency"])
    if _path == "Assets/Scripts/00_Core/CardDistributionService.cs":
        _tags.extend(["card-distribution", "pvp-team-allocation", "normal-remainder-split"])
    if _path == "Assets/Scripts/01_Gameplay/World/MapCatalog.cs":
        _tags.extend(["map-catalog", "map-prefab-map", "map-display-labels"])
    if _path == "Assets/Scripts/01_Gameplay/World/MapSpatialQueryService.cs":
        _tags.extend(["map-spatial-query", "map-bounds", "nearest-map"])
    if _path == "Assets/Scripts/01_Gameplay/World/GridSpatialQueryService.cs":
        _tags.extend(["grid-spatial-query", "nearest-grid", "grid-column"])
    if _path == "Assets/Scripts/01_Gameplay/World/PlantSpatialQueryService.cs":
        _tags.extend(["plant-spatial-query", "plant-target", "plant-radius"])
    if _path == "Assets/Scripts/01_Gameplay/World/GridSelectionService.cs":
        _tags.extend(["grid-selection", "random-grid", "farthest-grid"])
    if _path == "Assets/Scripts/01_Gameplay/World/ObstacleQueryService.cs":
        _tags.extend(["obstacle-query", "obstacle-map-filter", "obstacle-radius"])
    if _path == "Assets/Scripts/01_Gameplay/World/WaveTimingPolicy.cs":
        _tags.extend(["wave-timing", "gameplay-policy", "clamped-formula"])
    if _path == "Assets/Scripts/01_Gameplay/World/WaveWeightCalculator.cs":
        _tags.extend(["wave-weight", "big-wave-exclusion", "spawn-policy"])
    if _path == "Assets/Scripts/01_Gameplay/World/WaveDurationCalculator.cs":
        _tags.extend(["wave-duration", "level-timing", "map-count-validation"])
    _responsibility_rows.append([
        _path, _area, _r[1], _r[2], _r[3], _r[4], _r[5], _r[6], _r[7],
        _r[8], _r[9], _r[10], _r[11], _r[12], _r[13],
        _counts["network"], _counts["pooling"], _counts["spatial"],
        _counts["animator"], _counts["save-load"], _counts["component-lookup"],
        _counts["contract-string"], ";".join(_tags), _direction
    ])
write_csv("16-script-responsibility-matrix.csv", [
    "script","area","source_bytes","types_approx","methods_approx","unity_callbacks",
    "reflection_calls","dispatch_coroutines","pool_calls","network_symbols","spatial_calls",
    "animator_calls","save_load_symbols","component_lookups","serialization_attributes",
    "network_call_sites","pool_call_sites","spatial_call_sites","animator_call_sites",
    "save_load_call_sites","component_lookup_call_sites","contract_string_call_sites",
    "risk_tags","refactor_direction"
], _responsibility_rows)

# The CI contract requires the responsibility matrix report listed in pvz-static-audit.yml.


# Detailed script, scene and prefab cross-reference maps.
# These outputs are evidence indexes for refactor planning, not a semantic C# compiler.
_known_types_by_name = defaultdict(list)
_source_by_path = {}
_type_declarations_by_name = defaultdict(list)
_type_declaration_re = re.compile(
    r"\b(?P<modifiers>(?:(?:public|internal|private|protected|static|abstract|sealed|partial|new)\s+)*)"
    r"(?P<kind>class|struct|interface|enum)\s+(?P<name>\w+)"
)
for _p in cs_files:
    _src = read(_p)
    _source_by_path[rel(_p)] = _src
    for _match in _type_declaration_re.finditer(_src):
        _type_declarations_by_name[_match.group("name")].append((
            rel(_p), "partial" in _match.group("modifiers").split()
        ))

# Partial declarations are one C# type, not independent dependency targets.
# Prefer its non-partial source file; if every declaration is partial, choose
# one stable representative instead of multiplying every incoming edge.
for _name, _declarations in _type_declarations_by_name.items():
    _primary = sorted(
        path for path, _ in _declarations
        if Path(path).stem == _name
    )
    if not _primary:
        _primary = sorted(path for path, is_partial in _declarations if not is_partial)
    if not _primary:
        _primary = [min(path for path, _ in _declarations)]
    _known_types_by_name[_name].extend(_primary)

def _line_at(_src, _pos):
    return _src.count("\n", 0, _pos) + 1

def _extract_braced_body(_src, _open):
    _depth, _i = 0, _open
    _state, _quote, _escape = "code", "", False
    while _i < len(_src):
        _ch = _src[_i]
        _next = _src[_i + 1] if _i + 1 < len(_src) else ""
        if _state == "line-comment":
            if _ch == "\n": _state = "code"
        elif _state == "block-comment":
            if _ch == "*" and _next == "/": _state = "code"; _i += 1
        elif _state == "string":
            if _escape: _escape = False
            elif _ch == "\\": _escape = True
            elif _ch == _quote: _state = "code"
        else:
            if _ch == "/" and _next == "/": _state = "line-comment"; _i += 1
            elif _ch == "/" and _next == "*": _state = "block-comment"; _i += 1
            elif _ch in ("'", '"'): _state = "string"; _quote = _ch
            elif _ch == "{": _depth += 1
            elif _ch == "}":
                _depth -= 1
                if _depth == 0: return _src[_open + 1:_i]
        _i += 1
    return _src[_open + 1:]

_method_map_rows = []
_edge_counts = Counter()
_edge_lines = defaultdict(list)
_type_usage_counts = Counter()
_method_decl_re = re.compile(
    r"(?m)^[ \t]*(public|private|protected|internal)\s+"
    r"((?:(?:static|virtual|override|async|new|sealed|abstract|extern|partial)\s+)*)"
    r"([\w.<>,\[\]?]+\s+)(\w+)\s*\(([^;{}]*)\)\s*(\{|=>)"
)
for _path, _src in _source_by_path.items():
    _decls = type_re.findall(_src)
    _owner_matches = list(re.finditer(r"\b(?:class|struct|interface)\s+(\w+)", _src))
    for _mm in _method_decl_re.finditer(_src):
        _visibility, _mods, _ret, _method_name, _params, _body_kind = _mm.groups()
        _owner = ""
        for _om in _owner_matches:
            if _om.start() > _mm.start(): break
            _owner = _om.group(1)
        if _body_kind == "{":
            _body = _extract_braced_body(_src, _mm.end() - 1)
        else:
            _end = _src.find(";", _mm.end())
            _body = _src[_mm.end():_end if _end >= 0 else min(len(_src), _mm.end() + 500)]
        _full = _ret.strip() + " " + _method_name + "(" + re.sub(r"\s+", " ", _params.strip()) + ")"
        _singletons = sorted(set(re.findall(r"\b([A-Z]\w*)\.Instance\b", _body)))
        _lookups = sorted(set(re.findall(
            r"\b(?:GetComponent|GetComponentInChildren|GetComponentInParent|FindObjectOfType|FindObjectsOfType)\s*<\s*([A-Z]\w*)",
            _body)))
        _static_calls = sorted(set(re.findall(r"\b([A-Z]\w*)\s*\.\s*(\w+)\s*\(", _body)))
        _dispatch = sorted(set(re.findall(r'\b(?:SendMessage|BroadcastMessage|Invoke|InvokeRepeating)\s*\(\s*"([^"]+)"', _body)))
        _coroutines = sorted(set(re.findall(r"\b(?:StartCoroutine|StopCoroutine|StopAllCoroutines)\s*\(", _body)))
        _rpcs = sorted(set(re.findall(r"\b(?:ServerRpc|ClientRpc|NetworkVariable|CustomMessagingManager|SendNamedMessage)\b", _body)))
        _anim = sorted(set(re.findall(r'\b(?:SetTrigger|SetBool|SetFloat|SetInteger|CrossFade|Play)\s*\(\s*"([^"]+)"', _body)))
        _saveload = sorted(set(re.findall(r"\b(?:JsonUtility|PlayerPrefs|File\.(?:Read|Write|Open)|Save\w*|Load\w*)\b", _body)))
        _known_refs = sorted(set(re.findall(r"\b([A-Z]\w*)\b", _body)) & set(_known_types_by_name))
        _method_map_rows.append([
            _path, _owner, _method_name, _visibility, _mods.strip(), _full,
            _line_at(_src, _mm.start()), ";".join(_singletons), ";".join(_lookups),
            ";".join("%s.%s" % x for x in _static_calls), ";".join(_known_refs),
            ";".join(_dispatch), ";".join(_coroutines), ";".join(_rpcs),
            ";".join(_anim), ";".join(_saveload)
        ])
        for _target in _singletons:
            for _target_path in _known_types_by_name.get(_target, []):
                _edge_counts[(_path, _target_path, "singleton-reference", _target)] += 1
                _edge_lines[(_path, _target_path, "singleton-reference", _target)].append(_line_at(_src, _mm.start()))
        for _target in _lookups:
            for _target_path in _known_types_by_name.get(_target, []):
                _edge_counts[(_path, _target_path, "component-lookup", _target)] += 1
                _edge_lines[(_path, _target_path, "component-lookup", _target)].append(_line_at(_src, _mm.start()))
        for _target, _called in _static_calls:
            for _target_path in _known_types_by_name.get(_target, []):
                _edge_counts[(_path, _target_path, "static-type-call", "%s.%s" % (_target, _called))] += 1
                _edge_lines[(_path, _target_path, "static-type-call", "%s.%s" % (_target, _called))].append(_line_at(_src, _mm.start()))
        for _target in _known_refs:
            for _target_path in _known_types_by_name.get(_target, []):
                if _target_path != _path:
                    _edge_counts[(_path, _target_path, "type-reference", _target)] += 1

write_csv("17-script-method-reference-map.csv", [
    "script_path","declaring_type_approx","method","visibility","modifiers","signature",
    "line","singleton_dependencies","component_type_lookups","static_type_calls",
    "known_type_mentions","string_dispatch_targets","coroutine_calls","network_symbols",
    "animator_parameter_calls","save_load_symbols"
], _method_map_rows)
write_csv("18-script-dependency-edges.csv", [
    "source_script","target_script","relationship","symbol","occurrences","source_lines"
], [[a,b,c,d,n,";".join(map(str, sorted(set(_edge_lines[(a,b,c,d)]))))]
    for (a,b,c,d), n in sorted(_edge_counts.items())])

# Expand scene and prefab component records into exact object/script attachment rows.
_component_rows_by_asset_go = defaultdict(list)
for _cr in component_rows:
    _component_rows_by_asset_go[(_cr[0], _cr[1])].append(_cr)

_scene_module_rows = []
_scene_script_counts = Counter()
for _scene_path in sorted(p for p in component_lookup_by_asset if p.endswith(".unity")):
    _scene_objects = [r for r in scene_rows if r[0] == _scene_path]
    _by_transform = {str(r[7]): r for r in _scene_objects if r[7]}
    for _obj in _scene_objects:
        _asset, _goid, _name, _layer, _active, _comps, _parent, _transform, _children = _obj
        _root = _obj
        _depth = 0
        _parent_id = str(_parent or "")
        _seen = set()
        while _parent_id and _parent_id not in {"0", "None"} and _parent_id in _by_transform and _parent_id not in _seen:
            _seen.add(_parent_id)
            _root = _by_transform[_parent_id]
            _depth += 1
            _parent_id = str(_root[6] or "")
        _root_id, _root_name = _root[1], _root[2]
        _attached = _component_rows_by_asset_go.get((_scene_path, _goid), [])
        if not _attached:
            _scene_module_rows.append([_scene_path,_root_id,_root_name,_goid,_name,_depth,_parent,
                                      "", "", _active, _layer])
        for _comp in _attached:
            _script = _comp[6]
            if _script: _scene_script_counts[(_script,_scene_path)] += 1
            _scene_module_rows.append([_scene_path,_root_id,_root_name,_goid,_name,_depth,_parent,
                                      _comp[5],_script,_active,_layer])

write_csv("19-scene-object-script-map.csv", [
    "scene","root_gameobject_file_id","root_name","gameobject_file_id","gameobject_name",
    "depth_from_root","parent_transform_file_id","component_type","script_path","active","layer"
], _scene_module_rows)

_prefab_usage_rows = []
_prefab_script_counts = Counter()
for (_asset, _goid), _attached in sorted(_component_rows_by_asset_go.items()):
    if not _asset.endswith(".prefab"): continue
    for _comp in _attached:
        if _comp[5] == "MonoBehaviour" or _comp[5] == "missing-component-fileID":
            _prefab_usage_rows.append([_asset,_goid,_comp[2],_comp[3],_comp[5],_comp[6],_comp[7]])
            if _comp[6]: _prefab_script_counts[(_comp[6],_asset)] += 1
write_csv("20-prefab-script-usage.csv", [
    "prefab_path","gameobject_file_id","gameobject_name","component_file_id",
    "component_type","script_path","script_guid"
], _prefab_usage_rows)

_crossref_rows = []
_all_script_paths = sorted(_source_by_path)
for _script in _all_script_paths:
    _scenes = sorted((scene,count) for (script,scene),count in _scene_script_counts.items() if script == _script)
    _prefabs = sorted((prefab,count) for (script,prefab),count in _prefab_script_counts.items() if script == _script)
    _crossref_rows.append([
        _script, sum(n for _,n in _scenes), len(_scenes),
        ";".join("%s (%s)" % (p,n) for p,n in _scenes),
        sum(n for _,n in _prefabs), len(_prefabs),
        ";".join("%s (%s)" % (p,n) for p,n in _prefabs)
    ])
write_csv("21-script-scene-prefab-crossref.csv", [
    "script_path","scene_component_instances","scene_count","scene_usage",
    "prefab_component_instances","prefab_count","prefab_usage"
], _crossref_rows)

# Single-row-per-script migration catalog: joins role/risk estimates with concrete
# scene and prefab attachment counts, so migration planning does not need to
# manually reconcile separate CSV files.
_migration_catalog_rows = []
_crossref_by_script = {_row[0]: _row for _row in _crossref_rows}
for _responsibility in _responsibility_rows:
    _crossref = _crossref_by_script.get(_responsibility[0], [
        _responsibility[0], 0, 0, "", 0, 0, ""
    ])
    _previous_catalog_row = _previous_migration_catalog.get(_responsibility[0], {})
    _migration_catalog_rows.append([
        _responsibility[0], _previous_catalog_row.get("area") or _responsibility[1], _responsibility[2],
        _responsibility[3], _responsibility[4], _responsibility[5],
        _responsibility[6], _responsibility[7], _responsibility[8],
        _responsibility[9], _responsibility[10], _responsibility[11],
        _responsibility[12], _responsibility[13], _responsibility[14],
        _responsibility[15], _responsibility[16], _responsibility[17],
        _responsibility[18], _responsibility[19], _responsibility[20],
        _responsibility[21],
        _previous_catalog_row.get("risk_tags") or _responsibility[22],
        _previous_catalog_row.get("refactor_direction") or _responsibility[23],
        _crossref[1], _crossref[2], _crossref[3],
        _crossref[4], _crossref[5], _crossref[6]
    ])
write_csv("28-script-migration-catalog.csv", [
    "script","area","source_bytes","types_approx","methods_approx","unity_callbacks",
    "reflection_calls","dispatch_coroutines","pool_calls","network_symbols","spatial_calls",
    "animator_calls","save_load_symbols","component_lookups","serialization_attributes",
    "network_call_sites","pool_call_sites","spatial_call_sites","animator_call_sites",
    "save_load_call_sites","component_lookup_call_sites","contract_string_call_sites",
    "risk_tags","refactor_direction","scene_component_instances","scene_count","scene_usage",
    "prefab_component_instances","prefab_count","prefab_usage"
], _migration_catalog_rows)



# Additional architecture closure reports: serialized contracts, public API callsites,
# inheritance, and candidate work inside per-frame Unity callbacks.
_serialized_rows = []
_public_api_rows = []
_inheritance_rows = []
_frame_candidate_rows = []
_field_re = re.compile(
    r"(?m)^[ \t]*(?P<attrs>(?:\[[^\n]+\]\s*)*)"
    r"(?P<vis>public|private|protected|internal)\s+"
    r"(?P<mods>(?:(?:static|readonly|const|volatile|new)\s+)*)"
    r"(?P<type>[\w.<>,\[\]?]+)\s+(?P<name>\w+)\s*(?:=|;)"
)
_class_re = re.compile(r"\b(class|struct|interface)\s+(\w+)(?:\s*:\s*([^\{]+))?")
_frame_names = {"Update", "FixedUpdate", "LateUpdate"}
_expensive_patterns = {
    "scene-search": re.compile(r"\b(?:FindObjectOfType|FindObjectsOfType|FindFirstObjectByType|FindAnyObjectByType|GameObject\.Find|FindGameObjectWithTag)\s*\("),
    "component-search": re.compile(r"\b(?:GetComponent|GetComponentInChildren|GetComponentInParent|GetComponentsInChildren)\s*(?:<[^>]+>)?\s*\("),
    "instantiate-destroy": re.compile(r"\b(?:Instantiate|Destroy|DestroyImmediate)\s*\("),
    "linq": re.compile(r"\.(?:Where|Select|OrderBy|OrderByDescending|FirstOrDefault|ToList|ToArray|Any|Count|Distinct)\s*\("),
    # Unity value types (Vector2/3, Quaternion, RaycastHit) are not managed heap allocations.
    "managed-allocation": re.compile(r"\bnew\s+(?:List|Dictionary|HashSet|Queue|Stack|StringBuilder|WaitFor|\w+\[)"),
    "serialization-io": re.compile(r"\b(?:JsonUtility|File\.|Directory\.|PlayerPrefs)"),
    "spatial-query": re.compile(r"\b(?:GetGridByWorldPos|GetFarestGrid|GetCurrMap|OverlapCircle|OverlapBox|Raycast|SphereCast)\s*\("),
    "coroutine-scheduling": re.compile(r"\b(?:StartCoroutine|Invoke|InvokeRepeating)\s*\("),
}
for _path, _src in _source_by_path.items():
    _classes = list(_class_re.finditer(_src))
    for _cm in _classes:
        _inheritance_rows.append([_path, _cm.group(2), re.sub(r"\s+", " ", (_cm.group(3) or "").strip()), _line_at(_src, _cm.start())])
    _decl_spans = []
    for _fm in _field_re.finditer(_src):
        _attrs, _vis, _mods, _type, _name = (_fm.group("attrs"), _fm.group("vis"), _fm.group("mods"), _fm.group("type"), _fm.group("name"))
        _is_unity_serialized = (
            "NonSerialized" not in _attrs and (
                "SerializeField" in _attrs or "SerializeReference" in _attrs or
                (_vis == "public" and not any(x in _mods.split() for x in ("static", "const", "readonly")))
            )
        )
        if _is_unity_serialized:
            _line = _line_at(_src, _fm.start())
            _kind = "SerializeReference" if "SerializeReference" in _attrs else ("SerializeField" if "SerializeField" in _attrs else "public-field-candidate")
            _serialized_rows.append([_path, _name, _type, _vis, _mods.strip(), _kind, _line, _attrs.strip()])
        _decl_spans.append((_fm.start(), _fm.end()))
# Build one textual callsite index; avoid rescanning the whole project per method.
_callsite_index = defaultdict(list)
_method_declaration_locations = set()
for _source_path, _source_text in _source_by_path.items():
    for _decl in _method_decl_re.finditer(_source_text):
        _method_declaration_locations.add((_source_path, _line_at(_source_text, _decl.start()), _decl.group(4)))
    for _call in re.finditer(r"\b(\w+)\s*\(", _source_text):
        _call_name = _call.group(1)
        _call_line = _line_at(_source_text, _call.start())
        if (_source_path, _call_line, _call_name) in _method_declaration_locations:
            continue
        _callsite_index[_call_name].append((_source_path, _call_line))

# Emit call candidates for each public/protected method declaration.
for _row in _method_map_rows:
    if _row[3] not in {"public", "protected"}: continue
    _path, _name, _decl_line = _row[0], _row[2], int(_row[6])
    _hits = _callsite_index.get(_name, [])
    _public_api_rows.append([_path, _row[1], _name, _row[5], _decl_line, len(_hits),
                             ";".join("%s:%s" % x for x in _hits[:80]),
                             "textual call candidates; overload/dispatch/reflection not resolved"])
# Frame callback scan is separate from public API iteration and runs once per script.
for _source_path, _source_text in _source_by_path.items():
    for _mm in _method_decl_re.finditer(_source_text):
        _method_name = _mm.group(4)
        if _method_name not in _frame_names or _mm.group(6) != "{": continue
        _body = _extract_braced_body(_source_text, _mm.end()-1)
        for _category, _rx in _expensive_patterns.items():
            for _hit in _rx.finditer(_body):
                _line = _line_at(_source_text, _mm.start()) + _body.count("\n", 0, _hit.start()) + 1
                _frame_candidate_rows.append([_source_path, _method_name, _line, _category,
                    re.sub(r"\s+", " ", _body[max(0,_hit.start()-100):_hit.end()+120])[:260],
                    "static candidate only; profile runtime before optimizing"])

write_csv("22-unity-serialized-field-candidates.csv", [
    "script_path","field","type","visibility","modifiers","serialization_kind","line","attributes"
], _serialized_rows)
write_csv("23-public-api-callsite-candidates.csv", [
    "declaring_script","declaring_type_approx","method","signature","declaration_line",
    "textual_call_count","callsite_candidates","interpretation"
], _public_api_rows)
write_csv("24-type-inheritance-map.csv", [
    "script_path","type","base_types_or_interfaces_approx","line"
], _inheritance_rows)
write_csv("25-frame-callback-cost-candidates.csv", [
    "script_path","callback","line","candidate_category","context","interpretation"
], _frame_candidate_rows)

summary += [
    "- Synthetic DebugUI script components with verified remap: %s" % len(debugui_remap_rows),
    "- Synthetic DebugUI remap expected count: %s" % debugui_expected_count,
    "- Synthetic DebugUI remap unmapped components: %s" % debugui_unmapped_count,
    "- Synthetic DebugUI remap count mismatches: %s" % len(debugui_count_mismatches),
    "- DebugUI remap report: 27-debugui-script-remap.csv",
]
summary += [
    "- Shader files with explicit GLES2 static blockers: %s" % _shader_gles2_blockers,
    "- Shader files requiring GLES2 manual review: %s" % _shader_gles2_review,
    "- GLES2 shader compatibility report: 10-gles2-shader-compatibility.csv",
]
summary += [
    "", "## Additional architecture closure indexes",
    "- Unity serialized field candidates: %s" % len(_serialized_rows),
    "- Public/protected method callsite candidates: %s" % len(_public_api_rows),
    "- Type inheritance/interface declarations: %s" % len(_inheritance_rows),
    "- Potential expensive operations inside Update/FixedUpdate/LateUpdate: %s" % len(_frame_candidate_rows),
    "- These are static navigation aids; public call counts do not prove dead code and frame candidates do not prove performance regressions."
]
(OUT / "00-summary.md").write_text("\n".join(summary) + "\n", encoding="utf-8")


# Serializable JSON contract inventory for save models and network DTOs.
_contract_rows = []
for _path, _src in _source_by_path.items():
    if not ("/04_Save/Models/" in _path or "/03_Multiplayer/Messages/" in _path):
        continue
    _classes = list(re.finditer(r"(?m)^\s*(?:public|internal)\s+(?:partial\s+)?class\s+(\w+)", _src))
    for _ci, _cm in enumerate(_classes):
        _end = _classes[_ci+1].start() if _ci+1 < len(_classes) else len(_src)
        _start = _cm.start()
        # Inspect only the contiguous attribute block immediately above this
        # declaration. A fixed-size prefix can accidentally inherit a previous
        # class's [Serializable] marker and misclassify the next class.
        _preceding_lines = _src[:_start].splitlines()
        _attribute_lines = []
        for _line in reversed(_preceding_lines):
            _stripped = _line.strip()
            if not _stripped or _stripped.startswith("//"):
                continue
            if _stripped.startswith("[") and _stripped.endswith("]"):
                _attribute_lines.append(_stripped)
                continue
            break
        _serializable = any(
            re.search(r"(?<![\w.])(?:global::)?(?:System\.)?Serializable(?:Attribute)?(?!\w)", _line)
            for _line in _attribute_lines
        )
        _class_name = _cm.group(1)
        _class_body_open = _src.find("{", _cm.end(), _end)
        _class_body = _extract_braced_body(_src, _class_body_open) if _class_body_open >= 0 else ""
        _fields = []
        for _fm in _field_re.finditer(_class_body):
            if _fm.group("vis") != "public" or "NonSerialized" in _fm.group("attrs"):
                continue
            _fields.append("%s:%s" % (_fm.group("name"), _fm.group("type")))
        _contract_rows.append([
            _path, _class_name, "Serializable" if _serializable else "MISSING-Serializable-attribute",
            ";".join(_fields), len(_fields),
            "Review JsonUtility compatibility; attribute check is source-text heuristic"
        ])
write_csv("26-save-and-network-contract-schema.csv", [
    "source_path","class","serializable_attribute","public_field_schema","field_count","interpretation"
], _contract_rows)
summary += [
    "- Save/network contract classes indexed: %s" % len(_contract_rows),
    "- Classes without adjacent [Serializable] attribute: %s" % sum(1 for r in _contract_rows if r[2] != "Serializable"),
    "- Classes needing serialization review: %s" % ("; ".join("%s:%s" % (r[0], r[1]) for r in _contract_rows if r[2] != "Serializable") or "none")
]
(OUT / "00-summary.md").write_text("\n".join(summary) + "\n", encoding="utf-8")


# Shader/material lookup index. This complements serialized material references:
# a shader with no material GUID can still be loaded dynamically by code.
_shader_lookup_patterns = {
    "Shader.Find": re.compile(r'\bShader\.Find\s*\(\s*(?P<argument>[^,)]+)'),
    "Resources.Load<Shader>": re.compile(r'\bResources\.Load\s*<\s*Shader\s*>\s*\(\s*(?P<argument>[^,)]+)'),
    "Resources.Load<Material>": re.compile(r'\bResources\.Load\s*<\s*Material\s*>\s*\(\s*(?P<argument>[^,)]+)'),
    "Resources.Load(Type=Shader)": re.compile(r'\bResources\.Load\s*\(\s*(?P<argument>[^,)]+)\s*,\s*typeof\s*\(\s*Shader\s*\)\s*\)'),
    "Resources.Load(Type=Material)": re.compile(r'\bResources\.Load\s*\(\s*(?P<argument>[^,)]+)\s*,\s*typeof\s*\(\s*Material\s*\)\s*\)'),
    "Resources.LoadAll<Shader>": re.compile(r'\bResources\.LoadAll\s*<\s*Shader\s*>\s*\(\s*(?P<argument>[^,)]+)'),
    "Addressables.LoadAssetAsync<Shader>": re.compile(r'\bAddressables\.LoadAssetAsync\s*<\s*Shader\s*>\s*\(\s*(?P<argument>[^,)]+)'),
    "Addressables.LoadAssetAsync<Material>": re.compile(r'\bAddressables\.LoadAssetAsync\s*<\s*Material\s*>\s*\(\s*(?P<argument>[^,)]+)'),
    "AssetBundle.LoadAsset<Shader>": re.compile(r'\bAssetBundle\.LoadAsset\s*<\s*Shader\s*>\s*\(\s*(?P<argument>[^,)]+)'),
    "AssetBundle.LoadAsset<Material>": re.compile(r'\bAssetBundle\.LoadAsset\s*<\s*Material\s*>\s*\(\s*(?P<argument>[^,)]+)'),
    "AssetDatabase.LoadAssetAtPath<Shader>": re.compile(r'\bAssetDatabase\.LoadAssetAtPath\s*<\s*Shader\s*>\s*\(\s*(?P<argument>[^,)]+)'),
    "AssetDatabase.LoadAssetAtPath<Material>": re.compile(r'\bAssetDatabase\.LoadAssetAtPath\s*<\s*Material\s*>\s*\(\s*(?P<argument>[^,)]+)'),
}
_shader_lookup_rows = []
for _cs_path in cs_files:
    _cs_text = read(_cs_path)
    for _api, _rx in _shader_lookup_patterns.items():
        for _match in _rx.finditer(_cs_text):
            _argument = _match.group("argument").strip()
            _literal = _argument if string_re.fullmatch(_argument) else ""
            _shader_lookup_rows.append([
                rel(_cs_path),
                _cs_text.count("\n", 0, _match.start()) + 1,
                _api,
                _argument,
                _literal,
                "literal" if _literal else "dynamic-or-expression",
            ])

write_csv("30-shader-material-lookup-calls.csv", [
    "script_path", "line", "api", "argument", "literal_lookup", "lookup_kind"
], _shader_lookup_rows)
_runtime_shader_lookup_rows = [
    _r for _r in _shader_lookup_rows
    if not _r[2].startswith("AssetDatabase.")
]
_editor_shader_lookup_rows = [
    _r for _r in _shader_lookup_rows
    if _r[2].startswith("AssetDatabase.")
]
summary += [
    "- Runtime Shader/Material lookup callsites: %s" % len(_runtime_shader_lookup_rows),
    "- Literal runtime shader/material lookups: %s" %
        sum(1 for _r in _runtime_shader_lookup_rows if _r[5] == "literal"),
    "- Dynamic runtime shader/material lookups: %s" %
        sum(1 for _r in _runtime_shader_lookup_rows if _r[5] != "literal"),
    "- Editor AssetDatabase shader/material lookups: %s" % len(_editor_shader_lookup_rows),
    "- Shader/material lookup report: 30-shader-material-lookup-calls.csv",
]
(OUT / "00-summary.md").write_text("\n".join(summary) + "\n", encoding="utf-8")

print("\n".join(summary[-10:]))
