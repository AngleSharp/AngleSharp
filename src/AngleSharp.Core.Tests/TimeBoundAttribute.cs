namespace AngleSharp.Core.Tests;

using System;
using NUnit.Framework;

/// <summary>
/// Marks tests that fail if they take too long, which skips them on the .NET Framework. What
/// they guard is how the time grows with the input. That is a property of the algorithm, so the
/// other targets already determine it - while the .NET Framework needs several times as long for
/// the same work, which only tells that the bound is too tight for it.
/// </summary>
[AttributeUsage(AttributeTargets.Class | AttributeTargets.Method)]
sealed class TimeBoundAttribute : PlatformAttribute
{
    public TimeBoundAttribute()
    {
        // This is how NUnit calls the .NET Framework; everything newer is "NetCore"
        Exclude = "Net";
    }
}
