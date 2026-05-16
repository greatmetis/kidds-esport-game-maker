using System.Collections.Generic;

namespace GameMaker.Services;

public sealed class FormSaveResult
{
    public bool IsSuccess { get; }
    public IReadOnlyDictionary<string, string> Errors { get; }
    public string Message { get; }

    private FormSaveResult(bool isSuccess, Dictionary<string, string> errors, string message)
    {
        IsSuccess = isSuccess;
        Errors = errors;
        Message = message;
    }

    /// <summary>
    /// Creates a successful save result that the UI can use to refresh and close the modal.
    /// </summary>
    public static FormSaveResult Success(string message)
    {
        return new FormSaveResult(true, new Dictionary<string, string>(), message);
    }

    /// <summary>
    /// Creates a failed save result that contains field errors and a UI message.
    /// </summary>
    public static FormSaveResult Failure(Dictionary<string, string> errors, string message)
    {
        return new FormSaveResult(false, errors, message);
    }
}
