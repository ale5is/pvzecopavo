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


def method_body(source: str, signature: str) -> str:
    if source.count(signature) != 1:
        raise ValueError(f"Expected exactly one method signature {signature!r}")
    start = source.index(signature)
    opening = source.find("{", start)
    if opening < 0:
        raise ValueError(f"Method {signature!r} has no body")
    closing = matching_brace(source, opening)
    return source[start:closing + 1]


def validate_contract(server_source: str, client_source: str) -> None:
    receive_client = method_body(server_source, "public void ReceiveClientMessage(")
    if "clientId != NetworkManager.ServerClientId" not in receive_client:
        raise ValueError("ReceiveClientMessage no longer explicitly permits the local server ID")
    if "HandleClientMessage(" not in receive_client:
        raise ValueError("ReceiveClientMessage no longer dispatches to HandleClientMessage")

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
    identity_old = """        if (!clientPlayers.TryGetValue(
                clientId,
                out var player))
        {
            return;
        }"""
    identity_new = """        PlayerInfo player;

        if (clientId == NetworkManager.ServerClientId)
        {
            player = hostPlayer;
            if (player == null)
                return;
        }
        else if (!clientPlayers.TryGetValue(
                     clientId,
                     out player))
        {
            return;
        }"""
    if server_source.count(identity_old) != 1:
        raise ValueError("Expected exactly one remote-only player lookup in HandleClientMessage")
    result = server_source.replace(identity_old, identity_new, 1)

    send_anchor = """        if (!IsServer)
            return;

        var manager =
            NetworkManager.Singleton;"""
    send_replacement = """        if (!IsServer)
            return;

        if (clientId == NetworkManager.ServerClientId)
        {
            OnlineNetworkClient.Instance?.ReceiveMessage(
                type1,
                type2,
                content ?? "");
            return;
        }

        var manager =
            NetworkManager.Singleton;"""
    if result.count(send_anchor) != 1:
        raise ValueError("Expected exactly one SendMessageToClient server guard")
    result = result.replace(send_anchor, send_replacement, 1)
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
