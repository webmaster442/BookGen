//-----------------------------------------------------------------------------
// (c) 2019-2026 Ruzsinszki Gábor
// This code is licensed under MIT license (see LICENSE for details)
//-----------------------------------------------------------------------------

namespace BookGen.Lib;

public sealed record class PlantUmlSettings
{
    public enum ServerMethod
    {
        GET,
        POST
    }

    public required string PlantUmlServerPath { get; init; }
    public required bool UseServerRendering { get; init; }
    public required ServerMethod PlantUmlServerMethod { get; init; }
}
