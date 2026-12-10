namespace Connectly.Domain.Entities.Reactions.Enums;

/// <summary>
/// The fixed set of reactions a chat message can receive. Only the type is stored;
/// the emoji glyph for each type is chosen by the client, so the look can change without a data migration.
/// </summary>
public enum ReactionType
{
    Heart = 1,
    Like = 2,
    Smile = 3,
    Laugh = 4,
    Wow = 5,
    Sad = 6,
    Angry = 7,
    Thanks = 8
}
