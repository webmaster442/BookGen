//-----------------------------------------------------------------------------
// (c) 2019-2026 Ruzsinszki Gábor
// This code is licensed under MIT license (see LICENSE for details)
//-----------------------------------------------------------------------------

using System.Text.Json;
using System.Text.Json.Serialization;

namespace BookGen.Shellprog.CommandCode.Organize;

[JsonSerializable(typeof(OrganizeRule[]))]
[JsonSourceGenerationOptions(WriteIndented = true,
                             PropertyNamingPolicy = JsonKnownNamingPolicy.CamelCase,
                             AllowTrailingCommas = true,
                             ReadCommentHandling = JsonCommentHandling.Skip)]
internal sealed partial class OrganizeRuleJsonContext : JsonSerializerContext
{

}
