using UnityEngine;

// Whatever counts and shows the secrets of a screen (see RetroMenuSecrets and RetroRoomSecrets).
public abstract class RetroSecretHost : MonoBehaviour
{
    public abstract void Found(RetroSecret secret);
}
