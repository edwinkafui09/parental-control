using System;
using System.Collections.Generic;

public class ContentAnalyzer
{
    private static readonly HashSet<string> AdultKeywords = new(StringComparer.OrdinalIgnoreCase)
    {
        "adult", "xxx", "porn", "gambling", "casino"
    };

    public bool ShouldBlock(string domain)
    {
        if (string.IsNullOrWhiteSpace(domain))
            return false;

        foreach (var keyword in AdultKeywords)
        {
            if (domain.Contains(keyword, StringComparison.OrdinalIgnoreCase))
                return true;
        }

        return false;
    }
}
