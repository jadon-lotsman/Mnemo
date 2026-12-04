namespace Mnemo.Infrastructure.RequestResults.ErrorCodes
{
    public enum ErrorCode
    {
        // BadRequest
        InvalidData,
        InvalidSignature,
        InvalidPassword,

        // NotFound
        UserNotFound,
        GlossaryNotFound,
        EntryNotFound,
        LinkNotFound,
        StateNotFound,
        RepetitionNotFound,
        TaskNotFound,

        // Conflict/Dublicate
        EntryHasLinks,
        UsernameTaken,
        DuplicateEntry,

        // UnprocessableEntity
        TaskGenerationFailed,
        ExternalDictionaryError,
    }
}
