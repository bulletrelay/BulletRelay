namespace BulletRelay.Messaging.Models;

/// <summary>Event arguments for a new incoming message (text and/or location).<para>Аргументы события прихода нового сообщения (текстового и/или с геолокацией).</para></summary>
public sealed class BulletMessageReceivedEventArgs : EventArgs
{
    public required BulletMessage Message { get; init; }
}
