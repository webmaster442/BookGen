//-----------------------------------------------------------------------------
// (c) 2019-2026 Ruzsinszki Gábor
// This code is licensed under MIT license (see LICENSE for details)
//-----------------------------------------------------------------------------

using System.Diagnostics;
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

internal sealed class RuleLoader
{
    private readonly string _ruleFile;
    private const string RuleName = ".organize";

    public RuleLoader(string folder)
    {
        _ruleFile = Path.Combine(folder, RuleName);
    }

    public IReadOnlyList<OrganizeRule> LoadRules()
    {
        if (File.Exists(_ruleFile))
        {
            return Deserialize();
        }
        else
        {
            CreateDefaultFile();
            EditFile();
            return Deserialize();
        }
    }

    private void CreateDefaultFile()
    {
        var collection = JsonSerializer.Serialize(DefaultRulesProvider.Defaults.ToArray(), OrganizeRuleJsonContext.Default.OrganizeRuleArray);
        File.WriteAllText(_ruleFile, collection);
    }

    private void EditFile()
    {
        using var process = new Process();
        process.StartInfo.FileName = _ruleFile;
        process.StartInfo.UseShellExecute = true;
        process.Start();
        process.WaitForExit();
    }

    private OrganizeRule[] Deserialize()
    {
        OrganizeRule[]? collection = JsonSerializer.Deserialize<OrganizeRule[]>(File.ReadAllText(_ruleFile), OrganizeRuleJsonContext.Default.OrganizeRuleArray);
        return collection?.Length > 0 ? collection : [];
    }
}
