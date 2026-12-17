namespace GHCAA.Domain;

// 37.16e. A step the election's conflict rules refuse. The message is one of
// Constants.Elections.ConflictErrors, and controllers turn it into a 409 carrying that code.
public sealed class ElectionConflictException(string code) : InvalidOperationException(code);
