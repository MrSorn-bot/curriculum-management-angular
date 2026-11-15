namespace CurriculumandCourse_System;

/// <summary>
/// A rule the user broke (duplicate, still in use, wrong state). The message is shown to the
/// user as-is and maps to 409 in the global handler.
///
/// It derives from InvalidOperationException so existing <c>catch (InvalidOperationException)</c>
/// blocks keep working; anything that is a plain InvalidOperationException is now treated as an
/// internal error (500, logged, message hidden).
/// </summary>
public class BusinessRuleException : InvalidOperationException
{
    public BusinessRuleException(string message) : base(message) { }
}

/// <summary>The requested record does not exist. Maps to 404 in the global handler.</summary>
public class NotFoundException : KeyNotFoundException
{
    public NotFoundException(string message) : base(message) { }
}
