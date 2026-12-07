using System.Runtime.CompilerServices;

namespace SchoolERP.API.Extensions;

public static class RequestDtoExtensions
{
    /// <summary>
    /// The request, or an empty one (every field null) when the client sent no body: Node read a missing body as {}, so the
    /// service still answers with its own "x is required" message instead of a binding error.
    /// </summary>
    public static T OrEmpty<T>(this T? request) where T : class =>
        request ?? (T)RuntimeHelpers.GetUninitializedObject(typeof(T));
}
