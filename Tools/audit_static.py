#!/usr/bin/env python3
"""Read-only static audit for Unity projects; standard library only."""
import csv, re
from collections import Counter, defaultdict
from pathlib import Path

ROOT = Path(".")
ASSETS = ROOT / "Assets"
OUT = ROOT / "AuditReports"
OUT.mkdir(exist_ok=True)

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
            call_rows.append([rel(p), category, m.group(0).strip(), line, excerpt[:240]])
    for m in callbacks:
        call_rows.append([rel(p), "unity-callback", m.group(1), text.count("\n", 0, m.start()) + 1, ""])
    for m in string_re.finditer(text):
        value = m.group(0)
        if re.search(r"anim|prefab|resource|scene|event|rpc|network|shader|material|pool|grid|plant|zombie", value, re.I):
            call_rows.append([rel(p), "contract-string", value, text.count("\n", 0, m.start()) + 1, ""])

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

write_csv("01-script-index.csv", ["script","bytes","types","methods_approx","unity_callbacks","reflection_calls","dispatch_coroutines","pool_calls","network_symbols","spatial_calls","animator_calls","save_load_symbols","component_lookups","serialization_attributes"], script_rows)
write_csv("02-script-call-sites.csv", ["script","category","symbol","line","context"], call_rows)
write_csv("03-animation-events.csv", ["clip","record_type","function_or_curve_summary","same_name_method_candidate"], anim_rows)
write_csv("04-controller-graph.csv", ["controller","record_type","node_or_reference","details"], controller_rows)
write_csv("05-prefab-components.csv", ["prefab","game_object_file_id","name","layer","active","mono_behaviours","parent_transform_file_id","transform_file_id","child_transform_file_ids"], prefab_rows)
write_csv("06-scene-hierarchy.csv", ["scene","game_object_file_id","name","layer","active","mono_behaviours","parent_transform_file_id","transform_file_id","child_transform_file_ids"], scene_rows)
write_csv("07-asset-guid-references.csv", ["source_asset","line","guid","resolved_asset","status"], asset_ref_rows)
write_csv("08-materials.csv", ["material","shader_guid","shader_asset","keywords","texture_asset_paths"], material_rows)
write_csv("09-shaders.csv", ["shader","shader_name","grabpass","sample_scene_color","opaque_texture","stencil","blend","zwrite","passes","multi_compile"], shader_rows)

write_csv("11-unresolved-script-guid-references.csv", ["asset","component_file_id","game_object_file_id","script_guid","status"], unresolved_script_guid_rows)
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
