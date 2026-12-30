"""Read OnlineNetworkServer as one compiled partial component for source guards."""

from pathlib import Path


def read_online_network_server_source(root: Path) -> str:
    directory = root / "Assets/Scripts/03_Multiplayer/OnlineNetcode"
    main = directory / "OnlineNetworkServer.cs"
    partials = sorted(directory.glob("OnlineNetworkServer.*.cs"))
    return "\n".join(path.read_text(encoding="utf-8") for path in [main, *partials])
