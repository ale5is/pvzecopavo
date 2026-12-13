#!/usr/bin/env python3
"""Prepare (without applying) the authoritative host loopback routing fix.

This tool changes only a generated diff for OnlineNetworkServer.cs. The audit
branch remains read-only with respect to runtime/gameplay source files.
"""
from __future__ import annotations

import argparse
import difflib
import re
import sys
from pathlib import Path

ROOT = Path(__file__).resolve().parents[1]
SERVER = ROOT / "Assets/Scripts/03_Multiplayer/OnlineNetcode/OnlineNetworkServer.cs"
CLIENT = ROOT / "Assets/Scripts/03_Multiplayer/OnlineNetcode/OnlineNetworkClient.cs"


def matching_brace(source: str, opening: int) -> int:
    depth = 0
    quote = None
    escaped = False
    line_comment = False
    block_comment = False
    i = opening
    while i < len(source):
        ch = source[i]
        nxt = source[i + 1] if i + 1 < len(source) else ""
        if line_comment:
            if ch == "\n":
                line_comment = False
        elif block_comment:
            if ch == "*" and nxt == "/":
                block_comment = False
                i += 1
        elif quote:
            if escaped:
                escaped = False
            elif ch == "\\":
                escaped = True
            elif ch == quote:
                quote = None
        elif ch == "/" and nxt == "/":
            line_comment = True
            i += 1
        elif ch == "/" and nxt == "*":
            block_comment = True
            i += 1
        elif ch in ("'", '"'):
            quote = ch
        elif ch == "{":
            depth += 1
        elif ch == "}":
            depth -= 1
            if depth == 0:
                return i
        i += 1
    raise ValueError("Unbalanced C# braces")


def method_span(source: str, signature: str) -> tuple[int, int]:
    if source.count(signature) != 1:
        raise ValueError(f"Expected exactly one method signature {signature!r}")
    start = source.index(signature)
    opening = source.find("{", start)
    if opening < 0:
        raise ValueError(f"Method {signature!r} has no body")
    return start, matching_brace(source, opening) + 1


def method_body(source: str, signature: str) -> str:
    start, end = method_span(source, signature)
    return source[start:end]


def replace_in_method(
    source: str,
    signature: str,
    pattern: re.Pattern[str],
    replacement,
) -> tuple[str, int]:
    start, end = method_span(source, signature)
    body = source[start:end]
    updated, count = pattern.subn(replacement, body)
    return source[:start] + updated + source[end:], count


def validate_contract(server_source: str, client_source: str) -> None:
    receive_client = method_body(server_source, "public void ReceiveClientMessage(")
    if "clientId != NetworkManager.ServerClientId" not in receive_client:
        raise ValueError("ReceiveClientMessage no longer explicitly permits the local server ID")
    if "HandleClientMessage(" not in receive_client:
        raise ValueError("ReceiveClientMessage no longer dispatches to HandleClientMessage")

    on_network_spawn = method_body(server_source, "public override void OnNetworkSpawn(")
    if "InitializeHostPlayer();" not in on_network_spawn:
        raise ValueError("OnNetworkSpawn no longer initializes host identity")

    broadcast = method_body(server_source, "private void SendMessage(")
    if (
        "NetworkManager.ServerClientId" not in broadcast
        or "continue;" not in broadcast
    ):
        raise ValueError("Broadcast must continue excluding the authoritative host")

    except_send = method_body(server_source, "private void SendMessageExcept(")
    if (
        "NetworkManager.ServerClientId" not in except_send
        or "excludedClientId" not in except_send
        or "continue;" not in except_send
    ):
        raise ValueError("SendMessageExcept host/excluded-client behavior changed")

    initialize_host = method_body(server_source, "private void InitializeHostPlayer(")
    if "hostPlayer = new PlayerInfo" not in initialize_host:
        raise ValueError("InitializeHostPlayer no longer creates the host PlayerInfo")

    send_msg = method_body(client_source, "private void SendMsg(")
    if (
        "if (manager.IsServer)" not in send_msg
        or "ReceiveClientMessage(" not in send_msg
        or "NetworkManager.ServerClientId" not in send_msg
    ):
        raise ValueError("Host SendMsg loopback producer changed; re-audit before patching")

    local_receive = method_body(client_source, "public void ReceiveMessage(\n        byte type1,")
    if "ProcessMessage(" not in local_receive:
        raise ValueError("Local ReceiveMessage overload no longer dispatches to ProcessMessage")

    handle = method_body(server_source, "private void HandleClientMessage(")
    if "ConsumeMessageRate(" not in handle or "ProcessGameMessage(" not in handle:
        raise ValueError("Existing rate limits/game dispatch are not present in HandleClientMessage")

    send = method_body(server_source, "private void SendMessageToClient(")
    if "SendNamedMessageToClient(" not in send:
        raise ValueError("Remote SendMessageToClient route changed; re-audit before patching")


def transform(server_source: str) -> str:
    identity_pattern = re.compile(
        r"(?m)^(?P<indent>[ \t]*)if \(!clientPlayers\.TryGetValue\(\s*"
        r"clientId,\s*out var player\)\s*\)\s*\{\s*return;\s*\}"
    )

    def replace_identity(match: re.Match[str]) -> str:
        indent = match.group("indent")
        unit = "\t" if "\t" in indent else "    "
        inner = indent + unit
        return (
            f"{indent}PlayerInfo player;\n\n"
            f"{indent}if (clientId == NetworkManager.ServerClientId)\n"
            f"{indent}{{\n"
            f"{inner}player = hostPlayer;\n"
            f"{inner}if (player == null)\n"
            f"{inner}    return;\n"
            f"{indent}}}\n"
            f"{indent}else if (!clientPlayers.TryGetValue(\n"
            f"{inner}clientId,\n"
            f"{inner}out player))\n"
            f"{indent}{{\n"
            f"{inner}return;\n"
            f"{indent}}}"
        )

    handle_start, handle_end = method_span(
        server_source,
        "private void HandleClientMessage(",
    )
    handle_body = server_source[handle_start:handle_end]
    updated_handle, identity_count = identity_pattern.subn(
        replace_identity,
        handle_body,
    )
    if identity_count == 0:
        migrated_identity = re.compile(
            r"PlayerInfo player;\s*"
            r"if \(clientId == NetworkManager\.ServerClientId\)\s*"
            r"\{\s*player = hostPlayer;\s*if \(player == null\)\s*return;\s*\}\s*"
            r"else if \(!clientPlayers\.TryGetValue\(\s*clientId,\s*out player\)\)\s*"
            r"\{\s*return;\s*\}",
            re.S,
        )
        if len(migrated_identity.findall(handle_body)) != 1:
            raise ValueError("Expected one original or migrated player lookup in HandleClientMessage")
        updated_handle = handle_body
    elif identity_count != 1:
        raise ValueError(
            f"Expected one remote-only player lookup in HandleClientMessage, found {identity_count}"
        )
    result = (
        server_source[:handle_start]
        + updated_handle
        + server_source[handle_end:]
    )

    send_pattern = re.compile(
        r"(?m)^(?P<indent>[ \t]*)if \(!IsServer\)\n"
        r"(?P=indent)[ \t]+return;\n\s*"
        r"(?P=indent)var manager =\n"
        r"(?P=indent)[ \t]+NetworkManager\.Singleton;"
    )

    def replace_send(match: re.Match[str]) -> str:
        indent = match.group("indent")
        unit = "\t" if "\t" in indent else "    "
        inner = indent + unit
        return (
            f"{indent}if (!IsServer)\n"
            f"{inner}return;\n\n"
            f"{indent}if (clientId == NetworkManager.ServerClientId)\n"
            f"{indent}{{\n"
            f"{inner}OnlineNetworkClient.Instance?.ReceiveMessage(\n"
            f"{inner}{unit}type1,\n"
            f"{inner}{unit}type2,\n"
            f"{inner}{unit}content ?? \"\");\n"
            f"{inner}return;\n"
            f"{indent}}}\n\n"
            f"{indent}var manager =\n"
            f"{inner}NetworkManager.Singleton;"
        )

    send_start, send_end = method_span(
        result,
        "private void SendMessageToClient(",
    )
    send_body = result[send_start:send_end]
    updated_send, send_count = send_pattern.subn(
        replace_send,
        send_body,
    )
    if send_count == 0:
        local_route = re.compile(
            r"if \(clientId == NetworkManager\.ServerClientId\)\s*"
            r"\{\s*OnlineNetworkClient\.Instance\?\.ReceiveMessage\(\s*"
            r"type1,\s*type2,\s*content \?\? \"\"\);\s*return;\s*\}\s*"
            r"var manager =\s*NetworkManager\.Singleton;",
            re.S,
        )
        if len(local_route.findall(send_body)) != 1:
            raise ValueError("Expected one original or migrated SendMessageToClient server route")
        updated_send = send_body
    elif send_count != 1:
        raise ValueError(
            f"Expected one SendMessageToClient server guard, found {send_count}"
        )
    result = result[:send_start] + updated_send + result[send_end:]
    return result


def main() -> int:
    parser = argparse.ArgumentParser()
    parser.add_argument("--write", action="store_true", help="print the proposed unified patch")
    args = parser.parse_args()
    try:
        server = SERVER.read_text(encoding="utf-8")
        client = CLIENT.read_text(encoding="utf-8")
        validate_contract(server, client)
        updated = transform(server)
        validate_contract(updated, client)
    except (OSError, ValueError) as exc:
        print(f"Host loopback contract validation failed: {exc}", file=sys.stderr)
        return 1

    patch = "".join(
        difflib.unified_diff(
            server.splitlines(keepends=True),
            updated.splitlines(keepends=True),
            fromfile="a/Assets/Scripts/03_Multiplayer/OnlineNetcode/OnlineNetworkServer.cs",
            tofile="b/Assets/Scripts/03_Multiplayer/OnlineNetcode/OnlineNetworkServer.cs",
        )
    )
    if not patch:
        print("Host loopback patch is already present; no replacement needed.")
        return 0
    if args.write:
        sys.stdout.write(patch)
    else:
        print("Host loopback source contract verified; receiver/server patch is ready with --write.")
    return 0


if __name__ == "__main__":
    raise SystemExit(main())
