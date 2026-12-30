using System;
using System.IO;
using System.Linq;
using System.Text.RegularExpressions;
using LifeVerseHub;
using NUnit.Framework;
using UnityEditor.PackageManager;
using UnityEngine;

/// <summary>Các mã lỗi trong SDK phải trùng với contracts/api/openapi.yaml.</summary>
public sealed class ContractCodeTests
{
    private static readonly string OpenApi =
        File.ReadAllText(Path.Combine(Application.dataPath, "../../contracts/api/openapi.yaml")).Replace("\r\n", "\n");

    [Test]
    public void ServerErrorsMatchOpenApi()
    {
        LifeVerseError[] sdkOnly = { LifeVerseError.NotStarted, LifeVerseError.NotSignedIn, LifeVerseError.Cancelled, LifeVerseError.Offline };
        string[] inSdk = Enum.GetValues(typeof(LifeVerseError)).Cast<LifeVerseError>().Except(sdkOnly).Select(e => e.ToString()).ToArray();
        CollectionAssert.AreEquivalent(CodesAfter("    Problem:"), inSdk);
    }

    [Test]
    public void RejectReasonsMatchOpenApi() => CollectionAssert.AreEquivalent(CodesAfter("    RejectReason:"), Enum.GetNames(typeof(RejectReason)));

    [Test]
    public void SdkVersionMatchesPackage() =>
        Assert.AreEqual(PackageInfo.FindForAssembly(typeof(LifeVerse).Assembly).version, LifeVerse.SdkVersion);

    /// <summary>Lấy danh sách enum đầu tiên sau một schema, đổi ITEM_NOT_OWNED thành ItemNotOwned.</summary>
    private static string[] CodesAfter(string schema)
    {
        int start = OpenApi.IndexOf("\n" + schema + "\n", StringComparison.Ordinal);
        Assert.GreaterOrEqual(start, 0, $"Không thấy {schema.Trim()} trong openapi.yaml");
        Match list = Regex.Match(OpenApi.Substring(start), @"enum:\n((?:\s+- [A-Z_]+\n)+)");
        return Regex.Matches(list.Groups[1].Value, "[A-Z_]+").Cast<Match>()
            .Select(m => string.Concat(m.Value.Split('_').Select(w => w[0] + w.Substring(1).ToLowerInvariant()))).ToArray();
    }
}
