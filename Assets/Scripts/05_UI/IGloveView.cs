using UnityEngine;

public interface IGloveView
{
    Transform GloveImage { get; }
    Sprite AllGlove1 { get; set; }
    Sprite AllGlove2 { get; set; }
    Sprite PlantGlove1 { get; set; }
    Sprite PlantGlove2 { get; set; }
    Sprite ZombieGlove1 { get; set; }
    Sprite ZombieGlove2 { get; set; }
}
