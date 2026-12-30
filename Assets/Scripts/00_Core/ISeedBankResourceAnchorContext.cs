using UnityEngine;

/// <summary>
/// World-space destinations used by collected Sun and Moon resources.
/// </summary>
public interface ISeedBankResourceAnchorContext
{
    Transform SunAnchor { get; }
    Transform MoonAnchor { get; }
}
