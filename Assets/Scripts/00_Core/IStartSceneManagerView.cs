using UnityEngine;

public interface IStartSceneManagerView
{
    Animator BackLeft { get; }
    Animator BackCenter { get; }
    Animator BackRight { get; }
    Transform AlmanacTransform { get; }
    Transform StoreTransform { get; }
    TextMesh AdventureText { get; }
}
