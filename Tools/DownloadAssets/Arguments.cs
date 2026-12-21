internal class Arguments
{
    public bool MatchingPlatformOnly { get; private set; }

    public static Arguments Parse(string[] args)
    {
        Arguments result = new()
        {
            MatchingPlatformOnly = args.Contains("--matching-platform-only")
        };

        return result;
    }
}
